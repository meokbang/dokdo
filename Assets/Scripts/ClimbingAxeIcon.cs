using UnityEngine;

// 목공장갑과 같이 미보유 도구는 검은 실루엣, 보유 도구는 원래 색으로 표시합니다.
[RequireComponent(typeof(UnityEngine.UI.Image))]
public sealed class ClimbingAxeIcon : MonoBehaviour
{
    UnityEngine.UI.Image image;
    void OnEnable() { image = GetComponent<UnityEngine.UI.Image>(); PlayerTools.Changed += Refresh; Refresh(); }
    void OnDisable() { PlayerTools.Changed -= Refresh; }
    void Refresh() { if (image != null) image.color = PlayerTools.HasClimbingAxe ? Color.white : Color.black; }
}
