using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Une salle du plan : position sur la grille, type, modèle choisi, portes, et son état pendant la partie.</summary>
public sealed class RoomNode
{
    public int id, gx, gy, depth, seed;
    public RoomType type;
    public RoomTemplate template;
    /// <summary>Porte vers le voisin dans cette direction (0 N, 1 E, 2 S, 3 O).</summary>
    public readonly bool[] doors = new bool[4];
    /// <summary>Porte verrouillée par la clé du boss.</summary>
    public readonly bool[] needsKey = new bool[4];
    public bool hasKey;                     // le coffre de cette salle contient la clé du boss

    // état de la partie
    public bool visited, cleared, looted, fountainUsed;

    public int Degree { get { int n = 0; for (int i = 0; i < 4; i++) if (doors[i]) n++; return n; } }

    public ExitMask DoorMask
    {
        get { int m = 0; for (int i = 0; i < 4; i++) if (doors[i]) m |= 1 << i; return (ExitMask)m; }
    }
}

public sealed class DungeonLayout
{
    public int seed;
    public readonly List<RoomNode> rooms = new List<RoomNode>();
    public RoomNode start, boss;

    public RoomNode At(int gx, int gy)
    {
        foreach (var r in rooms) if (r.gx == gx && r.gy == gy) return r;
        return null;
    }

    /// <summary>Salle de l'autre côté de la porte 'dir' (null s'il n'y a pas de porte).</summary>
    public RoomNode Neighbor(RoomNode n, int dir)
    {
        if (n == null || !n.doors[dir]) return null;
        return At(n.gx + DungeonGenerator.DX[dir], n.gy + DungeonGenerator.DY[dir]);
    }

    public int Count(RoomType t) { int c = 0; foreach (var r in rooms) if (r.type == t) c++; return c; }
}

/// <summary>
/// Génère le plan d'un donjon : des salles sur une grille reliées en arbre (+ quelques boucles), avec départ, boss au bout d'une impasse,
/// trésors dans les impasses, repos à mi-chemin, porte du boss verrouillée et sa clé cachée dans un trésor. Pur C# : même graine = même plan.
/// </summary>
public static class DungeonGenerator
{
    public static readonly int[] DX = { 0, 1, 0, -1 };
    public static readonly int[] DY = { 1, 0, -1, 0 };

    public static int Opposite(int dir) { return (dir + 2) % 4; }

    static long Key(int x, int y) { return ((long)(x + 4096) << 20) | (long)(y + 4096); }

    static void Connect(RoomNode a, int dir, RoomNode b)
    {
        a.doors[dir] = true;
        b.doors[Opposite(dir)] = true;
    }

    static int CountNeighbors(Dictionary<long, RoomNode> grid, int x, int y)
    {
        int n = 0;
        for (int d = 0; d < 4; d++) if (grid.ContainsKey(Key(x + DX[d], y + DY[d]))) n++;
        return n;
    }

