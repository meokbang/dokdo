using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Only the current conversation is recorded; dialogue assets are never changed.
public class DialogueHistoryView : MonoBehaviour
{
    public sealed class Entry
    {
        public string speaker, text;
        public bool isPlayer;
    }
    static readonly List<Entry> entries = new List<Entry>();
    static DialogueHistoryView opened;
    static int blockedFrame = -1;
    static int version;
    public static IReadOnlyList<Entry> Entries => entries;
    public static bool IsBlocking => opened != null || blockedFrame == Time.frameCount;
    RectTransform overlay, content;
    UnityEngine.UI.ScrollRect scroll;
    TMP_FontAsset font;
    UnityEngine.UI.RawImage backdropView;
    Texture2D backdrop;
    Coroutine capture;
    int renderedVersion = -1;
    public void RefreshFontSize()
    {
        renderedVersion = -1;
        if (opened == this) Render();
    }
    readonly List<TextMeshProUGUI> rows = new List<TextMeshProUGUI>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        entries.Clear();
        opened = null;
        blockedFrame = -1;
        version = 0;
    }

    public static void ClearConversation()
    {
        if (opened != null) opened.Hide();
        entries.Clear();
        version++;
    }

    public static Entry Begin(string speaker, bool isPlayer)
    {
        var entry = new Entry { speaker = PlayerIdentity.ResolveSpeaker(speaker), text = "", isPlayer = isPlayer };
        entries.Add(entry);
        return entry;
    }

    public static void Reveal(Entry entry, string text)
    {
        if (entry == null || entry.text == text) return;
        entry.text = text ?? "";
        version++;
    }

    public void Toggle(TMP_FontAsset dialogueFont)
    {
        if (opened == this) { Hide(); return; }
        if (opened != null) opened.Hide();
        if (overlay == null) Build(dialogueFont);
        overlay.gameObject.SetActive(false);
        overlay.SetAsLastSibling();
        opened = this;
        blockedFrame = Time.frameCount;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        capture = StartCoroutine(CaptureBackground());
    }

    System.Collections.IEnumerator CaptureBackground()
    {
        yield return new WaitForEndOfFrame();
        capture = null;
        if (opened != this) yield break;
        var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        if (screenshot != null)
        {
            int width = Mathf.Max(1, screenshot.width / 8), height = Mathf.Max(1, screenshot.height / 8);
            var target = RenderTexture.GetTemporary(width, height, 0);
            var previous = RenderTexture.active;
            Graphics.Blit(screenshot, target);
            RenderTexture.active = target;
            backdrop = new Texture2D(width, height, TextureFormat.RGB24, false);
            backdrop.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = backdrop.GetPixels();
            var blurred = new Color[pixels.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Color sum = Color.clear;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            sum += pixels[Mathf.Clamp(y + dy, 0, height - 1) * width + Mathf.Clamp(x + dx, 0, width - 1)];
                    blurred[y * width + x] = sum / 9f;
                }
            backdrop.SetPixels(blurred);
            backdrop.Apply(false, true);
            backdrop.filterMode = FilterMode.Bilinear;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(screenshot);
            backdropView.texture = backdrop;
        }
        overlay.gameObject.SetActive(true);
        Render();
    }

    void Update()
    {
        if (MenuNavigationController.IsExitConfirmationBlocking) return;
        if (opened != this) return;
        if (GameplayInput.HistoryClosePressed) { Hide(); return; }
        int step = GameplayInput.ChoiceNavigation;
        if (step != 0 && content.rect.height > scroll.viewport.rect.height)
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - step * 0.12f);
    }

    public void Hide()
    {
        if (opened != this) return;
        opened = null;
        blockedFrame = Time.frameCount;
        if (capture != null) { StopCoroutine(capture); capture = null; }
        if (overlay != null) overlay.gameObject.SetActive(false);
        if (backdropView != null) backdropView.texture = null;
        if (backdrop != null) { Destroy(backdrop); backdrop = null; }
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    void OnDisable() { Hide(); }
    void OnDestroy()
    {
        Hide();
        if (overlay != null) Destroy(overlay.gameObject);
    }

    RectTransform Rect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    void Fill(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    UnityEngine.UI.Image Image(RectTransform rt, Color color, bool raycast = true)
    {
        var image = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color; image.raycastTarget = raycast;
        return image;
    }

    TextMeshProUGUI Text(string name, Transform parent, string value, float size)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.enableAutoSizing = false;
        text.text = value; text.color = Color.white;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }

    void Build(TMP_FontAsset dialogueFont)
    {
        font = dialogueFont;
        overlay = Rect("DialogueHistory", null);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay.gameObject, gameObject.scene);
        var canvas = overlay.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true; canvas.sortingOrder = 30000;
        var scaler = overlay.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        overlay.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        // A translucent veil softens the game behind the log without changing world materials.
        Image(overlay, Color.clear);
        var background = Rect("BlurredGame", overlay);
        Fill(background, Vector2.zero, Vector2.one);
        backdropView = background.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        backdropView.raycastTarget = false;
        var veil = Rect("DimBackground", overlay);
        Fill(veil, Vector2.zero, Vector2.one);
        Image(veil, new Color(0.05f, 0.06f, 0.09f, 0.55f));
        var panel = Rect("HistoryPanel", overlay);
        Fill(panel, new Vector2(0.16f, 0.1f), new Vector2(0.84f, 0.9f));
        Image(panel, new Color(0f, 0f, 0f, 0.2f));
        var title = Text("Title", panel, "대화 기록", 25);
        Fill(title.rectTransform, new Vector2(0, 1), Vector2.one);
        title.rectTransform.offsetMin = new Vector2(26, -60);
        title.rectTransform.offsetMax = new Vector2(-160, -12);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        var close = Rect("Close", panel);
        Fill(close, Vector2.one, Vector2.one);
        close.pivot = Vector2.one; close.sizeDelta = new Vector2(132, 42);
        close.anchoredPosition = new Vector2(-18, -12);
        Image(close, new Color(0.12f, 0.12f, 0.12f, 0.8f));
        close.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(Hide);
        var closeLabel = Text("Label", close, "닫기 · 메뉴 키", 17);
        Fill(closeLabel.rectTransform, Vector2.zero, Vector2.one);
        closeLabel.alignment = TextAlignmentOptions.Center;

        var scrollRoot = Rect("ScrollView", panel);
        Fill(scrollRoot, Vector2.zero, Vector2.one);
        scrollRoot.offsetMin = new Vector2(26, 46); scrollRoot.offsetMax = new Vector2(-22, -70);
        scroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35;
        var viewport = Rect("Viewport", scrollRoot);
        Fill(viewport, Vector2.zero, Vector2.one);
        viewport.offsetMax = new Vector2(-14, 0);
        Image(viewport, Color.white);
        viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
        content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 10, 10); layout.spacing = 22;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content;
        var track = Rect("Scrollbar", scrollRoot);
        Fill(track, new Vector2(1, 0), Vector2.one);
        track.offsetMin = new Vector2(-8, 0);
        Image(track, new Color(1f, 1f, 1f, 0.12f));
        var handle = Rect("Handle", track); Fill(handle, Vector2.zero, Vector2.one);
        var handleImage = Image(handle, new Color(0.8f, 0.8f, 0.8f));
        var bar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
        bar.handleRect = handle; bar.targetGraphic = handleImage;
        bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
        var footer = Text("Help", panel, "마우스 휠 / 방향키로 이전 대화 보기", 16);
        Fill(footer.rectTransform, Vector2.zero, new Vector2(1, 0));
        footer.rectTransform.offsetMin = new Vector2(26, 8); footer.rectTransform.offsetMax = new Vector2(-26, 36);
        footer.alignment = TextAlignmentOptions.Center;
    }

    void Render()
    {
        if (renderedVersion == version) { RefreshScrollLayout(); return; }
        int used = 0;
        foreach (var entry in entries)
        {
            if (string.IsNullOrEmpty(entry.text)) continue;
            if (used == rows.Count) rows.Add(Text("HistoryEntry", content, "", 22));
            var row = rows[used++];
            row.fontSize = 22f * GameSettings.TextScale;
            row.gameObject.SetActive(true);
            row.alignment = string.IsNullOrWhiteSpace(entry.speaker) ? TextAlignmentOptions.Top :
                entry.isPlayer ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            row.text = string.IsNullOrWhiteSpace(entry.speaker) ? entry.text : entry.speaker + "\n" + entry.text;
        }
        for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        renderedVersion = version;
        RefreshScrollLayout();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
    }

    void RefreshScrollLayout()
    {
        // Text wrapping and ContentSizeFitter must settle before measuring the scrollbar.
        Canvas.ForceUpdateCanvases();
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        scroll.Rebuild(UnityEngine.UI.CanvasUpdate.PostLayout);
        float viewHeight = scroll.viewport.rect.height;
        float contentHeight = content.rect.height;
        var bar = scroll.verticalScrollbar;
        if (bar == null) return;
        bar.size = Mathf.Clamp01(viewHeight / Mathf.Max(viewHeight, contentHeight));
        bar.gameObject.SetActive(contentHeight > viewHeight + 0.5f);
    }
}
