#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Catalogue de départ : tous les artes et skills passifs du jeu, générés en assets (ScriptableObject) + les deux bases
/// (Resources/ArteDatabase.asset, Resources/SkillDatabase.asset) lues par le jeu.
///
/// Règles : un asset existant n'est JAMAIS écrasé (vos réglages d'équilibrage restent), seules ses métadonnées de catalogue
/// (id, propriétaire, emplacement, niveau...) sont resynchronisées. « Réinitialiser » remet aussi les valeurs de jeu par défaut.
/// Pour ajouter un arte : copier une ligne A(...) ci-dessous (ou créer l'asset à la main : menu Create > Jeu > Arte, puis relancer le menu 1).
/// Les artes d'un même emplacement (propriétaire + standard/technique + direction) sont des évolutions : le plus haut niveau débloqué gagne.
/// </summary>
public static class LibraryCatalog
{
    public const string ArteFolder = "Assets/_Project/ScriptableObjects/Artes";
    public const string SkillFolder = "Assets/_Project/ScriptableObjects/Skills";
    public const string CharacterFolder = "Assets/_Project/ScriptableObjects/Characters";
    public const string ItemFolder = "Assets/_Project/ScriptableObjects/Items";
    const string ResourcesFolder = "Assets/_Project/Resources";

    // ------------------------------------------------------------------ définitions

    sealed class ArteDef
    {
        public string file, id;
        public ArteOwner owner; public bool technical; public ArteDir slot; public int level;
        public ArteElement element; public bool mystic;
        public System.Action<ArteData> fill;
    }

    sealed class SkillDef
    {
        public string file, id, name, description, requires;
        public ArteOwner owner; public int level, cost;
        public SkillModifier[] mods;
    }

    sealed class ItemDef
    {
        public string file, id, name, description;
        public ItemType type; public int price, level; public ArteOwner[] owners;
        public StatBlock stats; public SkillModifier[] bonuses; public float heal;
    }

    sealed class CharDef
    {
        public string file, id, name, title, bio, portrait, weapon, armor, accessory;
        public ArteOwner owner; public StatBlock baseStats, growth;
    }

    static ArteDef A(string file, string id, ArteOwner owner, bool technical, ArteDir slot, int level,
                     ArteElement element, System.Action<ArteData> fill, bool mystic = false)
    {
        return new ArteDef { file = file, id = id, owner = owner, technical = technical, slot = slot, level = level,
                             element = element, mystic = mystic, fill = fill };
    }

    static SkillDef S(string file, string id, string name, ArteOwner owner, int level, int cost, string requires,
                      string desc, params SkillModifier[] mods)
    {
        return new SkillDef { file = file, id = id, name = name, owner = owner, level = level, cost = cost, requires = requires,
                              description = desc, mods = mods };
    }

    static StatBlock St(float hp = 0f, float tp = 0f, float atk = 0f, float def = 0f, float spd = 0f) { return new StatBlock(hp, tp, atk, def, spd); }

    static ArteOwner[] Own(params ArteOwner[] o) { return o; }

    static ItemDef I(string file, string id, string name, ItemType type, int price, int level, ArteOwner[] owners,
                     StatBlock stats, string desc, params SkillModifier[] bonuses)
    {
        return new ItemDef { file = file, id = id, name = name, type = type, price = price, level = level, owners = owners,
                             stats = stats, description = desc, bonuses = bonuses };
    }

    static CharDef Ch(string file, string id, ArteOwner owner, string name, string title, string bio, string portrait,
                      StatBlock baseStats, StatBlock growth, string weapon, string armor)
    {
        return new CharDef { file = file, id = id, owner = owner, name = name, title = title, bio = bio, portrait = portrait,
                             baseStats = baseStats, growth = growth, weapon = weapon, armor = armor };
    }

    static SkillModifier M(SkillStat stat, float value) { return new SkillModifier { stat = stat, value = value }; }

    static Color C(float r, float g, float b) { return new Color(r, g, b); }

