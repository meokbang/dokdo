using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UButton = UnityEngine.UI.Button;

// 기존 종이 버튼에 해상도 펼침 목록과 적용 동작을 연결합니다.
public sealed class ResolutionDropdownSetting : MonoBehaviour
{
    [SerializeField] UButton selector;
    [SerializeField] UButton apply;
    [SerializeField] Text rowLabel;
    readonly List<Vector2Int> resolutions = new();
    readonly List<UButton> options = new();
    Action focusSelector;
    RectTransform popup;
    ScrollRect scroll;
    int pendingIndex, highlightedIndex, openedFrame;
    int repeatDirection;
    float nextRepeatTime;
    const float NavigationRepeatDelay = .25f;
    const float NavigationRepeatInterval = .06f;
    public bool IsOpen => popup != null;
    public Vector2Int PendingResolution => resolutions[pendingIndex];
    public IReadOnlyList<Vector2Int> Resolutions => resolutions;

    public void Configure(UButton selectorButton, UButton applyButton, UButton obsoleteButton, Text label, Action focus)
    {
        selector = selectorButton;
        apply = applyButton;
        rowLabel = label;
        focusSelector = focus;
        if (obsoleteButton != null) obsoleteButton.gameObject.SetActive(false);
        selector.onClick = new UButton.ButtonClickedEvent();
        selector.onClick.AddListener(Open);
        apply.onClick = new UButton.ButtonClickedEvent();
        apply.onClick.AddListener(Apply);
        selector.navigation = apply.navigation = new Navigation { mode = Navigation.Mode.None };
        var template = selector.GetComponentInChildren<Text>(true);
        var caption = apply.GetComponentInChildren<Text>(true);
        caption.font = template.font;
        caption.fontStyle = template.fontStyle;
        caption.color = template.color;
        caption.text = "적용";
        Layout();
        RefreshOptions();
    }

    void Layout()
    {
        var panel = (RectTransform)transform;
        float left = -panel.rect.width * .5f + 8f;
        float width = Mathf.Max(120f, panel.rect.width - 204f);
        float y = rowLabel.rectTransform.anchoredPosition.y;
        rowLabel.text = "해상도";
        Place(rowLabel.rectTransform, new Vector2(left + 40f, y), new Vector2(80, 40));
        Place((RectTransform)selector.transform, new Vector2(left + 88f + width * .5f, y), new Vector2(width, 62));
        Place((RectTransform)apply.transform, new Vector2(left + 96f + width + 42f, y), new Vector2(84, 62));
        foreach (var button in new[] { selector, apply })
        {
            var artwork = button.GetComponent<Image>();
            if (artwork != null) artwork.preserveAspect = false;
            var text = button.GetComponentInChildren<Text>(true);
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = 18;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.rectTransform.anchorMin = new Vector2(.14f, .23f);
            text.rectTransform.anchorMax = new Vector2(.86f, .76f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
    }

    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static List<Vector2Int> BuildOptions(IEnumerable<Vector2Int> supported, Vector2Int current)
    {
        var unique = new HashSet<Vector2Int>();
        foreach (var size in supported)
            if (size.x > 0 && size.y > 0) unique.Add(size);
        if (current.x > 0 && current.y > 0) unique.Add(current);
        if (unique.Count == 0) unique.Add(new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height)));
        var result = new List<Vector2Int>(unique);
        result.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return result;
    }

    public void RefreshOptions()
    {
        if (IsOpen) Close(false);
        var supported = new List<Vector2Int>();
        foreach (var size in Screen.resolutions) supported.Add(new Vector2Int(size.width, size.height));
        resolutions.Clear();
        resolutions.AddRange(BuildOptions(supported, GameSettings.Resolution));
        pendingIndex = Mathf.Max(0, resolutions.IndexOf(GameSettings.Resolution));
        RefreshCaption();
    }

