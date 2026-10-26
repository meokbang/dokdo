using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 기존 포인터 Image 하나만 사용해 내부가 비어 있는 노란색 테두리를 표시합니다.
/// 별도의 UI 오브젝트나 Graphic을 생성하지 않아 메뉴 초기화 순서에 영향을 주지 않습니다.
/// </summary>
public static class MenuPointerVisual
{
    private static Sprite outlineSprite;

    /// <summary>지정한 포인터 Image를 노란색 외곽선으로 바꾸고 레이캐스트를 끕니다.</summary>
    public static void Apply(RectTransform pointer)
    {
        // 일부 창이 비활성화된 상태에서 참조를 찾지 못해도 메뉴 초기화를 중단하지 않습니다.
        if (pointer == null) return;
        Image image = pointer.GetComponent<Image>();
        if (image == null) return;

        image.sprite = GetOutlineSprite();
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        image.raycastTarget = false;
        image.raycastPadding = Vector4.zero;
    }

    /// <summary>투명한 중앙과 3px 노란 테두리를 가진 9-slice 스프라이트를 한 번만 만듭니다.</summary>
    private static Sprite GetOutlineSprite()
    {
        if (outlineSprite != null) return outlineSprite;

        const int size = 16;
        const int border = 3;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        Color yellow = new Color(1f, 0.84f, 0.12f, 1f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, x < border || x >= size - border || y < border || y >= size - border ? yellow : Color.clear);
        texture.Apply();

        outlineSprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        outlineSprite.hideFlags = HideFlags.DontSave;
        return outlineSprite;
    }
}
