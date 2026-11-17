using System.Collections.Generic;
using UnityEngine;

/// <summary>Verrouille une cible en combat (la ligne du LMBS). Tab / RB change de cible.</summary>
public class TargetSelector : MonoBehaviour
{
    public float maxRange = 20f;
    public Transform Current { get; private set; }

    struct Candidate { public Transform t; public Health h; public float d; }

    static readonly System.Comparison<Candidate> byDistance = (a, b) => a.d.CompareTo(b.d);

    readonly List<Candidate> buffer = new List<Candidate>();   // réutilisé : plus de List allouée à chaque recherche
    Health currentHealth;
    float next;

    /// <summary>Remplit 'buffer' avec les ennemis actifs, vivants et à portée (distance au carré).</summary>
    void Collect()
    {
        buffer.Clear();
        float max2 = maxRange * maxRange;
        Vector3 me = transform.position;
        var all = EnemyAI.All;
        for (int i = 0; i < all.Count; i++)
        {
            var e = all[i];
            if (e == null || !e.Active) continue;
            var h = e.Health;
            if (h == null || h.IsDead) continue;
            float d2 = (e.transform.position - me).sqrMagnitude;
            if (d2 > max2) continue;
            buffer.Add(new Candidate { t = e.transform, h = h, d = d2 });
        }
    }

    void SetCurrent(Candidate c) { Current = c.t; currentHealth = c.h; }

    void Update()
    {
        if (!BattleManager.InBattle) { Current = null; currentHealth = null; return; }

        if (Current == null) currentHealth = null;
        else if (currentHealth == null || currentHealth.IsDead) { Current = null; currentHealth = null; }

        if (Current == null && Time.time >= next)
        {
            next = Time.time + 0.15f;
            Collect();
            if (buffer.Count == 0) return;
            int best = 0;                                   // simple minimum : pas besoin de trier pour l'auto-ciblage
            for (int i = 1; i < buffer.Count; i++) if (buffer[i].d < buffer[best].d) best = i;
            SetCurrent(buffer[best]);
        }
    }

    public void Cycle()
    {
        Collect();
        if (buffer.Count == 0) return;
        buffer.Sort(byDistance);
        int idx = -1;
        for (int i = 0; i < buffer.Count; i++) if (buffer[i].t == Current) { idx = i; break; }
        SetCurrent(buffer[(idx + 1) % buffer.Count]);
    }
}
