using System.Collections.Generic;
using UnityEngine;

// L'ordre Weapon, Armor, Accessory est utilisé comme index d'emplacement (0, 1, 2) : ne pas le changer.
public enum ItemType { Weapon, Armor, Accessory, Consumable, Key }

/// <summary>Objet : équipement (arme, armure, accessoire) ou consommable.</summary>
[CreateAssetMenu(menuName = "Jeu/Objet", fileName = "NouvelObjet")]
public class ItemData : ScriptableObject
{
    [Tooltip("Identifiant unique et stable (ex. w_hero_2).")]
    public string id;
    public string displayName = "Objet";
    [TextArea] public string description;
    public ItemType type = ItemType.Accessory;
    [Tooltip("Prix d'achat en gald (0 = introuvable en boutique). Revente = moitié.")]
    public int price;
    [Tooltip("Niveau minimum du personnage pour l'équiper.")]
    public int requiredLevel = 1;
    [Tooltip("Personnages autorisés (vide = tous).")]
    public ArteOwner[] allowedOwners = new ArteOwner[0];
    [Tooltip("Bonus de statistiques (équipement).")]
    public StatBlock stats;
    [Tooltip("Bonus spéciaux (équipement) : expérience, Overlimit, régénération de TP...")]
    public SkillModifier[] bonuses = new SkillModifier[0];
    [Range(0f, 1f), Tooltip("Consommable : part des PV max rendue.")]
    public float healPercent;

    public bool IsEquipment { get { return type == ItemType.Weapon || type == ItemType.Armor || type == ItemType.Accessory; } }
    public int SellPrice { get { return Mathf.Max(0, price / 2); } }

    public bool CanBeUsedBy(ArteOwner who)
    {
        if (allowedOwners == null || allowedOwners.Length == 0) return true;
        foreach (var o in allowedOwners) if (o == who) return true;
        return false;
    }
}
