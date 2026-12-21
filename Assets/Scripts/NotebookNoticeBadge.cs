using TMPro;
using UnityEngine;

/// <summary>행동 창과 메모 원에서 함께 사용하는 빨간 새 내용 표시입니다.</summary>
public static class NotebookNoticeBadge
{
    static Texture2D texture;
    static Sprite sprite;

    static Sprite CircleSprite()
    {
        if (sprite != null) return sprite;
        texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.name = "NotebookNoticeCircle";
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                pixels[y * 32 + x] = new Vector2(x - 15.5f, y - 15.5f).sqrMagnitude <= 15.5f * 15.5f ? Color.white : Color.clear;
        texture.SetPixels(pixels); texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 32);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    public static GameObject Create(Transform parent, TMP_FontAsset font, float diameter = 32f)
    {
        var go = new GameObject("NotebookUnreadBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = new Vector2(-4, -4);
        rect.sizeDelta = new Vector2(diameter, diameter);
        var image = go.GetComponent<UnityEngine.UI.Image>();
        image.sprite = CircleSprite();
        image.color = new Color(.88f, .08f, .08f, 1f);
        image.raycastTarget = false;
        var label = new GameObject("Exclamation", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.fontSize = diameter * .8f; label.fontStyle = FontStyles.Bold;
        label.text = "!"; label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white; label.raycastTarget = false;
        go.SetActive(false);
        return go;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime()
    {
        if (sprite != null) Object.Destroy(sprite);
        if (texture != null) Object.Destroy(texture);
        sprite = null; texture = null;
    }
}