    static List<ArteDef> ArteDefs()
    {
        const ArteOwner H = ArteOwner.Hero;
        var d = new List<ArteDef>();

        // ================= HÉROS : artes STANDARD (touche J + direction) =================

        // J + avant : onde de choc rasante
        d.Add(A("CrocDemoniaque", "hero_croc_1", H, false, ArteDir.Forward, 1, ArteElement.Dark, a =>
        {
            a.displayName = "Croc démoniaque"; a.description = "Onde de choc rasante qui traverse les ennemis.";
            a.kind = ArteKind.GroundWave; a.fxSprite = "slash_03";
            a.tpCost = 8; a.cooldown = 0.8f; a.windup = 0.15f; a.recovery = 0.35f;
            a.damage = 22; a.knockback = 12; a.poise = 30; a.range = 7; a.radius = 0.8f; a.projectileSpeed = 14;
            a.tint = C(0.75f, 0.2f, 1f);
        }));
        d.Add(A("CrocDevastateur", "hero_croc_2", H, false, ArteDir.Forward, 6, ArteElement.Dark, a =>
        {
            a.displayName = "Croc dévastateur"; a.description = "Onde plus large, plus rapide, qui porte plus loin.";
            a.kind = ArteKind.GroundWave; a.fxSprite = "slash_03";
            a.tpCost = 11; a.cooldown = 0.8f; a.windup = 0.15f; a.recovery = 0.35f;
            a.damage = 30; a.knockback = 14; a.poise = 34; a.range = 9; a.radius = 1.1f; a.projectileSpeed = 17;
            a.tint = C(0.8f, 0.25f, 1f);
        }));
        d.Add(A("CrocInfernal", "hero_croc_3", H, false, ArteDir.Forward, 12, ArteElement.Dark, a =>
        {
            a.displayName = "Croc infernal"; a.description = "Une vague immense qui balaie tout le terrain.";
            a.kind = ArteKind.GroundWave; a.fxSprite = "slash_03";
            a.tpCost = 14; a.cooldown = 0.9f; a.windup = 0.15f; a.recovery = 0.35f;
            a.damage = 40; a.knockback = 16; a.poise = 40; a.range = 11; a.radius = 1.4f; a.projectileSpeed = 20;
            a.tint = C(0.9f, 0.3f, 1f);
        }));

        // J + haut : lanceur
        d.Add(A("LameAscendante", "hero_lame_1", H, false, ArteDir.Up, 1, ArteElement.Wind, a =>
        {
            a.displayName = "Lame ascendante"; a.description = "Projette l'ennemi en l'air : enchaînez en l'air !";
            a.kind = ArteKind.Launcher; a.fxSprite = "slash_02";
            a.tpCost = 6; a.cooldown = 0.6f; a.windup = 0.12f; a.recovery = 0.3f;
            a.damage = 18; a.knockback = 3; a.poise = 40; a.launch = 9; a.radius = 1.8f;
            a.tint = C(1f, 0.65f, 0.3f);
        }));
        d.Add(A("LameCeleste", "hero_lame_2", H, false, ArteDir.Up, 7, ArteElement.Wind, a =>
        {
            a.displayName = "Lame céleste"; a.description = "Lancer plus haut et plus large : plus de temps pour jongler.";
            a.kind = ArteKind.Launcher; a.fxSprite = "slash_02";
            a.tpCost = 8; a.cooldown = 0.6f; a.windup = 0.12f; a.recovery = 0.3f;
            a.damage = 25; a.knockback = 3; a.poise = 45; a.launch = 10.5f; a.radius = 2.1f;
            a.tint = C(1f, 0.75f, 0.4f);
        }));
        d.Add(A("LameDuZenith", "hero_lame_3", H, false, ArteDir.Up, 13, ArteElement.Wind, a =>
        {
            a.displayName = "Lame du zénith"; a.description = "Projection maximale, zone très large.";
            a.kind = ArteKind.Launcher; a.fxSprite = "slash_02";
            a.tpCost = 10; a.cooldown = 0.7f; a.windup = 0.12f; a.recovery = 0.3f;
            a.damage = 34; a.knockback = 3; a.poise = 50; a.launch = 12; a.radius = 2.4f;
            a.tint = C(1f, 0.85f, 0.5f);
        }));

        // J + bas : rafale autour du héros
        d.Add(A("TempeteDeLames", "hero_tempete_1", H, false, ArteDir.Down, 1, ArteElement.None, a =>
        {
            a.displayName = "Tempête de lames"; a.description = "Rafale de coups autour du héros, finit par une mise à terre.";
            a.kind = ArteKind.Melee; a.fxSprite = "twirl_01";
            a.tpCost = 12; a.cooldown = 2.5f; a.windup = 0.1f; a.recovery = 0.4f;
            a.damage = 8; a.hits = 5; a.hitInterval = 0.12f; a.radius = 2.2f; a.knockback = 4; a.poise = 30; a.knockdown = true;
            a.tint = C(0.8f, 0.85f, 1f);
        }));
        d.Add(A("TourbillonSanglant", "hero_tempete_2", H, false, ArteDir.Down, 8, ArteElement.None, a =>
        {
            a.displayName = "Tourbillon sanglant"; a.description = "Sept coups tournoyants, plus de portée.";
            a.kind = ArteKind.Melee; a.fxSprite = "twirl_01";
            a.tpCost = 15; a.cooldown = 2.5f; a.windup = 0.1f; a.recovery = 0.4f;
            a.damage = 9; a.hits = 7; a.hitInterval = 0.11f; a.radius = 2.4f; a.knockback = 4; a.poise = 30; a.knockdown = true;
            a.tint = C(1f, 0.45f, 0.45f);
        }));
        d.Add(A("DanseDesMilleLames", "hero_tempete_3", H, false, ArteDir.Down, 14, ArteElement.None, a =>
        {
            a.displayName = "Danse des mille lames"; a.description = "Dix coups d'affilée dans un vaste cercle.";
            a.kind = ArteKind.Melee; a.fxSprite = "twirl_02";
            a.tpCost = 20; a.cooldown = 3f; a.windup = 0.1f; a.recovery = 0.45f;
            a.damage = 11; a.hits = 10; a.hitInterval = 0.1f; a.radius = 2.8f; a.knockback = 4; a.poise = 30; a.knockdown = true;
            a.tint = C(1f, 0.6f, 0.6f);
        }));

        // ================= HÉROS : artes TECHNIQUES (touche K + direction) =================

        // K : zone sur la cible
        d.Add(A("Photon", "hero_photon_1", H, true, ArteDir.Neutral, 1, ArteElement.Light, a =>
        {
            a.displayName = "Photon"; a.description = "Cercle de lumière qui explose sur la cible.";
            a.kind = ArteKind.AreaAtTarget; a.fxSprite = "magic_01";
            a.tpCost = 14; a.cooldown = 2.5f; a.windup = 0.4f; a.recovery = 0.4f;
            a.damage = 30; a.knockback = 10; a.poise = 40; a.radius = 3f; a.blastDelay = 0.6f;
            a.tint = C(1f, 0.95f, 0.5f);
        }));
        d.Add(A("EclatNoir", "hero_eclat_2", H, true, ArteDir.Neutral, 6, ArteElement.Dark, a =>
        {
            a.displayName = "Éclat noir"; a.description = "Double explosion d'énergie sombre sur la cible.";
            a.kind = ArteKind.AreaAtTarget; a.fxSprite = "magic_03";
            a.tpCost = 17; a.cooldown = 2.5f; a.windup = 0.4f; a.recovery = 0.4f;
            a.damage = 24; a.hits = 2; a.hitInterval = 0.25f; a.knockback = 10; a.poise = 40; a.radius = 3.4f; a.blastDelay = 0.6f;
            a.tint = C(0.6f, 0.3f, 0.9f);
        }));
        d.Add(A("NovaSombre", "hero_nova_3", H, true, ArteDir.Neutral, 12, ArteElement.Dark, a =>
        {
            a.displayName = "Nova sombre"; a.description = "Triple déflagration qui finit par une mise à terre.";
            a.kind = ArteKind.AreaAtTarget; a.fxSprite = "magic_03";
            a.tpCost = 24; a.cooldown = 3f; a.windup = 0.45f; a.recovery = 0.45f;
            a.damage = 30; a.hits = 3; a.hitInterval = 0.2f; a.knockback = 12; a.poise = 45; a.knockdown = true; a.radius = 4.2f; a.blastDelay = 0.7f;
            a.tint = C(0.5f, 0.2f, 0.85f);
        }));

        // K + avant : projectile chercheur
        d.Add(A("SphereDemoniaque", "hero_sphere_1", H, true, ArteDir.Forward, 1, ArteElement.Dark, a =>
        {
            a.displayName = "Sphère démoniaque"; a.description = "Orbe sombre à tête chercheuse.";
            a.kind = ArteKind.Projectile; a.fxSprite = "star_09";
            a.tpCost = 10; a.cooldown = 1.2f; a.windup = 0.25f; a.recovery = 0.3f;
            a.damage = 20; a.knockback = 6; a.poise = 35; a.range = 14; a.radius = 1.2f; a.projectileSpeed = 11;
            a.tint = C(0.8f, 0.2f, 0.5f);
        }));
        d.Add(A("SphereAbyssale", "hero_sphere_2", H, true, ArteDir.Forward, 8, ArteElement.Dark, a =>
        {
            a.displayName = "Sphère abyssale"; a.description = "Orbe plus gros et plus puissant.";
            a.kind = ArteKind.Projectile; a.fxSprite = "star_09";
            a.tpCost = 13; a.cooldown = 1.2f; a.windup = 0.25f; a.recovery = 0.3f;
            a.damage = 28; a.knockback = 7; a.poise = 40; a.range = 16; a.radius = 1.4f; a.projectileSpeed = 12;
            a.tint = C(0.7f, 0.15f, 0.6f);
        }));
        d.Add(A("MeteoreDemoniaque", "hero_meteore_3", H, true, ArteDir.Forward, 14, ArteElement.Fire, a =>
        {
            a.displayName = "Météore démoniaque"; a.description = "Boule de feu noir qui projette les ennemis.";
            a.kind = ArteKind.Projectile; a.fxSprite = "star_06";
            a.tpCost = 18; a.cooldown = 1.6f; a.windup = 0.3f; a.recovery = 0.35f;
            a.damage = 40; a.knockback = 9; a.poise = 50; a.launch = 4; a.range = 18; a.radius = 1.8f; a.projectileSpeed = 13;
            a.tint = C(0.9f, 0.25f, 0.4f);
        }));

        // K + haut : foudre
        d.Add(A("Foudre", "hero_foudre_1", H, true, ArteDir.Up, 1, ArteElement.Thunder, a =>
        {
            a.displayName = "Foudre"; a.description = "Un éclair s'abat sur la cible et la projette.";
            a.kind = ArteKind.Strike; a.fxSprite = "spark_05";
            a.tpCost = 16; a.cooldown = 3f; a.windup = 0.3f; a.recovery = 0.35f;
            a.damage = 34; a.knockback = 4; a.poise = 45; a.launch = 6; a.radius = 1.8f; a.blastDelay = 0.45f;
            a.tint = C(0.6f, 0.8f, 1f);
        }));
        d.Add(A("EclairDivin", "hero_foudre_2", H, true, ArteDir.Up, 9, ArteElement.Thunder, a =>
        {
            a.displayName = "Éclair divin"; a.description = "Trois éclairs successifs sur la cible.";
            a.kind = ArteKind.Strike; a.fxSprite = "spark_05";
            a.tpCost = 20; a.cooldown = 3f; a.windup = 0.3f; a.recovery = 0.35f;
            a.damage = 22; a.hits = 3; a.hitInterval = 0.18f; a.knockback = 4; a.poise = 45; a.launch = 5; a.radius = 2f; a.blastDelay = 0.4f;
            a.tint = C(0.7f, 0.85f, 1f);
        }));
        d.Add(A("Jugement", "hero_foudre_3", H, true, ArteDir.Up, 15, ArteElement.Thunder, a =>
        {
            a.displayName = "Jugement"; a.description = "Cinq éclairs dévastateurs dans une large zone.";
            a.kind = ArteKind.Strike; a.fxSprite = "spark_05";
            a.tpCost = 28; a.cooldown = 4f; a.windup = 0.3f; a.recovery = 0.4f;
            a.damage = 26; a.hits = 5; a.hitInterval = 0.15f; a.knockback = 4; a.poise = 55; a.launch = 6; a.radius = 2.6f; a.blastDelay = 0.45f;
            a.tint = C(0.85f, 0.92f, 1f);
        }));

        // K + bas : soin de groupe
        d.Add(A("SoinTenebreux", "hero_soin_1", H, true, ArteDir.Down, 1, ArteElement.None, a =>
        {
            a.displayName = "Soin ténébreux"; a.description = "Soigne tout le groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 14; a.cooldown = 6f; a.windup = 0.35f; a.recovery = 0.5f; a.healPercent = 0.35f;
            a.tint = C(0.5f, 1f, 0.6f);
        }));
        d.Add(A("SoinProfane", "hero_soin_2", H, true, ArteDir.Down, 9, ArteElement.None, a =>
        {
            a.displayName = "Soin profane"; a.description = "Soigne la moitié des PV de tout le groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 18; a.cooldown = 6f; a.windup = 0.35f; a.recovery = 0.5f; a.healPercent = 0.5f;
            a.tint = C(0.5f, 1f, 0.6f);
        }));
        d.Add(A("Renaissance", "hero_soin_3", H, true, ArteDir.Down, 15, ArteElement.None, a =>
        {
            a.displayName = "Renaissance"; a.description = "Rend les trois quarts des PV de tout le groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 24; a.cooldown = 7f; a.windup = 0.4f; a.recovery = 0.55f; a.healPercent = 0.75f;
            a.tint = C(0.7f, 1f, 0.75f);
        }));

        // ================= HÉROS : Mystic arte (données prêtes, pas encore branché : réservé à l'Overlimit) =================
        d.Add(A("NeantAbsolu", "hero_mystic_1", H, false, ArteDir.Neutral, 10, ArteElement.Dark, a =>
        {
            a.displayName = "Néant absolu"; a.description = "Mystic arte : huit éclairs de néant. (Pas encore utilisable en jeu.)";
            a.kind = ArteKind.Strike; a.fxSprite = "spark_05";
            a.tpCost = 0; a.cooldown = 0f; a.windup = 0.5f; a.recovery = 0.6f;
            a.damage = 45; a.hits = 8; a.hitInterval = 0.12f; a.knockback = 6; a.poise = 80; a.launch = 5; a.radius = 4f; a.blastDelay = 0.5f;
            a.tint = C(0.85f, 0.6f, 1f);
        }, mystic: true));

        // ================= CHEVALIER (allié, Fighter : standard + avant) =================
        d.Add(A("TrancheLune", "knight_tranche_1", ArteOwner.Knight, false, ArteDir.Forward, 1, ArteElement.None, a =>
        {
            a.displayName = "Tranche-lune"; a.description = "Onde tranchante lancée au sol.";
            a.kind = ArteKind.GroundWave; a.fxSprite = "slash_03";
            a.tpCost = 8; a.cooldown = 3f; a.windup = 0.2f; a.recovery = 0.35f;
            a.damage = 16; a.knockback = 8; a.poise = 25; a.range = 6; a.radius = 0.9f; a.projectileSpeed = 13;
            a.tint = C(0.85f, 0.9f, 1f);
        }));
        d.Add(A("CroixTranchante", "knight_croix_2", ArteOwner.Knight, false, ArteDir.Forward, 7, ArteElement.None, a =>
        {
            a.displayName = "Croix tranchante"; a.description = "Trois coups croisés autour du chevalier.";
            a.kind = ArteKind.Melee; a.fxSprite = "twirl_02";
            a.tpCost = 12; a.cooldown = 4f; a.windup = 0.15f; a.recovery = 0.35f;
            a.damage = 12; a.hits = 3; a.hitInterval = 0.15f; a.radius = 2f; a.knockback = 4; a.poise = 30; a.knockdown = true;
            a.tint = C(0.9f, 0.9f, 1f);
        }));
        d.Add(A("EpeeDuRoi", "knight_epee_3", ArteOwner.Knight, false, ArteDir.Forward, 13, ArteElement.Light, a =>
        {
            a.displayName = "Épée du roi"; a.description = "Un coup montant qui projette l'ennemi.";
            a.kind = ArteKind.Launcher; a.fxSprite = "slash_02";
            a.tpCost = 14; a.cooldown = 3f; a.windup = 0.2f; a.recovery = 0.35f;
            a.damage = 28; a.knockback = 4; a.poise = 45; a.launch = 9; a.radius = 2.2f;
            a.tint = C(1f, 0.95f, 0.6f);
        }));

        // ================= MAGE (allié, technique + neutre) =================
        d.Add(A("BouleDeFeu", "mage_boule_1", ArteOwner.Mage, true, ArteDir.Neutral, 1, ArteElement.Fire, a =>
        {
            a.displayName = "Boule de feu"; a.description = "Projectile de flammes.";
            a.kind = ArteKind.Projectile; a.fxSprite = "star_06";
            a.tpCost = 9; a.cooldown = 1.5f; a.windup = 0.3f; a.recovery = 0.3f;
            a.damage = 16; a.knockback = 5; a.poise = 20; a.range = 13; a.radius = 1f; a.projectileSpeed = 10;
            a.tint = C(1f, 0.5f, 0.15f);
        }));
        d.Add(A("EclatArcanique", "mage_eclat_2", ArteOwner.Mage, true, ArteDir.Neutral, 6, ArteElement.Light, a =>
        {
            a.displayName = "Éclat arcanique"; a.description = "Double explosion de lumière sur la cible.";
            a.kind = ArteKind.AreaAtTarget; a.fxSprite = "magic_03";
            a.tpCost = 14; a.cooldown = 2.5f; a.windup = 0.4f; a.recovery = 0.4f;
            a.damage = 24; a.hits = 2; a.hitInterval = 0.25f; a.knockback = 8; a.poise = 35; a.radius = 2.8f; a.blastDelay = 0.6f;
            a.tint = C(0.6f, 0.7f, 1f);
        }));
        d.Add(A("Meteore", "mage_meteore_3", ArteOwner.Mage, true, ArteDir.Neutral, 12, ArteElement.Fire, a =>
        {
            a.displayName = "Météore"; a.description = "Trois impacts de feu sur la cible.";
            a.kind = ArteKind.Strike; a.fxSprite = "spark_05";
            a.tpCost = 20; a.cooldown = 3.5f; a.windup = 0.4f; a.recovery = 0.4f;
            a.damage = 22; a.hits = 3; a.hitInterval = 0.2f; a.knockback = 4; a.poise = 40; a.launch = 5; a.radius = 2.4f; a.blastDelay = 0.5f;
            a.tint = C(1f, 0.55f, 0.2f);
        }));

        // ================= SOIGNEUSE (alliée, technique + bas) =================
        d.Add(A("PremiersSoins", "healer_soin_1", ArteOwner.Healer, true, ArteDir.Down, 1, ArteElement.Light, a =>
        {
            a.displayName = "Premiers soins"; a.description = "Soigne un tiers des PV du groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 12; a.cooldown = 5f; a.windup = 0.35f; a.recovery = 0.5f; a.healPercent = 0.3f;
            a.tint = C(0.6f, 1f, 0.7f);
        }));
        d.Add(A("SoinDeGroupe", "healer_soin_2", ArteOwner.Healer, true, ArteDir.Down, 7, ArteElement.Light, a =>
        {
            a.displayName = "Soin de groupe"; a.description = "Soin plus puissant pour tout le groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 15; a.cooldown = 5f; a.windup = 0.35f; a.recovery = 0.5f; a.healPercent = 0.45f;
            a.tint = C(0.6f, 1f, 0.7f);
        }));
        d.Add(A("RayonDeVie", "healer_soin_3", ArteOwner.Healer, true, ArteDir.Down, 13, ArteElement.Light, a =>
        {
            a.displayName = "Rayon de vie"; a.description = "Rend presque les deux tiers des PV du groupe.";
            a.kind = ArteKind.Heal; a.fxSprite = "circle_02";
            a.tpCost = 18; a.cooldown = 6f; a.windup = 0.4f; a.recovery = 0.55f; a.healPercent = 0.65f;
            a.tint = C(0.75f, 1f, 0.8f);
        }));

        return d;
    }

