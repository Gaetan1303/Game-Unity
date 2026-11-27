using UnityEngine;

/// <summary>Interface du donjon : mini-carte des salles découvertes, message, clé du boss, fondu entre les salles.</summary>
public class DungeonHud : MonoBehaviour
{
    const float Cell = 30f, Gap = 12f;

    void OnGUI()
    {
        var d = DungeonController.Instance;
        if (d == null || d.Layout == null || d.Current == null || Event.current.type != EventType.Repaint) return;
        GUI.depth = -50;
        float W = UiKit.Begin();

        DrawMinimap(d, W);

        if (Time.unscaledTime < d.MessageUntil && !string.IsNullOrEmpty(d.Message))
            UiKit.Text(new Rect(0, 830, W, 40), d.Message, 30, TextAnchor.UpperCenter, UiKit.Gold);

        if (d.FadeAlpha > 0.001f) UiKit.Fill(new Rect(0, 0, W, UiKit.H), new Color(0f, 0f, 0f, d.FadeAlpha));
        UiKit.End();
    }

    static bool Known(DungeonLayout layout, RoomNode n)
    {
        if (n.visited) return true;
        for (int dir = 0; dir < 4; dir++)
        {
            var nb = layout.Neighbor(n, dir);
            if (nb != null && nb.visited) return true;
        }
        return false;
    }

    static Color TypeColor(RoomNode n)
    {
        switch (n.type)
        {
            case RoomType.Boss: return new Color(1f, 0.35f, 0.3f);
            case RoomType.Treasure: return new Color(1f, 0.85f, 0.3f);
            case RoomType.Rest: return new Color(0.4f, 0.85f, 1f);
            case RoomType.Start: return new Color(0.6f, 1f, 0.7f);
            default: return new Color(0.7f, 0.75f, 0.9f);
        }
    }

    static string TypeLetter(RoomNode n)
    {
        switch (n.type)
        {
            case RoomType.Boss: return "B";
            case RoomType.Treasure: return "$";
            case RoomType.Rest: return "+";
            case RoomType.Start: return "E";
            default: return n.cleared ? "" : "!";
        }
    }

    void DrawMinimap(DungeonController d, float W)
    {
        var layout = d.Layout;
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var r in layout.rooms)
        {
            if (!Known(layout, r)) continue;
            minX = Mathf.Min(minX, r.gx); maxX = Mathf.Max(maxX, r.gx);
            minY = Mathf.Min(minY, r.gy); maxY = Mathf.Max(maxY, r.gy);
        }
        if (minX > maxX) return;

        float step = Cell + Gap;
        float width = (maxX - minX + 1) * step - Gap, height = (maxY - minY + 1) * step - Gap;
        float ox = W - 40f - width, oy = 380f;
        UiKit.Fill(new Rect(ox - 14, oy - 40, width + 28, height + 56), new Color(0f, 0f, 0f, 0.55f));
        UiKit.Text(new Rect(ox - 8, oy - 36, width + 16, 24), d.Config != null ? d.Config.displayName : "Donjon", 18, TextAnchor.UpperLeft, UiKit.Dim);

        foreach (var r in layout.rooms)
        {
            if (!Known(layout, r)) continue;
            float x = ox + (r.gx - minX) * step;
            float y = oy + (maxY - r.gy) * step;

            // liaisons (Nord et Est seulement : chaque porte n'est dessinée qu'une fois)
            for (int dir = 0; dir < 2; dir++)
            {
                var nb = layout.Neighbor(r, dir);
                if (nb == null || !Known(layout, nb)) continue;
                Color lc = r.needsKey[dir] ? new Color(0.8f, 0.4f, 1f) : new Color(1f, 1f, 1f, 0.5f);
                if (dir == 0) UiKit.Fill(new Rect(x + Cell * 0.5f - 2f, y - Gap, 4f, Gap), lc);
                else UiKit.Fill(new Rect(x + Cell, y + Cell * 0.5f - 2f, Gap, 4f), lc);
            }

            var rect = new Rect(x, y, Cell, Cell);
            bool here = r == d.Current;
            UiKit.Fill(rect, r.visited ? new Color(TypeColor(r).r * 0.55f, TypeColor(r).g * 0.55f, TypeColor(r).b * 0.55f, 0.95f) : new Color(0.25f, 0.25f, 0.3f, 0.9f));
            if (here) UiKit.Frame(rect, Color.white, 3f);
            else if (r.visited) UiKit.Frame(rect, TypeColor(r), 2f);
            UiKit.Text(rect, r.visited ? TypeLetter(r) : "?", 20, TextAnchor.MiddleCenter, r.visited ? Color.white : UiKit.Dim);
        }

        if (d.HasBossKey) UiKit.Text(new Rect(ox - 8, oy + height + 6, width + 16, 26), "Clé du gardien", 18, TextAnchor.UpperLeft, new Color(0.85f, 0.5f, 1f));
    }
}
