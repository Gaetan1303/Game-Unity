using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Statistiques du héros en scène : lit son niveau, son équipement et ses compétences dans le groupe (PartyManager),
/// gère le TP et l'Overlimit, et applique les statistiques à son Health. La progression elle-même vit dans PartyModel.
/// </summary>
[RequireComponent(typeof(Health))]
public class PlayerStats : MonoBehaviour
{
    [Tooltip("Id du personnage dans la base (CharacterDatabase).")]
    public string characterId = "hero";
    public float tpRegen = 1.5f;
    public float overlimitDuration = 12f;

    static readonly CharacterStats Fallback = new CharacterStats { maxHp = 200f, maxTp = 100f, attack = 100f, defense = 10f, speed = 100f };

    PartyModel Model { get { var pm = PartyManager.Instance; return pm != null ? pm.Model : null; } }

    CharacterState state;
    CharacterStats cs = Fallback;
    int seenVersion = -1;
    PartyModel subscribedTo;

    // ----- progression (lecture seule : on la modifie via PartyModel)
    public int level { get { return state != null ? state.level : 1; } }
    public int exp { get { return state != null ? state.exp : 0; } }
    public int SkillPoints { get { return state != null ? state.skillPoints : 0; } }
    public int gald { get { var m = Model; return m != null ? m.Gald : 0; } }
    public int items { get { var m = Model; return m != null ? m.Count(PartyModel.PotionId) : 0; } }
    public int ExpToNext { get { return PartyModel.ExpToNext(level); } }

    public SkillBonuses Bonuses { get { return cs.bonuses; } }
    public float MaxHp { get { return cs.maxHp; } }
    public float MaxTp { get { return cs.maxTp; } }
    public float Tp { get; private set; }
    public float Overlimit { get; private set; }       // 0..100
    public bool InOverlimit { get; private set; }
    public float LevelUpUntil { get; private set; }

    public float AttackMultiplier { get { return cs.AttackMul * (InOverlimit ? 1.3f : 1f); } }
    public float SpeedMultiplier { get { return cs.SpeedMul * (InOverlimit ? 1.25f : 1f); } }
    public float TpRegenRate { get { return tpRegen + cs.bonuses.tpRegen; } }

    /// <summary>Artes et compétences débloqués par la dernière montée de niveau (affichés par le HUD jusqu'à UnlocksUntil).</summary>
    public IList<string> Unlocks { get { return unlocks; } }
    public float UnlocksUntil { get; private set; }

    Health hp;
    float olTimer, olDuration;
    readonly List<string> unlocks = new List<string>();
    readonly List<ArteData> tmpArtes = new List<ArteData>();
    readonly List<SkillData> tmpSkills = new List<SkillData>();

    void Awake() { hp = GetComponent<Health>(); olDuration = overlimitDuration; }

    void OnEnable()
    {
        CombatUtil.HitLanded += OnHit;
        var m = Model;
        if (m != null) { m.LevelUp += OnLevelUp; subscribedTo = m; }
    }

    void OnDisable()
    {
        CombatUtil.HitLanded -= OnHit;
        if (subscribedTo != null) { subscribedTo.LevelUp -= OnLevelUp; subscribedTo = null; }
    }

    void Start()
    {
        hp.team = Team.Player; hp.maxPoise = 45f;
        Refresh();
        hp.Init(MaxHp);                                   // PV pleins au (re)chargement de la scène
        Tp = MaxTp;
        hp.OnDamaged += d => AddOverlimit(d.amount * 0.5f);
    }

    /// <summary>Relit le groupe : niveau, équipement et compétences changent les statistiques en direct.</summary>
    void Refresh()
    {
        var m = Model;
        state = m != null ? m.State(characterId) : null;
        cs = (m != null && state != null) ? m.Compute(state) : Fallback;
        seenVersion = m != null ? m.Version : 0;
        if (!Mathf.Approximately(hp.maxHp, cs.maxHp)) hp.SetMaxHp(cs.maxHp);
        hp.damageMultiplier = cs.DamageTakenMul;
        Tp = Mathf.Min(Tp, cs.maxTp);
    }

    void OnHit(Health t, DamageInfo d, float dealt) { if (d.source == Team.Player) AddOverlimit(dealt * 0.35f); }

    void AddOverlimit(float v) { if (!InOverlimit) Overlimit = Mathf.Min(100f, Overlimit + v * cs.bonuses.OverlimitMul); }

    void OnLevelUp(CharacterState s, int newLevel)
    {
        if (s.id != characterId) return;
        LevelUpUntil = Time.time + 4f;
        Refresh();
        hp.Heal(hp.maxHp);
        Tp = MaxTp;
        CollectUnlocks(newLevel - 1, newLevel);
    }

    void CollectUnlocks(int fromLevel, int toLevel)
    {
        if (Time.time >= UnlocksUntil) unlocks.Clear();
        tmpArtes.Clear(); tmpSkills.Clear();
        var m = Model;
        var owner = (m != null && state != null) ? m.OwnerOf(state) : ArteOwner.Hero;
        var adb = ArteDatabase.Instance;
        var sdb = SkillDatabase.Instance;
        if (adb != null) adb.NewlyUnlocked(owner, fromLevel, toLevel, tmpArtes);
        if (sdb != null) sdb.NewlyAvailable(owner, fromLevel, toLevel, tmpSkills);

        unlocks.Add("+" + PartyModel.SkillPointsPerLevel + " point de compétence");
        for (int i = 0; i < tmpArtes.Count; i++) unlocks.Add("Arte : " + tmpArtes[i].displayName);
        for (int i = 0; i < tmpSkills.Count; i++) unlocks.Add("Compétence disponible : " + tmpSkills[i].displayName);
        UnlocksUntil = Time.time + 6f;
    }

    void Update()
    {
        var m = Model;
        if (m != null && m.Version != seenVersion) Refresh();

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
        olDuration = overlimitDuration + cs.bonuses.overlimitDuration;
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
    public void RestoreTp() { Tp = MaxTp; }

    public void UseItem()
    {
        var m = Model;
        if (m == null || hp.IsDead || hp.Current >= hp.maxHp || m.Count(PartyModel.PotionId) <= 0) return;
        var potion = m.Items != null ? m.Items.Get(PartyModel.PotionId) : null;
        float pct = (potion != null && potion.healPercent > 0f) ? potion.healPercent : 0.4f;
        if (!m.Remove(PartyModel.PotionId)) return;
        hp.Heal(hp.maxHp * pct);
        Fx.Spawn("star_09", transform.position, 1f, 2.4f, new Color(1f, 0.4f, 0.4f), 0.6f, vel: Vector3.up, order: 70);
    }

    public void AddGald(int amount) { var m = Model; if (m != null) m.Earn(amount); }
}