    static List<SkillDef> SkillDefs()
    {
        const ArteOwner H = ArteOwner.Hero, K = ArteOwner.Knight, Mg = ArteOwner.Mage, He = ArteOwner.Healer;
        return new List<SkillDef>
        {
            // ----- Héros : 5 branches (dégâts, vie, énergie, mobilité, progression). Tout prendre est impossible : il faut choisir.
            S("GriffesAffutees1", "skill_griffes_1", "Griffes affûtées", H, 2, 1, null, "Dégâts +8 %.", M(SkillStat.AttackPower, 0.08f)),
            S("GriffesAffutees2", "skill_griffes_2", "Griffes affûtées II", H, 10, 2, "skill_griffes_1", "Dégâts +10 %.", M(SkillStat.AttackPower, 0.10f)),
            S("Tyran", "skill_tyran", "Tyran", H, 15, 3, "skill_griffes_2", "Dégâts +12 %.", M(SkillStat.AttackPower, 0.12f)),
            S("PeauDeDemon", "skill_peau_1", "Peau de démon", H, 3, 1, null, "+30 PV max.", M(SkillStat.MaxHp, 30f)),
            S("PeauDObsidienne", "skill_def_1", "Peau d'obsidienne", H, 9, 2, "skill_peau_1", "Défense +8.", M(SkillStat.Defense, 8f)),
            S("CoeurNoir", "skill_peau_2", "Cœur noir", H, 11, 2, "skill_peau_1", "+60 PV max.", M(SkillStat.MaxHp, 60f)),
            S("EspritVif", "skill_esprit_1", "Esprit vif", H, 4, 1, null, "+12 TP max.", M(SkillStat.MaxTp, 12f)),
            S("AmeInsatiable", "skill_esprit_2", "Âme insatiable", H, 12, 2, "skill_esprit_1", "+25 TP max et régénération +0,3/s.", M(SkillStat.MaxTp, 25f), M(SkillStat.TpRegen, 0.3f)),
            S("SouffleInfernal", "skill_souffle_1", "Souffle infernal", H, 5, 1, null, "Régénération des TP +0,5/s.", M(SkillStat.TpRegen, 0.5f)),
            S("PasDOmbre", "skill_ombre_1", "Pas d'ombre", H, 6, 1, null, "Vitesse de déplacement +6 %.", M(SkillStat.MoveSpeed, 0.06f)),
            S("PasDuChasseur", "skill_chasseur", "Pas du chasseur", H, 14, 2, "skill_ombre_1", "Vitesse de déplacement +8 %.", M(SkillStat.MoveSpeed, 0.08f)),
            S("SoifDeSang", "skill_sang_1", "Soif de sang", H, 7, 1, null, "La jauge Overlimit se remplit 25 % plus vite.", M(SkillStat.OverlimitGain, 0.25f)),
            S("Frenesie", "skill_frenesie", "Frénésie", H, 13, 2, "skill_sang_1", "L'Overlimit dure 3 secondes de plus.", M(SkillStat.OverlimitDuration, 3f)),
            S("MemoireMaudite", "skill_memoire_1", "Mémoire maudite", H, 8, 1, null, "Expérience gagnée +15 %.", M(SkillStat.ExpGain, 0.15f)),
            S("AuraDuVilain", "skill_aura", "Aura du vilain", H, 16, 3, "skill_memoire_1", "Expérience +25 % et Overlimit +25 %.", M(SkillStat.ExpGain, 0.25f), M(SkillStat.OverlimitGain, 0.25f)),

            // ----- Chevalier
            S("BouclierFidele", "skill_k_garde", "Bouclier fidèle", K, 2, 1, null, "Défense +6.", M(SkillStat.Defense, 6f)),
            S("VigueurDuChevalier", "skill_k_vigueur", "Vigueur du chevalier", K, 5, 1, null, "+40 PV max.", M(SkillStat.MaxHp, 40f)),
            S("FrappeLoyale", "skill_k_lame", "Frappe loyale", K, 8, 2, null, "Dégâts +10 %.", M(SkillStat.AttackPower, 0.10f)),
            S("Rempart", "skill_k_rempart", "Rempart", K, 12, 2, "skill_k_garde", "Défense +12.", M(SkillStat.Defense, 12f)),

            // ----- Mage
            S("Sagesse", "skill_m_sagesse", "Sagesse", Mg, 2, 1, null, "+20 TP max.", M(SkillStat.MaxTp, 20f)),
            S("PuissanceArcanique", "skill_m_puissance", "Puissance arcanique", Mg, 5, 1, null, "Dégâts +10 %.", M(SkillStat.AttackPower, 0.10f)),
            S("RobeRunique", "skill_m_robe", "Robe runique", Mg, 8, 2, "skill_m_sagesse", "+30 TP max et défense +4.", M(SkillStat.MaxTp, 30f), M(SkillStat.Defense, 4f)),
            S("MaitreDesArcanes", "skill_m_maitre", "Maître des arcanes", Mg, 12, 2, "skill_m_puissance", "Dégâts +15 %.", M(SkillStat.AttackPower, 0.15f)),

            // ----- Soigneuse
            S("Benediction", "skill_h_benediction", "Bénédiction", He, 2, 1, null, "+30 PV max.", M(SkillStat.MaxHp, 30f)),
            S("EspritPaisible", "skill_h_paix", "Esprit paisible", He, 5, 1, null, "+20 TP max.", M(SkillStat.MaxTp, 20f)),
            S("PasLeger", "skill_h_pas", "Pas léger", He, 8, 2, null, "Vitesse de déplacement +8 %.", M(SkillStat.MoveSpeed, 0.08f)),
            S("GraceDivine", "skill_h_grace", "Grâce divine", He, 12, 2, "skill_h_benediction", "+50 PV max et défense +5.", M(SkillStat.MaxHp, 50f), M(SkillStat.Defense, 5f)),
        };
    }

