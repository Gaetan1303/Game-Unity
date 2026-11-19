using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerStats : MonoBehaviour
{
    public int level = 1, exp, gald, items = 3;
    public float baseHp = 200f, baseTp = 100f, tpRegen = 1.5f;
    public float overlimitDuration = 12f;

    /// <summary>Somme des bonus des skills passifs débloqués (SkillDatabase). Recalculée au démarrage et à chaque montée de niveau.</summary>
    public SkillBonuses Bonuses { get; private set; }

    public float MaxHp => baseHp + (level - 1) * 25f + Bonuses.maxHp;
    public float MaxTp => baseTp + (level - 1) * 6f + Bonuses.maxTp;
    public int ExpToNext => 40 + level * 30;
    public float Tp { get; private set; }
    public float Overlimit { get; private set; }       // 0..100
    public bool InOverlimit { get; private set; }
    public float LevelUpUntil { get; private set; }

    public float AttackMultiplier => (1f + 0.08f * (level - 1)) * Bonuses.AttackMul * (InOverlimit ? 1.3f : 1f);
    public float SpeedMultiplier => Bonuses.SpeedMul * (InOverlimit ? 1.25f : 1f);
    public float TpRegenRate => tpRegen + Bonuses.tpRegen;

    /// <summary>Artes et skills débloqués par la dernière montée de niveau (affichés par le HUD jusqu'à UnlocksUntil).</summary>
    public IList<string> Unlocks => unlocks;
    public float UnlocksUntil { get; private set; }

    Health hp;
    float olTimer, olDuration;
    readonly List<string> unlocks = new List<string>();
    readonly List<ArteData> tmpArtes = new List<ArteData>();
    readonly List<SkillData> tmpSkills = new List<SkillData>();

    void Awake() { hp = GetComponent<Health>(); olDuration = overlimitDuration; }

    void Start()
    {
        var gm = GameManager.Instance;
        if (gm != null) { level = gm.level; exp = gm.exp; gald = gm.gald; items = gm.items; }
        RebuildBonuses();                                   // avant Init : MaxHp / MaxTp en dépendent
        hp.team = Team.Player; hp.maxPoise = 45f;
        hp.Init(MaxHp);
        Tp = MaxTp;
        hp.OnDamaged += d => AddOverlimit(d.amount * 0.5f);
    }

    void OnEnable() { CombatUtil.HitLanded += OnHit; }
    void OnDisable() { CombatUtil.HitLanded -= OnHit; }

    void OnHit(Health t, DamageInfo d, float dealt) { if (d.source == Team.Player) AddOverlimit(dealt * 0.35f); }

    void AddOverlimit(float v) { if (!InOverlimit) Overlimit = Mathf.Min(100f, Overlimit + v * Bonuses.OverlimitMul); }

    void RebuildBonuses()
    {
        var db = SkillDatabase.Instance;
        Bonuses = db != null ? db.Compute(level) : default(SkillBonuses);
    }

    void Update()
    {
        if (InOverlimit)
        {
            olTimer -= Time.deltaTime;
            Overlimit = olDuration > 0f ? Mathf.Max(0f, olTimer / olDuration * 100f) : 0f;
            Tp = MaxTp;
            if (olTimer <= 0f) { InOverlimit = false; Overlimit = 0f; }
        }
        else Tp = Mathf.Min(MaxTp, Tp + TpRegenRate * Time.deltaTime);
    }

    public bool TryOverlimit()
    {
        if (InOverlimit || Overlimit < 100f) return false;
        InOverlimit = true;
        olDuration = overlimitDuration + Bonuses.overlimitDuration;
        olTimer = olDuration;
        CameraFollow.Shake(0.3f);
        return true;
    }

    public bool TrySpend(float cost)
    {
        if (InOverlimit) return true;
        if (Tp < cost) return false;
        Tp -= cost; return true;
    }

    public void AddTp(float v) { Tp = Mathf.Min(MaxTp, Tp + v); }

    public void UseItem()
    {
        if (items <= 0 || hp.IsDead || hp.Current >= hp.maxHp) return;
        items--;
        hp.Heal(hp.maxHp * 0.4f);
        Fx.Spawn("star_09", transform.position, 1f, 2.4f, new Color(1f, 0.4f, 0.4f), 0.6f, vel: Vector3.up, order: 70);
        Save();
    }

    /// <summary>Ajoute de l'expérience (bonus de skills inclus) et retourne la quantité réellement gagnée.</summary>
    public int AddExp(int amount)
    {
        int gained = Mathf.RoundToInt(amount * Bonuses.ExpMul);
        exp += gained;
        bool first = true;
        while (exp >= ExpToNext)
        {
            exp -= ExpToNext; level++;
            RebuildBonuses();                               // un skill débloqué à ce niveau change MaxHp / MaxTp
            hp.maxHp = MaxHp; hp.Heal(hp.maxHp);
            Tp = MaxTp; LevelUpUntil = Time.time + 4f;
            if (first) { unlocks.Clear(); first = false; }
            CollectUnlocks(level - 1, level);
        }
        Save();
        return gained;
    }

    void CollectUnlocks(int fromLevel, int toLevel)
    {
        tmpArtes.Clear(); tmpSkills.Clear();
        var adb = ArteDatabase.Instance;
        var sdb = SkillDatabase.Instance;
        if (adb != null) adb.NewlyUnlocked(ArteOwner.Hero, fromLevel, toLevel, tmpArtes);
        if (sdb != null) sdb.NewlyUnlocked(fromLevel, toLevel, tmpSkills);
        for (int i = 0; i < tmpArtes.Count; i++) unlocks.Add("Arte : " + tmpArtes[i].displayName);
        for (int i = 0; i < tmpSkills.Count; i++) unlocks.Add("Passif : " + tmpSkills[i].displayName);
        if (unlocks.Count > 0) UnlocksUntil = Time.time + 6f;
    }

    public void AddGald(int amount) { gald += amount; Save(); }

    void Save()
    {
        var gm = GameManager.Instance;
        if (gm != null) { gm.level = level; gm.exp = exp; gm.gald = gald; gm.items = items; }
    }
}
