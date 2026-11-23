using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SkillDatabaseTests
{
    readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        created.Clear();
    }

    SkillData Skill(string id, int level, ArteOwner owner = ArteOwner.Any, int cost = 1, string requires = null, params SkillModifier[] mods)
    {
        var s = ScriptableObject.CreateInstance<SkillData>();
        s.id = id; s.displayName = id; s.unlockLevel = level; s.owner = owner; s.cost = cost; s.requires = requires; s.modifiers = mods;
        created.Add(s);
        return s;
    }

    SkillDatabase Db(params SkillData[] skills)
    {
        var db = ScriptableObject.CreateInstance<SkillDatabase>();
        db.skills = skills;
        created.Add(db);
        return db;
    }

    static SkillModifier M(SkillStat stat, float v) { return new SkillModifier { stat = stat, value = v }; }
    static SkillModifier[] Mods(params SkillModifier[] m) { return m; }
    static List<string> L(params string[] ids) { return new List<string>(ids); }

    [Test]
    public void Compute_SumsLearnedSkillsOnly()
    {
        var db = Db(Skill("a", 2, mods: Mods(M(SkillStat.AttackPower, 0.10f))),
                    Skill("b", 5, mods: new[] { M(SkillStat.AttackPower, 0.15f), M(SkillStat.MaxHp, 30f) }),
                    Skill("c", 9, mods: Mods(M(SkillStat.MaxHp, 100f))));
        Assert.AreEqual(1f, db.Compute(L()).AttackMul, 1e-5f);

        var ab = db.Compute(L("a", "b"));
        Assert.AreEqual(0.25f, ab.attack, 1e-5f);          // +10 % et +15 % s'additionnent
        Assert.AreEqual(1.25f, ab.AttackMul, 1e-5f);
        Assert.AreEqual(30f, ab.maxHp, 1e-5f);

        Assert.AreEqual(130f, db.Compute(L("a", "b", "c")).maxHp, 1e-5f);
        Assert.AreEqual(100f, db.Compute(L("c")).maxHp, 1e-5f);
    }

    [Test]
    public void Compute_HandlesEveryStat()
    {
        var db = Db(Skill("all", 1, mods: new[]
        {
            M(SkillStat.AttackPower, 0.1f), M(SkillStat.MoveSpeed, 0.2f), M(SkillStat.MaxHp, 10f), M(SkillStat.MaxTp, 20f),
            M(SkillStat.TpRegen, 0.5f), M(SkillStat.ExpGain, 0.3f), M(SkillStat.OverlimitGain, 0.4f), M(SkillStat.OverlimitDuration, 3f),
            M(SkillStat.Defense, 7f)
        }));
        var b = db.Compute(L("all"));
        Assert.AreEqual(1.1f, b.AttackMul, 1e-5f);
        Assert.AreEqual(1.2f, b.SpeedMul, 1e-5f);
        Assert.AreEqual(10f, b.maxHp);
        Assert.AreEqual(20f, b.maxTp);
        Assert.AreEqual(0.5f, b.tpRegen);
        Assert.AreEqual(1.3f, b.ExpMul, 1e-5f);
        Assert.AreEqual(1.4f, b.OverlimitMul, 1e-5f);
        Assert.AreEqual(3f, b.overlimitDuration);
        Assert.AreEqual(7f, b.defense);
    }

    [Test]
    public void Multipliers_NeverGoNegative()
    {
        var b = new SkillBonuses();
        b.Add(M(SkillStat.AttackPower, -5f));
        b.Add(M(SkillStat.ExpGain, -5f));
        Assert.Greater(b.AttackMul, 0f);
        Assert.AreEqual(0f, b.ExpMul);
    }

    [Test]
    public void EffectiveCost_TreatsZeroAsOne()
    {
        Assert.AreEqual(1, Skill("z", 1, cost: 0).EffectiveCost);
        Assert.AreEqual(3, Skill("t", 1, cost: 3).EffectiveCost);
    }

    [Test]
    public void ForOwner_FiltersAndSortsByLevel()
    {
        var db = Db(Skill("k9", 9, ArteOwner.Knight), Skill("h3", 3, ArteOwner.Hero), Skill("any5", 5), Skill("k2", 2, ArteOwner.Knight));
        var res = new List<SkillData>();
        db.ForOwner(ArteOwner.Knight, res);
        Assert.AreEqual(3, res.Count);
        Assert.AreEqual("k2", res[0].id);
        Assert.AreEqual("any5", res[1].id);
        Assert.AreEqual("k9", res[2].id);
    }

    [Test]
    public void NewlyAvailable_ReturnsOnlyTheRangeForTheOwner()
    {
        var db = Db(Skill("l2", 2, ArteOwner.Hero), Skill("l5", 5, ArteOwner.Hero), Skill("l9", 9, ArteOwner.Hero), Skill("m5", 5, ArteOwner.Mage));
        var res = new List<SkillData>();
        db.NewlyAvailable(ArteOwner.Hero, 2, 9, res);
        Assert.AreEqual(2, res.Count);
        Assert.AreEqual("l5", res[0].id);
        Assert.AreEqual("l9", res[1].id);
    }

    [Test]
    public void Validate_FlagsDuplicateIdsAndEmptyModifiers()
    {
        var db = Db(Skill("dup", 2, mods: Mods(M(SkillStat.MaxHp, 1f))), Skill("dup", 3, mods: Mods(M(SkillStat.MaxHp, 1f))), Skill("vide", 4));
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems));
        Assert.IsTrue(problems.Exists(p => p.Contains("en double")));
        Assert.IsTrue(problems.Exists(p => p.Contains("aucun modificateur")));
    }

    [Test]
    public void Validate_FlagsBadPrerequisites()
    {
        var db = Db(Skill("self", 3, requires: "self", mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("missing", 3, requires: "nope", mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("hi", 10, mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("low", 4, requires: "hi", mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("mageSkill", 2, ArteOwner.Mage, mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("heroNeedsMage", 5, ArteOwner.Hero, requires: "mageSkill", mods: Mods(M(SkillStat.MaxHp, 1f))));
        var problems = new List<string>();
        db.Validate(problems);
        Assert.IsTrue(problems.Exists(p => p.Contains("se requiert lui-même")));
        Assert.IsTrue(problems.Exists(p => p.Contains("introuvable")));
        Assert.IsTrue(problems.Exists(p => p.Contains("niveau plus élevé")));
        Assert.IsTrue(problems.Exists(p => p.Contains("autre personnage")));
    }

    [Test]
    public void Validate_AcceptsCoherentSkills()
    {
        var problems = new List<string>();
        var db = Db(Skill("root", 2, ArteOwner.Hero, mods: Mods(M(SkillStat.MaxHp, 1f))),
                    Skill("child", 6, ArteOwner.Hero, 2, "root", M(SkillStat.MaxHp, 1f)));
        Assert.IsTrue(db.Validate(problems), string.Join("\n", problems));
    }
}
