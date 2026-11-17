using System;
using System.Collections.Generic;

/// <summary>
/// Données d'animation chargées depuis Resources/Animations/*.json (modifiables sans toucher au code).
/// Toutes les valeurs absentes du JSON valent 0 : t=0 -> 0.1 s, sx/sy=0 -> 1, blend=0 -> 0.6.
/// </summary>
[Serializable]
public class AnimFrame
{
    public string s;      // nom du sprite ("" = garde le précédent, "$self" = le sprite de l'acteur)
    public float t;       // durée (secondes)
    public float x, y;    // décalage en unités monde ; x est relatif à la direction regardée (+ = vers l'avant)
    public float rot;     // degrés, + = penché vers l'avant
    public float sx, sy;  // échelle
    public float blend;   // part de la durée utilisée pour glisser depuis la pose précédente (0..1)
    public bool snap;     // vrai = pas de transition (coupure franche)
    public string tint;   // "#RRGGBB" (multiplie la couleur du sprite)
    public string ev;     // évènement déclenché à l'entrée dans ce frame (hit, release, step, land, slash...)

    [NonSerialized] bool tintReady;
    [NonSerialized] float tintR, tintG, tintB;

    /// <summary>Teinte multiplicative du frame. Le texte "#RRGGBB" n'est analysé qu'UNE fois (avant : à chaque image, avec allocations).</summary>
    public void GetTint(out float r, out float g, out float b)
    {
        if (!tintReady) { ParseTint(tint, out tintR, out tintG, out tintB); tintReady = true; }
        r = tintR; g = tintG; b = tintB;
    }

    static void ParseTint(string hex, out float r, out float g, out float b)
    {
        r = g = b = 1f;
        if (string.IsNullOrEmpty(hex) || hex.Length < 7 || hex[0] != '#') return;
        int ri, gi, bi;
        if (!TryHex(hex, 1, out ri) || !TryHex(hex, 3, out gi) || !TryHex(hex, 5, out bi)) return;   // invalide : pas de teinte
        r = ri / 255f; g = gi / 255f; b = bi / 255f;
    }

    static bool TryHex(string s, int start, out int value)
    {
        value = 0;
        for (int i = start; i < start + 2; i++)
        {
            int c = s[i], d;
            if (c >= '0' && c <= '9') d = c - '0';
            else if (c >= 'a' && c <= 'f') d = c - 'a' + 10;
            else if (c >= 'A' && c <= 'F') d = c - 'A' + 10;
            else return false;
            value = value * 16 + d;
        }
        return true;
    }
}

[Serializable]
public class AnimClip
{
    public string name;
    public bool loop;
    public AnimFrame[] frames;

    [NonSerialized] float[] starts;
    [NonSerialized] float length;

    public static float Dur(AnimFrame f) { return f.t > 0f ? f.t : 0.1f; }

    void Build()
    {
        if (starts != null) return;
        starts = new float[frames.Length];
        float acc = 0f;
        for (int i = 0; i < frames.Length; i++) { starts[i] = acc; acc += Dur(frames[i]); }
        length = acc;
    }

    public float Length { get { Build(); return length; } }
    public float Start(int i) { Build(); return starts[i]; }

    /// <summary>Instant (en secondes de clip) où le premier frame portant cet évènement commence, ou -1.</summary>
    public float TimeOf(string ev)
    {
        Build();
        for (int i = 0; i < frames.Length; i++) if (frames[i].ev == ev) return starts[i];
        return -1f;
    }
}

[Serializable]
public class AnimSet
{
    public string actor;
    public string folder;       // sous-dossier de Resources/Sprites contenant les images
    public bool facesRight;     // l'art d'origine regarde vers la droite ?
    public AnimClip[] clips;

    [NonSerialized] Dictionary<string, AnimClip> map;

    public AnimClip Get(string name)
    {
        if (clips == null) return null;
        if (map == null)
        {
            map = new Dictionary<string, AnimClip>();
            foreach (var c in clips) if (c != null && c.frames != null && c.frames.Length > 0) map[c.name] = c;
        }
        AnimClip r;
        return map.TryGetValue(name, out r) ? r : null;
    }
}
