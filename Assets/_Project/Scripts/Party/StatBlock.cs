using System;

/// <summary>
/// Les 5 statistiques d'un personnage. ATK et VIT sont des pourcentages (100 = normal) ;
/// DEF réduit les dégâts reçus (dégâts x 100 / (100 + DEF)).
/// </summary>
[Serializable]
public struct StatBlock
{
    public float hp, tp, atk, def, spd;

    public StatBlock(float hp, float tp, float atk, float def, float spd)
    {
        this.hp = hp; this.tp = tp; this.atk = atk; this.def = def; this.spd = spd;
    }

    public static StatBlock operator +(StatBlock a, StatBlock b)
    {
        return new StatBlock(a.hp + b.hp, a.tp + b.tp, a.atk + b.atk, a.def + b.def, a.spd + b.spd);
    }

    public static StatBlock operator *(StatBlock a, float k)
    {
        return new StatBlock(a.hp * k, a.tp * k, a.atk * k, a.def * k, a.spd * k);
    }
}
