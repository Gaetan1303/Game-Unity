using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ArteDatabaseTests
{
    readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        created.Clear();
    }

    ArteData Make(string id, ArteOwner owner, bool technical, ArteDir slot, int level, ArteKind kind = ArteKind.Launcher, bool mystic = false)
    {
        var a = ScriptableObject.CreateInstance<ArteData>();
        a.id = id; a.displayName = id; a.owner = owner; a.technical = technical; a.slot = slot;
        a.unlockLevel = level; a.kind = kind; a.mystic = mystic;
        created.Add(a);
        return a;
    }

    ArteDatabase Db(params ArteData[] artes)
    {
        var db = ScriptableObject.CreateInstance<ArteDatabase>();
        db.artes = artes;
        created.Add(db);
        return db;
    }

    [Test]
    public void Best_PicksHighestUnlockedLevel()
    {
        var a1 = Make("c1", ArteOwner.Hero, false, ArteDir.Forward, 1);
        var a2 = Make("c2", ArteOwner.Hero, false, ArteDir.Forward, 6);
        var a3 = Make("c3", ArteOwner.Hero, false, ArteDir.Forward, 12);
        var db = Db(a3, a1, a2);                       // ordre volontairement mélangé
        Assert.AreSame(a1, db.Best(ArteOwner.Hero, false, ArteDir.Forward, 1));
        Assert.AreSame(a1, db.Best(ArteOwner.Hero, false, ArteDir.Forward, 5));
        Assert.AreSame(a2, db.Best(ArteOwner.Hero, false, ArteDir.Forward, 6));
        Assert.AreSame(a3, db.Best(ArteOwner.Hero, false, ArteDir.Forward, 99));
    }

    [Test]
    public void Best_IgnoresOtherOwnerTypeAndSlot()
    {
        var db = Db(Make("a", ArteOwner.Mage, false, ArteDir.Forward, 1),
                    Make("b", ArteOwner.Hero, true, ArteDir.Forward, 1),
                    Make("c", ArteOwner.Hero, false, ArteDir.Up, 1));
        Assert.IsNull(db.Best(ArteOwner.Hero, false, ArteDir.Forward, 50));
    }

    [Test]
    public void Best_ExcludesMysticArts_AndLockedOnes()
    {
        var db = Db(Make("m", ArteOwner.Hero, false, ArteDir.Neutral, 1, mystic: true),
                    Make("late", ArteOwner.Hero, false, ArteDir.Down, 5));
        Assert.IsNull(db.Best(ArteOwner.Hero, false, ArteDir.Neutral, 99));
        Assert.IsNull(db.Best(ArteOwner.Hero, false, ArteDir.Down, 4));
    }

    [Test]
    public void FillLoadout_FillsSlots_AndKeepsManualOnes()
    {
        var manual = Make("manual", ArteOwner.Any, false, ArteDir.Neutral, 1);
        var fwd = Make("fwd", ArteOwner.Hero, false, ArteDir.Forward, 1);
        var tech = Make("tech", ArteOwner.Hero, true, ArteDir.Down, 1);
        var db = Db(fwd, tech);

        var std = new ArteData[ArteDatabase.SlotCount];
        var tch = new ArteData[ArteDatabase.SlotCount];
        std[0] = manual;                                // aucun arte « standard neutre » dans la base : doit rester

        Assert.IsTrue(db.FillLoadout(ArteOwner.Hero, 1, std, tch));
        Assert.AreSame(manual, std[0]);
        Assert.AreSame(fwd, std[(int)ArteDir.Forward]);
        Assert.AreSame(tech, tch[(int)ArteDir.Down]);
        Assert.IsFalse(db.FillLoadout(ArteOwner.Hero, 1, std, tch));   // rien à changer la 2e fois
    }

    [Test]
    public void FillLoadout_UpgradesWhenLevelIncreases()
    {
        var a1 = Make("c1", ArteOwner.Hero, false, ArteDir.Up, 1);
        var a2 = Make("c2", ArteOwner.Hero, false, ArteDir.Up, 7);
        var db = Db(a1, a2);
        var std = new ArteData[ArteDatabase.SlotCount];
        db.FillLoadout(ArteOwner.Hero, 6, std, null);
        Assert.AreSame(a1, std[(int)ArteDir.Up]);
        Assert.IsTrue(db.FillLoadout(ArteOwner.Hero, 7, std, null));
        Assert.AreSame(a2, std[(int)ArteDir.Up]);
    }

    [Test]
    public void NewlyUnlocked_ReturnsOnlyTheRangeAndNotMystic()
    {
        var db = Db(Make("l1", ArteOwner.Hero, false, ArteDir.Forward, 1),
                    Make("l6", ArteOwner.Hero, false, ArteDir.Forward, 6),
                    Make("l12", ArteOwner.Hero, false, ArteDir.Forward, 12),
                    Make("l20", ArteOwner.Hero, false, ArteDir.Forward, 20),
                    Make("mys", ArteOwner.Hero, false, ArteDir.Neutral, 8, mystic: true),
                    Make("other", ArteOwner.Mage, true, ArteDir.Neutral, 8));
        var res = new List<ArteData>();
        db.NewlyUnlocked(ArteOwner.Hero, 5, 12, res);
        Assert.AreEqual(2, res.Count);
        Assert.AreEqual("l6", res[0].id);
        Assert.AreEqual("l12", res[1].id);
    }

    [Test]
    public void Get_FindsById()
    {
        var a = Make("hero_x", ArteOwner.Hero, false, ArteDir.Up, 1);
        var db = Db(a);
        Assert.AreSame(a, db.Get("hero_x"));
        Assert.IsNull(db.Get("absent"));
        Assert.IsNull(db.Get(null));
    }

    // ---------------------------------------------------------------- Validate

    static bool Has(List<string> problems, string fragment) { return problems.Exists(p => p.Contains(fragment)); }

    [Test]
    public void Validate_AcceptsACoherentLibrary()
    {
        var db = Db(Make("a1", ArteOwner.Hero, false, ArteDir.Forward, 1),
                    Make("a2", ArteOwner.Hero, false, ArteDir.Forward, 6),
                    Make("b1", ArteOwner.Hero, true, ArteDir.Neutral, 1, ArteKind.AreaAtTarget));
        var problems = new List<string>();
        Assert.IsTrue(db.Validate(problems), string.Join("\n", problems));
        Assert.IsEmpty(problems);
    }

    [Test]
    public void Validate_FlagsDuplicateAndEmptyIds()
    {
        var db = Db(Make("dup", ArteOwner.Any, false, ArteDir.Neutral, 1),
                    Make("dup", ArteOwner.Any, false, ArteDir.Neutral, 1),
                    Make("", ArteOwner.Any, false, ArteDir.Neutral, 1));
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems));
        Assert.IsTrue(Has(problems, "en double"));
        Assert.IsTrue(Has(problems, "id vide"));
    }

    [Test]
    public void Validate_FlagsTwoArtesSameSlotSameLevel()
    {
        var db = Db(Make("x1", ArteOwner.Hero, false, ArteDir.Up, 1), Make("x2", ArteOwner.Hero, false, ArteDir.Up, 1));
        var problems = new List<string>();
        db.Validate(problems);
        Assert.IsTrue(Has(problems, "même niveau de déblocage"));
    }

    [Test]
    public void Validate_FlagsStandardNeutralSlot()
    {
        var db = Db(Make("x", ArteOwner.Hero, false, ArteDir.Neutral, 1));
        var problems = new List<string>();
        db.Validate(problems);
        Assert.IsTrue(Has(problems, "attaque normale"));
    }

    [Test]
    public void Validate_FlagsChainWithoutLevelOne()
    {
        var db = Db(Make("late", ArteOwner.Knight, false, ArteDir.Forward, 7));
        var problems = new List<string>();
        db.Validate(problems);
        Assert.IsTrue(Has(problems, "aucun arte disponible au niveau 1"));
    }

    [Test]
    public void Validate_FlagsKindSpecificProblems()
    {
        var melee = Make("m", ArteOwner.Any, false, ArteDir.Neutral, 1, ArteKind.Melee); melee.hits = 0;
        var heal = Make("h", ArteOwner.Any, false, ArteDir.Neutral, 1, ArteKind.Heal); heal.healPercent = 0f;
        var proj = Make("p", ArteOwner.Any, false, ArteDir.Neutral, 1, ArteKind.Projectile); proj.projectileSpeed = 0f;
        var problems = new List<string>();
        Db(melee, heal, proj).Validate(problems);
        Assert.IsTrue(Has(problems, "hits < 1"));
        Assert.IsTrue(Has(problems, "healPercent"));
        Assert.IsTrue(Has(problems, "projectileSpeed"));
    }

    [Test]
    public void Validate_FlagsNullEntries()
    {
        var db = Db(Make("ok", ArteOwner.Any, false, ArteDir.Neutral, 1), null);
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems));
        Assert.IsTrue(Has(problems, "vide"));
    }
}
