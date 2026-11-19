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

    SkillData Skill(string id, int level, params SkillModifier[] mods)
    {
        var s = ScriptableObject.CreateInstance<SkillData>();
        s.id = id; s.displayName = id; s.unlockLevel = level; s.modifiers = mods;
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

    [Test]
    public void Compute_SumsUnlockedSkillsOnly()
    {
        var db = Db(Skill("a", 2, M(SkillStat.AttackPower, 0.10f)),
                    Skill("b", 5, M(SkillStat.AttackPower, 0.15f), M(SkillStat.MaxHp, 30f)),
                    Skill("c", 9, M(SkillStat.MaxHp, 100f)));
        var at1 = db.Compute(1);
        Assert.AreEqual(0f, at1.attack);
        Assert.AreEqual(1f, at1.AttackMul, 1e-5f);

        var at5 = db.Compute(5);
        Assert.AreEqual(0.25f, at5.attack, 1e-5f);        // +10 % et +15 % s'additionnent
        Assert.AreEqual(1.25f, at5.AttackMul, 1e-5f);
        Assert.AreEqual(30f, at5.maxHp, 1e-5f);

        Assert.AreEqual(130f, db.Compute(9).maxHp, 1e-5f);
    }

    [Test]
    public void Compute_HandlesEveryStat()
    {
        var db = Db(Skill("all", 1,
            M(SkillStat.AttackPower, 0.1f), M(SkillStat.MoveSpeed, 0.2f), M(SkillStat.MaxHp, 10f), M(SkillStat.MaxTp, 20f),
            M(SkillStat.TpRegen, 0.5f), M(SkillStat.ExpGain, 0.3f), M(SkillStat.OverlimitGain, 0.4f), M(SkillStat.OverlimitDuration, 3f)));
        var b = db.Compute(1);
        Assert.AreEqual(1.1f, b.AttackMul, 1e-5f);
        Assert.AreEqual(1.2f, b.SpeedMul, 1e-5f);
        Assert.AreEqual(10f, b.maxHp);
        Assert.AreEqual(20f, b.maxTp);
        Assert.AreEqual(0.5f, b.tpRegen);
        Assert.AreEqual(1.3f, b.ExpMul, 1e-5f);
        Assert.AreEqual(1.4f, b.OverlimitMul, 1e-5f);
        Assert.AreEqual(3f, b.overlimitDuration);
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
    public void NewlyUnlocked_ReturnsOnlyTheRange()
    {
        var db = Db(Skill("l2", 2, M(SkillStat.MaxHp, 1f)), Skill("l5", 5, M(SkillStat.MaxHp, 1f)), Skill("l9", 9, M(SkillStat.MaxHp, 1f)));
        var res = new List<SkillData>();
        db.NewlyUnlocked(2, 9, res);
        Assert.AreEqual(2, res.Count);
        Assert.AreEqual("l5", res[0].id);
        Assert.AreEqual("l9", res[1].id);
    }

    [Test]
    public void Validate_FlagsDuplicateIdsAndEmptyModifiers()
    {
        var db = Db(Skill("dup", 2, M(SkillStat.MaxHp, 1f)), Skill("dup", 3, M(SkillStat.MaxHp, 1f)), Skill("vide", 4));
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems));
        Assert.IsTrue(problems.Exists(p => p.Contains("en double")));
        Assert.IsTrue(problems.Exists(p => p.Contains("aucun modificateur")));
    }

    [Test]
    public void Validate_AcceptsCoherentSkills()
    {
        var problems = new List<string>();
        Assert.IsTrue(Db(Skill("ok", 2, M(SkillStat.MaxHp, 1f))).Validate(problems), string.Join("\n", problems));
    }
}
