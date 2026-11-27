#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Catalogue de départ du donjon « Catacombes » : 10 ennemis, 14 salles dessinées à la main et la configuration.
/// Les assets existants ne sont jamais écrasés (vos réglages restent) ; pour ajouter une salle, copiez une ligne R(...)
/// ou créez l'asset à la main (Create > Jeu > Salle de donjon) puis relancez le menu 4.
/// Coordonnées des salles : X de -largeur/2 à +largeur/2, Z de -profondeur/2 à +profondeur/2, centre = 0.
/// Gardez les décors solides à plus de 3 unités des portes (milieu des bords) pour ne pas les bloquer.
/// </summary>
public static class DungeonCatalog
{
    public const string EnemyFolder = "Assets/_Project/ScriptableObjects/Enemies";
    public const string RoomFolder = "Assets/_Project/ScriptableObjects/Rooms";
    public const string DungeonFolder = "Assets/_Project/ScriptableObjects/Dungeons";

    // ------------------------------------------------------------------ ennemis

    sealed class EnemyDef
    {
        public string file; public System.Action<EnemyData> fill;
    }

    static EnemyDef E(string file, string id, string name, string sprite, float hp, float speed, float dmg, float poise,
                      string walk, string idle, float hover, int tier, int exp, int gald,
                      bool boss = false, bool slam = false, bool armor = false, float windup = 0.45f)
    {
        return new EnemyDef
        {
            file = file,
            fill = e =>
            {
                e.id = id; e.displayName = name; e.sprite = sprite; e.hp = hp; e.speed = speed; e.damage = dmg; e.poise = poise;
                e.walkClip = walk; e.idleClip = idle; e.hover = hover; e.tier = tier; e.exp = exp; e.gald = gald;
                e.boss = boss; e.bossSlam = slam; e.superArmor = armor; e.windup = windup;
            }
        };
    }

    static List<EnemyDef> EnemyDefs()
    {
        return new List<EnemyDef>
        {
            // palier 1
            E("Slime", "slime", "Slime", "slime", 40, 2.0f, 6, 18, "walk_hop", "idle_squash", 0f, 1, 8, 12),
            E("ChauveSouris", "bat", "Chauve-souris", "bat", 30, 4.0f, 5, 12, "walk_flap", "idle_hover", 1.0f, 1, 7, 10),
            E("Rat", "rat", "Rat des catacombes", "rat", 28, 3.6f, 5, 12, "walk_scuttle", "idle", 0f, 1, 7, 10),
            // palier 2
            E("Araignee", "spider", "Araignée", "spider", 55, 3.0f, 8, 25, "walk_scuttle", "idle", 0f, 2, 14, 20),
            E("Cultiste", "cultist", "Cultiste", "cultist", 70, 2.5f, 9, 30, "walk_waddle", "idle", 0f, 2, 16, 24),
            E("Scorpion", "scorpion", "Scorpion", "scorpion", 60, 2.8f, 10, 28, "walk_scuttle", "idle", 0f, 2, 15, 22),
            E("Diablotin", "imp", "Diablotin", "imp", 48, 3.4f, 7, 20, "walk_waddle", "idle", 0f, 2, 13, 18),
            // palier 3
            E("Fantome", "ghost", "Fantôme", "ghost", 52, 2.6f, 9, 15, "walk_flap", "idle_hover", 0.7f, 3, 18, 26),
            E("Brute", "brute", "Brute", "brute", 130, 2.0f, 13, 55, "walk_stomp", "idle", 0f, 3, 28, 40),
            // boss
            E("GardienCyclope", "cyclops_boss", "Gardien cyclope", "brute_boss", 320, 2.2f, 16, 90, "walk_stomp", "idle", 0f, 4, 120, 250,
              boss: true, slam: true, armor: true, windup: 0.6f),
        };
    }

    // ------------------------------------------------------------------ salles

    sealed class RoomDef
    {
        public string file, id, name; public RoomType type; public Vector2 size; public ExitMask exits; public int weight;
        public PropSpec[] props; public Vector2[] slots, features;
    }

    static RoomDef R(string file, string id, string name, RoomType type, float w, float d, ExitMask exits, int weight,
                     PropSpec[] props, Vector2[] slots, Vector2[] features)
    {
        return new RoomDef { file = file, id = id, name = name, type = type, size = new Vector2(w, d), exits = exits, weight = weight,
                             props = props, slots = slots, features = features };
    }

    static PropSpec P(string sprite, float x, float z, float scale = 1.1f, bool solid = true)
    {
        return new PropSpec { sprite = sprite, pos = new Vector2(x, z), scale = scale, solid = solid };
    }

    static PropSpec[] Ps(params PropSpec[] p) { return p; }
    static Vector2 V(float x, float z) { return new Vector2(x, z); }
    static Vector2[] Vs(params Vector2[] v) { return v; }

