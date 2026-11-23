using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PartyModelTests
{
    readonly List<Object> created = new List<Object>();
    CharacterDatabase cdb;
    ItemDatabase idb;
    SkillDatabase sdb;
    PartyModel model;
    CharacterState hero, knight;

    T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); created.Add(o); return o; }

    CharacterData Char(string id, ArteOwner owner, StatBlock b, StatBlock g, string weapon, string armor)
    {
        var c = Make<CharacterData>();
        c.id = id; c.owner = owner; c.displayName = id; c.baseStats = b; c.growth = g; c.startWeapon = weapon; c.startArmor = armor;
        return c;
    }

    ItemData Item(string id, ItemType type, StatBlock stats, int level = 1, ArteOwner[] owners = null, float heal = 0f, params SkillModifier[] bonuses)
    {
        var it = Make<ItemData>();
        it.id = id; it.displayName = id; it.type = type; it.stats = stats; it.requiredLevel = level;
        it.allowedOwners = owners ?? new ArteOwner[0]; it.healPercent = heal; it.bonuses = bonuses; it.price = 100;
        return it;
    }

    SkillData Skill(string id, int level, ArteOwner owner, int cost, string requires, params SkillModifier[] mods)
    {
        var s = Make<SkillData>();
        s.id = id; s.displayName = id; s.unlockLevel = level; s.owner = owner; s.cost = cost; s.requires = requires; s.modifiers = mods;
        return s;
    }

    static SkillModifier M(SkillStat stat, float v) { return new SkillModifier { stat = stat, value = v }; }

    [SetUp]
    public void SetUp()
    {
        cdb = Make<CharacterDatabase>();
        cdb.characters = new[]
        {
            Char("hero", ArteOwner.Hero, new StatBlock(200, 100, 100, 10, 100), new StatBlock(25, 6, 8, 2, 0), "w1", "a1"),
            Char("knight", ArteOwner.Knight, new StatBlock(150, 60, 90, 20, 100), new StatBlock(20, 3, 7, 3, 0), "wk", null),
        };
        idb = Make<ItemDatabase>();
        idb.items = new[]
        {
            Item("w1", ItemType.Weapon, new StatBlock(0, 0, 4, 0, 0), 1, new[] { ArteOwner.Hero }),
            Item("w2", ItemType.Weapon, new StatBlock(0, 0, 12, 0, 0), 5, new[] { ArteOwner.Hero }),
            Item("wk", ItemType.Weapon, new StatBlock(0, 0, 5, 0, 0), 1, new[] { ArteOwner.Knight }),
            Item("a1", ItemType.Armor, new StatBlock(10, 0, 0, 4, 0)),
            Item("ring", ItemType.Accessory, new StatBlock(), 1, null, 0f, M(SkillStat.ExpGain, 0.5f)),
            Item(PartyModel.PotionId, ItemType.Consumable, new StatBlock(), 1, null, 0.4f),
        };
        sdb = Make<SkillDatabase>();
        sdb.skills = new[]
        {
            Skill("atk1", 2, ArteOwner.Hero, 1, null, M(SkillStat.AttackPower, 0.10f)),
            Skill("atk2", 4, ArteOwner.Hero, 2, "atk1", M(SkillStat.AttackPower, 0.20f)),
            Skill("kshield", 2, ArteOwner.Knight, 1, null, M(SkillStat.Defense, 6f)),
        };
        model = new PartyModel(PartyModel.NewGame(cdb), cdb, idb, sdb);
        hero = model.State("hero");
        knight = model.State("knight");
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        created.Clear();
    }

    // ---------------------------------------------------------------- nouvelle partie

    [Test]
    public void NewGame_CreatesMembersGaldAndPotions()
    {
        Assert.AreEqual(2, model.Data.members.Count);
        Assert.AreEqual(PartyModel.StartGald, model.Gald);
        Assert.AreEqual(PartyModel.StartPotions, model.Count(PartyModel.PotionId));
        Assert.AreEqual(1, hero.level);
        Assert.AreEqual(0, hero.skillPoints);
        Assert.AreEqual("w1", hero.weapon);
        Assert.AreEqual("a1", hero.armor);
    }

    [Test]
    public void NewGame_SkipsCharactersNotStartingInParty()
    {
        cdb.characters[1].startsInParty = false;
        var data = PartyModel.NewGame(cdb);
        Assert.AreEqual(1, data.members.Count);
    }

    // ---------------------------------------------------------------- statistiques

    [Test]
    public void Compute_AddsGrowthAndEquipment()
    {
        var s1 = model.Compute(hero);
        Assert.AreEqual(210f, s1.maxHp, 1e-4f);            // 200 + armure 10
        Assert.AreEqual(104f, s1.attack, 1e-4f);           // 100 + arme 4
        Assert.AreEqual(14f, s1.defense, 1e-4f);           // 10 + armure 4
        Assert.AreEqual(1.04f, s1.AttackMul, 1e-4f);

        hero.level = 3;
        var s3 = model.Compute(hero);
        Assert.AreEqual(260f, s3.maxHp, 1e-4f);            // 200 + 2x25 + 10
        Assert.AreEqual(120f, s3.attack, 1e-4f);           // 100 + 2x8 + 4
    }

    [Test]
    public void Compute_AppliesSkillsAndDefense()
    {
        hero.skills.Add("atk1");
        Assert.AreEqual(104f / 100f * 1.10f, model.Compute(hero).AttackMul, 1e-4f);
        knight.skills.Add("kshield");
        var k = model.Compute(knight);
        Assert.AreEqual(26f, k.defense, 1e-4f);            // 20 + 6
        Assert.AreEqual(100f / 126f, k.DamageTakenMul, 1e-4f);
    }

    [Test]
    public void Compute_IgnoresUnknownItems()
    {
        hero.weapon = "n'existe pas";
        Assert.AreEqual(100f, model.Compute(hero).attack, 1e-4f);
    }

    // ---------------------------------------------------------------- équipement

    [Test]
    public void Equip_MovesItemFromInventory_AndSwapsTheOldOne()
    {
        hero.level = 5;
        model.Add("w2");
        string reason;
        Assert.IsTrue(model.Equip(hero, "w2", out reason), reason);
        Assert.AreEqual("w2", hero.weapon);
        Assert.AreEqual(0, model.Count("w2"));
        Assert.AreEqual(1, model.Count("w1"));             // l'ancienne arme retourne dans l'inventaire
    }

    [Test]
    public void Equip_RefusesWrongOwnerLowLevelAndMissingItem()
    {
        string reason;
        model.Add("w2");
        Assert.IsFalse(model.Equip(hero, "w2", out reason));              // niveau 5 requis
        StringAssert.Contains("Niveau 5", reason);

        hero.level = 5;
        model.Add("wk");
        Assert.IsFalse(model.Equip(hero, "wk", out reason));              // arme du chevalier
        StringAssert.Contains("personnage", reason);

        Assert.IsFalse(model.Equip(hero, "ring", out reason));            // absent de l'inventaire
        StringAssert.Contains("inventaire", reason);

        Assert.IsFalse(model.Equip(hero, PartyModel.PotionId, out reason)); // pas un équipement
        Assert.AreEqual("w1", hero.weapon);                                // rien n'a changé
    }

    [Test]
    public void Unequip_ReturnsItemToInventory()
    {
        Assert.IsTrue(model.Unequip(hero, ItemType.Armor));
        Assert.IsNull(hero.armor);
        Assert.AreEqual(1, model.Count("a1"));
        Assert.IsFalse(model.Unequip(hero, ItemType.Armor));              // déjà vide
    }

    [Test]
    public void Preview_DoesNotChangeAnything()
    {
        var before = model.Compute(hero);
        var preview = model.Preview(hero, ItemType.Weapon, "w2");
        Assert.AreEqual(112f, preview.attack, 1e-4f);                      // 100 + 12
        Assert.AreEqual("w1", hero.weapon);
        Assert.AreEqual(before.attack, model.Compute(hero).attack);
        Assert.AreEqual(100f, model.Preview(hero, ItemType.Weapon, null).attack, 1e-4f);   // slot vide
    }

    // ---------------------------------------------------------------- compétences

    [Test]
    public void LearnSkill_RequiresLevelPointsAndPrerequisite()
    {
        var atk1 = sdb.Get("atk1");
        var atk2 = sdb.Get("atk2");
        string reason;

        Assert.IsFalse(model.LearnSkill(hero, atk1, out reason));          // niveau 2 requis
        StringAssert.Contains("Niveau 2", reason);

        hero.level = 4;
        Assert.IsFalse(model.LearnSkill(hero, atk1, out reason));          // aucun point
        StringAssert.Contains("point", reason);

        hero.skillPoints = 3;
        Assert.IsFalse(model.LearnSkill(hero, atk2, out reason));          // prérequis manquant
        StringAssert.Contains("Requiert", reason);

        Assert.IsTrue(model.LearnSkill(hero, atk1, out reason), reason);
        Assert.AreEqual(2, hero.skillPoints);
        Assert.IsFalse(model.LearnSkill(hero, atk1, out reason));          // déjà apprise
        Assert.IsTrue(model.LearnSkill(hero, atk2, out reason), reason);
        Assert.AreEqual(0, hero.skillPoints);
        Assert.AreEqual(2, hero.skills.Count);
    }

    [Test]
    public void LearnSkill_RefusesAnotherCharactersSkill()
    {
        knight.level = 5; knight.skillPoints = 5;
        string reason;
        Assert.IsFalse(model.LearnSkill(knight, sdb.Get("atk1"), out reason));
        StringAssert.Contains("personnage", reason);
    }

    [Test]
    public void RefundSkills_ReturnsSpentPoints()
    {
        hero.level = 4; hero.skillPoints = 3;
        string reason;
        model.LearnSkill(hero, sdb.Get("atk1"), out reason);
        model.LearnSkill(hero, sdb.Get("atk2"), out reason);
        Assert.AreEqual(0, hero.skillPoints);

        Assert.AreEqual(3, model.RefundSkills(hero));
        Assert.AreEqual(3, hero.skillPoints);
        Assert.IsEmpty(hero.skills);
        Assert.AreEqual(100f / 100f * 1.04f, model.Compute(hero).AttackMul, 1e-4f);   // bonus perdus
    }

    [Test]
    public void RespecCost_GrowsWithLevel()
    {
        hero.level = 1; int c1 = model.RespecCost(hero);
        hero.level = 10; int c10 = model.RespecCost(hero);
        Assert.Greater(c10, c1);
    }

    // ---------------------------------------------------------------- expérience

    [Test]
    public void AddExp_LevelsUpAndGivesSkillPoints()
    {
        var events = new List<int>();
        model.LevelUp += (s, lv) => events.Add(lv);
        int gained;
        int need = PartyModel.ExpToNext(1) + PartyModel.ExpToNext(2) + 5;
        int levels = model.AddExp(hero, need, out gained);
        Assert.AreEqual(2, levels);
        Assert.AreEqual(3, hero.level);
        Assert.AreEqual(5, hero.exp);
        Assert.AreEqual(2 * PartyModel.SkillPointsPerLevel, hero.skillPoints);
        CollectionAssert.AreEqual(new[] { 2, 3 }, events);
        Assert.AreEqual(need, gained);
    }

    [Test]
    public void AddExp_AppliesTheExperienceBonus()
    {
        hero.accessory = "ring";                                            // +50 % d'expérience
        int gained;
        model.AddExp(hero, 10, out gained);
        Assert.AreEqual(15, gained);
        Assert.AreEqual(15, hero.exp);
    }

    [Test]
    public void AwardExp_GivesEveryMember_AndReturnsTheHeroShare()
    {
        int levels;
        int gained = model.AwardExp(20, "hero", out levels);
        Assert.AreEqual(20, gained);
        Assert.AreEqual(20, hero.exp);
        Assert.AreEqual(20, knight.exp);
        Assert.AreEqual(0, levels);

        model.AwardExp(PartyModel.ExpToNext(1), "hero", out levels);
        Assert.AreEqual(1, levels);
        Assert.AreEqual(2, knight.level);                                   // tout le groupe progresse
    }

    [Test]
    public void ExpToNext_Formula()
    {
        Assert.AreEqual(70, PartyModel.ExpToNext(1));
        Assert.AreEqual(100, PartyModel.ExpToNext(2));
    }

    // ---------------------------------------------------------------- argent, inventaire, version

    [Test]
    public void SpendAndEarn_AreChecked()
    {
        Assert.IsFalse(model.Spend(PartyModel.StartGald + 1));
        Assert.AreEqual(PartyModel.StartGald, model.Gald);
        Assert.IsTrue(model.Spend(50));
        model.Earn(20);
        Assert.AreEqual(PartyModel.StartGald - 30, model.Gald);
        Assert.IsFalse(model.Spend(-1));
    }

    [Test]
    public void Inventory_AddRemoveCount()
    {
        model.Add("ring", 2);
        Assert.AreEqual(2, model.Count("ring"));
        Assert.IsTrue(model.Remove("ring", 1));
        Assert.IsFalse(model.Remove("ring", 5));
        Assert.IsTrue(model.Remove("ring", 1));
        Assert.AreEqual(0, model.Count("ring"));
        Assert.IsFalse(model.Remove("ring", 1));
    }

    [Test]
    public void Version_IncreasesOnEveryChange()
    {
        int v = model.Version;
        model.Add("ring");
        Assert.Greater(model.Version, v);
        v = model.Version;
        model.Earn(10);
        Assert.Greater(model.Version, v);
    }

    [Test]
    public void SaveData_SurvivesAJsonRoundTrip()
    {
        hero.level = 4; hero.skillPoints = 2; hero.skills.Add("atk1"); hero.weapon = "w2";
        model.Add("ring", 2);
        var copy = JsonUtility.FromJson<PartyData>(JsonUtility.ToJson(model.Data));
        Assert.AreEqual(model.Data.gald, copy.gald);
        Assert.AreEqual(2, copy.members.Count);
        Assert.AreEqual(4, copy.members[0].level);
        Assert.AreEqual("atk1", copy.members[0].skills[0]);
        Assert.AreEqual("w2", copy.members[0].weapon);
        var restored = new PartyModel(copy, cdb, idb, sdb);
        Assert.AreEqual(2, restored.Count("ring"));
        Assert.AreEqual(model.Compute(hero).maxHp, restored.Compute(restored.State("hero")).maxHp, 1e-4f);
    }
}
