using System.Collections.Generic;
using UnityEngine;

/// <summary>Fiche d'un personnage jouable (héros ou allié) : identité, statistiques de base et croissance, équipement de départ.</summary>
[CreateAssetMenu(menuName = "Jeu/Personnage", fileName = "NouveauPersonnage")]
public class CharacterData : ScriptableObject
{
    [Header("Identité")]
    [Tooltip("Identifiant unique et stable (ex. hero, knight). Sert aux sauvegardes.")]
    public string id;
    [Tooltip("Lien avec la bibliothèque d'artes et de skills.")]
    public ArteOwner owner = ArteOwner.Any;
    public string displayName = "Personnage";
    public string title;
    [TextArea] public string bio;
    [Tooltip("Chemin sous Resources/Sprites du portrait de la fiche (ex. Hero/idle_0, Allies/knight).")]
    public string portrait;

    [Header("Progression")]
    public int startLevel = 1;
    [Tooltip("Statistiques au niveau 1.")]
    public StatBlock baseStats = new StatBlock(200f, 100f, 100f, 10f, 100f);
    [Tooltip("Gain par niveau.")]
    public StatBlock growth = new StatBlock(25f, 6f, 8f, 2f, 0f);
    public bool startsInParty = true;

    [Header("Équipement de départ (ids d'objets)")]
    public string startWeapon;
    public string startArmor;
    public string startAccessory;

    public StatBlock StatsAtLevel(int level) { return baseStats + growth * Mathf.Max(0, level - 1); }
}