    void RefreshCaption()
    {
        if (selector == null || resolutions.Count == 0) return;
        var size = resolutions[pendingIndex];
        selector.GetComponentInChildren<Text>(true).text = $"{size.x}×{size.y}  ▾";
    }

    public void Open()
    {
        if (IsOpen || selector == null || !gameObject.activeInHierarchy) return;
        focusSelector?.Invoke();
        var canvas = selector.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = new GameObject("ResolutionDropdownPopup", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        popup = overlay.GetComponent<RectTransform>();
        popup.SetParent(canvas.transform, false);
        popup.anchorMin = Vector2.zero; popup.anchorMax = Vector2.one;
        popup.offsetMin = popup.offsetMax = Vector2.zero;
        var overlayCanvas = overlay.GetComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 32761;
        var blocker = Rect("OutsideClick", popup);
        blocker.anchorMin = Vector2.zero; blocker.anchorMax = Vector2.one;
        blocker.offsetMin = blocker.offsetMax = Vector2.zero;
        var blockerImage = blocker.gameObject.AddComponent<Image>(); blockerImage.color = Color.clear;
        var blockerButton = blocker.gameObject.AddComponent<UButton>();
        blockerButton.targetGraphic = blockerImage;
        blockerButton.onClick.AddListener(() => Close());
        var view = DefaultControls.CreateScrollView(new DefaultControls.Resources());
        view.name = "ResolutionList";
        var listRect = (RectTransform)view.transform;
        listRect.SetParent(popup, false);
        listRect.anchorMin = listRect.anchorMax = new Vector2(.5f, .5f);
        listRect.pivot = new Vector2(0f, 1f);
        var buttonRect = (RectTransform)selector.transform;
        var corners = new Vector3[4]; buttonRect.GetWorldCorners(corners);
        var bottomLeft = (Vector2)popup.InverseTransformPoint(corners[0]);
        var bottomRight = (Vector2)popup.InverseTransformPoint(corners[3]);
        float width = bottomRight.x - bottomLeft.x;
        float height = Mathf.Min(206f, resolutions.Count * 35f + 12f);
        listRect.sizeDelta = new Vector2(width, height);
        float x = Mathf.Clamp(bottomLeft.x, popup.rect.xMin + 6f, popup.rect.xMax - width - 6f);
        float y = bottomLeft.y - 3f;
        if (y - height < popup.rect.yMin + 6f) y = popup.InverseTransformPoint(corners[1]).y + height + 3f;
        listRect.anchoredPosition = new Vector2(x, y);
        var background = view.GetComponent<Image>(); background.color = new Color(1f, .94f, .80f);
        var outline = view.AddComponent<Outline>(); outline.effectColor = new Color(.34f, .25f, .15f); outline.effectDistance = new Vector2(1.5f, -1.5f);
        scroll = view.GetComponent<ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true; scroll.inertia = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        scroll.horizontalScrollbar.gameObject.SetActive(false); scroll.horizontalScrollbar = null;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        var scrollbarRect = (RectTransform)scroll.verticalScrollbar.transform;
        scrollbarRect.anchorMin = new Vector2(1, 0); scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.pivot = new Vector2(1, 1);
        scrollbarRect.anchoredPosition = new Vector2(-4, -6);
        scrollbarRect.sizeDelta = new Vector2(10, -12);
        scrollbarRect.GetComponent<Image>().color = new Color(.55f, .43f, .27f, .25f);
        scroll.verticalScrollbar.targetGraphic.color = new Color(.65f, .49f, .28f);
        scroll.viewport.anchorMin = Vector2.zero; scroll.viewport.anchorMax = Vector2.one;
        scroll.viewport.offsetMin = new Vector2(5, 6); scroll.viewport.offsetMax = new Vector2(-18, -6);
        var content = scroll.content;
        content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false; layout.spacing = 1f;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var template = selector.GetComponentInChildren<Text>(true);
        options.Clear();
        for (int i = 0; i < resolutions.Count; i++)
        {
            int index = i;
            var rect = Rect("Resolution " + i, content);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<UButton>(); button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => Choose(index));
            var text = Rect("Label", rect).gameObject.AddComponent<Text>();
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(5, 0); text.rectTransform.offsetMax = new Vector2(-5, 0);
            text.font = template.font; text.fontStyle = template.fontStyle; text.fontSize = 17;
            text.color = Color.black; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.text = $"{resolutions[i].x}×{resolutions[i].y}";
            var trigger = rect.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => Highlight(index, false)); trigger.triggers.Add(enter);
            options.Add(button);
        }
        openedFrame = Time.frameCount;
        ResetNavigationRepeat();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Highlight(pendingIndex, true);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    void Highlight(int index, bool reveal)
    {
        highlightedIndex = Mathf.Clamp(index, 0, resolutions.Count - 1);
        for (int i = 0; i < options.Count; i++)
            options[i].GetComponent<Image>().color = i == highlightedIndex ? new Color(.94f, .77f, .43f) : Color.clear;
        if (!reveal || scroll == null) return;
        Canvas.ForceUpdateCanvases();
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, options[highlightedIndex].transform);
        var position = scroll.content.anchoredPosition;
        if (bounds.max.y > scroll.viewport.rect.yMax) position.y -= bounds.max.y - scroll.viewport.rect.yMax;
        else if (bounds.min.y < scroll.viewport.rect.yMin) position.y += scroll.viewport.rect.yMin - bounds.min.y;
        position.y = Mathf.Clamp(position.y, 0, Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height));
        scroll.StopMovement(); scroll.content.anchoredPosition = position;
    }

    public bool HandleInput()
    {
        if (!IsOpen) return false;
        if (Time.frameCount <= openedFrame) return true;
        if (GameplayInput.CancelPressed || GameplayInput.MenuPressed) { Close(); return true; }
        if (GameplayInput.ConfirmPressed) { Choose(highlightedIndex); return true; }
        var keyboard = Keyboard.current;
        if (keyboard == null) { ResetNavigationRepeat(); return true; }
        bool up = keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed;
        bool down = keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed;
        int direction = up == down ? 0 : up ? -1 : 1;
        bool pressed = direction < 0
            ? keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame
            : direction > 0 && (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame);
        MoveSelection(direction, pressed, Time.unscaledTime);
        return true;
    }

    void ResetNavigationRepeat()
    {
        repeatDirection = 0;
        nextRepeatTime = 0f;
    }

    void MoveSelection(int direction, bool pressed, float now)
    {
        if (direction == 0) { ResetNavigationRepeat(); return; }
        if (pressed || repeatDirection != direction)
        {
            repeatDirection = direction;
            nextRepeatTime = now + NavigationRepeatDelay;
            if (pressed) Highlight(highlightedIndex + direction, true);
            return;
        }
        if (now < nextRepeatTime) return;
        int steps = Mathf.FloorToInt((now - nextRepeatTime) / NavigationRepeatInterval) + 1;
        nextRepeatTime += steps * NavigationRepeatInterval;
        Highlight(highlightedIndex + direction * steps, true);
    }

    public void Choose(int index)
    {
        if (index < 0 || index >= resolutions.Count) return;
        pendingIndex = index;
        RefreshCaption();
        Close();
    }

    public void Apply()
    {
        if (resolutions.Count > 0) GameSettings.SetResolution(PendingResolution);
    }

    public void Close(bool restoreFocus = true)
    {
        ResetNavigationRepeat();
        if (popup == null) return;
        popup.gameObject.SetActive(false);
        Destroy(popup.gameObject);
        popup = null; scroll = null; options.Clear();
        if (restoreFocus) focusSelector?.Invoke();
    }

    void OnDisable() => Close(false);
    void OnDestroy() => Close(false);
}
