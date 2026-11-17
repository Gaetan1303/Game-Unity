using System.Collections.Generic;
using UnityEngine;

public static class CombatUtil
{
    public const float VerticalTolerance = CombatTuning.VerticalTolerance;

    public static Vector3 ScreenRight
    {
        get
        {
            var cam = PixelView.Cam;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
        }
    }

    public static float ScreenFacingDot(Transform actor) => Vector3.Dot(actor.forward, ScreenRight);

    /// <summary>(cible, dégâts, dégâts réellement infligés)</summary>
    public static event System.Action<Health, DamageInfo, float> HitLanded;

    /// <summary>
    /// Zone cylindrique 2,5D : rayon horizontal + tolérance verticale (permet de toucher les ennemis projetés).
    /// Parcourt le registre Health.All : aucune requête Physics, aucun tampon partagé (donc ré-entrant : un handler
    /// de mort ou de coup peut lui-même appeler Hit), aucune troncature à N colliders, et les ennemis dormants sont ignorés.
    /// 'already' : cibles déjà touchées (projectiles qui traversent) ; mis à jour par cette méthode.
    /// 'magic' : réservé (Health n'en tient pas compte pour l'instant).
    /// </summary>
    public static int Hit(Vector3 center, float radius, Team attacker, float damage, Vector3 dir, float knockback,
                          float poise = 15f, float launch = 0f, bool knockdown = false, bool magic = false,
                          HashSet<Health> already = null, bool fromHero = false)
    {
        int n = 0;
        float scale = 1f;
        if (attacker == Team.Player && ComboTracker.Instance != null) scale = ComboTracker.Instance.DamageScale;

        var all = Health.All;
        // à l'envers + test de borne : la liste peut rétrécir si un handler désactive un Health pendant la boucle
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (i >= all.Count) continue;
            var h = all[i];
            if (h == null || h.team == attacker || h.IsDead || h.Dormant) continue;
            if (already != null && already.Contains(h)) continue;

            Vector3 p = h.transform.position;
            float dx = p.x - center.x, dz = p.z - center.z;
            float reach = radius + h.BodyRadius;
            if (dx * dx + dz * dz > reach * reach) continue;
            if (Mathf.Abs(p.y - center.y) > VerticalTolerance) continue;
            if (already != null) already.Add(h);

            Vector3 d = dir.sqrMagnitude < 0.001f ? (p - center) : dir;
            d.y = 0f;
            d = d.sqrMagnitude < 0.0001f ? Vector3.right : d.normalized;

            var info = new DamageInfo
            {
                amount = damage * scale, knockback = d * knockback, poiseDamage = poise,
                launch = launch, knockdown = knockdown, magic = magic, source = attacker, fromHero = fromHero
            };
            float dealt = h.TakeDamage(info);
            if (dealt <= 0f && info.amount > 0f) continue;   // garde parfaite / invulnérable

            Fx.Hit(p + Vector3.up * 1f);
            HitLanded?.Invoke(h, info, dealt);
            // gros coup = projection, mise à terre ou fort dégât d'équilibre ; une garde (normale) annule le « gros » ressenti
            bool big = !h.Guarding && (launch > 0f || poise >= 30f || knockdown);
            // arrêt sur image : seulement pour les coups du héros (sinon le combat à 4 est quasi en permanence au ralenti)
            if (fromHero && GameManager.Instance != null) GameManager.Instance.HitStop(big ? 0.07f : 0.035f);
            CameraFollow.Shake(big ? 0.25f : 0.08f);
            n++;
        }
        return n;
    }
}
