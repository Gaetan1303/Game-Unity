using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Portail entre les mondes. Mettre un Collider "Is Trigger" sur l'objet.</summary>
public class PortalTravel : MonoBehaviour
{
    public WorldData destination;
    bool loading;

    void OnTriggerEnter(Collider other)
    {
        if (loading || other.GetComponentInParent<PlayerController>() == null) return;

        if (destination == null)
        {
            Debug.LogError($"Portail '{name}' : aucune destination (WorldData) assignée.", this);
            return;
        }
        if (string.IsNullOrEmpty(destination.sceneName))
        {
            Debug.LogError($"Portail '{name}' : le monde '{destination.worldName}' n'a pas de sceneName.", this);
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(destination.sceneName))
        {
            Debug.LogError($"Portail '{name}' : la scène '{destination.sceneName}' n'est pas dans le Build Settings (File > Build Profiles > Scene List).", this);
            return;
        }
        loading = true;
        SceneManager.LoadScene(destination.sceneName);
    }
}
