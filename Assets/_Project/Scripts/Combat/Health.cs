using System;
using System.Collections.Generic;
using UnityEngine;

public enum Team { Player, Enemy }

public class Health : MonoBehaviour
{
    public Team team = Team.Enemy;
    public float maxHp = 100f;
    public float maxPoise = 30f;
    public bool invulnerable;
    public float damageMultiplier = 1f;

    // État de garde / armure : écrit uniquement via SetGuard / GrantArmor (avant : champs publics modifiables de l'extérieur)
    public bool Guarding { get; private set; }
    public float GuardStartTime { get; private set; }
    /// <summary>Super armure : ignore vacillement/projection jusqu'à cet instant.</summary>
    public float ArmorUntil { get; private set; }

    /// <summary>Dormant : ne peut pas être touché (ennemi d'une rencontre qui n'a pas encore commencé).</summary>
    public bool Dormant { get; set; }

    /// <summary>Rayon du corps (CharacterController), mis en cache pour les zones de dégâts.</summary>
    public float BodyRadius { get; private set; } = 0.4f;

    public float Current { get; private set; }
    public float Poise { get; private set; }
    public bool IsDead => Current <= 0f;

    public event Action<float, float> OnChanged;
    public event Action<DamageInfo> OnDamaged;
    public event Action<DamageInfo> OnStaggered;
    public event Action OnDied;
    public event Action OnPerfectGuard;

    /// <summary>Registre de tous les Health actifs : évite les FindObjectsByType dans les IA et les zones de dégâts.</summary>
    public static readonly List<Health> All = new List<Health>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() { All.Clear(); }

    float lastHit;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        Current = maxHp; Poise = maxPoise;
        var cc = GetComponent<CharacterController>();
        if (cc != null) BodyRadius = cc.radius;
    }

    public void Init(float max)
    {
        maxHp = max; Current = max; Poise = maxPoise;
        OnChanged?.Invoke(Current, maxHp);
    }

    void Update() { if (Time.time - lastHit > CombatTuning.PoiseRegenDelay) Poise = maxPoise; }

    /// <summary>
    /// Change les PV max en cours de jeu (équipement, niveau). Une hausse rend la différence en PV ;
    /// une baisse plafonne les PV actuels. Un personnage mort le reste.
    /// </summary>
    public void SetMaxHp(float max)
    {
        float old = maxHp;
        maxHp = Mathf.Max(1f, max);
        if (!IsDead)
        {
            if (maxHp > old) Current = Mathf.Min(maxHp, Current + (maxHp - old));
            else Current = Mathf.Min(Current, maxHp);
        }
        OnChanged?.Invoke(Current, maxHp);
    }

    public void SetGuard(bool on, float startTime)
    {
        Guarding = on;
        GuardStartTime = startTime;
    }

    /// <summary>Super armure pendant 'seconds' secondes (ne raccourcit jamais une armure déjà active).</summary>
    public void GrantArmor(float seconds)
    {
        ArmorUntil = Mathf.Max(ArmorUntil, Time.time + seconds);
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHp, Current + amount);
        OnChanged?.Invoke(Current, maxHp);
    }

    /// <summary>Retourne les dégâts réellement infligés.</summary>
    public float TakeDamage(DamageInfo d)
    {
        if (IsDead || invulnerable) return 0f;

        if (Guarding)
        {
            if (Time.time - GuardStartTime < CombatTuning.PerfectGuardWindow) { OnPerfectGuard?.Invoke(); return 0f; } // garde parfaite
            d.amount *= CombatTuning.GuardDamageFactor; d.poiseDamage = 0f; d.launch = 0f; d.knockdown = false;
        }
        if (Time.time < ArmorUntil) { d.poiseDamage = 0f; d.launch = 0f; d.knockdown = false; }

        float dmg = d.amount > 0f ? Mathf.Max(1f, Mathf.Round(d.amount * damageMultiplier)) : 0f;
        Current = Mathf.Max(0f, Current - dmg);
        lastHit = Time.time;
        Poise -= d.poiseDamage;
        OnChanged?.Invoke(Current, maxHp);
        OnDamaged?.Invoke(d);

        if (Poise <= 0f || d.launch > 0f || d.knockdown)
        {
            Poise = maxPoise;
            OnStaggered?.Invoke(d);
        }
        if (IsDead) OnDied?.Invoke();
        return dmg;
    }
}
