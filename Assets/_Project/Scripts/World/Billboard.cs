using UnityEngine;

/// <summary>Décor 2D debout (tonneau, gargouille...) : reste de face devant la caméra comme les autres sprites.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Billboard : MonoBehaviour
{
    void LateUpdate() { transform.rotation = PixelView.Facing(); }
}
