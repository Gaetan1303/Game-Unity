using UnityEngine;

/// <summary>
/// Chef d'orchestre du Hub : détecte le point d'interaction le plus proche du héros, affiche son nom et l'invite
/// « Entrée : ... », et ouvre la boutique, l'auberge, le menu de fiches ou le portail. Un seul par scène.
/// </summary>
public class HubController : MonoBehaviour
{
    Transform hero;
    HubInteractable near;

    void Start()
    {
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) hero = pc.transform;
    }

    void Update()
    {
        near = null;
        if (hero == null || BattleManager.ControlsLocked) return;

        float best = float.MaxValue;
        foreach (var it in HubInteractable.All)
        {
            if (it == null) continue;
            Vector3 d = it.transform.position - hero.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist <= it.radius && dist < best) { best = dist; near = it; }
        }
        if (near != null && GameInput.InteractPressed()) Activate(near);
    }

    void Activate(HubInteractable it)
    {
        if (it.onInteract != null) { it.onInteract(); return; }
        switch (it.action)
        {
            case HubAction.Shop: if (HubUI.Instance != null) HubUI.Instance.OpenShop(); break;
            case HubAction.Inn: if (HubUI.Instance != null) HubUI.Instance.OpenInn(); break;
            case HubAction.Party: if (GameMenu.Instance != null) GameMenu.Instance.Open(0); break;
            case HubAction.Portal: PortalTravel.TryTravel(it.destination, it); break;
        }
    }

    static string Prompt(HubInteractable it)
    {
        if (!string.IsNullOrEmpty(it.prompt)) return it.prompt;
        switch (it.action)
        {
            case HubAction.Shop: return "Entrée : parler au marchand";
            case HubAction.Inn: return "Entrée : entrer à l'auberge";
            case HubAction.Party: return "Entrée : consulter les fiches du groupe";
            default: return "Entrée : franchir le portail";
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || BattleManager.ControlsLocked) return;
        GUI.depth = 10;
        float W = UiKit.Begin();

        foreach (var it in HubInteractable.All)
        {
            if (it == null) continue;
            Vector2 p;
            if (!UiKit.WorldToGui(it.transform.position + Vector3.up * it.labelHeight, out p)) continue;
            bool isNear = it == near;
            UiKit.Text(new Rect(p.x - 160, p.y - 16, 320, 32), it.label, isNear ? 26 : 22, TextAnchor.MiddleCenter, isNear ? UiKit.Gold : new Color(1f, 1f, 1f, 0.8f));
        }

        if (near != null)
        {
            var box = new Rect(W * 0.5f - 330f, 900, 660, 56);
            UiKit.Fill(box, new Color(0f, 0f, 0f, 0.7f));
            UiKit.Frame(box, UiKit.Gold, 2f);
            UiKit.Text(box, Prompt(near), 28, TextAnchor.MiddleCenter, Color.white);
        }
        UiKit.Text(new Rect(30, 20, 700, 30), "Échap : menu (fiches, équipement, compétences)", 20, TextAnchor.UpperLeft, UiKit.Dim);
        UiKit.End();
    }
}