    static List<ItemDef> ItemDefs()
    {
        const ArteOwner H = ArteOwner.Hero, K = ArteOwner.Knight, Mg = ArteOwner.Mage, He = ArteOwner.Healer;
        const ItemType W = ItemType.Weapon, A = ItemType.Armor, X = ItemType.Accessory;
        var all = new ArteOwner[0];
        return new List<ItemDef>
        {
            // ----- Armes (une famille par personnage, 3 paliers : départ, niveau 5, niveau 12)
            I("LameRouillee", "w_hero_1", "Lame rouillée", W, 0, 1, Own(H), St(atk: 4), "Une vieille lame héritée de ta vie précédente."),
            I("LameDuVilain", "w_hero_2", "Lame du vilain", W, 300, 5, Own(H), St(atk: 12), "Forgée pour semer la terreur."),
            I("LameDObsidienne", "w_hero_3", "Lame d'obsidienne", W, 900, 12, Own(H), St(atk: 24, spd: 2), "Tranchante comme une mauvaise réputation."),
            I("EpeeDEcuyer", "w_knight_1", "Épée d'écuyer", W, 0, 1, Own(K), St(atk: 5), "Une lame simple mais bien équilibrée."),
            I("EpeeDeChevalier", "w_knight_2", "Épée de chevalier", W, 400, 5, Own(K), St(atk: 16), "L'épée d'un vrai chevalier."),
            I("EpeeRoyale", "w_knight_3", "Épée royale", W, 1100, 12, Own(K), St(atk: 28, def: 3), "Elle porte les armes d'un royaume oublié."),
            I("BatonDeBois", "w_mage_1", "Bâton de bois", W, 0, 1, Own(Mg), St(atk: 5, tp: 5), "Un bâton de marche qui fait aussi office de catalyseur."),
            I("BatonRunique", "w_mage_2", "Bâton runique", W, 400, 5, Own(Mg), St(atk: 16, tp: 10), "Des runes courent le long du bois."),
            I("SceptreArcanique", "w_mage_3", "Sceptre arcanique", W, 1100, 12, Own(Mg), St(atk: 28, tp: 20), "Il vibre de magie à l'état pur."),
            I("BaguetteDeBois", "w_healer_1", "Baguette de bois", W, 0, 1, Own(He), St(atk: 4, tp: 5), "Simple, mais elle suffit pour un premier soin."),
            I("BaguetteBenie", "w_healer_2", "Baguette bénie", W, 350, 5, Own(He), St(atk: 12, tp: 10), "Bénie par un prêtre de passage."),
            I("SceptreDeVie", "w_healer_3", "Sceptre de vie", W, 1000, 12, Own(He), St(atk: 22, tp: 20, hp: 20), "On dit qu'il a déjà ramené quelqu'un."),

            // ----- Armures
            I("TuniqueDeCuir", "a_tunic", "Tunique de cuir", A, 80, 1, all, St(def: 4, hp: 10), "Mieux que rien."),
            I("CotteDeMailles", "a_mail", "Cotte de mailles", A, 350, 4, Own(H, K), St(def: 9, hp: 20), "Lourde, mais solide."),
            I("PlastronDeFer", "a_plate", "Plastron de fer", A, 800, 10, Own(H, K), St(def: 15, hp: 35, spd: -3), "Protection maximale, mobilité réduite."),
            I("RobeEnchantee", "a_robe_1", "Robe enchantée", A, 300, 3, Own(Mg, He), St(def: 5, tp: 15), "Le tissu est traversé de fils d'énergie."),
            I("RobeDeLumiere", "a_robe_2", "Robe de lumière", A, 900, 10, Own(Mg, He), St(def: 9, tp: 30), "Elle brille doucement dans le noir."),

            // ----- Accessoires (un seul emplacement)
            I("AnneauDeForce", "x_ring", "Anneau de force", X, 250, 1, all, St(atk: 6), "Un anneau qui serre les poings."),
            I("PendentifDeVie", "x_pendant", "Pendentif de vie", X, 250, 1, all, St(hp: 40), "Il bat comme un second cœur."),
            I("BottesDeVent", "x_boots", "Bottes de vent", X, 300, 1, all, St(spd: 8), "On se sent plus léger."),
            I("AmuletteDeSagesse", "x_amulet", "Amulette de sagesse", X, 300, 1, all, St(tp: 20), "Elle murmure de bons conseils."),
            I("EcharpeDuVoyageur", "x_scarf", "Écharpe du voyageur", X, 500, 3, all, St(), "Les voyages forment la jeunesse.", M(SkillStat.ExpGain, 0.10f)),
            I("CapeDuVilain", "x_cape", "Cape du vilain", X, 700, 6, Own(H), St(atk: 8, def: 4), "Indispensable pour une bonne entrée en scène."),

            // ----- Clé (ouvre la porte du boss d'un donjon ; jamais en vente)
            I("CleDuGardien", "key_boss", "Clé du gardien", ItemType.Key, 0, 1, all, St(), "Ouvre la porte de l'antre du gardien."),

            // ----- Consommable
            new ItemDef { file = "PommeGel", id = "potion", name = "Pomme gel", type = ItemType.Consumable, price = 50, level = 1,
                          owners = all, stats = new StatBlock(), bonuses = new SkillModifier[0], heal = 0.4f,
                          description = "Une pomme étrangement gélatineuse. Rend 40 % des PV." },
        };
    }

