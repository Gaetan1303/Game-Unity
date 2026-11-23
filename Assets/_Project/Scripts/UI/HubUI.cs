using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fenêtres du Hub : boutique (acheter / vendre, comparaison avec l'équipement porté) et auberge (repos, sauvegarde, réinitialisation
/// des compétences). Ouvertes par HubController ; le temps du jeu est arrêté pendant qu'elles sont ouvertes.
/// </summary>
public class HubUI : MonoBehaviour
{
    public static HubUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    public const int RestCost = 25;

    enum Kind { None, Shop, Inn }
    Kind kind;

    int shopTab, cursor, member, innCursor;
    string message; float messageUntil; bool messageGood;
    bool confirmRespec;
    int openedFrame = -1;     // on ignore les touches de l'image d'ouverture (Entrée qui a ouvert ne doit pas aussi valider)

    readonly List<ItemData> stock = new List<ItemData>();
    readonly List<ItemData> buyList = new List<ItemData>();
    readonly List<ItemData> sellList = new List<ItemData>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; IsOpen = false; }

    PartyModel Model { get { var pm = PartyManager.Instance; return pm != null ? pm.Model : null; } }

    void Awake() { Instance = this; }

    // ------------------------------------------------------------------ ouverture

    public void OpenShop() { Begin(Kind.Shop); }
    public void OpenInn() { Begin(Kind.Inn); }

    void Begin(Kind k)
    {
        if (PartyManager.Instance == null || IsOpen || GameMenu.IsOpen) return;
        kind = k; IsOpen = true; openedFrame = Time.frameCount;
        shopTab = 0; cursor = 0; member = 0; innCursor = 0; message = null; confirmRespec = false;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
        RebuildShop();
    }

    void Close()
    {
        IsOpen = false; kind = Kind.None; UiKit.LastCloseFrame = Time.frameCount;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    void Say(string msg, bool good) { message = msg; messageGood = good; messageUntil = Time.unscaledTime + 4f; }

    CharacterState Current(PartyModel m)
    {
        var list = m.Data.members;
        if (list.Count == 0) return null;
        member = Mathf.Clamp(member, 0, list.Count - 1);
        return list[member];
    }

    static int Wrap(int v, int dir, int n) { return n <= 0 ? 0 : (v + dir + n) % n; }

    /// <summary>Listes de la boutique : à l'achat, uniquement ce que le personnage choisi peut utiliser ; à la vente, tout l'inventaire.</summary>
    void RebuildShop()
    {
        var m = Model;
        if (m == null) return;
        var s = Current(m);
        buyList.Clear(); sellList.Clear();
        if (m.Items != null)
        {
            m.Items.ShopStock(stock);
            var owner = s != null ? m.OwnerOf(s) : ArteOwner.Any;
            foreach (var it in stock) if (!it.IsEquipment || it.CanBeUsedBy(owner)) buyList.Add(it);
            foreach (var e in m.Data.inventory)
            {
                var it = m.Items.Get(e.id);
                if (it != null && it.SellPrice > 0) sellList.Add(it);
            }
        }
        var cur = shopTab == 0 ? buyList : sellList;
        cursor = Mathf.Clamp(cursor, 0, Mathf.Max(0, cur.Count - 1));
    }

    // ------------------------------------------------------------------ entrées

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;
        var m = Model;
        if (m == null) { Close(); return; }

        if (GameInput.MenuBackPressed())
        {
            if (confirmRespec) confirmRespec = false; else Close();
            return;
        }
        if (kind == Kind.Shop) UpdateShop(m);
        else if (kind == Kind.Inn) UpdateInn(m);
    }

    void UpdateShop(PartyModel m)
    {
        if (GameInput.MenuTabNext() || GameInput.MenuTabPrev()) { shopTab = 1 - shopTab; cursor = 0; message = null; RebuildShop(); return; }
        if (shopTab == 0 && (GameInput.MenuRight() || GameInput.MenuLeft()))
        {
            member = Wrap(member, GameInput.MenuRight() ? 1 : -1, m.Data.members.Count);
            cursor = 0; RebuildShop();
            return;
        }

        var list = shopTab == 0 ? buyList : sellList;
        if (list.Count == 0) return;
        cursor = Mathf.Clamp(cursor, 0, list.Count - 1);
        if (GameInput.MenuUp()) cursor = Wrap(cursor, -1, list.Count);
        if (GameInput.MenuDown()) cursor = Wrap(cursor, 1, list.Count);
        if (!GameInput.ConfirmPressed()) return;

        var it = list[cursor];
        if (shopTab == 0)
        {
            if (m.Spend(it.price)) { m.Add(it.id); Say("Acheté : " + it.displayName, true); }
            else Say("Pas assez de gald.", false);
        }
        else
        {
            if (m.Remove(it.id)) { m.Earn(it.SellPrice); Say("Vendu : " + it.displayName + " (+" + it.SellPrice + ")", true); }
        }
        RebuildShop();
    }

    void UpdateInn(PartyModel m)
    {
        const int Entries = 4;
        if (GameInput.MenuUp()) { innCursor = Wrap(innCursor, -1, Entries); confirmRespec = false; }
        if (GameInput.MenuDown()) { innCursor = Wrap(innCursor, 1, Entries); confirmRespec = false; }
        if (GameInput.MenuRight()) { member = Wrap(member, 1, m.Data.members.Count); confirmRespec = false; }
        if (GameInput.MenuLeft()) { member = Wrap(member, -1, m.Data.members.Count); confirmRespec = false; }
        if (!GameInput.ConfirmPressed()) return;

        var s = Current(m);
        switch (innCursor)
        {
            case 0:     // se reposer
                if (!m.Spend(RestCost)) { Say("Pas assez de gald (" + RestCost + " requis).", false); break; }
                PartyManager.Instance.HealAll();
                Say("Le groupe est en pleine forme.", true);
                break;
            case 1:     // sauvegarder
                string err;
                if (PartyManager.Instance.Save(out err)) Say("Partie sauvegardée.", true);
                else Say("Échec de la sauvegarde : " + err, false);
                break;
            case 2:     // réinitialiser les compétences du personnage choisi
                if (s == null || s.skills.Count == 0) { Say("Aucune compétence à réinitialiser.", false); break; }
                int cost = m.RespecCost(s);
                if (!confirmRespec) { confirmRespec = true; Say("Entrée à nouveau pour confirmer (" + cost + " gald).", true); break; }
                confirmRespec = false;
                if (!m.Spend(cost)) { Say("Pas assez de gald (" + cost + " requis).", false); break; }
                Say(m.RefundSkills(s) + " point(s) de compétence rendus.", true);
                break;
            default:
                Close();
                break;
        }
    }

    // ------------------------------------------------------------------ dessin

    void OnGUI()
    {
        if (!IsOpen || Event.current.type != EventType.Repaint) return;
        var m = Model;
        if (m == null) return;
        GUI.depth = -100;
        float W = UiKit.Begin();
        UiKit.Fill(new Rect(0, 0, W, UiKit.H), new Color(0f, 0f, 0f, 0.8f));
        if (kind == Kind.Shop) DrawShop(m, W);
        else if (kind == Kind.Inn) DrawInn(m, W);
        if (message != null && Time.unscaledTime < messageUntil)
            UiKit.Text(new Rect(0, 1004, W, 34), message, 26, TextAnchor.UpperCenter, messageGood ? UiKit.Good : UiKit.Bad);
        UiKit.End();
    }

    void DrawShop(PartyModel m, float W)
    {
        var s = Current(m);
        var ch = s != null ? m.Character(s.id) : null;
        var list = shopTab == 0 ? buyList : sellList;

        UiKit.Text(new Rect(60, 30, 600, 50), "Boutique", 42, TextAnchor.UpperLeft, UiKit.Gold);
        UiKit.Text(new Rect(W - 460, 36, 400, 40), "Gald  " + m.Gald, 32, TextAnchor.UpperRight, UiKit.Gold);
        for (int i = 0; i < 2; i++)
        {
            var r = new Rect(360 + i * 210, 34, 200, 46);
            UiKit.Fill(r, i == shopTab ? new Color(0.3f, 0.5f, 0.9f, 0.55f) : new Color(1f, 1f, 1f, 0.08f));
            if (i == shopTab) UiKit.Frame(r, UiKit.Accent);
            UiKit.Text(r, i == 0 ? "Acheter" : "Vendre", 26, TextAnchor.MiddleCenter, i == shopTab ? Color.white : UiKit.Dim);
        }

        var left = new Rect(50, 100, 800, 880);
        UiKit.Panel(left, shopTab == 0 ? "À vendre  -  pour : " + (ch != null ? ch.displayName : "?") + (s != null ? "  (Niv. " + s.level + ")" : "") : "Votre inventaire");
        float y = left.y + 56;
        if (list.Count == 0) UiKit.Text(new Rect(left.x + 20, y, 700, 30), shopTab == 0 ? "Rien à vendre pour ce personnage." : "Rien à vendre.", 22, TextAnchor.UpperLeft, UiKit.Dim);
        int rows = 14;
        int cur = Mathf.Clamp(cursor, 0, Mathf.Max(0, list.Count - 1));
        int first = Mathf.Max(0, Mathf.Min(cur - 6, list.Count - rows));
        for (int i = first; i < list.Count && i < first + rows; i++)
        {
            var it = list[i];
            var row = new Rect(left.x + 12, y, left.width - 24, 54);
            UiKit.Row(row, i == cur);
            bool tooLow = shopTab == 0 && s != null && it.IsEquipment && s.level < it.requiredLevel;
            int price = shopTab == 0 ? it.price : it.SellPrice;
            bool afford = shopTab == 1 || m.Gald >= price;
            UiKit.Text(new Rect(row.x + 10, y + 2, 520, 28), it.displayName + (shopTab == 1 ? "  x" + m.Count(it.id) : ""), 24, TextAnchor.UpperLeft, tooLow ? UiKit.Dim : Color.white);
            UiKit.Text(new Rect(row.x + 10, y + 28, 640, 24), tooLow ? "Niveau " + it.requiredLevel + " requis" : UiKit.ItemSummary(it), 16, TextAnchor.UpperLeft, tooLow ? UiKit.Bad : UiKit.Accent);
            UiKit.Text(new Rect(row.xMax - 170, y + 10, 150, 32), price + " g", 26, TextAnchor.UpperRight, afford ? UiKit.Gold : UiKit.Bad);
            y += 58f;
        }

        var right = new Rect(870, 100, W - 920, 880);
        UiKit.Panel(right, "Détails");
        if (list.Count > 0) DrawItemDetails(m, s, ch, list[cur], right);

        string help = shopTab == 0
            ? "←→ personnage    Q / E acheter-vendre    ↑↓ choisir    Entrée acheter    Échap quitter"
            : "Q / E acheter-vendre    ↑↓ choisir    Entrée vendre    Échap quitter";
        UiKit.Text(new Rect(0, 1040, W, 30), help, 20, TextAnchor.UpperCenter, UiKit.Dim);
    }

    void DrawItemDetails(PartyModel m, CharacterState s, CharacterData ch, ItemData it, Rect r)
    {
        float x = r.x + 20, y = r.y + 56;
        UiKit.Text(new Rect(x, y, r.width - 40, 40), it.displayName, 32); y += 46f;
        UiKit.Text(new Rect(x, y, r.width - 40, 28), it.IsEquipment ? UiKit.SlotName(it.type) : "Consommable", 20, TextAnchor.UpperLeft, UiKit.Dim); y += 34f;
        UiKit.Text(new Rect(x, y, r.width - 40, 90), it.description, 20, TextAnchor.UpperLeft, Color.white, true); y += 100f;
        UiKit.Text(new Rect(x, y, r.width - 40, 28), UiKit.ItemSummary(it), 20, TextAnchor.UpperLeft, UiKit.Accent); y += 40f;
        UiKit.Text(new Rect(x, y, r.width - 40, 28), "En stock : " + m.Count(it.id), 20, TextAnchor.UpperLeft, UiKit.Dim); y += 40f;

        if (it.IsEquipment && s != null)
        {
            UiKit.Text(new Rect(x, y, r.width - 40, 28), "Si " + (ch != null ? ch.displayName : "ce personnage") + " l'équipe :", 22, TextAnchor.UpperLeft, UiKit.Gold); y += 36f;
            string reason;
            if (!m.CanEquip(s, it, out reason)) { UiKit.Text(new Rect(x, y, r.width - 40, 28), reason, 20, TextAnchor.UpperLeft, UiKit.Bad); return; }
            var cur = m.Compute(s);
            var pv = m.Preview(s, it.type, it.id);
            DeltaRow(x, ref y, "PV max", pv.maxHp - cur.maxHp);
            DeltaRow(x, ref y, "TP max", pv.maxTp - cur.maxTp);
            DeltaRow(x, ref y, "Attaque", pv.attack * pv.bonuses.AttackMul - cur.attack * cur.bonuses.AttackMul);
            DeltaRow(x, ref y, "Défense", pv.defense - cur.defense);
            DeltaRow(x, ref y, "Vitesse", pv.speed * pv.bonuses.SpeedMul - cur.speed * cur.bonuses.SpeedMul);
        }
    }

    static void DeltaRow(float x, ref float y, string label, float delta)
    {
        UiKit.Text(new Rect(x, y, 200, 30), label, 22, TextAnchor.UpperLeft, UiKit.Dim);
        string d = UiKit.Delta(delta);
        UiKit.Text(new Rect(x + 210, y, 160, 30), d == "" ? "=" : d, 24, TextAnchor.UpperLeft, d == "" ? UiKit.Dim : UiKit.DeltaColor(delta));
        y += 32f;
    }

    void DrawInn(PartyModel m, float W)
    {
        var box = new Rect(W * 0.5f - 420f, 200, 840, 640);
        UiKit.Panel(box, "Auberge");
        UiKit.Text(new Rect(box.xMax - 300, box.y + 8, 280, 34), "Gald  " + m.Gald, 26, TextAnchor.UpperRight, UiKit.Gold);

        var s = Current(m);
        var ch = s != null ? m.Character(s.id) : null;
        float x = box.x + 20, y = box.y + 70;
        string[] labels =
        {
            "Se reposer  (" + RestCost + " gald)  -  soigne tout le groupe",
            "Sauvegarder la partie",
            "Réinitialiser les compétences de " + (ch != null ? ch.displayName : "?") + (s != null ? "  (" + m.RespecCost(s) + " gald)" : ""),
            "Quitter"
        };
        for (int i = 0; i < labels.Length; i++)
        {
            var row = new Rect(x, y, box.width - 40, 64);
            UiKit.Row(row, i == innCursor);
            UiKit.Text(new Rect(x + 14, y + 16, box.width - 80, 34), labels[i], 24, TextAnchor.UpperLeft, i == 2 && confirmRespec ? UiKit.Bad : Color.white);
            y += 74f;
        }
        UiKit.Text(new Rect(x, y + 10, box.width - 40, 60), s != null ? "Personnage choisi : " + (ch != null ? ch.displayName : s.id) + "   -   " + s.skills.Count + " compétence(s), " + s.skillPoints + " point(s) disponible(s)   (←→ pour changer)" : "", 20, TextAnchor.UpperLeft, UiKit.Dim, true);
        UiKit.Text(new Rect(0, 1040, W, 30), "↑↓ choisir    ←→ personnage    Entrée valider    Échap quitter", 20, TextAnchor.UpperCenter, UiKit.Dim);
    }
}
