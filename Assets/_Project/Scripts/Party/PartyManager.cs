using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Hôte persistant du groupe (créé au démarrage par GameManager.Boot) : charge la sauvegarde ou démarre une partie,
/// sauvegarde en JSON, et retrouve les acteurs de la scène (pour soigner un membre).
/// </summary>
public class PartyManager : MonoBehaviour
{
    public static PartyManager Instance { get; private set; }

    public PartyModel Model { get; private set; }

    public static string SavePath { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }
    public static bool HasSave { get { return File.Exists(SavePath); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        Instance = this;
        BuildModel(TryLoad());
    }

    void BuildModel(PartyData data)
    {
        var chars = CharacterDatabase.Instance;
        if (chars == null) chars = CharacterDatabase.CreateFallback();
        if (data == null) data = PartyModel.NewGame(chars);
        Model = new PartyModel(data, chars, ItemDatabase.Instance, SkillDatabase.Instance);
        if (GameManager.Instance != null) GameManager.Instance.LoadConquered(data.conquered);
    }

    // ------------------------------------------------------------------ sauvegarde

    static PartyData TryLoad()
    {
        try
        {
            if (!File.Exists(SavePath)) return null;
            var d = JsonUtility.FromJson<PartyData>(File.ReadAllText(SavePath));
            if (d == null || d.members == null || d.members.Count == 0) return null;
            return d;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Sauvegarde illisible, nouvelle partie : " + e.Message);
            return null;
        }
    }

    public bool Save(out string error)
    {
        try
        {
            if (GameManager.Instance != null) Model.Data.conquered = GameManager.Instance.ConqueredList();
            File.WriteAllText(SavePath, JsonUtility.ToJson(Model.Data, true));
            error = null;
            return true;
        }
        catch (System.Exception e)
        {
            error = e.Message;
            Debug.LogWarning("Sauvegarde impossible : " + e.Message);
            return false;
        }
    }

    public static void DeleteSave()
    {
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (System.Exception e) { Debug.LogWarning("Suppression impossible : " + e.Message); }
    }

    /// <summary>Efface la sauvegarde, repart de zéro et recharge la scène (le Hub s'il existe).</summary>
    public void StartNewGame()
    {
        DeleteSave();
        if (GameManager.Instance != null) GameManager.Instance.LoadConquered(null);
        BuildModel(null);
        string hub = Application.CanStreamedLevelBeLoaded("Hub") ? "Hub" : null;
        if (hub != null) SceneManager.LoadScene(hub);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ------------------------------------------------------------------ acteurs en scène

    /// <summary>Le Health du personnage dans la scène actuelle (null s'il n'y est pas).</summary>
    public Health FindHealth(string id)
    {
        var c = Model.Character(id);
        if (c == null) return null;
        if (c.owner == ArteOwner.Hero)
        {
            var ps = FindFirstObjectByType<PlayerStats>();
            return ps != null ? ps.GetComponent<Health>() : null;
        }
        foreach (var a in AllyAI.All)
            if (a != null && a.owner == c.owner) return a.GetComponent<Health>();
        return null;
    }

    /// <summary>Soigne tout le groupe (PV complets, ressuscite les alliés encore présents).</summary>
    public void HealAll()
    {
        foreach (var m in Model.Data.members)
        {
            var h = FindHealth(m.id);
            if (h != null && !h.IsDead) h.Heal(h.maxHp);
        }
        var ps = FindFirstObjectByType<PlayerStats>();
        if (ps != null) ps.RestoreTp();
    }
}
