using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Image))]
public sealed class CarpentryGlovesIcon : MonoBehaviour
{
    UnityEngine.UI.Image image;
    void OnEnable() { image = GetComponent<UnityEngine.UI.Image>(); PlayerTools.Changed += Refresh; Refresh(); }
    void OnDisable() { PlayerTools.Changed -= Refresh; }
    void Refresh() { if (image != null) image.color = PlayerTools.HasCarpentryGloves ? Color.white : Color.black; }
}
