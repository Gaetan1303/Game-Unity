#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameSetupMenu
{
    const string ArteFolder = LibraryCatalog.ArteFolder;
    const string WorldDir = "Assets/_Project/ScriptableObjects/Worlds";
    const string SceneDir = "Assets/_Project/Scenes";
    const string Env = SpriteImporter.Root + "/Env/";

    [MenuItem("Jeu/0 - Importer les sprites")]
    public static void ImportSprites()
    {
        AssetDatabase.ImportAsset(SpriteImporter.Root, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        Debug.Log("Sprites réimportés.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static bool InBuildSettings(string scenePath)
    {
        foreach (var sc in EditorBuildSettings.scenes) if (sc.path == scenePath) return true;
        return false;
    }

    /// <summary>
    /// Ajoute la scène au Build Settings (sans cela SceneManager.LoadScene échoue : rechargement après game over, portails) et l'active.
    /// first = true : en première position (c'est la scène de démarrage du jeu compilé).
    /// </summary>
    static void AddToBuildSettings(string scenePath, bool first)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int i = list.FindIndex(sc => sc.path == scenePath);
        if (first)
        {
            if (i == 0 && list[0].enabled) return;                 // déjà première et activée
            if (i >= 0) list.RemoveAt(i);                          // présente mais désactivée ou pas en tête : on la remet en tête
            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        }
        else
        {
            if (i >= 0) { if (list[i].enabled) return; list[i].enabled = true; }
            else list.Add(new EditorBuildSettingsScene(scenePath, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"Build Settings : « {scenePath} » ajoutée et activée" + (first ? " (scène de démarrage)." : "."));
    }

    static ArteData Load(string f) => AssetDatabase.LoadAssetAtPath<ArteData>($"{ArteFolder}/{f}.asset");

    /// <summary>Crée la bibliothèque complète (artes + skills + bases) : voir LibraryCatalog. Le menu correspondant est dans LibraryCatalog.</summary>
    public static void CreateArtes() { LibraryCatalog.CreateLibrary(false); }

    // ---------- helpers de scène ----------
    static GameObject Actor(string name, Vector3 pos, float height, float radius)
    {
        var go = new GameObject(name);
        go.transform.position = pos + Vector3.up * (height * 0.5f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = height; cc.radius = radius; cc.center = Vector3.zero;
        return go;
    }

    static SpriteRenderer Tiled(string name, string sprite, Vector3 pos, Vector3 euler, Vector2 size, Vector3 scale, int order)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Env + sprite + ".png");
        var go = new GameObject(name);
        go.transform.position = pos; go.transform.eulerAngles = euler; go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size; sr.sortingOrder = order;
        return sr;
    }

    static void Box(string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    /// <summary>Hauteur monde d'un sprite d'ennemi (pixels / PPU) -> sert à dimensionner la collision.</summary>
    static float SpriteHeight(string folder, string name)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteImporter.Root}/{folder}/{name}.png");
        return sp != null ? sp.rect.height / sp.pixelsPerUnit : 1.25f;
    }

    static EnemyAI Foe(string name, string sprite, float x, float z, float hp, float speed, float dmg,
                       float poise, bool boss, WorldData world, string walk, string idle = "idle", float hover = 0f)
    {
        float h = SpriteHeight("Enemies", sprite);
        var e = Actor(name, new Vector3(x, 0.05f, z), h, Mathf.Min(0.55f, h * 0.32f));
        e.AddComponent<Health>().team = Team.Enemy;
        e.AddComponent<Knockable>();
        var ai = e.AddComponent<EnemyAI>();
        ai.maxHp = hp; ai.moveSpeed = speed; ai.attackDamage = dmg; ai.maxPoise = poise;
        ai.attackRange = Mathf.Max(1.5f, h * 1.2f); ai.aggroRange = 20f;
        if (boss) { ai.superArmor = true; ai.bossSlam = true; ai.conquersWorldOnDeath = world; ai.windup = 0.6f; }
        var vis = e.AddComponent<EnemySprite>();
        vis.spriteName = sprite; vis.scale = 1f;          // échelle ENTIÈRE (norme) : un boss = un sprite plus grand
        vis.walkClip = walk; vis.idleClip = idle; vis.hover = hover;
        return ai;
    }

    static void Zone(string name, float x, string banner, int exp, int gald, params EnemyAI[] foes)
    {
        var z = new GameObject("Rencontre " + name);
        z.transform.position = new Vector3(x, 0, 0);
        var ez = z.AddComponent<EncounterZone>();
        ez.enemies = foes; ez.expReward = exp; ez.galdReward = gald; ez.banner = banner; ez.triggerRadius = 9f;
    }

    static void Ally(string name, string sprite, AllyRole role, Vector3 pos, ArteData arte, float hp, ArteOwner owner = ArteOwner.Any)
    {
        var a = Actor(name, pos, 1.25f, 0.4f);
        a.AddComponent<Health>().team = Team.Player;
        a.AddComponent<Knockable>();
        var ai = a.AddComponent<AllyAI>();
        ai.role = role; ai.arte = arte; ai.maxHp = hp; ai.owner = owner;   // owner : l'arte évolue avec le niveau (bibliothèque)
        a.AddComponent<AllySprite>().spriteName = sprite;
    }

    [MenuItem("Jeu/2 - Créer l'arène de test")]
    public static void BuildArena()
    {
        if (System.IO.File.Exists(SceneDir + "/TestArena.unity") &&
            !EditorUtility.DisplayDialog("Arène de test", "TestArena.unity existe déjà. La recréer écrase vos modifications manuelles de cette scène.", "Recréer", "Annuler"))
            return;
        ImportSprites();
        CreateArtes();
        EnsureFolder(WorldDir); EnsureFolder(SceneDir);

        var world = EnsureWorld("Catacombes", "Les Catacombes", "Premier monde conquis par le vilain.", "TestArena");
        var hubWorld = EnsureWorld("Hub", "Le Hub", "La base du vilain : auberge, boutique et archives.", "Hub");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ----- décor -----
        Tiled("Sol", "floor", new Vector3(0, 0, 0), new Vector3(90, 0, 0), new Vector2(64, 28), Vector3.one, -100);
        Tiled("Mur", "wall", new Vector3(0, 8, 14.5f), Vector3.zero, new Vector2(64, 16), Vector3.one, -200);   // tuiles à l'échelle 1
        var banner = AssetDatabase.LoadAssetAtPath<Sprite>(Env + "banner.png");
        for (int x = -24; x <= 24; x += 8)
        {
            var b = new GameObject("Banniere"); b.transform.position = new Vector3(x, 5, 14.3f); 
            var sr = b.AddComponent<SpriteRenderer>(); sr.sprite = banner; sr.sortingOrder = -190;
        }
        Box("SolCollider", new Vector3(0, -0.5f, 0), new Vector3(80, 1, 30));
        Box("Mur Z+", new Vector3(0, 3, 7), new Vector3(70, 8, 1));
        Box("Mur Z-", new Vector3(0, 3, -7), new Vector3(70, 8, 1));
        Box("Mur X+", new Vector3(30, 3, 0), new Vector3(1, 8, 30));
        Box("Mur X-", new Vector3(-30, 3, 0), new Vector3(1, 8, 30));

        // ----- héros + alliés IA (leurs statistiques viennent des fiches de personnage) -----
        var player = SpawnParty(new Vector3(-8, 0.05f, 0));

        // ----- portail de retour vers le Hub (se déclenche en marchant dedans) -----
        var back = Prop("Retour au Hub", "gargoyle", new Vector3(-27, 0, 0), 1.6f);
        var trig = back.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(2.5f, 3f, 4f);
        back.AddComponent<PortalTravel>().destination = hubWorld;

        // ----- rencontres : nom, sprite, x, z, pv, vitesse, dégâts, équilibre, boss, monde, démarche, repos, vol -----
        Zone("1", 4, "ENCOUNTER !", 35, 60,
            Foe("Slime", "slime", 2, 2, 40, 2.0f, 6, 18, false, world, "walk_hop", "idle_squash"),
            Foe("Slime", "slime", 5, -2, 40, 2.0f, 6, 18, false, world, "walk_hop", "idle_squash"),
            Foe("Chauve-souris", "bat", 6, 1, 30, 4.0f, 5, 12, false, world, "walk_flap", "idle_hover", 1.0f));
        Zone("2", 16, "ENCOUNTER !", 70, 120,
            Foe("Araignée", "spider", 14, 2, 55, 3.0f, 8, 25, false, world, "walk_scuttle"),
            Foe("Cultiste", "cultist", 17, -2, 70, 2.5f, 9, 30, false, world, "walk_waddle"),
            Foe("Araignée", "spider", 19, 2, 55, 3.0f, 8, 25, false, world, "walk_scuttle"));
        Zone("Boss", 27, "BOSS BATTLE !", 180, 400,
            Foe("Cyclope (boss)", "brute_boss", 28, 0, 320, 2.2f, 16, 90, true, world, "walk_stomp"),
            Foe("Chauve-souris", "bat", 25, 3, 30, 4.0f, 5, 12, false, world, "walk_flap", "idle_hover", 1.0f),
            Foe("Chauve-souris", "bat", 25, -3, 30, 4.0f, 5, 12, false, world, "walk_flap", "idle_hover", 1.0f));

        SetupCamera(player.transform, new Color(0.04f, 0.03f, 0.07f));

        string path = SceneDir + "/TestArena.unity";
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path, !InBuildSettings(SceneDir + "/Hub.unity"));     // le Hub, s'il existe, reste la scène de démarrage
        AssetDatabase.SaveAssets();
        Debug.Log("Arène créée : " + path + " — clique dans Game puis Play !");
    }

    // ---------- éléments communs à l'arène et au Hub ----------

    /// <summary>Monde (WorldData) : créé s'il manque ; sceneName renseigné s'il est vide (un portail vers un monde sans scène échoue).</summary>
    static WorldData EnsureWorld(string file, string worldName, string description, string sceneName, bool forceScene = false)
    {
        EnsureFolder(WorldDir);
        string p = WorldDir + "/" + file + ".asset";
        var w = AssetDatabase.LoadAssetAtPath<WorldData>(p);
        if (w == null)
        {
            w = ScriptableObject.CreateInstance<WorldData>();
            w.worldName = worldName; w.description = description;
            AssetDatabase.CreateAsset(w, p);
        }
        if (forceScene || string.IsNullOrEmpty(w.sceneName)) w.sceneName = sceneName;
        EditorUtility.SetDirty(w);
        return w;
    }

    /// <summary>Le héros et ses trois alliés. Les statistiques et artes viennent des fiches (PartyManager) ; les valeurs ci-dessous ne servent que de repli.</summary>
    static GameObject SpawnParty(Vector3 heroPos)
    {
        var player = Actor("Vilain", heroPos, 2f, 0.45f);
        player.AddComponent<Health>().team = Team.Player;
        player.AddComponent<Knockable>();
        player.AddComponent<PlayerStats>();
        player.AddComponent<TargetSelector>();
        player.AddComponent<PlayerController>();
        var caster = player.AddComponent<ArteCaster>();
        caster.standard = new ArteData[] { null, Load("CrocDemoniaque"), Load("LameAscendante"), Load("TempeteDeLames") };
        caster.technical = new ArteData[] { Load("Photon"), Load("SphereDemoniaque"), Load("Foudre"), Load("SoinTenebreux") };
        player.AddComponent<HeroVisual>();
        player.AddComponent<Hud>();

        Ally("Chevalier", "knight", AllyRole.Fighter, heroPos + new Vector3(-2, 0, -2), Load("TrancheLune"), 150, ArteOwner.Knight);
        Ally("Mage", "mage", AllyRole.Mage, heroPos + new Vector3(-3, 0, 2), Load("BouleDeFeu"), 90, ArteOwner.Mage);
        Ally("Soigneuse", "healer", AllyRole.Healer, heroPos + new Vector3(-4, 0, 0), Load("PremiersSoins"), 100, ArteOwner.Healer);
        return player;
    }

    static void SetupCamera(Transform target, Color background)
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.fieldOfView = 38f;
        var cf = cam.gameObject.AddComponent<CameraFollow>();
        cf.target = target; cf.offset = new Vector3(0, 4f, -9f);
        cf.pixelPerfect = true; cf.pixelsPerUnit = 24f; cf.baseHeight = 180f;   // 320x180 -> x6 en 1080p
    }

    /// <summary>Décor 2D debout (sprites Env à pivot centré : on pose le bas du sprite sur le sol).</summary>
    static GameObject Prop(string name, string sprite, Vector3 ground, float scale)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Env + sprite + ".png");
        var go = new GameObject(name);
        float half = sp != null ? sp.bounds.extents.y * scale : 1f;
        go.transform.position = ground + Vector3.up * half;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.sortingOrder = 0;
        go.AddComponent<Billboard>();
        return go;
    }

    static GameObject Npc(string name, string folder, string sprite, Vector3 pos, HubAction action, string label)
    {
        var go = Actor(name, pos, 2f, 0.45f);
        go.AddComponent<Health>().team = Team.Player;
        go.AddComponent<Knockable>();
        var npc = go.AddComponent<NpcSprite>(); npc.folder = folder; npc.spriteName = sprite;
        var it = go.AddComponent<HubInteractable>(); it.action = action; it.label = label;
        return go;
    }

    // ---------- le Hub ----------
    [MenuItem("Jeu/3 - Créer le Hub")]
    public static void BuildHub()
    {
        if (System.IO.File.Exists(SceneDir + "/Hub.unity") &&
            !EditorUtility.DisplayDialog("Hub", "Hub.unity existe déjà. Le recréer écrase vos modifications manuelles de cette scène.", "Recréer", "Annuler"))
            return;
        ImportSprites();
        CreateArtes();
        EnsureFolder(WorldDir); EnsureFolder(SceneDir);
        var catacombes = EnsureWorld("Catacombes", "Les Catacombes", "Premier monde conquis par le vilain.", "Dungeon", true);
        var arenaWorld = EnsureWorld("Arene", "L'Arène", "Salle d'entraînement.", "TestArena");
        EnsureWorld("Hub", "Le Hub", "La base du vilain : auberge, boutique et archives.", "Hub");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ----- décor : même salle que l'arène, plus lumineuse -----
        Tiled("Sol", "floor", new Vector3(0, 0, 0), new Vector3(90, 0, 0), new Vector2(64, 28), Vector3.one, -100);
        Tiled("Mur", "wall", new Vector3(0, 8, 14.5f), Vector3.zero, new Vector2(64, 16), Vector3.one, -200);
        var banner = AssetDatabase.LoadAssetAtPath<Sprite>(Env + "banner.png");
        for (int x = -24; x <= 24; x += 8)
        {
            var b = new GameObject("Banniere"); b.transform.position = new Vector3(x, 5, 14.3f);
            var sr = b.AddComponent<SpriteRenderer>(); sr.sprite = banner; sr.sortingOrder = -190;
        }
        Box("SolCollider", new Vector3(0, -0.5f, 0), new Vector3(80, 1, 30));
        Box("Mur Z+", new Vector3(0, 3, 7), new Vector3(70, 8, 1));
        Box("Mur Z-", new Vector3(0, 3, -7), new Vector3(70, 8, 1));
        Box("Mur X+", new Vector3(30, 3, 0), new Vector3(1, 8, 30));
        Box("Mur X-", new Vector3(-30, 3, 0), new Vector3(1, 8, 30));

        // ----- décors posés -----
        Prop("Tonneau", "barrel", new Vector3(-21, 0, 5), 1.2f);
        Prop("Tonneau", "barrel", new Vector3(-19.5f, 0, 4.2f), 1.0f);
        Prop("Tonneau", "barrel", new Vector3(4, 0, 5.5f), 1.1f);
        Prop("Tonneau", "barrel", new Vector3(16, 0, 5), 1.2f);

        // ----- le groupe -----
        var player = SpawnParty(new Vector3(-4, 0.05f, -3));

        // ----- PNJ : nom, dossier de sprites, sprite, position, action, étiquette -----
        Npc("Aubergiste", "Allies", "healer-2", new Vector3(-14, 0.05f, 3.5f), HubAction.Inn, "Auberge");
        Npc("Marchand", "Enemies", "imp", new Vector3(-2, 0.05f, 3.5f), HubAction.Shop, "Boutique");
        Npc("Archiviste", "Enemies", "ghost", new Vector3(10, 0.05f, 3.5f), HubAction.Party, "Archives");

        // ----- portails (interaction : Entrée) : le donjon généré, et l'arène d'entraînement -----
        var portal = Prop("Portail des Catacombes", "gargoyle", new Vector3(24, 0, 3.5f), 1.6f);
        var pi = portal.AddComponent<HubInteractable>();
        pi.action = HubAction.Portal; pi.label = "Catacombes (donjon)"; pi.destination = catacombes; pi.radius = 2.6f; pi.labelHeight = 4.2f;
        var portal2 = Prop("Portail de l'Arène", "gargoyle", new Vector3(24, 0, -3.5f), 1.6f);
        var pi2 = portal2.AddComponent<HubInteractable>();
        pi2.action = HubAction.Portal; pi2.label = "Arène d'entraînement"; pi2.destination = arenaWorld; pi2.radius = 2.6f; pi2.labelHeight = 4.2f;

        new GameObject("HubController").AddComponent<HubController>();
        SetupCamera(player.transform, new Color(0.10f, 0.12f, 0.22f));

        string path = SceneDir + "/Hub.unity";
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path, true);                               // scène de démarrage du jeu
        AssetDatabase.SaveAssets();
        Debug.Log("Hub créé : " + path + " — Play, parle aux PNJ (Entrée), Échap pour le menu, portail à droite vers les Catacombes.");
    }

    // ---------- le donjon ----------
    [MenuItem("Jeu/4 - Créer le donjon (ennemis, salles, scène)")]
    public static void BuildDungeon()
    {
        if (System.IO.File.Exists(SceneDir + "/Dungeon.unity") &&
            !EditorUtility.DisplayDialog("Donjon", "Dungeon.unity existe déjà. La recréer écrase vos modifications manuelles de cette scène (les salles et ennemis, eux, ne sont jamais écrasés).", "Recréer", "Annuler"))
            return;
        ImportSprites();
        CreateArtes();                                   // inclut la clé du gardien (ItemDatabase)
        var cfg = DungeonCatalog.CreateAssets(false);
        EnsureFolder(WorldDir); EnsureFolder(SceneDir);
        var catacombes = EnsureWorld("Catacombes", "Les Catacombes", "Premier monde conquis par le vilain.", "Dungeon", true);
        catacombes.dungeon = cfg;
        EditorUtility.SetDirty(catacombes);
        var hub = EnsureWorld("Hub", "Le Hub", "La base du vilain : auberge, boutique et archives.", "Hub");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var player = SpawnParty(new Vector3(-8, 0.05f, 0));      // le contrôleur le replace dans chaque salle

        var go = new GameObject("DungeonController");
        var dc = go.AddComponent<DungeonController>();
        dc.defaultConfig = cfg; dc.defaultWorld = catacombes; dc.hubWorld = hub;
        go.AddComponent<DungeonHud>();
        new GameObject("HubController").AddComponent<HubController>();      // invites d'interaction (coffre, fontaine, sortie)
        SetupCamera(player.transform, new Color(0.03f, 0.03f, 0.06f));

        string path = SceneDir + "/Dungeon.unity";
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path, !InBuildSettings(SceneDir + "/Hub.unity"));
        AssetDatabase.SaveAssets();
        Debug.Log("Donjon créé : " + path + " — Play ici, ou passez par le Hub (portail « Catacombes »). Jeu > Outils > Aperçu de 5 donjons pour voir des plans.");
    }
}

#endif
