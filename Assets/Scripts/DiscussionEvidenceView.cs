using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DiscussionEvidenceView : MonoBehaviour
{
    [SerializeField] RectTransform bar;
    [SerializeField] TextMeshProUGUI selectionTitle;
    [SerializeField] TextMeshProUGUI emptyMessage;
    [SerializeField] TMP_FontAsset font;
    [Min(1f)] [SerializeField] float selectedScale = 1.3f;
    [Min(.01f)] [SerializeField] float slideDuration = .24f;
    [SerializeField] Color selectedBorder = new Color(1f, 0.78f, 0.05f);
    readonly List<RectTransform> cards = new List<RectTransform>();
    readonly List<UnityEngine.UI.Outline> outlines = new List<UnityEngine.UI.Outline>();
    readonly List<UnityEngine.UI.Image> icons = new List<UnityEngine.UI.Image>();
    string[] names;
    Action<int> onSubmit;
    int selected, shownFrame;
    float displayedSelection, slideStart, slideElapsed;
    bool sliding, submitAfterSlide;
    public int SelectedIndex => selected;
    public int ItemCount => names == null ? 0 : names.Length;

    public void Show(string[] numberedNames, Action<int> submit, Sprite[] evidenceIcons = null)
    {
        names = numberedNames ?? Array.Empty<string>();
        onSubmit = submit;
        selected = 0;
        shownFrame = Time.frameCount;
        gameObject.SetActive(true);
        while (cards.Count < names.Length) CreateCard();
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].gameObject.SetActive(i < names.Length);
            if (i < names.Length)
            {
                cards[i].GetComponentInChildren<TextMeshProUGUI>().text = names[i];
                icons[i].sprite = evidenceIcons != null && i < evidenceIcons.Length ? evidenceIcons[i] : null;
                icons[i].enabled = icons[i].sprite != null;
            }
        }
        if (emptyMessage != null) emptyMessage.gameObject.SetActive(names.Length == 0);
        SelectImmediate(0);
    }

    void CreateCard()
    {
        var card = new GameObject("Evidence " + (cards.Count + 1), typeof(RectTransform)).GetComponent<RectTransform>();
        card.SetParent(bar, false);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(100f, 150f);
        // 투명한 카드 영역이 마우스 클릭을 받고, 그림과 이름은 클릭을 가로채지 않습니다.
        var hitArea = card.gameObject.AddComponent<UnityEngine.UI.Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;
        var button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hitArea;
        button.transition = UnityEngine.UI.Selectable.Transition.None;
        // 확인 키 처리는 PollInput에서만 수행해 EventSystem의 중복 Submit을 방지합니다.
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        int index = cards.Count;
        button.onClick.AddListener(() => ClickCard(index));
        var square = new GameObject("Placeholder", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        square.transform.SetParent(card, false);
        square.rectTransform.anchorMin = square.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        square.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        square.rectTransform.sizeDelta = new Vector2(86f, 86f);
        square.color = new Color(0.5f, 0.5f, 0.5f);
        square.raycastTarget = false;
        var outline = square.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = selectedBorder;
        outline.effectDistance = new Vector2(3f, -3f);
        outlines.Add(outline);
        // 선택 테두리는 사각 배경에 유지하고, 증거품 그림은 내부에 비율을 보존해 표시합니다.
        var icon = new GameObject("EvidenceIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        icon.transform.SetParent(square.transform, false);
        icon.rectTransform.anchorMin = Vector2.zero;
        icon.rectTransform.anchorMax = Vector2.one;
        icon.rectTransform.offsetMin = Vector2.one * 4f;
        icon.rectTransform.offsetMax = Vector2.one * -4f;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icons.Add(icon);
        var caption = new GameObject("Caption", typeof(RectTransform), typeof(UnityEngine.UI.Image))
            .GetComponent<UnityEngine.UI.Image>();
        caption.transform.SetParent(card, false);
        caption.rectTransform.anchoredPosition = new Vector2(0f, -52f);
        caption.rectTransform.sizeDelta = new Vector2(136f, 42f);
        caption.color = new Color(.34f, .34f, .34f, .5f);
        caption.raycastTarget = false;
        caption.gameObject.AddComponent<DiscussionPanelBorder>();

        var label = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(caption.transform, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(10f, 4f);
        label.rectTransform.offsetMax = new Vector2(-10f, -4f);
        label.font = font;
        label.fontSize = label.fontSizeMax = 20f;
        label.fontSizeMin = 13f;
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        cards.Add(card);
    }

    /// <summary>다른 카드는 선택만 바꾸고, 이미 선택된 카드를 다시 클릭하면 확정합니다.</summary>
    void ClickCard(int index)
    {
        if (!gameObject.activeInHierarchy || Time.frameCount <= shownFrame ||
            DialogueHistoryView.IsBlocking || names == null || index < 0 || index >= names.Length) return;
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        if (index == selected) Submit();
        else BeginSlide(index);
    }

    void Update()
    {
        if (DialogueHistoryView.IsBlocking) return;
        AdvanceSlide(Time.unscaledDeltaTime);
    }

    void AdvanceSlide(float deltaTime)
    {
        if (!sliding) return;
        slideElapsed += Mathf.Max(0f, deltaTime);
        float progress = Mathf.Clamp01(slideElapsed / Mathf.Max(.01f, slideDuration));
        displayedSelection = Mathf.Lerp(slideStart, selected, Mathf.SmoothStep(0f, 1f, progress));
        Refresh();
        if (progress < 1f) return;
        sliding = false;
        if (submitAfterSlide)
        {
            submitAfterSlide = false;
            Submit();
        }
    }

    void BeginSlide(int index)
    {
        if (index == selected) return;
        selected = index;
        // 연속 입력도 현재 화면 위치에서 이어 가므로 카드가 순간 이동하지 않습니다.
        slideStart = displayedSelection;
        slideElapsed = 0f;
        sliding = true;
        submitAfterSlide = false;
    }

    // 창을 다시 열 때 이전 증거품 복원은 이동 연출 없이 처리합니다.
    public void SelectImmediate(int index)
    {
        if (names == null) return;
        selected = names.Length == 0 ? 0 : (index % names.Length + names.Length) % names.Length;
        displayedSelection = selected;
        sliding = submitAfterSlide = false;
        Refresh();
    }

    void Refresh()
    {
        float gap = Mathf.Clamp(bar.rect.width * 0.14f, 155f, 180f);
        for (int i = 0; i < names.Length; i++)
        {
            cards[i].anchoredPosition = new Vector2((i - displayedSelection) * gap, 0f);
            float focus = Mathf.Clamp01(1f - Mathf.Abs(i - displayedSelection));
            cards[i].localScale = Vector3.one * Mathf.Lerp(1f, selectedScale, focus);
            outlines[i].enabled = i == selected;
        }
        selectionTitle.text = names.Length == 0 ? "보유한 증거품이 없습니다." : names[selected] + " 선택";
    }

    public void MoveSelection(int step)
    {
        if (!gameObject.activeInHierarchy || names == null || names.Length == 0) return;
        BeginSlide((selected + step % names.Length + names.Length) % names.Length);
    }

    public void Submit()
    {
        if (names == null || names.Length == 0 || !gameObject.activeInHierarchy) return;
        // 이동 중 확인해도 화면에 보이는 선택과 제출되는 증거품이 어긋나지 않습니다.
        if (sliding) { submitAfterSlide = true; return; }
        onSubmit?.Invoke(selected);
    }

    public void PollInput()
    {
        if (!gameObject.activeInHierarchy || Time.frameCount <= shownFrame) return;
        int step = 0;
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame) step--;
            if (keyboard.rightArrowKey.wasPressedThisFrame) step++;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.LeftArrow)) step = -1;
        if (Input.GetKeyDown(KeyCode.RightArrow)) step = 1;
#endif
        if (step != 0) MoveSelection(step);
        if (GameplayInput.DialoguePressed) Submit();
    }

    void OnDisable() { sliding = submitAfterSlide = false; }

    public void Hide()
    {
        sliding = submitAfterSlide = false;
        gameObject.SetActive(false);
        onSubmit = null;
    }
}