    static List<RoomDef> RoomDefs()
    {
        const ExitMask All = ExitMask.All;
        return new List<RoomDef>
        {
            // ----- départ
            R("HallDEntree", "start_hall", "Hall d'entrée", RoomType.Start, 32, 14, All, 2,
              Ps(P("barrel", -14, 5.5f), P("barrel", -12.6f, 6f, 1.0f), P("barrel", 14, 5.5f), P("gargoyle", 9, 6f, 1.4f, false), P("gargoyle", -9, 6f, 1.4f, false)),
              Vs(), Vs(V(-9, 3))),
            R("Vestibule", "start_vestibule", "Vestibule", RoomType.Start, 26, 12, All, 1,
              Ps(P("barrel", -11, 4.5f), P("barrel", 11, 4.5f), P("gargoyle", 6, 5f, 1.4f, false), P("gargoyle", -6, 5f, 1.4f, false)),
              Vs(), Vs(V(-7, 2.5f))),

            // ----- combat
            R("SalleDesGardes", "combat_guards", "Salle des gardes", RoomType.Combat, 34, 14, All, 3,
              Ps(P("barrel", -14, 5.5f), P("barrel", -12.7f, 6f, 1.0f), P("barrel", 14, 5.5f)),
              Vs(V(-6, 3), V(0, -3), V(6, 3), V(10, -2)), Vs()),
            R("Couloir", "combat_corridor", "Couloir", RoomType.Combat, 46, 10, ExitMask.East | ExitMask.West, 2,
              Ps(P("barrel", -20, 3.8f), P("barrel", 20, 3.8f), P("barrel", -8, -3.8f, 1.0f), P("barrel", 12, -3.8f, 1.0f)),
              Vs(V(-10, 0.5f), V(-2, -2), V(6, 2), V(14, 0)), Vs()),
            R("SalleAPiliers", "combat_pillars", "Salle à piliers", RoomType.Combat, 32, 16, All, 3,
              Ps(P("barrel", -6, -3.5f, 1.6f), P("barrel", 6, -3.5f, 1.6f), P("barrel", -6, 4, 1.6f), P("barrel", 6, 4, 1.6f)),
              Vs(V(0, 0), V(-11, 0), V(11, 0), V(0, -5)), Vs()),
            R("Carrefour", "combat_cross", "Carrefour", RoomType.Combat, 28, 14, All, 3,
              Ps(P("barrel", -12, 5), P("barrel", 12, -5)),
              Vs(V(-6, 0), V(6, 0), V(0, 3), V(0, -3)), Vs()),
            R("GalerieDesGargouilles", "combat_gargoyles", "Galerie des gargouilles", RoomType.Combat, 36, 14, All, 2,
              Ps(P("gargoyle", -12, 4, 1.5f), P("gargoyle", 12, 4, 1.5f), P("gargoyle", -12, -4, 1.5f), P("gargoyle", 12, -4, 1.5f)),
              Vs(V(-5, 0), V(5, 0), V(0, 3.5f), V(0, -3.5f)), Vs()),
            R("SalleEtroite", "combat_tall", "Salle étroite", RoomType.Combat, 22, 18, All, 1,
              Ps(P("barrel", -9, 7), P("barrel", 9, 7)),
              Vs(V(0, 5), V(-4, -3), V(4, -3)), Vs()),

            // ----- trésor
            R("Reserve", "treasure_store", "Réserve", RoomType.Treasure, 24, 12, All, 2,
              Ps(P("barrel", -9, 4.5f), P("barrel", -7.7f, 4.8f, 1.0f), P("barrel", 9, 4.5f), P("barrel", 7.5f, 4.2f, 1.0f), P("barrel", -9, -3.5f)),
              Vs(), Vs(V(0, 3))),
            R("Crypte", "treasure_crypt", "Crypte", RoomType.Treasure, 26, 14, All, 1,
              Ps(P("gargoyle", -9, 4, 1.5f), P("gargoyle", 9, 4, 1.5f)),
              Vs(), Vs(V(0, 3.5f))),

            // ----- repos
            R("Sanctuaire", "rest_sanctuary", "Sanctuaire", RoomType.Rest, 22, 12, All, 1,
              Ps(P("gargoyle", -8, 4.5f, 1.4f, false), P("gargoyle", 8, 4.5f, 1.4f, false)),
              Vs(), Vs(V(0, 2.5f))),
            R("Chapelle", "rest_chapel", "Chapelle", RoomType.Rest, 26, 12, All, 1,
              Ps(P("barrel", -10, 4), P("barrel", 10, 4)),
              Vs(), Vs(V(0, 2.5f))),

            // ----- boss (le premier emplacement est celui du boss)
            R("AntreDuGardien", "boss_lair", "Antre du gardien", RoomType.Boss, 38, 16, All, 2,
              Ps(P("gargoyle", -16, 6, 1.5f), P("gargoyle", 16, 6, 1.5f), P("gargoyle", -16, -6, 1.5f), P("gargoyle", 16, -6, 1.5f), P("barrel", -5, 7)),
              Vs(V(6, 0), V(-5, 4.5f), V(-5, -4.5f)), Vs()),
            R("ArenaSombre", "boss_dark", "Arène sombre", RoomType.Boss, 34, 16, All, 1,
              Ps(P("gargoyle", -12, 6.5f, 1.5f, false), P("gargoyle", 12, 6.5f, 1.5f, false), P("barrel", -12, -6.5f), P("barrel", 12, -6.5f)),
              Vs(V(4, 0), V(-7, 5), V(-7, -5)), Vs()),
        };
    }