    static List<CharDef> CharDefs()
    {
        return new List<CharDef>
        {
            Ch("Vilain", "hero", ArteOwner.Hero, "Vilain", "Seigneur déchu",
               "Réincarné dans un autre monde, le vilain compte bien y reprendre le trône qu'on lui a refusé.",
               "Hero/idle_0", St(200, 100, 100, 10, 100), St(25, 6, 8, 2, 0), "w_hero_1", "a_tunic"),
            Ch("Chevalier", "knight", ArteOwner.Knight, "Chevalier", "Garde loyal",
               "Ancien chevalier d'un royaume voisin, il suit le vilain par dette d'honneur... et un peu par curiosité.",
               "Allies/knight", St(150, 60, 90, 20, 100), St(20, 3, 7, 3, 0), "w_knight_1", "a_tunic"),
            Ch("Mage", "mage", ArteOwner.Mage, "Mage", "Apprenti arcaniste",
               "Brillant mais distrait, il a rejoint le groupe pour étudier la magie de ce monde.",
               "Allies/mage", St(90, 80, 110, 5, 100), St(12, 5, 9, 1, 0), "w_mage_1", "a_tunic"),
            Ch("Soigneuse", "healer", ArteOwner.Healer, "Soigneuse", "Prêtresse errante",
               "Elle soigne tout le monde, même ceux qui ne le méritent pas. Surtout le vilain.",
               "Allies/healer", St(100, 90, 80, 8, 100), St(14, 6, 5, 1.5f, 0), "w_healer_1", "a_tunic"),
        };
    }

