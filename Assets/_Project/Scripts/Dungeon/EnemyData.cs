using UnityEngine;

/// <summary>Fiche d'un type d'ennemi : le donjon (et plus tard les autres zones) fabrique les ennemis à partir de ces données.</summary>
[CreateAssetMenu(menuName = "Jeu/Ennemi", fileName = "NouvelEnnemi")]
public class EnemyData : ScriptableObject
{
    [Tooltip("Identifiant unique et stable (ex. slime).")]
    public string id;
    public string displayName = "Ennemi";
    [Tooltip("Fichier de Resources/Sprites/Enemies (slime, bat, spider, cultist, imp, ghost, scorpion, rat, brute, brute_boss).")]
    public string sprite = "slime";

    [Header("Combat")]
    public float hp = 40f;
    public float speed = 2.5f;
    public float damage = 6f;
    public float poise = 18f;
    public float windup = 0.45f;
    public float attackCooldown = 1.6f;
    [Tooltip("Hauteur de vol stationnaire (chauve-souris, fantôme).")]
    public float hover;
    [Tooltip("walk_waddle | walk_hop | walk_scuttle | walk_flap | walk_stomp")]
    public string walkClip = "walk_waddle";
    public string idleClip = "idle";

    [Header("Rôle")]
    [Tooltip("Plus le palier est élevé, plus l'ennemi n'apparaît que loin dans le donjon.")]
    public int tier = 1;
    public bool boss;
    [Tooltip("Boss : toutes les 3 attaques, onde de choc de zone.")]
    public bool bossSlam;
    public bool superArmor;

    [Header("Récompenses (somme sur la salle)")]
    public int exp = 10;
    public int gald = 15;
}
