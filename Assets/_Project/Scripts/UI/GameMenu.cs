using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu pause (Échap / Start) hors combat : fiches des personnages, équipement, compétences au choix, objets, système.
/// Le temps du jeu est arrêté pendant qu'il est ouvert. Toute la lecture des touches est dans Update, le dessin dans OnGUI.
/// </summary>
public class GameMenu : MonoBehaviour
{
    public static GameMenu Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    const int TabStatus = 0, TabEquip = 1, TabSkills = 2, TabItems = 3, TabSystem = 4;
    static readonly string[] TabNames = { "Statut", "Équipement", "Compétences", "Objets", "Système" };
    enum Mode { List, PickItem, PickMember, ConfirmNewGame }

    int tab, member, cursor, pickCursor;
    Mode mode;
    string message; float messageUntil; bool messageGood;
    int openedFrame = -1;     // on ignore les touches de l'image d'ouverture (même touche que celle qui a ouvert)

    readonly List<ItemData> pickList = new List<ItemData>();       // candidats pour un emplacement ; null = « Retirer »
    readonly List<SkillData> skillList = new List<SkillData>();
    readonly List<ItemData> consumables = new List<ItemData>();
    readonly List<ItemData> ownedGear = new List<ItemData>();
    readonly List<ArteData> upcoming = new List<ArteData>();
    readonly List<string> sysIds = new List<string>();
    readonly Dictionary<string, Health> healths = new Dictionary<string, Health>();   // mis en cache à l'ouverture (pas de recherche dans la scène à chaque image)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; IsOpen = false; }

    PartyModel Model { get { var pm = PartyManager.Instance; return pm != null ? pm.Model : null; } }

    void Awake() { Instance = this; }

    // ------------------------------------------------------------------ ouverture / fermeture

    static bool CanOpen()
    {
        if (HubUI.IsOpen || PartyManager.Instance == null) return false;
        var gm = GameManager.Instance;
        if (gm != null && gm.Paused) return false;
        var bm = BattleManager.Instance;
        return bm == null || bm.State == BattleState.Field;
    }

    /// <summary>Ouvre le menu sur un onglet (0 Statut, 1 Équipement, 2 Compétences, 3 Objets, 4 Système).</summary>
    public void Open(int startTab = 0)
    {
        if (PartyManager.Instance == null) return;
        IsOpen = true; openedFrame = Time.frameCount;
        tab = Mathf.Clamp(startTab, 0, TabNames.Length - 1);
        member = 0; cursor = 0; pickCursor = 0; mode = Mode.List; message = null;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
        RebuildLists();
    }

