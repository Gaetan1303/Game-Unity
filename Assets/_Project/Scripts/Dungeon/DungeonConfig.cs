using System.Collections.Generic;
using UnityEngine;

/// <summary>Réglages d'un donjon : taille, salles disponibles, ennemis, difficulté, butin. Un WorldData peut le référencer.</summary>
[CreateAssetMenu(menuName = "Jeu/Donjon", fileName = "NouveauDonjon")]
public class DungeonConfig : ScriptableObject
{
    public string displayName = "Donjon";
    [Tooltip("0 = graine aléatoire à chaque entrée ; sinon le même donjon à chaque fois.")]
    public int seed;

    [Header("Plan")]
    [Min(5)] public int minRooms = 7;
    [Min(5)] public int maxRooms = 10;
    [Range(0f, 1f), Tooltip("Chance de relier deux salles voisines non reliées (boucles).")]
    public float loopChance = 0.2f;
    public int treasureRooms = 2;
    public int restRooms = 1;
    public RoomTemplate[] templates = new RoomTemplate[0];

    [Header("Ennemis")]
    public EnemyData[] enemyPool = new EnemyData[0];
    public EnemyData boss;
    public int minEnemies = 2;
    public int maxEnemies = 3;
    [Tooltip("Tous les N pas de profondeur, un palier d'ennemis de plus devient possible.")]
    public int depthPerTier = 2;
    [Tooltip("Tous les N pas de profondeur, un ennemi de plus par salle.")]
    public int depthPerExtraEnemy = 3;

    [Header("Difficulté et butin")]
    public float baseDifficulty = 1f;
    [Tooltip("Gain de force (PV et dégâts) par pas de profondeur : 0,06 = +6 %.")]
    public float difficultyPerDepth = 0.06f;
    [Tooltip("Id de l'objet clé qui ouvre la porte du boss (voir ItemDatabase).")]
    public string keyItemId = "key_boss";

    public bool Validate(List<string> problems)
    {
        int before = problems.Count;
        string n = string.IsNullOrEmpty(displayName) ? name : displayName;
        if (minRooms < 5) problems.Add($"{n} : minRooms < 5 (départ, boss, trésor et au moins 2 autres salles).");
        if (maxRooms < minRooms) problems.Add($"{n} : maxRooms < minRooms.");
        if (boss == null) problems.Add($"{n} : aucun boss.");
        if (enemyPool == null || enemyPool.Length == 0) problems.Add($"{n} : réserve d'ennemis vide.");
        else
        {
            bool tier1 = false;
            foreach (var e in enemyPool)
            {
                if (e == null) { problems.Add($"{n} : entrée vide dans la réserve d'ennemis."); continue; }
                if (e.tier <= 1) tier1 = true;
            }
            if (!tier1) problems.Add($"{n} : aucun ennemi de palier 1 (les premières salles seraient vides).");
        }
        if (string.IsNullOrEmpty(keyItemId)) problems.Add($"{n} : keyItemId vide (la porte du boss ne pourrait pas s'ouvrir).");
        if (depthPerTier < 1 || depthPerExtraEnemy < 1) problems.Add($"{n} : depthPerTier et depthPerExtraEnemy doivent être >= 1.");
        if (minEnemies < 1 || maxEnemies < minEnemies) problems.Add($"{n} : minEnemies / maxEnemies incohérents.");

        if (templates == null || templates.Length == 0) { problems.Add($"{n} : aucune salle."); return false; }
        foreach (RoomType t in System.Enum.GetValues(typeof(RoomType)))
        {
            bool any = false, universal = false;
            foreach (var tpl in templates)
            {
                if (tpl == null || tpl.type != t) continue;
                any = true;
                if (tpl.exits == ExitMask.All) universal = true;
            }
            if (!any) problems.Add($"{n} : aucune salle de type {t}.");
            else if (!universal) problems.Add($"{n} : aucune salle {t} avec les 4 sorties (certains plans ne pourraient pas être couverts).");
        }
        foreach (var tpl in templates)
        {
            if (tpl == null) { problems.Add($"{n} : entrée vide dans la liste de salles."); continue; }
            string tn = string.IsNullOrEmpty(tpl.displayName) ? tpl.name : tpl.displayName;
            if (tpl.size.x < 14f || tpl.size.y < 8f) problems.Add($"{tn} : salle trop petite (min 14 x 8).");
            if ((tpl.type == RoomType.Combat || tpl.type == RoomType.Boss) && (tpl.enemySlots == null || tpl.enemySlots.Length == 0))
                problems.Add($"{tn} : salle de combat sans emplacement d'ennemi.");
            if ((tpl.type == RoomType.Treasure || tpl.type == RoomType.Rest || tpl.type == RoomType.Start) && (tpl.featurePoints == null || tpl.featurePoints.Length == 0))
                problems.Add($"{tn} : aucun point d'intérêt (coffre / fontaine / sortie).");
            float hx = tpl.size.x * 0.5f, hz = tpl.size.y * 0.5f;
            if (tpl.enemySlots != null) foreach (var s in tpl.enemySlots) if (Mathf.Abs(s.x) > hx || Mathf.Abs(s.y) > hz) problems.Add($"{tn} : un emplacement d'ennemi est hors de la salle.");
            if (tpl.featurePoints != null) foreach (var s in tpl.featurePoints) if (Mathf.Abs(s.x) > hx || Mathf.Abs(s.y) > hz) problems.Add($"{tn} : un point d'intérêt est hors de la salle.");
            if (tpl.props != null) foreach (var p in tpl.props) if (Mathf.Abs(p.pos.x) > hx || Mathf.Abs(p.pos.y) > hz) problems.Add($"{tn} : le décor « {p.sprite} » est hors de la salle.");
        }
        return problems.Count == before;
    }
}
