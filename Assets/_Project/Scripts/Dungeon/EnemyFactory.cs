using UnityEngine;

/// <summary>Fabrique un ennemi à l'exécution à partir d'une fiche EnemyData (mêmes composants que ceux posés à la main dans l'arène).</summary>
public static class EnemyFactory
{
    public static EnemyAI Create(EnemyData d, Vector3 ground, float statScale, WorldData conquers, Transform parent)
    {
        var sp = Resources.Load<Sprite>("Sprites/Enemies/" + d.sprite);
        float h = sp != null ? sp.rect.height / sp.pixelsPerUnit : 1.25f;

        // objet INACTIF le temps de régler les champs : les Awake (EnemySprite charge son sprite) lisent alors les bonnes valeurs
        var go = new GameObject(d.displayName);
        go.SetActive(false);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = ground + Vector3.up * (h * 0.5f);

        var cc = go.AddComponent<CharacterController>();
        cc.height = h; cc.radius = Mathf.Min(0.55f, h * 0.32f); cc.center = Vector3.zero;
        go.AddComponent<Health>().team = Team.Enemy;
        go.AddComponent<Knockable>();

        var ai = go.AddComponent<EnemyAI>();
        ai.maxHp = d.hp * statScale;
        ai.attackDamage = d.damage * statScale;
        ai.moveSpeed = d.speed;
        ai.maxPoise = d.poise;
        ai.windup = d.boss ? Mathf.Max(d.windup, 0.6f) : d.windup;
        ai.attackCooldown = d.attackCooldown;
        ai.attackRange = Mathf.Max(1.5f, h * 1.2f);
        ai.aggroRange = 40f;                                   // une salle entière : l'ennemi n'ignore jamais le héros
        ai.superArmor = d.superArmor || d.boss;
        ai.bossSlam = d.bossSlam;
        if (d.boss) ai.conquersWorldOnDeath = conquers;

        var vis = go.AddComponent<EnemySprite>();
        vis.spriteName = d.sprite; vis.scale = 1f;             // échelle ENTIÈRE (norme pixel-art)
        vis.walkClip = d.walkClip; vis.idleClip = d.idleClip; vis.hover = d.hover;

        go.SetActive(true);
        return ai;
    }
}