    // ------------------------------------------------------------------ génération

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        created = false;
        if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); created = true; }
        return a;
    }

    [MenuItem("Jeu/1 - Créer la bibliothèque (artes, skills, objets, personnages)")]
    public static void CreateLibraryMenu() { CreateLibrary(false); }

    [MenuItem("Jeu/Outils/Réinitialiser la bibliothèque (écrase vos réglages)")]
    public static void ResetLibraryMenu()
    {
        if (!EditorUtility.DisplayDialog("Réinitialiser la bibliothèque",
                "Remet TOUS les artes, skills, objets et personnages du catalogue à leurs valeurs par défaut. Vos modifications sur ces assets seront perdues " +
                "(les assets que vous avez créés vous-même, hors catalogue, ne sont pas touchés).", "Réinitialiser", "Annuler")) return;
        CreateLibrary(true);
    }

    /// <summary>Crée les assets manquants, resynchronise les métadonnées, reconstruit les bases et valide le tout.</summary>
    public static void CreateLibrary(bool forceDefaults)
    {
        EnsureFolder(ArteFolder); EnsureFolder(SkillFolder); EnsureFolder(CharacterFolder); EnsureFolder(ItemFolder); EnsureFolder(ResourcesFolder);
        int createdArtes = 0, createdSkills = 0, createdItems = 0, createdChars = 0;

        foreach (var def in ArteDefs())
        {
            bool created;
            var a = LoadOrCreate<ArteData>($"{ArteFolder}/{def.file}.asset", out created);
            if (created || forceDefaults) { def.fill(a); }
            // métadonnées de catalogue : toujours resynchronisées (n'altèrent pas l'équilibrage)
            a.id = def.id; a.owner = def.owner; a.technical = def.technical; a.slot = def.slot;
            a.unlockLevel = def.level; a.element = def.element; a.mystic = def.mystic;
            EditorUtility.SetDirty(a);
            if (created) createdArtes++;
        }

        foreach (var def in SkillDefs())
        {
            bool created;
            var s = LoadOrCreate<SkillData>($"{SkillFolder}/{def.file}.asset", out created);
            // structure (id, propriétaire, prérequis) : toujours resynchronisée ; réglages : seulement à la création,
            // en réinitialisation, ou si le coût n'a jamais été renseigné (assets créés avant l'apprentissage au choix)
            bool fill = created || forceDefaults || s.cost <= 0;
            if (fill)
            {
                s.displayName = def.name; s.description = def.description; s.unlockLevel = def.level; s.cost = def.cost;
                s.modifiers = (SkillModifier[])def.mods.Clone();
            }
            s.id = def.id; s.owner = def.owner; s.requires = def.requires;
            EditorUtility.SetDirty(s);
            if (created) createdSkills++;
        }

        foreach (var def in ItemDefs())
        {
            bool created;
            var it = LoadOrCreate<ItemData>($"{ItemFolder}/{def.file}.asset", out created);
            if (created || forceDefaults)
            {
                it.displayName = def.name; it.description = def.description; it.type = def.type; it.price = def.price;
                it.requiredLevel = def.level; it.allowedOwners = (ArteOwner[])def.owners.Clone(); it.stats = def.stats;
                it.bonuses = def.bonuses != null ? (SkillModifier[])def.bonuses.Clone() : new SkillModifier[0]; it.healPercent = def.heal;
            }
            it.id = def.id;
            EditorUtility.SetDirty(it);
            if (created) createdItems++;
        }

        foreach (var def in CharDefs())
        {
            bool created;
            var c = LoadOrCreate<CharacterData>($"{CharacterFolder}/{def.file}.asset", out created);
            if (created || forceDefaults)
            {
                c.displayName = def.name; c.title = def.title; c.bio = def.bio; c.portrait = def.portrait;
                c.baseStats = def.baseStats; c.growth = def.growth; c.startLevel = 1; c.startsInParty = true;
                c.startWeapon = def.weapon; c.startArmor = def.armor; c.startAccessory = "";
            }
            c.id = def.id; c.owner = def.owner;
            EditorUtility.SetDirty(c);
            if (created) createdChars++;
        }
        AssetDatabase.SaveAssets();

        RebuildDatabases();
        Debug.Log($"Bibliothèque : {createdArtes} arte(s), {createdSkills} skill(s), {createdItems} objet(s), {createdChars} personnage(s) créés" + (forceDefaults ? " (valeurs par défaut rétablies)." : "."));
        ValidateAll(false);
    }

    static int CompareArtes(ArteData x, ArteData y)
    {
        int c = x.owner.CompareTo(y.owner); if (c != 0) return c;
        c = x.technical.CompareTo(y.technical); if (c != 0) return c;
        c = x.slot.CompareTo(y.slot); if (c != 0) return c;
        c = x.unlockLevel.CompareTo(y.unlockLevel); if (c != 0) return c;
        return string.CompareOrdinal(x.name, y.name);
    }

    static List<T> LoadAll<T>(string folder) where T : ScriptableObject
    {
        var list = new List<T>();
        foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }))
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (a != null) list.Add(a);
        }
        return list;
    }

    /// <summary>Les bases contiennent TOUS les assets des dossiers (y compris vos artes, skills, objets et personnages créés à la main).</summary>
    static void RebuildDatabases()
    {
        bool created;

        var artes = LoadAll<ArteData>(ArteFolder);
        artes.Sort(CompareArtes);
        var adb = LoadOrCreate<ArteDatabase>($"{ResourcesFolder}/{ArteDatabase.ResourceName}.asset", out created);
        adb.artes = artes.ToArray();
        EditorUtility.SetDirty(adb);

        var skills = LoadAll<SkillData>(SkillFolder);
        skills.Sort((x, y) =>
        {
            int c = x.owner.CompareTo(y.owner); if (c != 0) return c;
            c = x.unlockLevel.CompareTo(y.unlockLevel); return c != 0 ? c : string.CompareOrdinal(x.name, y.name);
        });
        var sdb = LoadOrCreate<SkillDatabase>($"{ResourcesFolder}/{SkillDatabase.ResourceName}.asset", out created);
        sdb.skills = skills.ToArray();
        EditorUtility.SetDirty(sdb);

        var items = LoadAll<ItemData>(ItemFolder);
        items.Sort((x, y) => { int c = x.type.CompareTo(y.type); return c != 0 ? c : string.CompareOrdinal(x.name, y.name); });
        var idb = LoadOrCreate<ItemDatabase>($"{ResourcesFolder}/{ItemDatabase.ResourceName}.asset", out created);
        idb.items = items.ToArray();
        EditorUtility.SetDirty(idb);

        var chars = LoadAll<CharacterData>(CharacterFolder);
        chars.Sort((x, y) => x.owner.CompareTo(y.owner));          // le héros d'abord
        var cdb = LoadOrCreate<CharacterDatabase>($"{ResourcesFolder}/{CharacterDatabase.ResourceName}.asset", out created);
        cdb.characters = chars.ToArray();
        EditorUtility.SetDirty(cdb);

        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ validation / outils

    static bool InBuildSettings(string sceneName)
    {
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == sceneName) return true;
        return false;
    }

    [MenuItem("Jeu/Outils/Valider la bibliothèque et les mondes")]
    public static void ValidateMenu() { ValidateAll(true); }

    static void ValidateAll(bool dialog)
    {
        var problems = new List<string>();

        var adb = AssetDatabase.LoadAssetAtPath<ArteDatabase>($"{ResourcesFolder}/{ArteDatabase.ResourceName}.asset");
        if (adb == null) problems.Add("ArteDatabase introuvable : lancez Jeu > 1 - Créer la bibliothèque.");
        else adb.Validate(problems);

        var sdb = AssetDatabase.LoadAssetAtPath<SkillDatabase>($"{ResourcesFolder}/{SkillDatabase.ResourceName}.asset");
        if (sdb == null) problems.Add("SkillDatabase introuvable : lancez Jeu > 1 - Créer la bibliothèque.");
        else sdb.Validate(problems);

        var idb = AssetDatabase.LoadAssetAtPath<ItemDatabase>($"{ResourcesFolder}/{ItemDatabase.ResourceName}.asset");
        if (idb == null) problems.Add("ItemDatabase introuvable : lancez Jeu > 1 - Créer la bibliothèque.");
        else idb.Validate(problems);

        var cdb = AssetDatabase.LoadAssetAtPath<CharacterDatabase>($"{ResourcesFolder}/{CharacterDatabase.ResourceName}.asset");
        if (cdb == null) problems.Add("CharacterDatabase introuvable : lancez Jeu > 1 - Créer la bibliothèque.");
        else cdb.Validate(problems, idb);

        foreach (var guid in AssetDatabase.FindAssets("t:DungeonConfig"))
        {
            var dc = AssetDatabase.LoadAssetAtPath<DungeonConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (dc == null) continue;
            dc.Validate(problems);
            if (idb != null && !string.IsNullOrEmpty(dc.keyItemId) && idb.Get(dc.keyItemId) == null)
                problems.Add($"{dc.displayName} : l'objet clé « {dc.keyItemId} » n'existe pas dans ItemDatabase (relancez Jeu > 1).");
        }

        // mondes / portails : la destination doit exister dans le Build Settings
        foreach (var guid in AssetDatabase.FindAssets("t:WorldData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var w = AssetDatabase.LoadAssetAtPath<WorldData>(path);
            if (w == null) continue;
            if (string.IsNullOrEmpty(w.sceneName)) problems.Add($"Monde « {w.worldName} » ({path}) : sceneName vide, un portail vers ce monde échouera.");
            else if (!InBuildSettings(w.sceneName)) problems.Add($"Monde « {w.worldName} » : la scène « {w.sceneName} » n'est pas (activée) dans le Build Settings.");
        }

        if (problems.Count == 0)
        {
            Debug.Log("Validation : aucun problème détecté.");
            if (dialog) EditorUtility.DisplayDialog("Validation", "Aucun problème détecté.", "OK");
            return;
        }
        foreach (var p in problems) Debug.LogWarning("Validation : " + p);
        if (dialog) EditorUtility.DisplayDialog("Validation", $"{problems.Count} problème(s) : voir la Console.", "OK");
    }

    [MenuItem("Jeu/Outils/Lister la bibliothèque (Console)")]
    public static void ListMenu()
    {
        var adb = AssetDatabase.LoadAssetAtPath<ArteDatabase>($"{ResourcesFolder}/{ArteDatabase.ResourceName}.asset");
        var sdb = AssetDatabase.LoadAssetAtPath<SkillDatabase>($"{ResourcesFolder}/{SkillDatabase.ResourceName}.asset");
        if (adb == null || sdb == null) { Debug.LogWarning("Bibliothèque absente : lancez Jeu > 1 - Créer la bibliothèque."); return; }

        var sb = new System.Text.StringBuilder("ARTES (propriétaire | type/emplacement | niveau | nom | genre | TP | dégâts x coups)\n");
        foreach (var a in adb.artes)
        {
            if (a == null) continue;
            int hits = (a.kind == ArteKind.Melee || a.kind == ArteKind.Strike || a.kind == ArteKind.AreaAtTarget) ? Mathf.Max(1, a.hits) : 1;
            sb.AppendLine($"{a.owner,-7} | {(a.technical ? "K" : "J")}+{a.slot,-7} | Nv{a.unlockLevel,2} | {a.displayName,-22} | {a.kind,-12} | TP {a.tpCost,4:0.#} | {(a.kind == ArteKind.Heal ? $"soin {a.healPercent:P0}" : $"{a.damage:0.#} x{hits}")}{(a.mystic ? "  [mystic]" : "")}");
        }
        sb.AppendLine("\nSKILLS PASSIFS");
        foreach (var s in sdb.skills) if (s != null) sb.AppendLine($"{s.owner,-7} | Nv{s.unlockLevel,2} | {s.EffectiveCost} pt | {s.displayName,-22} | {s.description}{(string.IsNullOrEmpty(s.requires) ? "" : "  [requiert " + s.requires + "]")}");
        Debug.Log(sb.ToString());
    }
}
#endif