    static void Shuffle<T>(IList<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T t = list[i]; list[i] = list[j]; list[j] = t;
        }
    }

    static void ComputeDepth(DungeonLayout layout)
    {
        foreach (var r in layout.rooms) r.depth = -1;
        var queue = new Queue<RoomNode>();
        layout.start.depth = 0;
        queue.Enqueue(layout.start);
        while (queue.Count > 0)
        {
            var r = queue.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                var n = layout.Neighbor(r, d);
                if (n != null && n.depth < 0) { n.depth = r.depth + 1; queue.Enqueue(n); }
            }
        }
    }

    public static DungeonLayout Generate(DungeonConfig cfg, int seed)
    {
        var rng = new System.Random(seed);
        int min = Mathf.Max(5, cfg.minRooms);
        int max = Mathf.Max(min, cfg.maxRooms);
        int count = Mathf.Min(40, rng.Next(min, max + 1));

        var layout = new DungeonLayout { seed = seed };
        var grid = new Dictionary<long, RoomNode>();

        layout.start = new RoomNode { id = 0, gx = 0, gy = 0 };
        layout.rooms.Add(layout.start);
        grid[Key(0, 0)] = layout.start;

        // ---- 1. croissance en arbre : chaque nouvelle salle touche exactement une salle existante.
        //         Les salles profondes sont favorisées (plus de couloirs, moins de grappes).
        var candRoom = new List<RoomNode>();
        var candDir = new List<int>();
        while (layout.rooms.Count < count)
        {
            candRoom.Clear(); candDir.Clear();
            float total = 0f;
            foreach (var r in layout.rooms)
                for (int d = 0; d < 4; d++)
                {
                    int cx = r.gx + DX[d], cy = r.gy + DY[d];
                    if (grid.ContainsKey(Key(cx, cy)) || CountNeighbors(grid, cx, cy) != 1) continue;
                    candRoom.Add(r); candDir.Add(d); total += r.depth + 1;
                }
            if (candRoom.Count == 0) break;

            double roll = rng.NextDouble() * total;
            int pick = candRoom.Count - 1;
            float acc = 0f;
            for (int i = 0; i < candRoom.Count; i++)
            {
                acc += candRoom[i].depth + 1;
                if (roll < acc) { pick = i; break; }
            }
            var parent = candRoom[pick];
            int dir = candDir[pick];
            var node = new RoomNode { id = layout.rooms.Count, gx = parent.gx + DX[dir], gy = parent.gy + DY[dir], depth = parent.depth + 1 };
            layout.rooms.Add(node);
            grid[Key(node.gx, node.gy)] = node;
            Connect(parent, dir, node);
        }

        // ---- 2. le boss : l'impasse la plus éloignée du départ
        var leaves = new List<RoomNode>();
        foreach (var r in layout.rooms) if (r != layout.start && r.Degree == 1) leaves.Add(r);
        int bestDepth = -1;
        foreach (var r in leaves) if (r.depth > bestDepth) bestDepth = r.depth;
        var farthest = new List<RoomNode>();
        foreach (var r in leaves) if (r.depth == bestDepth) farthest.Add(r);
        layout.boss = farthest[rng.Next(farthest.Count)];

        // ---- 3. boucles : relie quelques salles voisines (jamais le boss, qui reste une impasse)
        foreach (var a in layout.rooms)
            for (int d = 0; d < 2; d++)                 // Nord et Est suffisent : chaque paire n'est vue qu'une fois
            {
                if (a == layout.boss || a.doors[d]) continue;
                RoomNode b;
                if (!grid.TryGetValue(Key(a.gx + DX[d], a.gy + DY[d]), out b) || b == layout.boss) continue;
                if (rng.NextDouble() < cfg.loopChance) Connect(a, d, b);
            }
        ComputeDepth(layout);

        // ---- 4. types de salles
        layout.start.type = RoomType.Start;
        layout.boss.type = RoomType.Boss;

        var others = new List<RoomNode>();
        foreach (var r in layout.rooms) if (r != layout.start && r != layout.boss) others.Add(r);

        var treasurePool = new List<RoomNode>();
        var deadEnds = new List<RoomNode>();
        var corridors = new List<RoomNode>();
        foreach (var r in others) { if (r.Degree == 1) deadEnds.Add(r); else if (r.Degree == 2) corridors.Add(r); }
        Shuffle(deadEnds, rng); Shuffle(corridors, rng);
        treasurePool.AddRange(deadEnds);
        treasurePool.AddRange(corridors);
        int wantTreasure = Mathf.Clamp(cfg.treasureRooms, 1, Mathf.Max(1, others.Count - 1));
        var treasures = new List<RoomNode>();
        for (int i = 0; i < treasurePool.Count && treasures.Count < wantTreasure; i++) treasures.Add(treasurePool[i]);
        if (treasures.Count == 0) treasures.Add(others[rng.Next(others.Count)]);       // sécurité (plan dégénéré)
        foreach (var t in treasures) t.type = RoomType.Treasure;
        treasures[rng.Next(treasures.Count)].hasKey = true;

        var restPool = new List<RoomNode>();
        foreach (var r in others) if (r.type != RoomType.Treasure) restPool.Add(r);
        int mid = layout.boss.depth / 2;
        restPool.Sort((x, y) =>
        {
            int c = Mathf.Abs(x.depth - mid).CompareTo(Mathf.Abs(y.depth - mid));
            return c != 0 ? c : x.id.CompareTo(y.id);
        });
        int wantRest = Mathf.Clamp(cfg.restRooms, 0, Mathf.Max(0, restPool.Count - 1));     // garde au moins une salle de combat
        for (int i = 0; i < wantRest; i++) restPool[i].type = RoomType.Rest;
        foreach (var r in others) if (r.type != RoomType.Treasure && r.type != RoomType.Rest) r.type = RoomType.Combat;

        // ---- 5. porte du boss verrouillée (vue des deux côtés)
        for (int d = 0; d < 4; d++)
            if (layout.boss.doors[d])
            {
                layout.boss.needsKey[d] = true;
                var n = layout.Neighbor(layout.boss, d);
                if (n != null) n.needsKey[Opposite(d)] = true;
            }

        // ---- 6. modèle de chaque salle + graine propre à la salle (contenu stable)
        foreach (var r in layout.rooms)
        {
            r.seed = rng.Next();
            r.template = PickTemplate(cfg, r, rng);
        }
        return layout;
    }

    /// <summary>Modèle du bon type qui sait porter toutes les portes nécessaires, tiré au hasard selon son poids.</summary>
    public static RoomTemplate PickTemplate(DungeonConfig cfg, RoomNode node, System.Random rng)
    {
        var t = PickFrom(cfg.templates, node.type, node.DoorMask, rng);
        if (t == null && node.type != RoomType.Combat) t = PickFrom(cfg.templates, RoomType.Combat, node.DoorMask, rng);   // repli : une salle de combat
        return t;
    }

    static RoomTemplate PickFrom(RoomTemplate[] all, RoomType type, ExitMask need, System.Random rng)
    {
        if (all == null) return null;
        int total = 0;
        foreach (var t in all) if (Fits(t, type, need)) total += Mathf.Max(1, t.weight);
        if (total == 0) return null;
        int roll = rng.Next(total), acc = 0;
        foreach (var t in all)
        {
            if (!Fits(t, type, need)) continue;
            acc += Mathf.Max(1, t.weight);
            if (roll < acc) return t;
        }
        return null;
    }

    static bool Fits(RoomTemplate t, RoomType type, ExitMask need)
    {
        return t != null && t.type == type && (t.exits & need) == need;
    }

    /// <summary>Plan en texte (S départ, C combat, T trésor, R repos, B boss, K trésor avec la clé) : pratique pour juger un tirage.</summary>
    public static string ToAscii(DungeonLayout layout)
    {
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var r in layout.rooms)
        {
            minX = Mathf.Min(minX, r.gx); maxX = Mathf.Max(maxX, r.gx);
            minY = Mathf.Min(minY, r.gy); maxY = Mathf.Max(maxY, r.gy);
        }
        int w = (maxX - minX) * 2 + 1, h = (maxY - minY) * 2 + 1;
        var cells = new char[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) cells[y, x] = ' ';
        foreach (var r in layout.rooms)
        {
            int cx = (r.gx - minX) * 2, cy = (maxY - r.gy) * 2;
            char c = 'C';
            switch (r.type)
            {
                case RoomType.Start: c = 'S'; break;
                case RoomType.Boss: c = 'B'; break;
                case RoomType.Treasure: c = r.hasKey ? 'K' : 'T'; break;
                case RoomType.Rest: c = 'R'; break;
            }
            cells[cy, cx] = c;
            if (r.doors[0] && cy > 0) cells[cy - 1, cx] = r.needsKey[0] ? '#' : '|';
            if (r.doors[1] && cx + 1 < w) cells[cy, cx + 1] = r.needsKey[1] ? '#' : '-';
        }
        var sb = new StringBuilder();
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++) sb.Append(cells[y, x]);
            sb.AppendLine();
        }
        return sb.ToString();
    }
}

