using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴 선택 포인터를 투명한 중앙과 노란색 테두리만 가진 9-슬라이스 이미지로 표시합니다.
/// 런타임에 스프라이트를 생성하므로 각 포인터에 별도 이미지 에셋을 연결할 필요가 없습니다.
/// </summary>
[RequireComponent(typeof(Image))]
public sealed class MenuPointerVisual : MonoBehaviour
{
    private static Sprite outlineSprite;

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        // 비활성 상태의 창에 붙은 포인터도 창을 열 때 반드시 외곽선 표현을 갱신합니다.
        Apply();
    }

    /// <summary>포인터의 기존 채움 이미지를 노란색 외곽선으로 바꾸고 UI 클릭을 가로막지 않게 합니다.</summary>
    public void Apply()
    {
        Image image = GetComponent<Image>();
        if (image == null) return;

        image.sprite = GetOutlineSprite();
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        image.raycastTarget = false;

        // 이미지를 늘려도 테두리 두께를 유지하며, 이미지의 내부/외부 패딩을 사용하지 않습니다.
        image.useSpriteMesh = false;
        image.pixelsPerUnitMultiplier = 1f;
    }

    private static Sprite GetOutlineSprite()
    {
        if (outlineSprite != null) return outlineSprite;

        const int size = 16;
        // 16px 원본에서 1px 테두리만 사용해 선택 영역을 가리지 않도록 합니다.
        const int border = 1;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "RuntimeMenuPointerOutline",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color transparent = new Color(0f, 0f, 0f, 0f);
        Color yellow = new Color(1f, 0.88f, 0f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                texture.SetPixel(x, y, isBorder ? yellow : transparent);
            }
        }
        texture.Apply();

        outlineSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        outlineSprite.name = "MenuPointerOutline";
        return outlineSprite;
    }
}
