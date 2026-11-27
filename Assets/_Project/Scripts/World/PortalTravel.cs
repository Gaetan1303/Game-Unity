using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Portail entre les mondes : se déclenche en marchant dedans (Collider "Is Trigger"). Le Hub utilise TryTravel directement.</summary>
public class PortalTravel : MonoBehaviour
{
    public WorldData destination;
    bool loading;

    /// <summary>Charge la scène du monde si la destination est valide ; sinon explique pourquoi dans la Console. Retourne true si le chargement commence.</summary>
    public static bool TryTravel(WorldData destination, Object context)
    {
        string who = context != null ? context.name : "portail";
        if (destination == null)
        {
            Debug.LogError($"Portail '{who}' : aucune destination (WorldData) assignée.", context);
            return false;
        }
        if (string.IsNullOrEmpty(destination.sceneName))
        {
            Debug.LogError($"Portail '{who}' : le monde '{destination.worldName}' n'a pas de sceneName.", context);
            return false;
        }
        if (!Application.CanStreamedLevelBeLoaded(destination.sceneName))
        {
            Debug.LogError($"Portail '{who}' : la scène '{destination.sceneName}' n'est pas dans le Build Settings (File > Build Profiles > Scene List).", context);
            return false;
        }
        if (GameManager.Instance != null) GameManager.Instance.CurrentWorld = destination;
        SceneManager.LoadScene(destination.sceneName);
        return true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (loading || other.GetComponentInParent<PlayerController>() == null) return;
        loading = TryTravel(destination, this);
    }
}