/// <summary>Choix des ennemis d'une salle : pur C#, déterministe avec la graine de la salle.</summary>
public static class EnemyPicker
{
    /// <summary>Tire un ennemi de palier <= maxTier (les paliers élevés sont plus fréquents). Null si aucun ne convient.</summary>
    public static EnemyData Pick(IList<EnemyData> pool, int maxTier, System.Random rng)
    {
        if (pool == null) return null;
        int total = 0;
        foreach (var e in pool) if (e != null && !e.boss && e.tier <= maxTier) total += Mathf.Max(1, e.tier);
        if (total == 0) return null;
        int roll = rng.Next(total), acc = 0;
        foreach (var e in pool)
        {
            if (e == null || e.boss || e.tier > maxTier) continue;
            acc += Mathf.Max(1, e.tier);
            if (roll < acc) return e;
        }
        return null;
    }

    /// <summary>Palier maximum possible à cette profondeur.</summary>
    public static int MaxTier(DungeonConfig cfg, int depth) { return 1 + depth / Mathf.Max(1, cfg.depthPerTier); }

    /// <summary>Ennemis d'une salle : combat = plusieurs ennemis tirés dans la réserve ; boss = le boss d'abord, puis des renforts.</summary>
    public static List<EnemyData> BuildGroup(DungeonConfig cfg, RoomNode node, int slots, System.Random rng)
    {
        var group = new List<EnemyData>();
        int maxTier = MaxTier(cfg, node.depth);
        if (node.type == RoomType.Boss)
        {
            if (cfg.boss != null) group.Add(cfg.boss);
            int adds = Mathf.Min(2, slots - group.Count);
            for (int i = 0; i < adds; i++) { var e = Pick(cfg.enemyPool, Mathf.Max(1, maxTier - 1), rng); if (e != null) group.Add(e); }
            return group;
        }
        int want = rng.Next(cfg.minEnemies, cfg.maxEnemies + 1) + node.depth / Mathf.Max(1, cfg.depthPerExtraEnemy);
        want = Mathf.Clamp(want, 1, Mathf.Max(1, slots));
        for (int i = 0; i < want; i++) { var e = Pick(cfg.enemyPool, maxTier, rng); if (e != null) group.Add(e); }
        return group;
    }

    /// <summary>Multiplicateur de PV et de dégâts à cette profondeur.</summary>
    public static float StatScale(DungeonConfig cfg, int depth) { return cfg.baseDifficulty + cfg.difficultyPerDepth * depth; }
}
