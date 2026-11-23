using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class CatalogDatabaseTests
{
    readonly List<Object> created = new List<Object>();

    T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); created.Add(o); return o; }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        created.Clear();
    }

    CharacterData Char(string id, ArteOwner owner, string weapon = null)
    {
        var c = Make<CharacterData>();
        c.id = id; c.owner = owner; c.displayName = id; c.startWeapon = weapon;
        return c;
    }

    ItemData Item(string id, ItemType type, ArteOwner[] owners = null, int level = 1, float heal = 0f)
    {
        var it = Make<ItemData>();
        it.id = id; it.displayName = id; it.type = type; it.allowedOwners = owners ?? new ArteOwner[0]; it.requiredLevel = level; it.healPercent = heal;
        return it;
    }

    [Test]
    public void CharacterDatabase_FindsByIdAndOwner()
    {
        var db = Make<CharacterDatabase>();
        var h = Char("hero", ArteOwner.Hero); var k = Char("knight", ArteOwner.Knight);
        db.characters = new[] { h, k };
        Assert.AreSame(k, db.Get("knight"));
        Assert.AreSame(h, db.ByOwner(ArteOwner.Hero));
        Assert.IsNull(db.Get("x"));
        Assert.IsNull(db.ByOwner(ArteOwner.Any));
    }

    [Test]
    public void CharacterDatabase_Fallback_HasAPlayableHero()
    {
        var db = CharacterDatabase.CreateFallback();
        created.Add(db);
        foreach (var c in db.characters) created.Add(c);
        Assert.IsNotNull(db.Get("hero"));
        Assert.AreEqual(ArteOwner.Hero, db.Get("hero").owner);
        var data = PartyModel.NewGame(db);
        Assert.AreEqual(1, data.members.Count);
    }

    [Test]
    public void CharacterDatabase_Validate_FlagsProblems()
    {
        var db = Make<CharacterDatabase>();
        var items = Make<ItemDatabase>();
        items.items = new[] { Item("sword", ItemType.Weapon, new[] { ArteOwner.Knight }, 1), Item("heavy", ItemType.Weapon, null, 9) };
        db.characters = new[]
        {
            Char("dup", ArteOwner.Hero), Char("dup", ArteOwner.Hero),                 // id et propriétaire en double
            Char("", ArteOwner.Any),                                                  // id vide + owner Any
            Char("wrong", ArteOwner.Mage, "sword"),                                   // arme d'un autre personnage
            Char("lowlvl", ArteOwner.Healer, "heavy"),                                // niveau trop élevé au départ
            Char("ghost", ArteOwner.Knight, "absent"),                                // objet introuvable
        };
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems, items));
        Assert.IsTrue(problems.Exists(p => p.Contains("en double")));
        Assert.IsTrue(problems.Exists(p => p.Contains("id vide")));
        Assert.IsTrue(problems.Exists(p => p.Contains("owner = Any")));
        Assert.IsTrue(problems.Exists(p => p.Contains("déjà utilisé")));
        Assert.IsTrue(problems.Exists(p => p.Contains("ne convient pas")));
        Assert.IsTrue(problems.Exists(p => p.Contains("demande le niveau")));
        Assert.IsTrue(problems.Exists(p => p.Contains("introuvable")));
    }

    [Test]
    public void ItemDatabase_ShopStock_OnlySellableItemsSorted()
    {
        var db = Make<ItemDatabase>();
        var cheapArmor = Item("a", ItemType.Armor); cheapArmor.price = 50;
        var weapon = Item("w", ItemType.Weapon); weapon.price = 300;
        var cheapWeapon = Item("w0", ItemType.Weapon); cheapWeapon.price = 100;
        var notForSale = Item("starter", ItemType.Weapon); notForSale.price = 0;
        db.items = new[] { cheapArmor, weapon, notForSale, cheapWeapon };
        var stock = new List<ItemData>();
        db.ShopStock(stock);
        Assert.AreEqual(3, stock.Count);
        Assert.AreEqual("w0", stock[0].id);       // armes d'abord (type), puis par prix
        Assert.AreEqual("w", stock[1].id);
        Assert.AreEqual("a", stock[2].id);
    }

    [Test]
    public void ItemData_OwnerRulesAndSellPrice()
    {
        var any = Item("any", ItemType.Accessory);
        var heroOnly = Item("h", ItemType.Weapon, new[] { ArteOwner.Hero });
        heroOnly.price = 301;
        Assert.IsTrue(any.CanBeUsedBy(ArteOwner.Mage));
        Assert.IsTrue(heroOnly.CanBeUsedBy(ArteOwner.Hero));
        Assert.IsFalse(heroOnly.CanBeUsedBy(ArteOwner.Mage));
        Assert.AreEqual(150, heroOnly.SellPrice);
        Assert.IsTrue(heroOnly.IsEquipment);
        Assert.IsFalse(Item("p", ItemType.Consumable, null, 1, 0.4f).IsEquipment);
    }

    [Test]
    public void ItemDatabase_Validate_FlagsProblems()
    {
        var db = Make<ItemDatabase>();
        var neg = Item("neg", ItemType.Weapon); neg.price = -1;
        var potion = Item("potion", ItemType.Consumable, null, 1, 0f);       // consommable sans effet
        db.items = new[] { Item("dup", ItemType.Armor), Item("dup", ItemType.Armor), Item("", ItemType.Armor), neg, potion };
        var problems = new List<string>();
        Assert.IsFalse(db.Validate(problems));
        Assert.IsTrue(problems.Exists(p => p.Contains("en double")));
        Assert.IsTrue(problems.Exists(p => p.Contains("id vide")));
        Assert.IsTrue(problems.Exists(p => p.Contains("prix négatif")));
        Assert.IsTrue(problems.Exists(p => p.Contains("sans effet")));
    }

    [Test]
    public void StatBlock_Arithmetic()
    {
        var a = new StatBlock(10, 5, 100, 4, 100);
        var b = new StatBlock(1, 2, 3, 4, 5);
        var sum = a + b;
        Assert.AreEqual(11f, sum.hp); Assert.AreEqual(7f, sum.tp); Assert.AreEqual(103f, sum.atk);
        Assert.AreEqual(8f, sum.def); Assert.AreEqual(105f, sum.spd);
        var scaled = b * 2f;
        Assert.AreEqual(2f, scaled.hp); Assert.AreEqual(10f, scaled.spd);
    }
}
