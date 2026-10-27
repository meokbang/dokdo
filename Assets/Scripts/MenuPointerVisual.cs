using UnityEngine;

/// <summary>중앙이 투명한 노란색 테두리로 메뉴 선택 영역을 표시합니다.</summary>
public static class MenuPointerVisual
{
    private static Sprite outline;

    public static void Apply(RectTransform pointer)
    {
        if (pointer == null) return;
        var image = pointer.GetComponent<UnityEngine.UI.Image>();
        if (image == null) image = pointer.gameObject.AddComponent<UnityEngine.UI.Image>();
        if (outline == null)
        {
            const int size = 8;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, x == 0 || y == 0 || x == size - 1 || y == size - 1
                        ? new Color(1f, 0.88f, 0f, 1f) : Color.clear);
            texture.Apply();
            // 기본 Canvas의 referencePixelsPerUnit(100)에 맞춰 테두리를 약 1 UI 픽셀로 유지합니다.
            outline = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect, Vector4.one);
        }
        image.sprite = outline;
        image.overrideSprite = null;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.color = Color.white;
        image.fillCenter = false;
        image.preserveAspect = false;
        image.pixelsPerUnitMultiplier = 1f;
        image.raycastTarget = false;
        image.raycastPadding = Vector4.zero;
        image.enabled = true;
        // 이전에 붙어 있던 Outline 효과가 선 두께를 중복해서 늘리지 않게 합니다.
        foreach (var effect in pointer.GetComponents<UnityEngine.UI.Shadow>()) effect.enabled = false;
    }
}
