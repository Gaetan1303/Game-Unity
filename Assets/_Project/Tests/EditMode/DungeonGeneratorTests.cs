using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class DungeonGeneratorTests
{
    readonly List<Object> created = new List<Object>();

    T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); created.Add(o); return o; }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        created.Clear();
    }

    RoomTemplate Tpl(string id, RoomType type, ExitMask exits = ExitMask.All, int weight = 1)
    {
        var t = Make<RoomTemplate>();
        t.id = id; t.displayName = id; t.type = type; t.exits = exits; t.weight = weight; t.size = new Vector2(30f, 14f);
        t.enemySlots = (type == RoomType.Combat || type == RoomType.Boss)
            ? new[] { new Vector2(-5, 2), new Vector2(5, -2), new Vector2(0, 0), new Vector2(8, 3) } : new Vector2[0];
        t.featurePoints = (type == RoomType.Start || type == RoomType.Treasure || type == RoomType.Rest) ? new[] { new Vector2(0, 3) } : new Vector2[0];
        return t;
    }

    EnemyData Enemy(string id, int tier, bool boss = false)
    {
        var e = Make<EnemyData>();
        e.id = id; e.displayName = id; e.tier = tier; e.boss = boss;
        return e;
    }

    DungeonConfig Cfg(params RoomTemplate[] extra)
    {
        var cfg = Make<DungeonConfig>();
        cfg.displayName = "Test";
        var list = new List<RoomTemplate>
        {
            Tpl("start", RoomType.Start), Tpl("combatA", RoomType.Combat), Tpl("combatB", RoomType.Combat, ExitMask.All, 2),
            Tpl("treasure", RoomType.Treasure), Tpl("rest", RoomType.Rest), Tpl("boss", RoomType.Boss),
        };
        list.AddRange(extra);
        cfg.templates = list.ToArray();
        cfg.enemyPool = new[] { Enemy("t1", 1), Enemy("t2", 2), Enemy("t3", 3) };
        cfg.boss = Enemy("boss", 4, true);
        cfg.minRooms = 7; cfg.maxRooms = 10;
        return cfg;
    }

    static string Signature(DungeonLayout l)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var r in l.rooms)
            sb.Append(r.id).Append(':').Append(r.gx).Append(',').Append(r.gy).Append(':').Append(r.type).Append(':')
              .Append(r.template != null ? r.template.id : "-").Append(':').Append((int)r.DoorMask).Append(':').Append(r.hasKey).Append(':').Append(r.seed).Append(';');
        return sb.ToString();
    }

    void AssertLayout(DungeonConfig cfg, DungeonLayout L, int seed)
    {
        string ctx = "graine " + seed + "\n" + DungeonGenerator.ToAscii(L);

        Assert.GreaterOrEqual(L.rooms.Count, Mathf.Max(5, cfg.minRooms), ctx);
        Assert.LessOrEqual(L.rooms.Count, Mathf.Max(cfg.minRooms, cfg.maxRooms), ctx);

        var cells = new HashSet<string>();
        foreach (var r in L.rooms) Assert.IsTrue(cells.Add(r.gx + "," + r.gy), "deux salles sur la même case. " + ctx);

        int lockedSides = 0;
        foreach (var r in L.rooms)
            for (int d = 0; d < 4; d++)
            {
                if (r.needsKey[d]) lockedSides++;
                if (!r.doors[d]) { Assert.IsFalse(r.needsKey[d], ctx); continue; }
                var n = L.Neighbor(r, d);
                Assert.IsNotNull(n, "porte vers le vide. " + ctx);
                Assert.IsTrue(n.doors[DungeonGenerator.Opposite(d)], "porte à sens unique. " + ctx);
                Assert.AreEqual(r.needsKey[d], n.needsKey[DungeonGenerator.Opposite(d)], "verrou asymétrique. " + ctx);
            }

        // connexité depuis le départ
        var seen = new HashSet<RoomNode> { L.start };
        var queue = new Queue<RoomNode>();
        queue.Enqueue(L.start);
        while (queue.Count > 0)
        {
            var r = queue.Dequeue();
            for (int d = 0; d < 4; d++) { var n = L.Neighbor(r, d); if (n != null && seen.Add(n)) queue.Enqueue(n); }
        }
        Assert.AreEqual(L.rooms.Count, seen.Count, "salles inaccessibles. " + ctx);

        Assert.AreSame(L.rooms[0], L.start, ctx);
        Assert.AreEqual(RoomType.Start, L.start.type, ctx);
        Assert.AreEqual(0, L.start.gx, ctx); Assert.AreEqual(0, L.start.gy, ctx); Assert.AreEqual(0, L.start.depth, ctx);

        Assert.AreEqual(1, L.Count(RoomType.Boss), ctx);
        Assert.AreNotSame(L.start, L.boss, ctx);
        Assert.AreEqual(RoomType.Boss, L.boss.type, ctx);
        Assert.AreEqual(1, L.boss.Degree, "le boss doit être une impasse. " + ctx);
        Assert.Greater(L.boss.depth, 0, ctx);
        Assert.AreEqual(2, lockedSides, "une seule porte verrouillée (vue des deux côtés). " + ctx);
        for (int d = 0; d < 4; d++) if (L.boss.doors[d]) Assert.IsTrue(L.boss.needsKey[d], ctx);

        int keys = 0;
        foreach (var r in L.rooms)
            if (r.hasKey) { keys++; Assert.AreEqual(RoomType.Treasure, r.type, "la clé doit être dans un trésor. " + ctx); }
        Assert.AreEqual(1, keys, ctx);
        Assert.GreaterOrEqual(L.Count(RoomType.Treasure), 1, ctx);
        Assert.GreaterOrEqual(L.Count(RoomType.Combat), 1, ctx);

        foreach (var r in L.rooms)
        {
            Assert.IsNotNull(r.template, "salle sans modèle. " + ctx);
            Assert.AreEqual((int)r.DoorMask, (int)(r.template.exits & r.DoorMask), "le modèle ne porte pas toutes les portes. " + ctx);
        }
    }

    // ---------------------------------------------------------------- plan

    [Test]
    public void Generate_KeepsAllInvariants_OnManySeeds()
    {
        var cfg = Cfg();
        for (int seed = 1; seed <= 300; seed++) AssertLayout(cfg, DungeonGenerator.Generate(cfg, seed), seed);
    }

    [Test]
    public void Generate_WorksAtTheMinimumSize()
    {
        var cfg = Cfg();
        cfg.minRooms = 5; cfg.maxRooms = 5; cfg.treasureRooms = 3; cfg.restRooms = 3;     // demandes excessives : le plan doit rester valide
        for (int seed = 1; seed <= 100; seed++) AssertLayout(cfg, DungeonGenerator.Generate(cfg, seed), seed);
    }

    [Test]
    public void Generate_WorksWithoutLoopsAndWithManyLoops()
    {
        var cfg = Cfg();
        cfg.loopChance = 0f;
        for (int seed = 1; seed <= 60; seed++) AssertLayout(cfg, DungeonGenerator.Generate(cfg, seed), seed);
        cfg.loopChance = 1f;
        for (int seed = 1; seed <= 60; seed++) AssertLayout(cfg, DungeonGenerator.Generate(cfg, seed), seed);
    }

    [Test]
    public void Generate_IsDeterministic_AndSeedsDiffer()
    {
        var cfg = Cfg();
        Assert.AreEqual(Signature(DungeonGenerator.Generate(cfg, 4242)), Signature(DungeonGenerator.Generate(cfg, 4242)));
        var distinct = new HashSet<string>();
        for (int seed = 1; seed <= 30; seed++) distinct.Add(DungeonGenerator.ToAscii(DungeonGenerator.Generate(cfg, seed)));
        Assert.Greater(distinct.Count, 8);
    }

    [Test]
    public void Generate_NeverUsesATemplateMissingAnExit()
    {
        var cfg = Cfg(Tpl("corridor", RoomType.Combat, ExitMask.East | ExitMask.West, 20));      // très fréquent mais limité
        bool corridorUsed = false;
        for (int seed = 1; seed <= 200; seed++)
        {
            var l = DungeonGenerator.Generate(cfg, seed);
            AssertLayout(cfg, l, seed);
            foreach (var r in l.rooms) if (r.template.id == "corridor") corridorUsed = true;
        }
        Assert.IsTrue(corridorUsed, "le couloir aurait dû être tiré au moins une fois");
    }

    [Test]
    public void PickTemplate_FallsBackToACombatRoom()
    {
        var cfg = Make<DungeonConfig>();
        var restrictedTreasure = Tpl("tr", RoomType.Treasure, ExitMask.East | ExitMask.West);
        var combat = Tpl("co", RoomType.Combat);
        cfg.templates = new[] { restrictedTreasure, combat };
        var node = new RoomNode { type = RoomType.Treasure };
        node.doors[0] = true;                                       // une porte au Nord : le trésor ne peut pas la porter
        Assert.AreSame(combat, DungeonGenerator.PickTemplate(cfg, node, new System.Random(1)));

        var ok = new RoomNode { type = RoomType.Treasure };
        ok.doors[1] = true;
        Assert.AreSame(restrictedTreasure, DungeonGenerator.PickTemplate(cfg, ok, new System.Random(1)));

        cfg.templates = new[] { restrictedTreasure };
        Assert.IsNull(DungeonGenerator.PickTemplate(cfg, node, new System.Random(1)));
    }

    [Test]
    public void ToAscii_ShowsTheMainRoomKinds()
    {
        var cfg = Cfg();
        string ascii = DungeonGenerator.ToAscii(DungeonGenerator.Generate(cfg, 7));
        StringAssert.Contains("S", ascii);
        StringAssert.Contains("B", ascii);
        StringAssert.Contains("K", ascii);
        StringAssert.Contains("#", ascii);
    }

    [Test]
    public void Layout_NeighborAndAt()
    {
        var cfg = Cfg();
        var l = DungeonGenerator.Generate(cfg, 3);
        Assert.AreSame(l.start, l.At(0, 0));
        Assert.IsNull(l.At(999, 999));
        for (int d = 0; d < 4; d++)
        {
            var n = l.Neighbor(l.start, d);
            if (l.start.doors[d]) Assert.AreEqual(l.start.gx + DungeonGenerator.DX[d], n.gx);
            else Assert.IsNull(n);
        }
    }

    [Test]
    public void ExitMask_BitsMatchDirections()
    {
        var t = Tpl("x", RoomType.Combat, ExitMask.North | ExitMask.South);
        Assert.IsTrue(t.Supports(0)); Assert.IsFalse(t.Supports(1)); Assert.IsTrue(t.Supports(2)); Assert.IsFalse(t.Supports(3));
        var n = new RoomNode();
        n.doors[1] = true; n.doors[3] = true;
        Assert.AreEqual(ExitMask.East | ExitMask.West, n.DoorMask);
        Assert.AreEqual(2, n.Degree);
        Assert.AreEqual(2, DungeonGenerator.Opposite(0));
        Assert.AreEqual(3, DungeonGenerator.Opposite(1));
    }

    // ---------------------------------------------------------------- ennemis

    [Test]
    public void EnemyPicker_RespectsTierAndIgnoresBosses()
    {
        var pool = new[] { Enemy("t1", 1), Enemy("t2", 2), Enemy("t3", 3), Enemy("boss", 1, true) };
        var rng = new System.Random(5);
        for (int i = 0; i < 300; i++)
        {
            var e = EnemyPicker.Pick(pool, 1, rng);
            Assert.AreEqual("t1", e.id);
        }
        var seen = new HashSet<string>();
        for (int i = 0; i < 300; i++) seen.Add(EnemyPicker.Pick(pool, 3, rng).id);
        CollectionAssert.AreEquivalent(new[] { "t1", "t2", "t3" }, seen);
        Assert.IsNull(EnemyPicker.Pick(new[] { Enemy("only3", 3) }, 1, rng));
        Assert.IsNull(EnemyPicker.Pick(new EnemyData[0], 3, rng));
        Assert.IsNull(EnemyPicker.Pick(null, 3, rng));
    }

    [Test]
    public void EnemyPicker_BuildGroup_CombatAndBoss()
    {
        var cfg = Cfg();
        cfg.minEnemies = 2; cfg.maxEnemies = 3;
        var rng = new System.Random(9);
        for (int depth = 1; depth <= 8; depth++)
        {
            var node = new RoomNode { type = RoomType.Combat, depth = depth };
            var g = EnemyPicker.BuildGroup(cfg, node, 4, rng);
            Assert.GreaterOrEqual(g.Count, 1);
            Assert.LessOrEqual(g.Count, 4);
            foreach (var e in g) Assert.LessOrEqual(e.tier, EnemyPicker.MaxTier(cfg, depth));
        }
        var boss = EnemyPicker.BuildGroup(cfg, new RoomNode { type = RoomType.Boss, depth = 5 }, 3, rng);
        Assert.AreSame(cfg.boss, boss[0]);
        Assert.LessOrEqual(boss.Count, 3);
        var tiny = EnemyPicker.BuildGroup(cfg, new RoomNode { type = RoomType.Boss, depth = 5 }, 1, rng);
        Assert.AreEqual(1, tiny.Count);                                   // emplacements insuffisants : le boss seul
    }

    [Test]
    public void Difficulty_Formulas()
    {
        var cfg = Cfg();
        cfg.depthPerTier = 2; cfg.baseDifficulty = 1f; cfg.difficultyPerDepth = 0.1f;
        Assert.AreEqual(1, EnemyPicker.MaxTier(cfg, 0));
        Assert.AreEqual(1, EnemyPicker.MaxTier(cfg, 1));
        Assert.AreEqual(2, EnemyPicker.MaxTier(cfg, 2));
        Assert.AreEqual(4, EnemyPicker.MaxTier(cfg, 6));
        Assert.AreEqual(1.5f, EnemyPicker.StatScale(cfg, 5), 1e-5f);
    }

    // ---------------------------------------------------------------- validation

    static bool Has(List<string> problems, string fragment) { return problems.Exists(p => p.Contains(fragment)); }

    [Test]
    public void Validate_AcceptsACoherentConfig()
    {
        var problems = new List<string>();
        var cfg = Cfg();
        cfg.enemyPool[0].tier = 1;
        Assert.IsTrue(cfg.Validate(problems), string.Join("\n", problems));
    }

    [Test]
    public void Validate_FlagsConfigProblems()
    {
        var cfg = Cfg();
        cfg.minRooms = 3; cfg.maxRooms = 2; cfg.boss = null; cfg.enemyPool = new EnemyData[0]; cfg.keyItemId = "";
        var problems = new List<string>();
        Assert.IsFalse(cfg.Validate(problems));
        Assert.IsTrue(Has(problems, "minRooms < 5"));
        Assert.IsTrue(Has(problems, "maxRooms < minRooms"));
        Assert.IsTrue(Has(problems, "aucun boss"));
        Assert.IsTrue(Has(problems, "réserve d'ennemis vide"));
        Assert.IsTrue(Has(problems, "keyItemId vide"));
    }

    [Test]
    public void Validate_FlagsTemplateProblems()
    {
        var bad = Tpl("bad", RoomType.Combat);
        bad.enemySlots = new[] { new Vector2(99, 0) };                      // hors de la salle
        var empty = Tpl("empty", RoomType.Combat); empty.enemySlots = new Vector2[0];
        var tiny = Tpl("tiny", RoomType.Rest); tiny.size = new Vector2(5, 5);
        var noFeature = Tpl("nofeat", RoomType.Treasure); noFeature.featurePoints = new Vector2[0];
        var cfg = Cfg(bad, empty, tiny, noFeature);
        var problems = new List<string>();
        Assert.IsFalse(cfg.Validate(problems));
        Assert.IsTrue(Has(problems, "hors de la salle"));
        Assert.IsTrue(Has(problems, "sans emplacement d'ennemi"));
        Assert.IsTrue(Has(problems, "trop petite"));
        Assert.IsTrue(Has(problems, "aucun point d'intérêt"));
    }

    [Test]
    public void Validate_FlagsMissingTypeAndMissingUniversalTemplate()
    {
        var cfg = Make<DungeonConfig>();
        cfg.boss = Enemy("b", 4, true); cfg.enemyPool = new[] { Enemy("t1", 1) };
        cfg.templates = new[] { Tpl("s", RoomType.Start), Tpl("c", RoomType.Combat, ExitMask.East | ExitMask.West) };
        var problems = new List<string>();
        cfg.Validate(problems);
        Assert.IsTrue(Has(problems, "aucune salle de type Boss"));
        Assert.IsTrue(Has(problems, "aucune salle Combat avec les 4 sorties"));
    }
}
