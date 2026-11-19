using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Artes du héros. Attaque (J) + direction = artes STANDARD, Technique (K) + direction = artes TECHNIQUES.
/// Index : 0 neutre, 1 avant (vers la cible), 2 haut, 3 bas. Un arte peut annuler la récupération d'une attaque qui a touché.
/// Un arte demandé trop tôt (pendant l'action en cours) est mémorisé 0,2 s et lancé dès que c'est possible.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(PlayerStats), typeof(Knockable))]
[RequireComponent(typeof(TargetSelector))]
public class ArteCaster : MonoBehaviour
{
    public const int SlotCount = 4;
    const float BufferWindow = 0.2f;

    [Header("Bibliothèque")]
    [Tooltip("Remplit les emplacements avec le meilleur arte débloqué (ArteDatabase) : au démarrage et à chaque niveau. Les emplacements sans arte dans la bibliothèque gardent ce que vous avez assigné.")]
    public bool autoLoadout = true;
    public ArteOwner owner = ArteOwner.Hero;

    [Header("Emplacements")]
    [Tooltip("0 = neutre (attaque normale, laisser vide), 1 = avant, 2 = haut, 3 = bas")]
    public ArteData[] standard = new ArteData[SlotCount];
    [Tooltip("0 = neutre, 1 = avant, 2 = haut, 3 = bas")]
    public ArteData[] technical = new ArteData[SlotCount];

    PlayerController pc;
    PlayerStats stats;
    TargetSelector sel;
    Knockable kn;
    Health hp;
    readonly Dictionary<ArteData, float> cd = new Dictionary<ArteData, float>();
    Coroutine running;
    bool inRecovery;
    ArteData buffered;
    float bufferedAt;
    int loadoutLevel = -1;

    public bool IsCasting { get; private set; }
    public string Message { get; private set; }
    public float MessageUntil { get; private set; }
    public event System.Action<ArteData> Casted;

    void Say(string m) { Message = m; MessageUntil = Time.time + 1.2f; }

    public float CooldownLeft(ArteData a) => (a != null && cd.TryGetValue(a, out float t)) ? Mathf.Max(0f, t - Time.time) : 0f;
    public bool Affordable(ArteData a) => a != null && (stats.InOverlimit || stats.Tp >= a.tpCost);

    /// <summary>Arte standard de l'emplacement i (null si vide ou hors limites).</summary>
    public ArteData GetStandard(int i) => Slot(standard, i);
    /// <summary>Arte technique de l'emplacement i (null si vide ou hors limites).</summary>
    public ArteData GetTechnical(int i) => Slot(technical, i);

    static ArteData Slot(ArteData[] arr, int i) => (arr != null && i >= 0 && i < arr.Length) ? arr[i] : null;

    // Un tableau redimensionné dans l'inspecteur ne doit pas faire planter (IndexOutOfRange) : on force 4 emplacements.
    void OnValidate()
    {
        if (standard == null || standard.Length != SlotCount) System.Array.Resize(ref standard, SlotCount);
        if (technical == null || technical.Length != SlotCount) System.Array.Resize(ref technical, SlotCount);
    }

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        stats = GetComponent<PlayerStats>();
        sel = GetComponent<TargetSelector>();
        kn = GetComponent<Knockable>();
        hp = GetComponent<Health>();
        hp.OnStaggered += _ => Interrupt();   // un coup qui fait vaciller interrompt l'incantation
    }

    void Interrupt()
    {
        buffered = null;
        if (!IsCasting) return;
        if (running != null) StopCoroutine(running);
        running = null;
        IsCasting = false; inRecovery = false;
        Say("Interrompu !");
    }

    public void TryStandard(ArteDir d) { if (d != ArteDir.Neutral) Try(Slot(standard, (int)d)); }
    public void TryTechnical(ArteDir d) { Try(Slot(technical, (int)d)); }

    bool CanStart()
    {
        if (kn.Stunned) return false;
        if (IsCasting) return inRecovery && Time.time < pc.cancelUntil;   // annulation d'un arte qui a touché
        return pc.CanAct || Time.time < pc.cancelUntil;                    // annulation d'une attaque qui a touché
    }

    /// <summary>Rééquipe les emplacements selon le niveau actuel (no-op si la bibliothèque n'existe pas encore).</summary>
    public void RefreshLoadout()
    {
        loadoutLevel = stats.level;
        var db = ArteDatabase.Instance;
        if (db != null) db.FillLoadout(owner, stats.level, standard, technical);
    }

    void Update()
    {
        if (autoLoadout && stats.level != loadoutLevel) RefreshLoadout();

        if (buffered == null) return;
        if (hp.IsDead || kn.Stunned || Time.time - bufferedAt > BufferWindow) { buffered = null; return; }
        if (CanStart()) { var a = buffered; buffered = null; Try(a); }
    }

    void Try(ArteData a)
    {
        if (a == null) return;
        if (!CanStart()) { buffered = a; bufferedAt = Time.time; return; }   // trop tôt : on mémorise la demande
        buffered = null;
        if (!stats.InOverlimit && Time.time < (cd.TryGetValue(a, out float t) ? t : 0f)) return;
        if (!stats.TrySpend(a.tpCost)) { Say("Pas assez de TP !"); return; }

        if (IsCasting && running != null) StopCoroutine(running);
        cd[a] = Time.time + a.cooldown;
        running = StartCoroutine(Cast(a));
    }

    IEnumerator Cast(ArteData a)
    {
        IsCasting = true; inRecovery = false;
        pc.FaceTarget();
        pc.SetLock(ArteExecutor.Duration(a));
        Say(a.displayName + " !");
        Casted?.Invoke(a);

        yield return ArteExecutor.Run(a, Team.Player, transform, sel.Current, stats.AttackMultiplier,
                                      n => { if (n > 0) stats.AddTp(1f * n); }, () => inRecovery = true);
        IsCasting = false;
    }
}
