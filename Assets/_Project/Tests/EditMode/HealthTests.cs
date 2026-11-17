using NUnit.Framework;
using UnityEngine;

public class HealthTests
{
    GameObject go;
    Health h;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("test-health");
        h = go.AddComponent<Health>();
        h.Init(100f);                            // Init : ne dépend pas de Awake
    }

    [TearDown]
    public void TearDown() { UnityEngine.Object.DestroyImmediate(go); }

    static DamageInfo Dmg(float amount, float poise = 0f, float launch = 0f, bool knockdown = false)
    {
        return new DamageInfo { amount = amount, poiseDamage = poise, launch = launch, knockdown = knockdown };
    }

    [Test]
    public void Damage_IsRoundedAndAtLeastOne()
    {
        Assert.AreEqual(10f, h.TakeDamage(Dmg(10f)));
        Assert.AreEqual(1f, h.TakeDamage(Dmg(0.2f)));
        Assert.AreEqual(89f, h.Current);
    }

    [Test]
    public void Invulnerable_TakesNothing()
    {
        h.invulnerable = true;
        Assert.AreEqual(0f, h.TakeDamage(Dmg(50f)));
        Assert.AreEqual(100f, h.Current);
    }

    [Test]
    public void LethalDamage_KillsOnce()
    {
        int died = 0;
        h.OnDied += () => died++;
        h.TakeDamage(Dmg(500f));
        h.TakeDamage(Dmg(500f));
        Assert.IsTrue(h.IsDead);
        Assert.AreEqual(1, died);
    }

    [Test]
    public void PerfectGuard_BlocksEverything()
    {
        bool perfect = false;
        h.OnPerfectGuard += () => perfect = true;
        h.SetGuard(true, Time.time);             // garde déclenchée à l'instant du coup
        Assert.AreEqual(0f, h.TakeDamage(Dmg(50f)));
        Assert.IsTrue(perfect);
        Assert.AreEqual(100f, h.Current);
    }

    [Test]
    public void NormalGuard_ReducesDamage_AndPreventsStagger()
    {
        bool staggered = false;
        h.OnStaggered += _ => staggered = true;
        h.SetGuard(true, Time.time - 10f);       // garde tenue depuis longtemps : pas de garde parfaite
        float dealt = h.TakeDamage(Dmg(50f, poise: 100f, launch: 5f, knockdown: true));
        Assert.AreEqual(10f, dealt);             // 50 x GuardDamageFactor (0,2)
        Assert.IsFalse(staggered);
    }

    [Test]
    public void Poise_BreaksIntoStagger_ThenResets()
    {
        int staggers = 0;
        h.OnStaggered += _ => staggers++;
        h.TakeDamage(Dmg(1f, poise: h.maxPoise));
        Assert.AreEqual(1, staggers);
        Assert.AreEqual(h.maxPoise, h.Poise);
    }

    [Test]
    public void Launch_AlwaysStaggers()
    {
        bool staggered = false;
        h.OnStaggered += _ => staggered = true;
        h.TakeDamage(Dmg(1f, poise: 0f, launch: 5f));
        Assert.IsTrue(staggered);
    }

    [Test]
    public void Armor_IgnoresStagger_AndNeverShortens()
    {
        bool staggered = false;
        h.OnStaggered += _ => staggered = true;
        h.GrantArmor(10f);
        float until = h.ArmorUntil;
        h.GrantArmor(1f);                        // plus court : ignoré
        Assert.AreEqual(until, h.ArmorUntil);
        h.TakeDamage(Dmg(5f, poise: 999f, launch: 8f, knockdown: true));
        Assert.IsFalse(staggered);
    }

    [Test]
    public void Heal_ClampsToMax_AndIgnoresDead()
    {
        h.TakeDamage(Dmg(30f));
        h.Heal(1000f);
        Assert.AreEqual(100f, h.Current);
        h.TakeDamage(Dmg(500f));
        h.Heal(50f);
        Assert.AreEqual(0f, h.Current);
    }
}