    void Close()
    {
        IsOpen = false; UiKit.LastCloseFrame = Time.frameCount;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    // ------------------------------------------------------------------ listes dérivées

    CharacterState Current(PartyModel m)
    {
        var list = m.Data.members;
        if (list.Count == 0) return null;
        member = Mathf.Clamp(member, 0, list.Count - 1);
        return list[member];
    }

    void RebuildLists()
    {
        var m = Model;
        if (m == null) return;
        var s = Current(m);

        skillList.Clear(); upcoming.Clear();
        if (s != null)
        {
            var owner = m.OwnerOf(s);
            if (m.Skills != null) m.Skills.ForOwner(owner, skillList);
            var adb = ArteDatabase.Instance;
            if (adb != null && adb.artes != null)
            {
                foreach (var a in adb.artes)
                    if (a != null && !a.mystic && a.owner == owner && a.unlockLevel > s.level) upcoming.Add(a);
                upcoming.Sort((x, y) => x.unlockLevel.CompareTo(y.unlockLevel));
            }
        }

        healths.Clear();
        foreach (var st in m.Data.members) healths[st.id] = PartyManager.Instance.FindHealth(st.id);

        consumables.Clear(); ownedGear.Clear();
        if (m.Items != null)
            foreach (var e in m.Data.inventory)
            {
                var it = m.Items.Get(e.id);
                if (it == null) continue;
                if (it.IsEquipment) ownedGear.Add(it);
                else if (it.type == ItemType.Consumable) consumables.Add(it);      // les clés ne s'utilisent pas depuis le menu
            }

        sysIds.Clear();
        sysIds.Add("save");
        if (Application.CanStreamedLevelBeLoaded("Hub") && SceneManager.GetActiveScene().name != "Hub") sysIds.Add("hub");
        sysIds.Add("new");
        sysIds.Add("close");
    }

    void Say(string msg, bool good) { message = msg; messageGood = good; messageUntil = Time.unscaledTime + 4f; }

    // ------------------------------------------------------------------ entrées

    void Update()
    {
        if (!IsOpen)
        {
            if (GameInput.PausePressed() && CanOpen()) Open();
            return;
        }
        if (Time.frameCount == openedFrame) return;
        HandleInput();
    }

    void SwitchTab(int dir)
    {
        tab = (tab + dir + TabNames.Length) % TabNames.Length;
        cursor = 0; pickCursor = 0; mode = Mode.List; message = null;
        RebuildLists();
    }

    void SwitchMember(int dir)
    {
        var m = Model;
        int n = m.Data.members.Count;
        member = (member + dir + n) % n;
        cursor = 0; message = null;
        RebuildLists();
    }

    static int Wrap(int v, int dir, int n) { return n <= 0 ? 0 : (v + dir + n) % n; }

    void HandleInput()
    {
        var m = Model;
        if (m == null || m.Data.members.Count == 0) { Close(); return; }
        var s = Current(m);

        if (GameInput.MenuBackPressed())
        {
            if (mode == Mode.List) Close(); else mode = Mode.List;
            return;
        }

        if (mode == Mode.List)
        {
            if (GameInput.MenuTabNext()) { SwitchTab(1); return; }
            if (GameInput.MenuTabPrev()) { SwitchTab(-1); return; }
            if (tab <= TabSkills)
            {
                if (GameInput.MenuRight()) { SwitchMember(1); return; }
                if (GameInput.MenuLeft()) { SwitchMember(-1); return; }
            }
        }

        switch (tab)
        {
            case TabStatus: HandleStatus(); break;
            case TabEquip: HandleEquip(m, s); break;
            case TabSkills: HandleSkills(m, s); break;
            case TabItems: HandleItems(m); break;
            case TabSystem: HandleSystem(); break;
        }
    }

    void HandleStatus()
    {
        if (GameInput.MenuUp()) SwitchMember(-1);
        else if (GameInput.MenuDown()) SwitchMember(1);
    }

    ItemType SlotOf(int index) { return (ItemType)Mathf.Clamp(index, 0, 2); }

    void HandleEquip(PartyModel m, CharacterState s)
    {
        if (mode == Mode.List)
        {
            if (GameInput.MenuUp()) cursor = Wrap(cursor, -1, 3);
            if (GameInput.MenuDown()) cursor = Wrap(cursor, 1, 3);
            if (GameInput.ConfirmPressed())
            {
                var slot = SlotOf(cursor);
                pickList.Clear();
                if (!string.IsNullOrEmpty(s.GetSlot(slot))) pickList.Add(null);
                foreach (var it in ownedGear) if (it.type == slot) pickList.Add(it);
                if (pickList.Count == 0) { Say("Aucun objet de ce type dans l'inventaire.", false); return; }
                pickCursor = 0; mode = Mode.PickItem;
            }
        }
        else if (mode == Mode.PickItem)
        {
            if (GameInput.MenuUp()) pickCursor = Wrap(pickCursor, -1, pickList.Count);
            if (GameInput.MenuDown()) pickCursor = Wrap(pickCursor, 1, pickList.Count);
            if (GameInput.ConfirmPressed())
            {
                var it = pickList[Mathf.Clamp(pickCursor, 0, pickList.Count - 1)];
                string reason;
                if (it == null) { m.Unequip(s, SlotOf(cursor)); Say("Équipement retiré.", true); }
                else if (m.Equip(s, it.id, out reason)) Say("Équipé : " + it.displayName, true);
                else Say(reason, false);
                mode = Mode.List;
                RebuildLists();
            }
        }
    }

    void HandleSkills(PartyModel m, CharacterState s)
    {
        if (skillList.Count == 0) return;
        cursor = Mathf.Clamp(cursor, 0, skillList.Count - 1);
        if (GameInput.MenuUp()) cursor = Wrap(cursor, -1, skillList.Count);
        if (GameInput.MenuDown()) cursor = Wrap(cursor, 1, skillList.Count);
        if (GameInput.ConfirmPressed())
        {
            var sk = skillList[cursor];
            string reason;
            if (m.LearnSkill(s, sk, out reason)) Say("Appris : " + sk.displayName, true);
            else Say(reason, false);
        }
    }

    void HandleItems(PartyModel m)
    {
        if (mode == Mode.List)
        {
            if (consumables.Count == 0) return;
            cursor = Mathf.Clamp(cursor, 0, consumables.Count - 1);
            if (GameInput.MenuUp()) cursor = Wrap(cursor, -1, consumables.Count);
            if (GameInput.MenuDown()) cursor = Wrap(cursor, 1, consumables.Count);
            if (GameInput.ConfirmPressed()) { pickCursor = member; mode = Mode.PickMember; }
        }
        else if (mode == Mode.PickMember)
        {
            int n = m.Data.members.Count;
            if (GameInput.MenuUp()) pickCursor = Wrap(pickCursor, -1, n);
            if (GameInput.MenuDown()) pickCursor = Wrap(pickCursor, 1, n);
            if (GameInput.ConfirmPressed()) UseConsumable(m, consumables[Mathf.Clamp(cursor, 0, consumables.Count - 1)], m.Data.members[pickCursor]);
        }
    }

    void UseConsumable(PartyModel m, ItemData item, CharacterState target)
    {
        Health h;
        healths.TryGetValue(target.id, out h);
        if (h == null) Say("Ce personnage n'est pas là.", false);
        else if (h.IsDead) Say("Ce personnage est hors de combat.", false);
        else if (h.Current >= h.maxHp - 0.01f) Say("Ses PV sont déjà au maximum.", false);
        else if (item.healPercent <= 0f) Say("Cet objet ne s'utilise pas ici.", false);
        else if (m.Remove(item.id))
        {
            h.Heal(h.maxHp * item.healPercent);
            Say(item.displayName + " utilisé.", true);
        }
        RebuildLists();
        if (consumables.Count == 0) { cursor = 0; mode = Mode.List; }
    }

    void HandleSystem()
    {
        if (mode == Mode.ConfirmNewGame)
        {
            if (GameInput.ConfirmPressed()) { Close(); PartyManager.Instance.StartNewGame(); }
            return;
        }
        if (GameInput.MenuUp()) cursor = Wrap(cursor, -1, sysIds.Count);
        if (GameInput.MenuDown()) cursor = Wrap(cursor, 1, sysIds.Count);
        if (!GameInput.ConfirmPressed()) return;
        cursor = Mathf.Clamp(cursor, 0, sysIds.Count - 1);
        switch (sysIds[cursor])
        {
            case "save":
                string err;
                if (PartyManager.Instance.Save(out err)) Say("Partie sauvegardée.", true);
                else Say("Échec de la sauvegarde : " + err, false);
                break;
            case "hub": Close(); SceneManager.LoadScene("Hub"); break;
            case "new": mode = Mode.ConfirmNewGame; break;
            case "close": Close(); break;
        }
    }

    // ------------------------------------------------------------------ dessin

    void OnGUI()
    {
        if (!IsOpen || Event.current.type != EventType.Repaint) return;
        var m = Model;
        if (m == null || m.Data.members.Count == 0) return;
        GUI.depth = -100;
        float W = UiKit.Begin();
        var s = Current(m);

        UiKit.Fill(new Rect(0, 0, W, UiKit.H), new Color(0f, 0f, 0f, 0.8f));
        DrawTabs(m, W);
        DrawParty(m);
        DrawSheet(m, s);
        var right = new Rect(1250, 100, Mathf.Max(420f, W - 1280f), 900);
        switch (tab)
        {
            case TabStatus: DrawStatus(m, s, right); break;
            case TabEquip: DrawEquip(m, s, right); break;
            case TabSkills: DrawSkills(m, s, right); break;
            case TabItems: DrawItems(m, right); break;
            case TabSystem: DrawSystem(right); break;
        }
        DrawFooter(W);
        UiKit.End();
    }

    void DrawTabs(PartyModel m, float W)
    {
        float x = 30f;
        UiKit.Text(new Rect(x, 38, 40, 30), "Q", 20, TextAnchor.UpperCenter, UiKit.Dim);
        x += 40f;
        for (int i = 0; i < TabNames.Length; i++)
        {
            var r = new Rect(x + i * 205f, 28, 195, 52);
            UiKit.Fill(r, i == tab ? new Color(0.3f, 0.5f, 0.9f, 0.55f) : new Color(1f, 1f, 1f, 0.08f));
            if (i == tab) UiKit.Frame(r, UiKit.Accent);
            UiKit.Text(r, TabNames[i], 26, TextAnchor.MiddleCenter, i == tab ? Color.white : UiKit.Dim);
        }
        UiKit.Text(new Rect(x + TabNames.Length * 205f, 38, 40, 30), "E", 20, TextAnchor.UpperCenter, UiKit.Dim);
        UiKit.Text(new Rect(W - 430, 34, 400, 40), "Gald  " + m.Gald, 30, TextAnchor.UpperRight, UiKit.Gold);
    }

    void DrawParty(PartyModel m)
    {
        UiKit.Panel(new Rect(30, 100, 520, 900), "Groupe");
        for (int i = 0; i < m.Data.members.Count; i++)
        {
            var st = m.Data.members[i];
            var ch = m.Character(st.id);
            var cs = m.Compute(st);
            var card = new Rect(46, 150 + i * 210, 488, 196);
            bool sel = i == member;
            bool target = mode == Mode.PickMember && i == pickCursor;
            UiKit.Fill(card, sel ? new Color(0.3f, 0.5f, 0.9f, 0.3f) : new Color(1f, 1f, 1f, 0.05f));
            if (sel || target) UiKit.Frame(card, target ? UiKit.Gold : UiKit.Accent, 3f);
            UiKit.DrawSprite(new Rect(58, 162 + i * 210, 150, 172), UiKit.LoadPortrait(ch));

            UiKit.Text(new Rect(222, 160 + i * 210, 300, 34), ch != null ? ch.displayName : st.id, 30);
            UiKit.Text(new Rect(222, 196 + i * 210, 300, 28), "Niveau " + st.level, 22, TextAnchor.UpperLeft, UiKit.Dim);

            float cur = cs.maxHp;
            Health h;
            if (healths.TryGetValue(st.id, out h) && h != null) cur = h.Current;
            UiKit.Bar(new Rect(222, 236 + i * 210, 290, 16), cur / cs.maxHp, new Color(0.25f, 0.85f, 0.35f));
            UiKit.Text(new Rect(222, 256 + i * 210, 290, 26), "PV " + cur.ToString("0") + " / " + cs.maxHp.ToString("0"), 18);
            UiKit.Bar(new Rect(222, 292 + i * 210, 290, 8), (float)st.exp / PartyModel.ExpToNext(st.level), new Color(0.85f, 0.8f, 0.3f));
            if (st.skillPoints > 0)
                UiKit.Text(new Rect(222, 304 + i * 210, 290, 26), st.skillPoints + " pt compétence", 18, TextAnchor.UpperLeft, UiKit.Accent);
        }
    }

    void StatRow(float x, float y, string label, float value, float delta, string suffix = "")
    {
        UiKit.Text(new Rect(x, y, 200, 32), label, 24, TextAnchor.UpperLeft, UiKit.Dim);
        UiKit.Text(new Rect(x + 190, y, 140, 32), value.ToString("0") + suffix, 26, TextAnchor.UpperRight);
        string d = UiKit.Delta(delta);
        if (d != "") UiKit.Text(new Rect(x + 340, y, 120, 32), d, 24, TextAnchor.UpperLeft, UiKit.DeltaColor(delta));
    }

    void DrawSheet(PartyModel m, CharacterState s)
    {
        var box = new Rect(570, 100, 660, 900);
        UiKit.Panel(box, "Fiche");
        var ch = m.Character(s.id);
        var cs = m.Compute(s);

        UiKit.DrawSprite(new Rect(590, 150, 220, 250), UiKit.LoadPortrait(ch));
        UiKit.Text(new Rect(830, 150, 380, 50), ch != null ? ch.displayName : s.id, 40);
        UiKit.Text(new Rect(830, 200, 380, 30), ch != null ? ch.title : "", 22, TextAnchor.UpperLeft, UiKit.Dim);
        UiKit.Text(new Rect(830, 240, 380, 36), "Niveau " + s.level, 30, TextAnchor.UpperLeft, UiKit.Gold);
        int need = PartyModel.ExpToNext(s.level);
        UiKit.Bar(new Rect(830, 288, 380, 14), (float)s.exp / need, new Color(0.85f, 0.8f, 0.3f));
        UiKit.Text(new Rect(830, 306, 380, 28), "EXP " + s.exp + " / " + need, 20);
        UiKit.Text(new Rect(830, 340, 380, 28), "Points de compétence : " + s.skillPoints, 22, TextAnchor.UpperLeft, UiKit.Accent);

        // aperçu des différences quand on choisit un équipement
        CharacterStats cmp = cs;
        bool preview = tab == TabEquip && mode == Mode.PickItem && pickList.Count > 0;
        if (preview)
        {
            var it = pickList[Mathf.Clamp(pickCursor, 0, pickList.Count - 1)];
            var slot = SlotOf(cursor);
            string reason;
            if (it == null || m.CanEquip(s, it, out reason)) cmp = m.Preview(s, slot, it != null ? it.id : null);
        }

        float y = 410f, x = 600f;
        UiKit.Text(new Rect(x, y - 4, 400, 28), "Statistiques", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 36f;
        StatRow(x, y, "PV max", cs.maxHp, cmp.maxHp - cs.maxHp); y += 38f;
        StatRow(x, y, "TP max", cs.maxTp, cmp.maxTp - cs.maxTp); y += 38f;
        StatRow(x, y, "Attaque", cs.attack * cs.bonuses.AttackMul, cmp.attack * cmp.bonuses.AttackMul - cs.attack * cs.bonuses.AttackMul, " %"); y += 38f;
        StatRow(x, y, "Défense", cs.defense, cmp.defense - cs.defense); y += 38f;
        StatRow(x, y, "Vitesse", cs.speed * cs.bonuses.SpeedMul, cmp.speed * cmp.bonuses.SpeedMul - cs.speed * cs.bonuses.SpeedMul, " %"); y += 42f;

        var b = cs.bonuses;
        if (Mathf.Abs(b.exp) > 0.001f) { UiKit.Text(new Rect(x, y, 480, 26), "Expérience +" + (b.exp * 100f).ToString("0.#") + " %", 20, TextAnchor.UpperLeft, UiKit.Accent); y += 26f; }
        if (Mathf.Abs(b.overlimit) > 0.001f) { UiKit.Text(new Rect(x, y, 480, 26), "Overlimit +" + (b.overlimit * 100f).ToString("0.#") + " %", 20, TextAnchor.UpperLeft, UiKit.Accent); y += 26f; }
        if (Mathf.Abs(b.tpRegen) > 0.001f) { UiKit.Text(new Rect(x, y, 480, 26), "Régén. TP +" + b.tpRegen.ToString("0.#") + "/s", 20, TextAnchor.UpperLeft, UiKit.Accent); y += 26f; }
        if (Mathf.Abs(b.overlimitDuration) > 0.001f) { UiKit.Text(new Rect(x, y, 480, 26), "Overlimit +" + b.overlimitDuration.ToString("0.#") + " s", 20, TextAnchor.UpperLeft, UiKit.Accent); y += 26f; }

        // artes actuellement débloqués
        y = Mathf.Max(y + 10f, 700f);
        UiKit.Text(new Rect(x, y, 400, 28), "Artes", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 32f;
        DrawArteLines(x, y, ch, s);

        if (ch != null && !string.IsNullOrEmpty(ch.bio))
            UiKit.Text(new Rect(x, 900, 600, 90), ch.bio, 17, TextAnchor.UpperLeft, UiKit.Dim, true);
    }

    void DrawArteLines(float x, float y, CharacterData ch, CharacterState s)
    {
        var adb = ArteDatabase.Instance;
        if (adb == null || ch == null) { UiKit.Text(new Rect(x, y, 600, 26), "(bibliothèque d'artes absente)", 18, TextAnchor.UpperLeft, UiKit.Dim); return; }
        string[] dirs = { "", "→", "↑", "↓" };
        int line = 0;
        for (int t = 0; t < 2; t++)
            for (int d = 0; d < ArteDatabase.SlotCount; d++)
            {
                if (t == 0 && d == 0) continue;                       // standard + neutre = attaque normale
                var a = adb.Best(ch.owner, t == 1, (ArteDir)d, s.level);
                if (a == null) continue;
                string key = (t == 1 ? "K" : "J") + (dirs[d] != "" ? "+" + dirs[d] : "");
                int col = line % 2, row = line / 2;
                UiKit.Text(new Rect(x + col * 300f, y + row * 26f, 300, 26), key + "  " + a.displayName, 18);
                line++;
            }
        if (line == 0) UiKit.Text(new Rect(x, y, 600, 26), "Aucun arte pour l'instant.", 18, TextAnchor.UpperLeft, UiKit.Dim);
    }

    // ----- onglet Statut
    void DrawStatus(PartyModel m, CharacterState s, Rect r)
    {
        UiKit.Panel(r, "Résumé");
        float x = r.x + 20, y = r.y + 56;
        UiKit.Text(new Rect(x, y, r.width - 40, 28), "Équipement", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 34f;
        for (int i = 0; i < 3; i++)
        {
            var it = (m.Items != null && !string.IsNullOrEmpty(s.GetSlot(SlotOf(i)))) ? m.Items.Get(s.GetSlot(SlotOf(i))) : null;
            UiKit.Text(new Rect(x, y, 130, 28), UiKit.SlotName(SlotOf(i)), 20, TextAnchor.UpperLeft, UiKit.Dim);
            UiKit.Text(new Rect(x + 130, y, r.width - 170, 28), it != null ? it.displayName : "(vide)", 20, TextAnchor.UpperLeft, it != null ? Color.white : UiKit.Dim);
            y += 30f;
        }
        y += 18f;
        UiKit.Text(new Rect(x, y, r.width - 40, 28), "Compétences apprises", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 34f;
        if (s.skills.Count == 0) { UiKit.Text(new Rect(x, y, r.width - 40, 28), "Aucune. Onglet Compétences !", 20, TextAnchor.UpperLeft, UiKit.Dim); y += 30f; }
        for (int i = 0; i < s.skills.Count && i < 10; i++)
        {
            var sk = m.Skills != null ? m.Skills.Get(s.skills[i]) : null;
            UiKit.Text(new Rect(x, y, r.width - 40, 28), "✓ " + (sk != null ? sk.displayName : s.skills[i]), 20, TextAnchor.UpperLeft, UiKit.Good);
            y += 28f;
        }
        y = Mathf.Max(y + 18f, r.y + 520f);
        UiKit.Text(new Rect(x, y, r.width - 40, 28), "Prochains artes", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 34f;
        if (upcoming.Count == 0) UiKit.Text(new Rect(x, y, r.width - 40, 28), "Tous les artes sont débloqués.", 20, TextAnchor.UpperLeft, UiKit.Dim);
        for (int i = 0; i < upcoming.Count && i < 5; i++)
        {
            UiKit.Text(new Rect(x, y, r.width - 40, 28), "Niv. " + upcoming[i].unlockLevel + "   " + upcoming[i].displayName, 20);
            y += 28f;
        }
    }

    // ----- onglet Équipement
    void DrawEquip(PartyModel m, CharacterState s, Rect r)
    {
        UiKit.Panel(r, "Équipement");
        float x = r.x + 16, y = r.y + 56;
        for (int i = 0; i < 3; i++)
        {
            var slot = SlotOf(i);
            var row = new Rect(x, y, r.width - 32, 82);
            UiKit.Row(row, mode == Mode.List && cursor == i);
            string id = s.GetSlot(slot);
            var it = (m.Items != null && !string.IsNullOrEmpty(id)) ? m.Items.Get(id) : null;
            UiKit.Text(new Rect(x + 10, y + 6, 160, 28), UiKit.SlotName(slot), 20, TextAnchor.UpperLeft, UiKit.Dim);
            UiKit.Text(new Rect(x + 10, y + 30, r.width - 60, 30), it != null ? it.displayName : "(vide)", 26, TextAnchor.UpperLeft, it != null ? Color.white : UiKit.Dim);
            if (it != null) UiKit.Text(new Rect(x + 10, y + 58, r.width - 60, 24), UiKit.ItemSummary(it), 17, TextAnchor.UpperLeft, UiKit.Accent);
            y += 90f;
        }

        if (mode != Mode.PickItem)
        {
            UiKit.Text(new Rect(x, y + 20, r.width - 32, 60), "Entrée sur un emplacement pour choisir un objet de l'inventaire.", 20, TextAnchor.UpperLeft, UiKit.Dim, true);
            return;
        }

        y += 10f;
        UiKit.Text(new Rect(x, y, r.width - 32, 28), "Choisir : " + UiKit.SlotName(SlotOf(cursor)), 22, TextAnchor.UpperLeft, UiKit.Gold); y += 34f;
        int rows = 9;
        int first = Mathf.Max(0, Mathf.Min(pickCursor - 4, pickList.Count - rows));
        for (int i = first; i < pickList.Count && i < first + rows; i++)
        {
            var it = pickList[i];
            var row = new Rect(x, y, r.width - 32, 52);
            UiKit.Row(row, i == pickCursor);
            if (it == null) UiKit.Text(new Rect(x + 10, y + 12, r.width - 60, 30), "Retirer", 24, TextAnchor.UpperLeft, UiKit.Bad);
            else
            {
                string reason;
                bool ok = m.CanEquip(s, it, out reason);
                UiKit.Text(new Rect(x + 10, y + 2, r.width - 140, 28), it.displayName + "  x" + m.Count(it.id), 22, TextAnchor.UpperLeft, ok ? Color.white : UiKit.Dim);
                UiKit.Text(new Rect(x + 10, y + 28, r.width - 60, 22), ok ? UiKit.ItemSummary(it) : reason, 16, TextAnchor.UpperLeft, ok ? UiKit.Accent : UiKit.Bad);
            }
            y += 56f;
        }
    }

    // ----- onglet Compétences
    void DrawSkills(PartyModel m, CharacterState s, Rect r)
    {
        UiKit.Panel(r, "Compétences   (points : " + s.skillPoints + ")");
        float x = r.x + 16, y = r.y + 56;
        if (skillList.Count == 0) { UiKit.Text(new Rect(x, y, r.width - 32, 30), "Aucune compétence pour ce personnage.", 22, TextAnchor.UpperLeft, UiKit.Dim); return; }

        int cur = Mathf.Clamp(cursor, 0, skillList.Count - 1);
        int rows = 11;
        int first = Mathf.Max(0, Mathf.Min(cur - 5, skillList.Count - rows));
        for (int i = first; i < skillList.Count && i < first + rows; i++)
        {
            var sk = skillList[i];
            bool learned = s.skills.Contains(sk.id);
            string reason;
            bool can = m.CanLearn(s, sk, out reason);
            var row = new Rect(x, y, r.width - 32, 52);
            UiKit.Row(row, i == cur);
            string icon = learned ? "✓" : (can ? "●" : "○");
            Color col = learned ? UiKit.Good : (can ? Color.white : UiKit.Dim);
            UiKit.Text(new Rect(x + 8, y + 10, 34, 32), icon, 26, TextAnchor.UpperLeft, col);
            UiKit.Text(new Rect(x + 46, y + 10, r.width - 250, 32), sk.displayName, 24, TextAnchor.UpperLeft, col);
            UiKit.Text(new Rect(r.xMax - 190, y + 12, 170, 30), "Niv." + sk.unlockLevel + "   " + sk.EffectiveCost + " pt", 20, TextAnchor.UpperRight, learned ? UiKit.Good : UiKit.Dim);
            y += 56f;
        }

        var d = skillList[cur];
        var box = new Rect(x, r.yMax - 190, r.width - 32, 175);
        UiKit.Fill(box, new Color(1f, 1f, 1f, 0.06f));
        UiKit.Text(new Rect(box.x + 10, box.y + 6, box.width - 20, 30), d.displayName, 24, TextAnchor.UpperLeft, UiKit.Gold);
        UiKit.Text(new Rect(box.x + 10, box.y + 38, box.width - 20, 50), d.description, 19, TextAnchor.UpperLeft, Color.white, true);
        string status;
        Color sc;
        string rs;
        if (s.skills.Contains(d.id)) { status = "Apprise."; sc = UiKit.Good; }
        else if (m.CanLearn(s, d, out rs)) { status = "Entrée : apprendre (" + d.EffectiveCost + " pt)"; sc = UiKit.Accent; }
        else { status = rs; sc = UiKit.Bad; }
        UiKit.Text(new Rect(box.x + 10, box.yMax - 40, box.width - 20, 30), status, 20, TextAnchor.UpperLeft, sc);
    }

    // ----- onglet Objets
    void DrawItems(PartyModel m, Rect r)
    {
        UiKit.Panel(r, "Objets");
        float x = r.x + 16, y = r.y + 56;
        if (consumables.Count == 0) { UiKit.Text(new Rect(x, y, r.width - 32, 30), "Aucun objet utilisable.", 22, TextAnchor.UpperLeft, UiKit.Dim); y += 40f; }
        for (int i = 0; i < consumables.Count; i++)
        {
            var it = consumables[i];
            var row = new Rect(x, y, r.width - 32, 66);
            UiKit.Row(row, mode == Mode.List && i == cursor);
            UiKit.Text(new Rect(x + 10, y + 4, r.width - 120, 30), it.displayName, 24);
            UiKit.Text(new Rect(r.xMax - 130, y + 4, 100, 30), "x" + m.Count(it.id), 24, TextAnchor.UpperRight);
            UiKit.Text(new Rect(x + 10, y + 36, r.width - 60, 26), UiKit.ItemSummary(it), 17, TextAnchor.UpperLeft, UiKit.Accent);
            y += 72f;
        }
        if (mode == Mode.PickMember) UiKit.Text(new Rect(x, y + 4, r.width - 32, 30), "Qui soigner ?  (↑↓ puis Entrée)", 22, TextAnchor.UpperLeft, UiKit.Gold);

        y = Mathf.Max(y + 50f, r.y + 330f);
        UiKit.Text(new Rect(x, y, r.width - 32, 28), "Équipement possédé", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 34f;
        if (ownedGear.Count == 0) UiKit.Text(new Rect(x, y, r.width - 32, 26), "Rien dans l'inventaire (voir la boutique du Hub).", 19, TextAnchor.UpperLeft, UiKit.Dim);
        for (int i = 0; i < ownedGear.Count && i < 14; i++)
        {
            var it = ownedGear[i];
            UiKit.Text(new Rect(x, y, r.width - 100, 28), UiKit.SlotName(it.type) + " : " + it.displayName, 19);
            UiKit.Text(new Rect(r.xMax - 110, y, 90, 28), "x" + m.Count(it.id), 19, TextAnchor.UpperRight, UiKit.Dim);
            y += 28f;
        }
    }

    // ----- onglet Système
    void DrawSystem(Rect r)
    {
        UiKit.Panel(r, "Système");
        float x = r.x + 16, y = r.y + 56;
        if (mode == Mode.ConfirmNewGame)
        {
            UiKit.Text(new Rect(x, y, r.width - 32, 120), "Effacer la sauvegarde et recommencer une nouvelle partie ?\nEntrée pour confirmer, Échap pour annuler.", 24, TextAnchor.UpperLeft, UiKit.Bad, true);
            return;
        }
        for (int i = 0; i < sysIds.Count; i++)
        {
            string label;
            switch (sysIds[i])
            {
                case "save": label = "Sauvegarder la partie"; break;
                case "hub": label = "Retourner au Hub"; break;
                case "new": label = "Nouvelle partie"; break;
                default: label = "Fermer le menu"; break;
            }
            var row = new Rect(x, y, r.width - 32, 56);
            UiKit.Row(row, i == cursor);
            UiKit.Text(new Rect(x + 12, y + 12, r.width - 60, 32), label, 26);
            y += 62f;
        }
        UiKit.Text(new Rect(x, y + 20, r.width - 32, 60), PartyManager.HasSave ? "Une sauvegarde existe sur ce PC." : "Aucune sauvegarde pour l'instant.", 19, TextAnchor.UpperLeft, UiKit.Dim, true);
    }

    void DrawFooter(float W)
    {
        if (message != null && Time.unscaledTime < messageUntil)
            UiKit.Text(new Rect(0, 1004, W, 34), message, 26, TextAnchor.UpperCenter, messageGood ? UiKit.Good : UiKit.Bad);
        string help = tab <= TabSkills
            ? "←→ personnage    Q / E onglet    ↑↓ choisir    Entrée valider    Échap retour"
            : "Q / E onglet    ↑↓ choisir    Entrée valider    Échap retour";
        UiKit.Text(new Rect(0, 1040, W, 30), help, 20, TextAnchor.UpperCenter, UiKit.Dim);
    }
}
