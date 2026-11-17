/// <summary>Constantes de réglage du combat, regroupées au même endroit (avant : nombres magiques éparpillés).</summary>
public static class CombatTuning
{
    /// <summary>Une garde déclenchée moins de X secondes avant le coup = garde parfaite.</summary>
    public const float PerfectGuardWindow = 0.18f;
    /// <summary>Part des dégâts qui passe pendant une garde normale (0,2 = -80 %).</summary>
    public const float GuardDamageFactor = 0.2f;
    /// <summary>Fenêtre d'annulation (enchaîner un arte) ouverte par un coup du héros qui touche.</summary>
    public const float CancelWindow = 0.5f;
    /// <summary>Délai sans coup avant que le compteur de combo retombe.</summary>
    public const float ComboWindow = 2.2f;
    /// <summary>Délai sans coup avant que l'équilibre (poise) se régénère.</summary>
    public const float PoiseRegenDelay = 1.8f;
    /// <summary>Portée du soin de groupe.</summary>
    public const float HealRange = 14f;
    /// <summary>Tolérance verticale des zones de dégâts 2,5D.</summary>
    public const float VerticalTolerance = 2.6f;
}

/// <summary>Physique commune aux acteurs (héros, alliés, ennemis).</summary>
public static class ActorPhysics
{
    public const float Gravity = -25f;
}
