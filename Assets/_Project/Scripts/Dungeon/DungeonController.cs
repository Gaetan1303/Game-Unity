using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fait vivre un donjon dans la scène « Dungeon » : génère le plan, construit UNE salle à la fois à partir de son modèle
/// (sol, murs, décors, ennemis, coffre, fontaine, portes), gère les portes (verrouillées pendant un combat, ou par la clé du boss),
/// les changements de salle avec fondu, la sortie vers le Hub et la mort du héros.
/// Les portes sont détectées par la position du héros (pas de colliders de déclenchement).
/// </summary>
public class DungeonController : MonoBehaviour
{
    public static DungeonController Instance { get; private set; }
    /// <summary>Vrai pendant un changement de salle : les contrôles du jeu sont verrouillés.</summary>
    public static bool Transitioning { get; private set; }

    [Header("Réglages (renseignés par Jeu > 4 - Créer le donjon)")]
    public DungeonConfig defaultConfig;
    [Tooltip("Monde conquis à la mort du boss quand le portail n'en fournit pas.")]
    public WorldData defaultWorld;
    [Tooltip("Destination de la sortie du donjon.")]
    public WorldData hubWorld;
    [Tooltip("0 = graine de la config, ou aléatoire si elle vaut 0 aussi. Fixez une valeur pour rejouer un plan précis.")]
    public int forcedSeed;

    public DungeonLayout Layout { get; private set; }
    public RoomNode Current { get; private set; }
    public DungeonConfig Config { get; private set; }
    public float FadeAlpha { get; private set; }
    public string Message { get; private set; }
    public float MessageUntil { get; private set; }

    Transform hero;
    WorldData world;
    GameObject roomRoot;
    float hx, hz;                       // demi-dimensions de la salle courante
    bool combatLocked;
    float doorCooldown, nextLockMessage;
    Sprite quad;
    readonly List<EnemyAI> roomEnemies = new List<EnemyAI>();
    readonly SpriteRenderer[] doorMarks = new SpriteRenderer[4];

    static readonly Color DoorOpen = new Color(0.35f, 0.8f, 1f, 0.6f);
    static readonly Color DoorCombat = new Color(1f, 0.3f, 0.25f, 0.65f);
    static readonly Color DoorKey = new Color(0.8f, 0.4f, 1f, 0.75f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; Transitioning = false; }

    void Awake() { Instance = this; Transitioning = false; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Transitioning = false;
    }

    PartyModel Model { get { var pm = PartyManager.Instance; return pm != null ? pm.Model : null; } }

    public void Say(string msg, float seconds = 3f) { Message = msg; MessageUntil = Time.unscaledTime + seconds; }

    public bool HasBossKey
    {
        get { var m = Model; return m != null && Config != null && m.Count(Config.keyItemId) > 0; }
    }

    // ------------------------------------------------------------------ démarrage

    void Start()
    {
        var pc = FindAnyObjectByType<PlayerController>();
        hero = pc != null ? pc.transform : null;

        var gm = GameManager.Instance;
        world = (gm != null && gm.CurrentWorld != null && gm.CurrentWorld.dungeon != null) ? gm.CurrentWorld : defaultWorld;
        Config = (world != null && world.dungeon != null) ? world.dungeon : defaultConfig;
        if (Config == null || hero == null)
        {
            Debug.LogError("DungeonController : il faut une DungeonConfig (défaut ou via le monde) et un héros dans la scène. Lancez Jeu > 4 - Créer le donjon.", this);
            enabled = false;
            return;
        }

        int seed = forcedSeed != 0 ? forcedSeed : (Config.seed != 0 ? Config.seed : System.Environment.TickCount);
        Layout = DungeonGenerator.Generate(Config, seed);
        Debug.Log($"Donjon « {Config.displayName} » : graine {seed}, {Layout.rooms.Count} salles.\n{DungeonGenerator.ToAscii(Layout)}");

        EnterRoom(Layout.start, -1, true);
    }

    // ------------------------------------------------------------------ construction d'une salle

