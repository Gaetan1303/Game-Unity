using UnityEngine;

/// <summary>
/// Petits outils de dessin OnGUI partagés par le menu, la boutique et l'auberge (résolution virtuelle 1080p, comme le HUD).
/// À n'appeler que depuis OnGUI. Toute la lecture des touches se fait dans Update, jamais ici.
/// </summary>
public static class UiKit
{
    public const float H = 1080f;

    public static readonly Color PanelColor = new Color(0.05f, 0.05f, 0.1f, 0.94f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
    public static readonly Color Dim = new Color(1f, 1f, 1f, 0.45f);
    public static readonly Color Good = new Color(0.5f, 1f, 0.55f);
    public static readonly Color Bad = new Color(1f, 0.45f, 0.4f);
    public static readonly Color Accent = new Color(0.55f, 0.78f, 1f);

    static GUIStyle style;

    /// <summary>Image où un menu s'est fermé : les contrôles du jeu restent verrouillés jusqu'à la fin de cette image,
    /// pour que la touche qui ferme (Entrée, Échap...) ne déclenche pas aussi une action du jeu (ordre des Update non garanti).</summary>
    public static int LastCloseFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { LastCloseFrame = -1; style = null; }

    /// <summary>Active la résolution virtuelle ; retourne la largeur virtuelle de l'écran (la hauteur est H).</summary>
    public static float Begin()
    {
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        float s = Screen.height / H;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        return Screen.width / s;
    }

    public static void End()
    {
        GUI.matrix = Matrix4x4.identity;
        GUI.color = Color.white;
    }

    public static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public static void Frame(Rect r, Color c, float t = 2f)
    {
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    public static void Panel(Rect r, string title = null)
    {
        Fill(r, PanelColor);
        Frame(r, new Color(1f, 1f, 1f, 0.18f));
        if (title != null) Text(new Rect(r.x + 16, r.y + 8, r.width - 32, 34), title, 24, TextAnchor.UpperLeft, Gold);
    }

    public static void Bar(Rect r, float k, Color c)
    {
        Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0f, 0f, 0f, 0.75f));
        Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(k), r.height), c);
    }

    /// <summary>Ligne de liste : fond surligné si sélectionnée.</summary>
    public static void Row(Rect r, bool selected)
    {
        if (selected)
        {
            Fill(r, new Color(0.3f, 0.5f, 0.9f, 0.35f));
            Frame(r, new Color(0.55f, 0.78f, 1f, 0.9f), 2f);
        }
    }

    public static void Text(Rect r, string s, int size = 22, TextAnchor a = TextAnchor.UpperLeft, Color? col = null, bool wrap = false)
    {
        style.fontSize = size; style.alignment = a; style.wordWrap = wrap;
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, style);
        style.normal.textColor = col ?? Color.white;
        GUI.Label(r, s, style);
    }

    /// <summary>Dessine un sprite dans 'r' en gardant ses proportions (pixel art : pas de lissage).</summary>
    public static void DrawSprite(Rect r, Sprite sp)
    {
        if (sp == null || sp.texture == null) return;
        var tex = sp.texture;
        var tr = sp.textureRect;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        float aspect = tr.width / Mathf.Max(1f, tr.height);
        var fit = r;
        if (r.width / r.height > aspect) { fit.width = r.height * aspect; fit.x = r.x + (r.width - fit.width) * 0.5f; }
        else { fit.height = r.width / aspect; fit.y = r.y + (r.height - fit.height) * 0.5f; }
        GUI.DrawTextureWithTexCoords(fit, tex, uv);
    }

    /// <summary>Position écran (en pixels virtuels) d'un point du monde ; false s'il est derrière la caméra.</summary>
    public static bool WorldToGui(Vector3 world, out Vector2 p)
    {
        p = Vector2.zero;
        var cam = PixelView.Cam;
        if (cam == null) return false;
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0f) return false;
        float s = Screen.height / H;
        p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        return true;
    }

    public static Sprite LoadPortrait(CharacterData c)
    {
        if (c == null || string.IsNullOrEmpty(c.portrait)) return null;
        return Resources.Load<Sprite>("Sprites/" + c.portrait);
    }

    /// <summary>Texte de différence coloré : "+12" vert, "-3" rouge, "" si nul.</summary>
    public static string Delta(float d)
    {
        if (Mathf.Abs(d) < 0.05f) return "";
        return (d > 0 ? "+" : "") + d.ToString("0.#");
    }

    public static Color DeltaColor(float d) { return d > 0.05f ? Good : (d < -0.05f ? Bad : Dim); }

    // ------------------------------------------------------------------ textes de statistiques (menus et boutique)

    /// <summary>Texte d'un bonus : "Dégâts +8 %", "PV max +30"...</summary>
    public static string ModText(SkillModifier m)
    {
        string v = m.value.ToString("0.#");
        string pct = (m.value * 100f).ToString("0.#");
        switch (m.stat)
        {
            case SkillStat.AttackPower: return "Dégâts +" + pct + " %";
            case SkillStat.MoveSpeed: return "Vitesse +" + pct + " %";
            case SkillStat.MaxHp: return "PV max +" + v;
            case SkillStat.MaxTp: return "TP max +" + v;
            case SkillStat.TpRegen: return "Régén. TP +" + v + "/s";
            case SkillStat.ExpGain: return "Expérience +" + pct + " %";
            case SkillStat.OverlimitGain: return "Overlimit +" + pct + " %";
            case SkillStat.OverlimitDuration: return "Overlimit +" + v + " s";
            case SkillStat.Defense: return "DEF +" + v;
            default: return "";
        }
    }

    static void AddPart(System.Text.StringBuilder sb, string label, float v)
    {
        if (Mathf.Abs(v) < 0.01f) return;
        if (sb.Length > 0) sb.Append("   ");
        sb.Append(label).Append(v > 0 ? " +" : " ").Append(v.ToString("0.#"));
    }

    /// <summary>Résumé d'un équipement : "ATK +12   DEF +4   Expérience +10 %".</summary>
    public static string ItemSummary(ItemData it)
    {
        if (it == null) return "";
        var sb = new System.Text.StringBuilder();
        AddPart(sb, "PV", it.stats.hp); AddPart(sb, "TP", it.stats.tp); AddPart(sb, "ATK", it.stats.atk);
        AddPart(sb, "DEF", it.stats.def); AddPart(sb, "VIT", it.stats.spd);
        if (it.bonuses != null)
            foreach (var m in it.bonuses) { if (sb.Length > 0) sb.Append("   "); sb.Append(ModText(m)); }
        if (it.type == ItemType.Consumable && it.healPercent > 0f)
            sb.Append("Rend ").Append((it.healPercent * 100f).ToString("0")).Append(" % des PV");
        return sb.ToString();
    }

    public static string SlotName(ItemType t)
    {
        switch (t)
        {
            case ItemType.Weapon: return "Arme";
            case ItemType.Armor: return "Armure";
            case ItemType.Accessory: return "Accessoire";
            default: return "Objet";
        }
    }
}
