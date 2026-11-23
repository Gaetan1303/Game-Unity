using System;
using System.Collections.Generic;

/// <summary>État d'un personnage : niveau, expérience, points de compétence, compétences apprises, équipement porté.</summary>
[Serializable]
public class CharacterState
{
    public string id;
    public int level = 1;
    public int exp;
    public int skillPoints;
    public List<string> skills = new List<string>();
    public string weapon, armor, accessory;

    public string GetSlot(ItemType slot)
    {
        switch (slot)
        {
            case ItemType.Weapon: return weapon;
            case ItemType.Armor: return armor;
            case ItemType.Accessory: return accessory;
            default: return null;
        }
    }

    public void SetSlot(ItemType slot, string itemId)
    {
        switch (slot)
        {
            case ItemType.Weapon: weapon = itemId; break;
            case ItemType.Armor: armor = itemId; break;
            case ItemType.Accessory: accessory = itemId; break;
        }
    }
}

[Serializable]
public class InventoryEntry
{
    public string id;
    public int count;
}

/// <summary>Tout ce qui est sauvegardé : groupe, inventaire, argent, mondes conquis.</summary>
[Serializable]
public class PartyData
{
    public int version = 1;
    public List<CharacterState> members = new List<CharacterState>();
    public List<InventoryEntry> inventory = new List<InventoryEntry>();
    public int gald;
    public List<string> conquered = new List<string>();
}
