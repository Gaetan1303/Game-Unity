using System.Collections.Generic;
using UnityEngine;

/// <summary>Charge Resources/Animations/&lt;nom&gt;.json et les sprites associés (avec cache).</summary>
public static class AnimLibrary
{
    static readonly Dictionary<string, AnimSet> sets = new Dictionary<string, AnimSet>();
    // cache des sprites par AnimSet puis par nom : AUCUNE concaténation de string à la lecture (avant : une string allouée
    // par acteur et par image dans SpriteActor.ApplyPose)
    static readonly Dictionary<AnimSet, Dictionary<string, Sprite>> sprites = new Dictionary<AnimSet, Dictionary<string, Sprite>>();
    static readonly HashSet<string> warned = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCaches() { sets.Clear(); sprites.Clear(); warned.Clear(); }

    public static void Warn(string key, string msg) { if (warned.Add(key)) Debug.LogWarning(msg); }

    public static AnimSet Load(string name)
    {
        AnimSet s;
        if (sets.TryGetValue(name, out s) && s != null) return s;
        var ta = Resources.Load<TextAsset>("Animations/" + name);
        if (ta == null) { Warn("set:" + name, $"Animations/{name}.json introuvable dans un dossier Resources."); return null; }
        try { s = JsonUtility.FromJson<AnimSet>(ta.text); }
        catch (System.Exception e)
        {
            Debug.LogError($"Animations/{name}.json invalide : {e.Message}");
            return null;
        }
        sets[name] = s;
        return s;
    }

    /// <summary>
    /// Résout un nom de sprite. "attack1_0|walk_2" = essaie attack1_0, sinon walk_2 : les nouvelles frames générées
    /// (AssetPack) prennent automatiquement la place des anciennes dès qu'elles existent dans Resources/Sprites.
    /// </summary>
    public static Sprite GetSprite(AnimSet set, string name, Sprite self)
    {
        if (string.IsNullOrEmpty(name) || name == "$self" || set == null) return self;

        Dictionary<string, Sprite> perSet;
        if (!sprites.TryGetValue(set, out perSet)) { perSet = new Dictionary<string, Sprite>(); sprites[set] = perSet; }

        Sprite sp;
        if (perSet.TryGetValue(name, out sp))
        {
            // sp != null : sprite valide ; object.ReferenceEquals(sp, null) : sprite connu comme introuvable (déjà signalé).
            // Un sprite détruit (« faux null » Unity) retombe plus bas et est rechargé.
            if (sp != null || object.ReferenceEquals(sp, null)) return sp;
        }

        sp = null;
        foreach (var cand in name.Split('|'))
        {
            sp = Resources.Load<Sprite>("Sprites/" + set.folder + "/" + cand.Trim());
            if (sp != null) break;
        }
        if (sp == null)
        {
            sp = null;
            Warn("spr:" + set.folder + "/" + name, $"Sprite introuvable : Sprites/{set.folder}/{name}");
        }
        perSet[name] = sp;
        return sp;
    }
}
