using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AllyRole { Fighter, Mage, Healer }

/// <summary>Allié contrôlé par l'IA : combat sur la même cible que le héros, lance ses propres artes, soigne le groupe.</summary>
[RequireComponent(typeof(CharacterController), typeof(Health), typeof(Knockable))]
public class AllyAI : MonoBehaviour
{
    public static readonly List<AllyAI> All = new List<AllyAI>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() { All.Clear(); }

    public AllyRole role = AllyRole.Fighter;
    public float maxHp = 120f;
    public float moveSpeed = 5.5f;
    public float meleeDamage = 9f;
    public float maxTp = 60f;
    public ArteData arte;            // Fighter / Mage : arte offensif, Healer : arte de soin
    [Tooltip("Propriétaire dans la bibliothèque d'artes : l'arte est alors choisi automatiquement selon le niveau du héros (Any = arte assigné à la main).")]
    public ArteOwner owner = ArteOwner.Any;
    public bool Attacking { get; private set; }
    public bool Casting { get; private set; }

    CharacterController cc;
    Health hp;
    Knockable kn;
    Transform hero, target;
    TargetSelector heroSel;
    float vy, tp, nextAct, nextRetarget;
    int arteLevel = -1;
    float baseMoveSpeed, baseMeleeDamage, attackMul = 1f;
    int seenVersion = -1;
    PartyModel subscribedTo;
    bool busy;
    Coroutine act;
    float nextHpCheck, lowCache = 1f;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        hp = GetComponent<Health>();
        kn = GetComponent<Knockable>();
        baseMoveSpeed = moveSpeed; baseMeleeDamage = meleeDamage;
    }

    void OnEnable()
    {
        All.Add(this);
        var pm = PartyManager.Instance;
        if (pm != null) { pm.Model.LevelUp += OnLevelUp; subscribedTo = pm.Model; }
    }

    void OnDisable()
    {
        All.Remove(this);
        if (subscribedTo != null) { subscribedTo.LevelUp -= OnLevelUp; subscribedTo = null; }
    }

    /// <summary>Statistiques de la fiche du personnage (niveau, équipement, compétences). Sans fiche (owner = Any) : valeurs de l'inspecteur.</summary>
    void ApplyStats(bool initial)
    {
        var pm = PartyManager.Instance;
        if (pm == null || owner == ArteOwner.Any) return;
        var s = pm.Model.StateByOwner(owner);
        if (s == null) return;
        var cs = pm.Model.Compute(s);
        seenVersion = pm.Model.Version;
        attackMul = cs.AttackMul;
        moveSpeed = baseMoveSpeed * cs.SpeedMul;
        meleeDamage = baseMeleeDamage * attackMul;
        maxHp = cs.maxHp; maxTp = cs.maxTp;
        hp.damageMultiplier = cs.DamageTakenMul;
        if (!initial) { hp.SetMaxHp(maxHp); tp = Mathf.Min(tp, maxTp); }
    }

    void OnLevelUp(CharacterState s, int newLevel)
    {
        var pm = PartyManager.Instance;
        if (pm == null || pm.Model.StateByOwner(owner) != s) return;
        ApplyStats(false);
        hp.Heal(hp.maxHp);
        tp = maxTp;
    }

    void Start()
    {
        hp.team = Team.Player; hp.maxPoise = 30f;
        ApplyStats(true);
        hp.Init(maxHp);
        tp = maxTp;
        hp.OnDied += () => Destroy(gameObject, 1.2f);
        hp.OnStaggered += _ => InterruptAct();      // touché pendant une attaque / un sort : l'action est annulée
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) { hero = pc.transform; heroSel = pc.GetComponent<TargetSelector>(); }
        RefreshArte();
    }

    /// <summary>Choisit l'arte débloqué le plus puissant pour le rôle (Fighter : standard/avant, Mage : technique/neutre, Healer : technique/bas).</summary>
    void RefreshArte()
    {
        if (owner == ArteOwner.Any) return;
        var db = ArteDatabase.Instance;
        if (db == null) return;
        var pm = PartyManager.Instance;
        var st = pm != null ? pm.Model.StateByOwner(owner) : null;
        int lvl = st != null ? st.level : 1;     // niveau du personnage lui-même
        if (lvl == arteLevel) return;
        arteLevel = lvl;
        ArteData best = role == AllyRole.Fighter ? db.Best(owner, false, ArteDir.Forward, lvl)
                      : role == AllyRole.Mage ? db.Best(owner, true, ArteDir.Neutral, lvl)
                      : db.Best(owner, true, ArteDir.Down, lvl);
        if (best != null) arte = best;
    }

    void Retarget()
    {
        nextRetarget = Time.time + 0.5f;
        RefreshArte();
        if (heroSel != null && heroSel.Current != null) { target = heroSel.Current; return; }   // focus du héros
        float best = float.MaxValue; target = null;
        foreach (var e in EnemyAI.All)
        {
            var h = e.Health;
            if (!e.Active || h == null || h.IsDead) continue;
            float d = (e.transform.position - transform.position).sqrMagnitude;
            if (d < best) { best = d; target = e.transform; }
        }
    }

    Vector3 Flat(Vector3 v) { v.y = 0; return v; }

    Vector3 Toward(Vector3 pos, float stop)
    {
        Vector3 to = Flat(pos - transform.position);
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        return to.magnitude > stop ? to.normalized * moveSpeed : Vector3.zero;
    }

    void Update()
    {
        if (hp.IsDead) return;
        var party = PartyManager.Instance;
        if (party != null && party.Model.Version != seenVersion) ApplyStats(false);   // équipement / compétences changés dans le menu
        if (kn.Stunned) { vy = -2f; return; }
        tp = Mathf.Min(maxTp, tp + 2f * Time.deltaTime);

        Vector3 move = Vector3.zero;
        if (!busy)
        {
            if (Time.time >= nextRetarget) Retarget();   // (avant : recherche dans la scène à chaque image hors combat)

            // La soigneuse soigne selon les PV du groupe, qu'il y ait un ennemi ciblé ou non
            if (role == AllyRole.Healer && arte != null && tp >= arte.tpCost && Time.time >= nextAct && LowestHpRatio() < 0.55f)
                act = StartCoroutine(CastArte(arte, null));

            if (busy) { /* sort lancé à l'instant : on reste en place */ }
            else if (!BattleManager.InBattle || target == null)
            {
                if (hero != null && Flat(hero.position - transform.position).magnitude > 3.5f) move = Toward(hero.position, 2.5f);
            }
            else
            {
                float d = Flat(target.position - transform.position).magnitude;
                switch (role)
                {
                    case AllyRole.Fighter:
                        move = Toward(target.position, 1.6f);
                        if (d < 2f && Time.time >= nextAct)
                            act = StartCoroutine(arte != null && tp >= arte.tpCost && Random.value < 0.4f ? CastArte(arte, target) : Melee());
                        break;
                    case AllyRole.Mage:
                        if (d < 4f) { Vector3 away = Flat(transform.position - target.position); away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.left; move = away * moveSpeed; transform.rotation = Quaternion.LookRotation(-away); }
                        else if (d > 9f) move = Toward(target.position, 8f);
                        else transform.rotation = Quaternion.LookRotation(Flat(target.position - transform.position));
                        if (arte != null && tp >= arte.tpCost && Time.time >= nextAct) act = StartCoroutine(CastArte(arte, target));
                        break;
                    case AllyRole.Healer:
                        if (hero != null && Flat(hero.position - transform.position).magnitude > 5f) move = Toward(hero.position, 4f);
                        break;
                }
            }
        }

        if (cc.isGrounded && vy < 0) vy = -2f;
        vy += ActorPhysics.Gravity * Time.deltaTime;
        move.y = vy;
        cc.Move(move * Time.deltaTime);
    }

    float LowestHpRatio()
    {
        if (Time.time < nextHpCheck) return lowCache;          // recalculé 2,5 fois par seconde seulement
        nextHpCheck = Time.time + 0.4f;
        float low = 1f;
        foreach (var h in Health.All)
            if (h.team == Team.Player && !h.IsDead) low = Mathf.Min(low, h.Current / h.maxHp);
        return lowCache = low;
    }

    void InterruptAct()
    {
        if (act != null) StopCoroutine(act);
        act = null;
        busy = false; Attacking = false; Casting = false;
        nextAct = Time.time + 0.8f;
    }

    IEnumerator Melee()
    {
        busy = true; Attacking = true;
        yield return new WaitForSeconds(0.2f);
        if (!hp.IsDead && !kn.Stunned)
            CombatUtil.Hit(transform.position + transform.forward * 0.9f, 1.4f, Team.Player, meleeDamage, transform.forward, 3f, 12f);
        yield return new WaitForSeconds(0.25f);
        nextAct = Time.time + 0.7f;
        Attacking = false; busy = false;
    }

    IEnumerator CastArte(ArteData a, Transform t)
    {
        busy = true; Attacking = true;
        Casting = true;
        tp -= a.tpCost;
        yield return ArteExecutor.Run(a, Team.Player, transform, t, 0.8f * attackMul, null, null);
        Casting = false;
        nextAct = Time.time + a.cooldown + (role == AllyRole.Healer ? 4f : 1.2f);
        Attacking = false; busy = false;
    }
}
