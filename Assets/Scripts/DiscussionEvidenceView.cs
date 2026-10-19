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
    [SerializeField] Color selectedBorder = new Color(1f, 0.78f, 0.05f);
    readonly List<RectTransform> cards = new List<RectTransform>();
    readonly List<UnityEngine.UI.Outline> outlines = new List<UnityEngine.UI.Outline>();
    string[] names;
    Action<int> onSubmit;
    int selected, shownFrame;
    public int SelectedIndex => selected;
    public int ItemCount => names == null ? 0 : names.Length;

    public void Show(string[] numberedNames, Action<int> submit)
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
            if (i < names.Length) cards[i].GetComponentInChildren<TextMeshProUGUI>().text = names[i];
        }
        if (emptyMessage != null) emptyMessage.gameObject.SetActive(names.Length == 0);
        Refresh();
    }

    void CreateCard()
    {
        var card = new GameObject("Evidence " + (cards.Count + 1), typeof(RectTransform)).GetComponent<RectTransform>();
        card.SetParent(bar, false);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(100f, 150f);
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
        var label = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(card, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -52f);
        label.rectTransform.sizeDelta = new Vector2(178f, 34f);
        label.font = font;
        label.fontSize = label.fontSizeMax = 20f;
        label.fontSizeMin = 13f;
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.08f, 0.08f, 0.1f);
        label.raycastTarget = false;
        cards.Add(card);
    }

    void Refresh()
    {
        float gap = Mathf.Min(180f, bar.rect.width * 0.14f);
        for (int i = 0; i < names.Length; i++)
        {
            cards[i].anchoredPosition = new Vector2((i - selected) * gap, 0f);
            cards[i].localScale = Vector3.one * (i == selected ? selectedScale : 1f);
            outlines[i].enabled = i == selected;
        }
        selectionTitle.text = names.Length == 0 ? "보유한 증거품이 없습니다." : names[selected] + " 선택";
    }

    public void MoveSelection(int step)
    {
        if (!gameObject.activeInHierarchy || names == null || names.Length == 0) return;
        selected = (selected + step % names.Length + names.Length) % names.Length;
        Refresh();
    }

    public void Submit()
    {
        if (names == null || names.Length == 0 || !gameObject.activeInHierarchy) return;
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

    public void Hide()
    {
        gameObject.SetActive(false);
        onSubmit = null;
    }
}