    Sprite QuadSprite()
    {
        if (quad == null)
        {
            var t = Texture2D.whiteTexture;
            quad = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);   // 1 x 1 unité
        }
        return quad;
    }

    SpriteRenderer MakeTiled(string name, string spriteName, Vector3 pos, Vector3 euler, Vector2 size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(roomRoot.transform, false);
        go.transform.position = pos; go.transform.eulerAngles = euler;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Sprites/Env/" + spriteName);
        sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size; sr.sortingOrder = order;
        return sr;
    }

    void MakeBox(string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(roomRoot.transform, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    /// <summary>Sprite de décor debout (pivot centré : on pose le bas sur le sol).</summary>
    GameObject MakeProp(string name, string spriteName, Vector3 ground, float scale, bool solid)
    {
        var sp = Resources.Load<Sprite>("Sprites/Env/" + spriteName);
        var go = new GameObject(name);
        go.transform.SetParent(roomRoot.transform, false);
        float half = sp != null ? sp.bounds.extents.y * scale : 1f;
        go.transform.position = ground + Vector3.up * half;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.sortingOrder = 0;
        go.AddComponent<Billboard>();
        if (solid)
        {
            float w = sp != null ? Mathf.Min(sp.bounds.size.x, 1.6f) : 1f;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(w * 0.8f, 3f, w * 0.8f);       // l'échelle de l'objet s'applique déjà
        }
        return go;
    }

    SpriteRenderer MakeDoorMark(int dir, float zBack)
    {
        var go = new GameObject("Porte " + dir);
        go.transform.SetParent(roomRoot.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = QuadSprite();
        if (dir == 0)                // fond de la salle : porte debout sur le mur
        {
            go.transform.position = new Vector3(0f, 2.6f, zBack + 0.1f);
            go.transform.localScale = new Vector3(3.2f, 5.2f, 1f);
            sr.sortingOrder = -180;
        }
        else                         // E / S / O : marque lumineuse au sol, au bord de la salle
        {
            Vector3 p = dir == 1 ? new Vector3(hx - 0.9f, 0.04f, 0f) : dir == 2 ? new Vector3(0f, 0.04f, -hz + 0.9f) : new Vector3(-hx + 0.9f, 0.04f, 0f);
            go.transform.position = p;
            go.transform.eulerAngles = new Vector3(90f, 0f, 0f);
            go.transform.localScale = dir == 2 ? new Vector3(4.6f, 1.8f, 1f) : new Vector3(1.8f, 4.6f, 1f);
            sr.sortingOrder = -90;
        }
        return sr;
    }

    static Vector2[] DefaultSlots(Vector2 size)
    {
        float x = size.x * 0.25f, z = size.y * 0.2f;
        return new[] { new Vector2(-x, z), new Vector2(x, -z), new Vector2(x, z), new Vector2(-x, -z) };
    }

    void BuildRoom(RoomNode n)
    {
        if (roomRoot != null) Destroy(roomRoot);
        roomEnemies.Clear();
        for (int i = 0; i < 4; i++) doorMarks[i] = null;
        roomRoot = new GameObject("Salle " + n.id + " (" + n.type + ")");

        var t = n.template;
        Vector2 size = t != null ? t.size : new Vector2(30f, 14f);
        hx = size.x * 0.5f; hz = size.y * 0.5f;

        // sol, mur du fond, bannières (même décor que l'arène)
        float zBack = hz + 1.2f, zFront = -hz - 10f;
        MakeTiled("Sol", "floor", new Vector3(0f, 0f, (zBack + zFront) * 0.5f), new Vector3(90f, 0f, 0f), new Vector2(size.x + 8f, zBack - zFront), -100);
        MakeTiled("Mur", "wall", new Vector3(0f, 8f, zBack + 0.3f), Vector3.zero, new Vector2(size.x + 8f, 16f), -200);
        var banner = Resources.Load<Sprite>("Sprites/Env/banner");
        for (float bx = -hx + 4f; bx <= hx - 4f; bx += 8f)
        {
            var b = new GameObject("Banniere");
            b.transform.SetParent(roomRoot.transform, false);
            b.transform.position = new Vector3(bx, 5f, zBack + 0.1f);
            var sr = b.AddComponent<SpriteRenderer>(); sr.sprite = banner; sr.sortingOrder = -190;
        }

        // collisions : sol + 4 murs
        MakeBox("SolCollider", new Vector3(0f, -0.5f, 0f), new Vector3(size.x + 8f, 1f, size.y + 20f));
        MakeBox("Mur N", new Vector3(0f, 3f, hz + 0.5f), new Vector3(size.x + 4f, 8f, 1f));
        MakeBox("Mur S", new Vector3(0f, 3f, -hz - 0.5f), new Vector3(size.x + 4f, 8f, 1f));
        MakeBox("Mur E", new Vector3(hx + 0.5f, 3f, 0f), new Vector3(1f, 8f, size.y + 2f));
        MakeBox("Mur O", new Vector3(-hx - 0.5f, 3f, 0f), new Vector3(1f, 8f, size.y + 2f));

        // décors posés à la main
        if (t != null && t.props != null)
            foreach (var p in t.props)
                MakeProp("Decor " + p.sprite, p.sprite, new Vector3(p.pos.x, 0f, p.pos.y), p.scale > 0f ? p.scale : 1.1f, p.solid);

        for (int d = 0; d < 4; d++) if (n.doors[d]) doorMarks[d] = MakeDoorMark(d, zBack);

        // contenu de la salle
        combatLocked = false;
        if ((n.type == RoomType.Combat || n.type == RoomType.Boss) && !n.cleared) SpawnEnemies(n, t, size);
        else n.cleared = true;

        Vector2 fp = t != null ? t.FeaturePoint : Vector2.zero;
        Vector3 feature = new Vector3(fp.x, 0f, fp.y);
        switch (n.type)
        {
            case RoomType.Start:
                MakeInteractable("Sortie", "gargoyle", feature, 1.3f, new Color(0.6f, 0.9f, 1f), "Sortie du donjon", "Entrée : quitter le donjon", LeaveDungeon);
                break;
            case RoomType.Treasure:
                if (!n.looted) { var it = MakeInteractable("Coffre", "barrel", feature, 1.2f, new Color(1f, 0.85f, 0.3f), "Coffre", "Entrée : ouvrir le coffre", null); var node = n; it.onInteract = () => OpenChest(node, it); }
                break;
            case RoomType.Rest:
                if (!n.fountainUsed) { var it = MakeInteractable("Fontaine", "gargoyle", feature, 1.4f, new Color(0.4f, 0.8f, 1f), "Fontaine de vie", "Entrée : boire (soin + sauvegarde)", null); var node = n; it.onInteract = () => UseFountain(node, it); }
                break;
            case RoomType.Boss:
                if (n.cleared) SpawnExit();
                break;
        }
        RefreshDoors();
    }

    void SpawnEnemies(RoomNode n, RoomTemplate t, Vector2 size)
    {
        var rng = new System.Random(n.seed);
        Vector2[] slots = (t != null && t.enemySlots != null && t.enemySlots.Length > 0) ? t.enemySlots : DefaultSlots(size);
        var group = EnemyPicker.BuildGroup(Config, n, slots.Length, rng);
        float scale = EnemyPicker.StatScale(Config, n.depth);
        int exp = 0, gald = 0;
        for (int i = 0; i < group.Count && i < slots.Length; i++)
        {
            var d = group[i];
            var ai = EnemyFactory.Create(d, new Vector3(slots[i].x, 0.05f, slots[i].y), scale, world, roomRoot.transform);
            roomEnemies.Add(ai);
            exp += d.exp; gald += d.gald;
        }
        if (roomEnemies.Count == 0) { n.cleared = true; return; }

        // rencontre : se déclenche dès l'entrée dans la salle (rayon = toute la salle) ; objet inactif le temps de régler les champs
        var zone = new GameObject("Rencontre");
        zone.SetActive(false);
        zone.transform.SetParent(roomRoot.transform, false);
        var ez = zone.AddComponent<EncounterZone>();
        ez.enemies = roomEnemies.ToArray();
        ez.expReward = exp; ez.galdReward = gald;
        ez.banner = n.type == RoomType.Boss ? "BOSS BATTLE !" : "ENCOUNTER !";
        ez.triggerRadius = Mathf.Max(size.x, size.y);
        zone.SetActive(true);
        combatLocked = true;
    }

    HubInteractable MakeInteractable(string name, string sprite, Vector3 ground, float scale, Color tint, string label, string prompt, System.Action act)
    {
        var go = MakeProp(name, sprite, ground, scale, false);
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = tint;                          // provisoire : pas encore de sprite dédié
        var it = go.AddComponent<HubInteractable>();
        it.label = label; it.prompt = prompt; it.onInteract = act; it.radius = 2.4f; it.labelHeight = 3f;
        return it;
    }

    void SpawnExit()
    {
        MakeInteractable("Portail de sortie", "gargoyle", Vector3.zero, 1.6f, new Color(0.7f, 1f, 0.8f), "Portail de sortie", "Entrée : quitter le donjon", LeaveDungeon);
    }

    // ------------------------------------------------------------------ portes

    Vector3 DoorPoint(int dir)
    {
        switch (dir)
        {
            case 0: return new Vector3(0f, 0f, hz);
            case 1: return new Vector3(hx, 0f, 0f);
            case 2: return new Vector3(0f, 0f, -hz);
            default: return new Vector3(-hx, 0f, 0f);
        }
    }

    static Vector3 Inward(int dir)
    {
        switch (dir)
        {
            case 0: return new Vector3(0f, 0f, -1f);
            case 1: return new Vector3(-1f, 0f, 0f);
            case 2: return new Vector3(0f, 0f, 1f);
            default: return new Vector3(1f, 0f, 0f);
        }
    }

    bool InDoorZone(int dir, Vector3 p)
    {
        switch (dir)
        {
            case 0: return Mathf.Abs(p.x) < 2.4f && p.z > hz - 1.8f;
            case 1: return Mathf.Abs(p.z) < 2.4f && p.x > hx - 1.8f;
            case 2: return Mathf.Abs(p.x) < 2.4f && p.z < -hz + 1.8f;
            default: return Mathf.Abs(p.z) < 2.4f && p.x < -hx + 1.8f;
        }
    }

    void RefreshDoors()
    {
        for (int d = 0; d < 4; d++)
        {
            var sr = doorMarks[d];
            if (sr == null) continue;
            sr.color = combatLocked ? DoorCombat : (Current.needsKey[d] ? DoorKey : DoorOpen);
        }
    }

    bool AllEnemiesDead()
    {
        foreach (var e in roomEnemies)
        {
            if (e == null) continue;
            var h = e.Health;
            if (h != null && !h.IsDead) return false;
        }
        return true;
    }

    void Update()
    {
        if (hero == null || Layout == null || Current == null || Transitioning) return;

        if (combatLocked && AllEnemiesDead())
        {
            combatLocked = false;
            Current.cleared = true;
            RefreshDoors();
            if (Current.type == RoomType.Boss) { Say("Le gardien est vaincu ! Un portail s'ouvre au centre de la salle.", 5f); SpawnExit(); }
            else Say("Salle terminée : les portes s'ouvrent.");
        }

        if (Time.time < doorCooldown || BattleManager.ControlsLocked) return;
        for (int d = 0; d < 4; d++)
            if (Current.doors[d] && InDoorZone(d, hero.position)) { TryUseDoor(d); break; }
    }

    void TryUseDoor(int dir)
    {
        var target = Layout.Neighbor(Current, dir);
        if (target == null) return;

        if (combatLocked)
        {
            if (Time.time >= nextLockMessage) { Say("Les portes sont verrouillées : vainquez les ennemis !", 2f); nextLockMessage = Time.time + 2f; }
            return;
        }
        if (Current.needsKey[dir])
        {
            var m = Model;
            if (m != null && m.Remove(Config.keyItemId))
            {
                Current.needsKey[dir] = false;
                target.needsKey[DungeonGenerator.Opposite(dir)] = false;
                RefreshDoors();
                Say("La clé tourne dans la serrure : la porte du gardien s'ouvre.", 3f);
            }
            else
            {
                if (Time.time >= nextLockMessage) { Say("Porte verrouillée : il faut la clé du gardien (cherchez dans les coffres).", 3f); nextLockMessage = Time.time + 3f; }
                return;
            }
        }
        StartCoroutine(Transition(target, dir));
    }

    // ------------------------------------------------------------------ changement de salle

    IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            FadeAlpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        FadeAlpha = to;
    }

    IEnumerator Transition(RoomNode target, int throughDir)
    {
        Transitioning = true;
        yield return Fade(0f, 1f, 0.25f);
        EnterRoom(target, throughDir, false);
        yield return null;
        yield return Fade(1f, 0f, 0.25f);
        Transitioning = false;
        doorCooldown = Time.time + 0.6f;
    }

    /// <summary>Construit la salle et y place le groupe (au bord de la porte d'où l'on vient, ou au centre au départ).</summary>
    void EnterRoom(RoomNode node, int throughDir, bool first)
    {
        Current = node;
        node.visited = true;
        BuildRoom(node);

        Vector3 entry = first || throughDir < 0
            ? new Vector3(-hx * 0.5f, 0f, 0f)
            : DoorPoint(DungeonGenerator.Opposite(throughDir)) + Inward(DungeonGenerator.Opposite(throughDir)) * 3.4f;
        Teleport(hero, entry);
        var offsets = new[] { new Vector3(-1.6f, 0f, -1.4f), new Vector3(-2.4f, 0f, 1.4f), new Vector3(-3.2f, 0f, 0f) };
        int i = 0;
        foreach (var a in AllyAI.All)
        {
            if (a == null) continue;
            Teleport(a.transform, entry + offsets[i % offsets.Length]);
            i++;
        }

        var cam = PixelView.Cam;
        var cf = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (cf != null) cf.SnapToTarget();
        doorCooldown = Time.time + 0.6f;
        if (!first) Say(RoomTitle(node), 2f);
    }

    static string RoomTitle(RoomNode n)
    {
        string name = n.template != null && !string.IsNullOrEmpty(n.template.displayName) ? n.template.displayName : n.type.ToString();
        return name;
    }

    static void Teleport(Transform t, Vector3 ground)
    {
        var cc = t.GetComponent<CharacterController>();
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        t.position = ground + (cc != null ? Vector3.up * (cc.height * 0.5f + 0.05f) : Vector3.zero);
        if (cc != null) cc.enabled = was;
    }

    // ------------------------------------------------------------------ butin, fontaine, sortie

    string ItemName(PartyModel m, string id, string fallback)
    {
        var it = m.Items != null ? m.Items.Get(id) : null;
        return it != null ? it.displayName : fallback;
    }

    void OpenChest(RoomNode n, HubInteractable it)
    {
        if (n.looted) return;
        var m = Model;
        if (m == null) return;
        n.looted = true;

        var rng = new System.Random(n.seed ^ 0x2F6B);
        int gald = Mathf.RoundToInt((40 + rng.Next(0, 41)) * EnemyPicker.StatScale(Config, n.depth));
        m.Earn(gald);
        var parts = new List<string> { gald + " gald" };

        int potions = rng.Next(1, 3);
        m.Add(PartyModel.PotionId, potions);
        parts.Add(potions + " " + ItemName(m, PartyModel.PotionId, "Pomme gel"));

        if (m.Items != null && m.Items.items != null && rng.NextDouble() < 0.35)
        {
            var st = m.StateByOwner(ArteOwner.Hero);
            int lvl = st != null ? st.level : 1;
            var pool = new List<ItemData>();
            foreach (var item in m.Items.items)
                if (item != null && item.IsEquipment && item.price > 0 && item.requiredLevel <= lvl + 2) pool.Add(item);
            if (pool.Count > 0) { var g = pool[rng.Next(pool.Count)]; m.Add(g.id); parts.Add(g.displayName); }
        }
        if (n.hasKey) { m.Add(Config.keyItemId); parts.Add(ItemName(m, Config.keyItemId, "Clé du gardien")); }

        Say("Coffre : " + string.Join(", ", parts), 5f);
        CloseInteractable(it);
    }

    void UseFountain(RoomNode n, HubInteractable it)
    {
        if (n.fountainUsed) return;
        n.fountainUsed = true;
        var pm = PartyManager.Instance;
        if (pm != null)
        {
            pm.HealAll();
            string err;
            Say(pm.Save(out err) ? "La fontaine soigne le groupe. Partie sauvegardée." : "La fontaine soigne le groupe (sauvegarde impossible : " + err + ").", 4f);
        }
        CloseInteractable(it);
    }

    static void CloseInteractable(HubInteractable it)
    {
        if (it == null) return;
        var sr = it.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(0.4f, 0.4f, 0.4f, 1f);
        Destroy(it);                     // retire l'invite (HubInteractable.OnDisable le sort du registre)
    }

    public void LeaveDungeon()
    {
        if (hubWorld == null) { Say("Aucun Hub configuré pour la sortie.", 3f); return; }
        PortalTravel.TryTravel(hubWorld, this);
    }

    /// <summary>Appelé par PlayerController après un game over. Retourne true si le retour au Hub est pris en charge.</summary>
    public bool HandlePlayerDeath()
    {
        if (hubWorld == null || string.IsNullOrEmpty(hubWorld.sceneName) || !Application.CanStreamedLevelBeLoaded(hubWorld.sceneName)) return false;
        SceneManager.LoadScene(hubWorld.sceneName);
        return true;
    }
}
