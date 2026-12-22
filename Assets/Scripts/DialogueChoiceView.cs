using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 키보드와 마우스가 같은 선택 상태를 사용한다. 일반 대사 넘기기와 분리한다.
public class DialogueChoiceView : MonoBehaviour
{
    [SerializeField] Sprite normalSprite;
    [SerializeField] Sprite highlightedSprite;
    [SerializeField] Sprite pointerSprite;
    [Min(100f)] [SerializeField] float width = 405f;
    [Min(24f)] [SerializeField] float rowHeight = 55f;
    [Min(0f)] [SerializeField] float spacing = 6f;
    [SerializeField] float fontSize = 20f;
    [Min(0f)] [SerializeField] float centeredTextLeftPadding = 36f;
    [SerializeField] Color textColor = new Color(0.16f, 0.1f, 0.06f);
    RectTransform root;
    readonly List<UnityEngine.UI.Image> backgrounds = new List<UnityEngine.UI.Image>();
    readonly List<UnityEngine.UI.Image> pointers = new List<UnityEngine.UI.Image>();
    readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
    Action<int> onChoose;
    int count, selected, shownFrame;
    bool navigationAwaitingRelease;
    int lastNavigationFrame = -1;
    Vector2 lastPointer;
    Camera eventCamera;
    public bool IsVisible => root != null && root.gameObject.activeSelf;

