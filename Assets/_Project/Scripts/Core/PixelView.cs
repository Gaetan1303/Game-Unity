using UnityEngine;

/// <summary>
/// Réglages « pixel-perfect » partagés : 1 pixel d'art = 1/PPU unité monde, jamais d'échelle non entière à l'écran.
/// Valeurs pilotées par CameraFollow. PPU doit correspondre à celui de Editor/SpritePack.json (dossiers Hero/Enemies/Allies/Env).
/// </summary>
public static class PixelView
{
    public static float PPU = 24f;
    public static bool Enabled = true;

    static Camera cam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { PPU = 24f; Enabled = true; cam = null; }

    /// <summary>Caméra principale, mise en cache (Camera.main était appelé plusieurs fois par acteur et par FX à chaque image).</summary>
    public static Camera Cam
    {
        get
        {
            if (cam == null) cam = Camera.main;
            return cam;
        }
    }

    /// <summary>Appelé par CameraFollow : la caméra du jeu est connue sans passer par le tag MainCamera.</summary>
    public static void SetCamera(Camera c) { cam = c; }

    public static bool Active
    {
        get { var c = Cam; return Enabled && c != null && c.orthographic; }
    }

    /// <summary>Rotation d'un sprite « debout » face à la caméra. En orthographique il est parallèle à l'écran (pixels non déformés).</summary>
    public static Quaternion Facing()
    {
        var c = Cam;
        if (c == null) return Quaternion.identity;
        if (Enabled && c.orthographic) return c.transform.rotation;
        Vector3 f = c.transform.forward; f.y = 0f;
        return f.sqrMagnitude > 0.001f ? Quaternion.LookRotation(f) : Quaternion.identity;
    }

    /// <summary>Aligne une position sur la grille de pixels de l'écran (évite le scintillement / les demi-pixels).</summary>
    public static Vector3 Snap(Vector3 p)
    {
        var c = Cam;
        if (c == null || !Enabled || !c.orthographic) return p;
        Quaternion r = c.transform.rotation;
        Vector3 l = Quaternion.Inverse(r) * p;
        l.x = Mathf.Round(l.x * PPU) / PPU;
        l.y = Mathf.Round(l.y * PPU) / PPU;
        return r * l;
    }
}
