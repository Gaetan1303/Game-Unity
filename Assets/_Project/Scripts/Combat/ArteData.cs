using UnityEngine;

public enum ArteKind { GroundWave, AreaAtTarget, Melee, Launcher, Projectile, Strike, Heal }

/// <summary>À qui appartient l'arte dans la bibliothèque (Any = hors catalogue / arte libre).</summary>
public enum ArteOwner { Any, Hero, Knight, Mage, Healer }

/// <summary>Élément de l'arte (pour l'instant informatif / visuel ; prévu pour les résistances et faiblesses).</summary>
public enum ArteElement { None, Dark, Light, Fire, Ice, Thunder, Wind, Earth }

[CreateAssetMenu(menuName = "Jeu/Arte", fileName = "NouvelArte")]
public class ArteData : ScriptableObject
{
    public string displayName = "Arte";
    [TextArea] public string description;
    public ArteKind kind = ArteKind.GroundWave;

    [Header("Bibliothèque")]
    [Tooltip("Identifiant unique et stable (ex. hero_croc_1). Sert aux sauvegardes et à ArteDatabase.Get.")]
    public string id;
    public ArteOwner owner = ArteOwner.Any;
    [Tooltip("false = arte standard (J + direction), true = arte technique (K + direction)")]
    public bool technical;
    [Tooltip("Emplacement : Neutral / Forward / Up / Down. Standard + Neutral = attaque normale (pas d'arte).")]
    public ArteDir slot = ArteDir.Neutral;
    [Tooltip("Niveau à partir duquel cet arte remplace le précédent du même emplacement.")]
    public int unlockLevel = 1;
    public ArteElement element;
    [Tooltip("Mystic arte (réservé à l'Overlimit) : exclu de l'équipement automatique, pas encore branché au jeu.")]
    public bool mystic;

    [Header("Coût & rythme")]
    public float tpCost = 8f;
    public float cooldown = 1f;
    public float windup = 0.2f;
    public float recovery = 0.3f;

    [Header("Dégâts")]
    public float damage = 20f;
    public float knockback = 10f;
    public float poise = 25f;       // dégâts d'équilibre (fait vaciller)
    public float launch = 0f;       // > 0 : projette en l'air
    public bool knockdown;
    public int hits = 1;
    public float hitInterval = 0.12f;

    [Header("Portée / zone")]
    public float range = 7f;
    public float radius = 1f;
    public float projectileSpeed = 14f;
    public float blastDelay = 0.5f;
    [Range(0f, 1f)] public float healPercent = 0.35f;
    [Tooltip("Arte de zone (AreaAtTarget) : true = le lanceur reste bloqué jusqu'à la fin de l'impact ; false (défaut) = il reprend la main pendant que la zone se charge.")]
    public bool waitForImpact;

    [Header("Visuel")]
    [Tooltip("Nom d'un sprite de Resources/Sprites/Fx (vide = valeur par défaut selon le type)")]
    public string fxSprite;
    [Tooltip("Clip de hero.json (vide = défaut selon le type : cast_wave, cast_launch, cast_spin, cast_magic...)")]
    public string animClip;
    public Color tint = Color.white;
}
