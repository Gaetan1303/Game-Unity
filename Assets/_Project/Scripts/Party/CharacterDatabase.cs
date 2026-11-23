using System.Collections.Generic;
using UnityEngine;

/// <summary>Base des personnages (Resources/CharacterDatabase.asset, générée par le menu Jeu).</summary>
[CreateAssetMenu(menuName = "Jeu/Base des personnages", fileName = "CharacterDatabase")]
public class CharacterDatabase : ScriptableObject
{
    public const string ResourceName = "CharacterDatabase";

    public CharacterData[] characters = new CharacterData[0];

    static CharacterDatabase instance;

    public static CharacterDatabase Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<CharacterDatabase>(ResourceName);
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }

    public CharacterData Get(string id)
    {
        if (string.IsNullOrEmpty(id) || characters == null) return null;
        foreach (var c in characters) if (c != null && c.id == id) return c;
        return null;
    }

    public CharacterData ByOwner(ArteOwner owner)
    {
        if (characters == null || owner == ArteOwner.Any) return null;
        foreach (var c in characters) if (c != null && c.owner == owner) return c;
        return null;
    }

    /// <summary>Base minimale en mémoire (héros seul) si la bibliothèque n'a pas encore été générée : le jeu reste jouable.</summary>
    public static CharacterDatabase CreateFallback()
    {
        var hero = CreateInstance<CharacterData>();
        hero.id = "hero"; hero.owner = ArteOwner.Hero; hero.displayName = "Vilain"; hero.title = "Seigneur déchu";
        hero.portrait = "Hero/idle_0";
        hero.hideFlags = HideFlags.DontSave;
        var db = CreateInstance<CharacterDatabase>();
        db.characters = new[] { hero };
        db.hideFlags = HideFlags.DontSave;
        return db;
    }

    public bool Validate(List<string> problems, ItemDatabase items)
    {
        int before = problems.Count;
        if (characters == null || characters.Length == 0) { problems.Add("Aucun personnage dans la base."); return false; }
        var ids = new HashSet<string>();
        var owners = new HashSet<ArteOwner>();
        for (int i = 0; i < characters.Length; i++)
        {
            var c = characters[i];
            if (c == null) { problems.Add($"Personnage n°{i} vide."); continue; }
            string n = string.IsNullOrEmpty(c.displayName) ? c.name : c.displayName;
            if (string.IsNullOrEmpty(c.id)) problems.Add($"{n} : id vide.");
            else if (!ids.Add(c.id)) problems.Add($"{n} : id « {c.id} » en double.");
            if (c.owner == ArteOwner.Any) problems.Add($"{n} : owner = Any (pas de lien avec les artes / skills).");
            else if (!owners.Add(c.owner)) problems.Add($"{n} : le propriétaire {c.owner} est déjà utilisé par un autre personnage.");
            if (c.startLevel < 1) problems.Add($"{n} : startLevel < 1.");
            if (c.baseStats.hp <= 0f) problems.Add($"{n} : PV de base <= 0.");
            if (c.baseStats.atk <= 0f || c.baseStats.spd <= 0f) problems.Add($"{n} : ATK ou VIT de base <= 0.");

            if (items == null) continue;
            CheckStart(problems, items, c, n, c.startWeapon, ItemType.Weapon);
            CheckStart(problems, items, c, n, c.startArmor, ItemType.Armor);
            CheckStart(problems, items, c, n, c.startAccessory, ItemType.Accessory);
        }
        return problems.Count == before;
    }

    static void CheckStart(List<string> problems, ItemDatabase items, CharacterData c, string n, string itemId, ItemType slot)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        var it = items.Get(itemId);
        if (it == null) problems.Add($"{n} : équipement de départ « {itemId} » introuvable.");
        else if (it.type != slot) problems.Add($"{n} : « {it.displayName} » n'est pas du type {slot}.");
        else if (!it.CanBeUsedBy(c.owner)) problems.Add($"{n} : « {it.displayName} » ne convient pas à ce personnage.");
        else if (it.requiredLevel > c.startLevel) problems.Add($"{n} : « {it.displayName} » demande le niveau {it.requiredLevel}.");
    }
}
