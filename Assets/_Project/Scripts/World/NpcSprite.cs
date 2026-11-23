using UnityEngine;

/// <summary>
/// Personnage non joueur du Hub : un sprite fixe qui se tourne vers le héros quand il s'approche.
/// Invulnérable et « dormant » (ignoré par tout le système de combat).
/// </summary>
[RequireComponent(typeof(Knockable))]
public class NpcSprite : SpriteActor
{
    [Tooltip("Dossier sous Resources/Sprites (Allies, Enemies...).")]
    public string folder = "Allies";
    public string spriteName = "healer";
    public float faceDistance = 7f;

    Transform hero;

    protected override void Awake()
    {
        base.Awake();
        UseAnims("creature");
        selfSprite = Load("Sprites/" + folder + "/" + spriteName);
        if (sr != null) sr.sprite = selfSprite;
        hp.team = Team.Player;
        hp.invulnerable = true;
        hp.Dormant = true;
    }

    void Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) hero = pc.transform;
    }

    protected override void Animate()
    {
        if (hero != null)
        {
            Vector3 d = hero.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f && d.magnitude < faceDistance) transform.rotation = Quaternion.LookRotation(d);
        }
        if (Forced || InAction) return;
        Play("idle");
    }
}