    public void Show(RectTransform panel, TMP_FontAsset font, DialogueDatabase.Choice[] choices, Action<int> choose, bool centered = false, Vector2 centeredInsets = default, float textHeightScale = 1f)
    {
        if (root == null)
        {
            root = new GameObject("DialogueChoices", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(panel, false);
            root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-8f, 12f);
        }
        root.SetParent(panel, false);
        root.anchorMin = root.anchorMax = centered ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 1f);
        root.pivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 0f);
        root.anchoredPosition = centered ? new Vector2(0f, -10f) : new Vector2(-8f, 12f);
        count = choices.Length;
        onChoose = choose;
        selected = 0;
        shownFrame = Time.frameCount;
        navigationAwaitingRelease = GameplayInput.ChoiceNavigationHeld;
        lastPointer = GameplayInput.PointerPosition;
        var canvas = panel.GetComponentInParent<Canvas>();
        eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        // 선택지가 많으면 Canvas 높이에 맞게 행 크기를 줄인다.
        var canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        float available = canvasRect != null ? Mathf.Max(70f, canvasRect.rect.height - panel.rect.height - 60f) : 450f;
        float height = Mathf.Min(rowHeight, Mathf.Max(20f, (available - spacing * (count - 1)) / Mathf.Max(1, count)));
        if (centered) height = Mathf.Min(120f, (panel.rect.height * 0.7f - spacing * (count - 1)) / Mathf.Max(1, count));
        // 토론은 제목과 하단 안내를 제외한 영역 안에 선택지를 배치한다.
        // 별도 여백을 전달하지 않은 일반 대화 선택지는 기존 배치를 유지한다.
        if (centered && centeredInsets != Vector2.zero)
        {
            available = Mathf.Max(1f, panel.rect.height - centeredInsets.x - centeredInsets.y);
            height = Mathf.Min(120f, Mathf.Max(1f, (available - spacing * (count - 1)) / Mathf.Max(1, count)));
            root.anchoredPosition = new Vector2(0f, (centeredInsets.y - centeredInsets.x) * 0.5f);
        }
        root.sizeDelta = new Vector2(centered ? Mathf.Min(1040f, panel.rect.width * 0.84f) : Mathf.Min(width, Mathf.Max(100f, panel.rect.width - 16f)), count * (height + spacing) - spacing);
        while (backgrounds.Count < count) CreateRow();
        for (int i = 0; i < backgrounds.Count; i++)
        {
            bool active = i < count;
            backgrounds[i].gameObject.SetActive(active);
            if (!active) continue;
            var rt = backgrounds[i].rectTransform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, -i * (height + spacing));
            labels[i].font = font;
            labels[i].fontSizeMax = (centered ? 24f : Mathf.Min(fontSize, height * 0.42f)) * GameSettings.TextScale;
            labels[i].fontSizeMin = Mathf.Min(centered ? 14f : 10f, labels[i].fontSizeMax);
            labels[i].fontSize = labels[i].fontSizeMax;
            labels[i].text = (i < 9 ? (i + 1) + ". " : "") + PlayerIdentity.ResolveText(choices[i]?.text);
            // 버튼 크기는 유지하고 텍스트 영역만 중앙을 기준으로 세로 여백을 늘립니다.
            float baseInset = centered ? 14f : 4f;
            float textInset = baseInset + Mathf.Max(0f, height - baseInset * 2f) * (1f - Mathf.Clamp01(textHeightScale)) * .5f;
            labels[i].rectTransform.offsetMin = new Vector2(centered ? Mathf.Max(44f, centeredTextLeftPadding) : 24f, textInset);
            labels[i].rectTransform.offsetMax = new Vector2(centered ? -44f : -18f, -textInset);
            labels[i].color = centered ? Color.black : textColor;
            labels[i].overflowMode = centered ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
        }
        root.gameObject.SetActive(true);
        Refresh();
    }

    void CreateRow()
    {
        var image = new GameObject("Choice " + (backgrounds.Count + 1), typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        image.transform.SetParent(root, false);
        image.raycastTarget = true;
        image.type = UnityEngine.UI.Image.Type.Simple;
        backgrounds.Add(image);
        var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(image.transform, false);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(24f, 4f); text.rectTransform.offsetMax = new Vector2(-18f, -4f);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableAutoSizing = true; text.fontSizeMin = 10f; text.fontSizeMax = fontSize;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        labels.Add(text);
        var pointer = new GameObject("Pointer", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        pointer.transform.SetParent(image.transform, false);
        pointer.sprite = pointerSprite; pointer.preserveAspect = true; pointer.raycastTarget = false;
        pointer.rectTransform.anchorMin = pointer.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        pointer.rectTransform.sizeDelta = new Vector2(20f, 28f);
        pointer.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
        pointers.Add(pointer);
    }

    void Refresh()
    {
        for (int i = 0; i < count; i++)
        {
            backgrounds[i].sprite = i == selected ? highlightedSprite : normalSprite;
            backgrounds[i].color = Color.white;
            pointers[i].gameObject.SetActive(i == selected);
        }
    }

    public void PollInput(bool allowZ, bool allowClick)
    {
        if (MenuNavigationController.IsExitConfirmationBlocking) return;
        if (NotebookController.IsBlocking || DialogueHistoryView.IsBlocking || !IsVisible || Time.frameCount <= shownFrame) return;
        Vector2 pointer = GameplayInput.PointerPosition;
        int hovered = -1;
        for (int i = 0; i < count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(backgrounds[i].rectTransform, pointer, eventCamera)) { hovered = i; break; }
        if (allowClick && pointer != lastPointer && hovered >= 0) { selected = hovered; Refresh(); }
        lastPointer = pointer;
        if (!GameplayInput.ChoiceNavigationHeld) navigationAwaitingRelease = false;
        int step = GameplayInput.ChoiceNavigation;
        if (step != 0 && !navigationAwaitingRelease && lastNavigationFrame != Time.frameCount)
        {
            navigationAwaitingRelease = true;
            lastNavigationFrame = Time.frameCount;
            selected = Mathf.Clamp(selected + step, 0, count - 1);
            Refresh();
        }
        int number = GameplayInput.ChoiceNumberPressed;
        if (number >= 0 && number < count) { selected = number; Refresh(); onChoose?.Invoke(selected); return; }
        if (allowClick && GameplayInput.ClickPressed && hovered >= 0)
        { selected = hovered; Refresh(); onChoose?.Invoke(selected); return; }
        if (allowZ && GameplayInput.DialoguePressed) onChoose?.Invoke(selected);
    }

    public void Hide()
    {
        if (root != null) root.gameObject.SetActive(false);
        onChoose = null;
    }
}
