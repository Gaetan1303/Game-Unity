using System.Collections.Generic;
using UnityEngine;

public enum HubAction { Shop, Inn, Party, Portal }

/// <summary>Point d'interaction du Hub (PNJ, portail). HubController affiche l'invite et déclenche l'action.</summary>
public class HubInteractable : MonoBehaviour
{
    public HubAction action = HubAction.Shop;
    public string label = "PNJ";
    public float radius = 2.6f;
    [Tooltip("Portail : monde de destination.")]
    public WorldData destination;
    [Tooltip("Hauteur de l'étiquette au-dessus des pieds.")]
    public float labelHeight = 3.2f;

    [Tooltip("Texte de l'invite (vide = texte standard de l'action).")]
    public string prompt;
    /// <summary>Si renseigné, remplace l'action : permet de créer des interactions par code (donjon).</summary>
    public System.Action onInteract;

    public static readonly List<HubInteractable> All = new List<HubInteractable>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() { All.Clear(); }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
