using UnityEngine;

/// <summary>기존 포인터 오브젝트는 유지하되 선택 테두리는 표시하지 않습니다.</summary>
public static class MenuPointerVisual
{
    public static void Apply(RectTransform pointer)
    {
        if (pointer == null) return;
        var image = pointer.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            image.enabled = false;
            image.raycastTarget = false;
        }
        foreach (var effect in pointer.GetComponents<UnityEngine.UI.Shadow>()) effect.enabled = false;
    }
}