    // ------------------------------------------------------------------ génération des assets

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        created = false;
        if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); created = true; }
        return a;
    }

    /// <summary>Crée les ennemis, salles et la configuration « Catacombes » manquants. Retourne la configuration.</summary>
    public static DungeonConfig CreateAssets(bool force)
    {
        EnsureFolder(EnemyFolder); EnsureFolder(RoomFolder); EnsureFolder(DungeonFolder);
        var enemies = new Dictionary<string, EnemyData>();
        int newEnemies = 0, newRooms = 0;

        foreach (var def in EnemyDefs())
        {
            bool created;
            var e = LoadOrCreate<EnemyData>($"{EnemyFolder}/{def.file}.asset", out created);
            if (created || force) def.fill(e);
            else if (string.IsNullOrEmpty(e.id)) { var tmp = ScriptableObject.CreateInstance<EnemyData>(); def.fill(tmp); e.id = tmp.id; Object.DestroyImmediate(tmp); }
            EditorUtility.SetDirty(e);
            enemies[e.id] = e;
            if (created) newEnemies++;
        }

        var rooms = new List<RoomTemplate>();
        foreach (var def in RoomDefs())
        {
            bool created;
            var t = LoadOrCreate<RoomTemplate>($"{RoomFolder}/{def.file}.asset", out created);
            if (created || force)
            {
                t.displayName = def.name; t.type = def.type; t.size = def.size; t.exits = def.exits; t.weight = def.weight;
                t.props = def.props; t.enemySlots = def.slots; t.featurePoints = def.features;
            }
            t.id = def.id;
            EditorUtility.SetDirty(t);
            rooms.Add(t);
            if (created) newRooms++;
        }

        bool cfgCreated;
        var cfg = LoadOrCreate<DungeonConfig>($"{DungeonFolder}/Catacombes.asset", out cfgCreated);
        if (cfgCreated || force)
        {
            cfg.displayName = "Les Catacombes";
            cfg.minRooms = 7; cfg.maxRooms = 10; cfg.loopChance = 0.2f; cfg.treasureRooms = 2; cfg.restRooms = 1;
            cfg.minEnemies = 2; cfg.maxEnemies = 3; cfg.depthPerTier = 2; cfg.depthPerExtraEnemy = 3;
            cfg.baseDifficulty = 1f; cfg.difficultyPerDepth = 0.06f; cfg.keyItemId = "key_boss"; cfg.seed = 0;
        }
        // listes : remplies à la création, en réinitialisation, ou si elles sont vides (ne touche pas à vos ajouts)
        if (cfgCreated || force || cfg.templates == null || cfg.templates.Length == 0) cfg.templates = rooms.ToArray();
        if (cfgCreated || force || cfg.enemyPool == null || cfg.enemyPool.Length == 0)
        {
            var pool = new List<EnemyData>();
            foreach (var kv in enemies) if (!kv.Value.boss) pool.Add(kv.Value);
            pool.Sort((a, b) => { int c = a.tier.CompareTo(b.tier); return c != 0 ? c : string.CompareOrdinal(a.id, b.id); });
            cfg.enemyPool = pool.ToArray();
        }
        if (cfgCreated || force || cfg.boss == null)
        {
            EnemyData boss;
            enemies.TryGetValue("cyclops_boss", out boss);
            cfg.boss = boss;
        }
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        Debug.Log($"Donjon : {newEnemies} ennemi(s), {newRooms} salle(s) créés" + (cfgCreated ? ", configuration « Catacombes » créée." : "."));
        return cfg;
    }

    // ------------------------------------------------------------------ aperçu

    [MenuItem("Jeu/Outils/Aperçu de 5 donjons générés (Console)")]
    public static void PreviewMenu()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>($"{DungeonFolder}/Catacombes.asset");
        if (cfg == null) { Debug.LogWarning("Configuration absente : lancez Jeu > 4 - Créer le donjon."); return; }
        var sb = new System.Text.StringBuilder("Légende : S départ, C combat, T trésor, K trésor avec la clé, R repos, B boss, # porte verrouillée\n\n");
        var rng = new System.Random();
        for (int i = 0; i < 5; i++)
        {
            int seed = rng.Next(1, 1000000);
            var layout = DungeonGenerator.Generate(cfg, seed);
            sb.AppendLine($"--- graine {seed} : {layout.rooms.Count} salles ---");
            sb.AppendLine(DungeonGenerator.ToAscii(layout));
        }
        Debug.Log(sb.ToString());
    }
}
#endif
