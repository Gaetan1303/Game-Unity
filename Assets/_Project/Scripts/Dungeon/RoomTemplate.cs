using UnityEngine;

public enum RoomType { Start, Combat, Treasure, Rest, Boss }

/// <summary>
/// Directions : 0 Nord (fond de la salle, +Z), 1 Est (+X), 2 Sud (bas de l'écran, -Z), 3 Ouest (-X).
/// </summary>
[System.Flags]
public enum ExitMask { None = 0, North = 1, East = 2, South = 4, West = 8, All = 15 }

/// <summary>Un décor posé à la main : sprite de Resources/Sprites/Env, position dans la salle (X, Z), échelle, collision.</summary>
[System.Serializable]
public struct PropSpec
{
    public string sprite;
    public Vector2 pos;
    public float scale;
    [Tooltip("Bloque le passage.")]
    public bool solid;
}

/// <summary>
/// Salle dessinée à la main : taille, décors, emplacements d'ennemis, point d'intérêt (coffre, fontaine, sortie) et sorties possibles.
/// Le contenu (quels ennemis, quel butin) est tiré au hasard par le générateur ; la forme de la salle, elle, est la vôtre.
/// Coordonnées relatives au centre de la salle : X de -largeur/2 à +largeur/2, Z de -profondeur/2 à +profondeur/2.
/// </summary>
[CreateAssetMenu(menuName = "Jeu/Salle de donjon", fileName = "NouvelleSalle")]
public class RoomTemplate : ScriptableObject
{
    [Tooltip("Identifiant unique et stable.")]
    public string id;
    public string displayName = "Salle";
    public RoomType type = RoomType.Combat;
    [Tooltip("Largeur (X) et profondeur (Z) de la zone jouable, en unités.")]
    public Vector2 size = new Vector2(30f, 14f);
    [Tooltip("Sorties que cette salle sait porter. Une salle n'ouvre que celles dont le plan a besoin ; les autres restent des murs.")]
    public ExitMask exits = ExitMask.All;
    [Tooltip("Poids dans le tirage au sort (plus grand = plus fréquent).")]
    public int weight = 1;

    public PropSpec[] props = new PropSpec[0];
    [Tooltip("Emplacements des ennemis (le premier est celui du boss dans une salle de boss).")]
    public Vector2[] enemySlots = new Vector2[0];
    [Tooltip("Point d'intérêt : coffre (Treasure), fontaine (Rest), sortie du donjon (Start), portail (Boss, au centre si vide).")]
    public Vector2[] featurePoints = new Vector2[0];

    public bool Supports(int dir) { return (exits & (ExitMask)(1 << dir)) != 0; }
    public Vector2 FeaturePoint { get { return featurePoints != null && featurePoints.Length > 0 ? featurePoints[0] : Vector2.zero; } }
}
