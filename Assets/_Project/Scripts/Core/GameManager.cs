using System.Collections.Generic;
using UnityEngine;

/// <summary>Singleton persistant : mondes conquis, pause, arrêt sur image (hit-stop). La progression du groupe est dans PartyManager.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public string LastConquered { get; private set; }

    /// <summary>Dernier monde choisi par un portail (la scène Dungeon s'en sert pour savoir quel donjon générer).</summary>
    public WorldData CurrentWorld { get; set; }
    public float LastConqueredTime { get; private set; }

    /// <summary>Vrai tant qu'un menu (pause, boutique, auberge) est ouvert : le temps du jeu est arrêté.</summary>
    public bool Paused { get; private set; }

    readonly HashSet<string> conquered = new HashSet<string>();
    float hitStopUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
        go.AddComponent<ComboTracker>();
        go.AddComponent<BattleManager>();
        go.AddComponent<PartyManager>();     // après GameManager : il lui transmet les mondes conquis
        go.AddComponent<GameMenu>();
        go.AddComponent<HubUI>();
        DontDestroyOnLoad(go);
    }

    void Awake() { Instance = this; Time.timeScale = 1f; }

    public void SetPaused(bool paused)
    {
        Paused = paused;
        hitStopUntil = 0f;
        Time.timeScale = paused ? 0f : 1f;
    }

    public void HitStop(float seconds)
    {
        if (Paused) return;
        float until = Time.unscaledTime + seconds;
        if (until <= hitStopUntil) return;
        hitStopUntil = until;
        Time.timeScale = 0.05f;
    }

    void Update()
    {
        if (!Paused && hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil) { hitStopUntil = 0f; Time.timeScale = 1f; }
    }

    public void Conquer(WorldData w)
    {
        if (w == null) return;
        if (conquered.Add(w.worldName)) { Debug.Log($"Monde conquis : {w.worldName}"); LastConquered = w.worldName; LastConqueredTime = Time.time; }
    }

    public bool IsConquered(WorldData w) => w != null && conquered.Contains(w.worldName);

    public void LoadConquered(IList<string> names)
    {
        conquered.Clear();
        if (names != null) foreach (var n in names) conquered.Add(n);
    }

    public List<string> ConqueredList() { return new List<string>(conquered); }
}
