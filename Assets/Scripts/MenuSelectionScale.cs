using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>키보드 선택 또는 마우스가 가리키는 UI 하나만 부드럽게 확대합니다.</summary>
[DisallowMultipleComponent]
public sealed class MenuSelectionScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    private static MenuSelectionScale keyboardSelection;
    private static MenuSelectionScale hoveredSelection;
    private RectTransform rect;
    private UnityEngine.UI.Selectable selectable;
    private Vector3 originalScale;
    private float multiplier = 1f;
    private float velocity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        keyboardSelection = null;
        hoveredSelection = null;
    }

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        selectable = GetComponent<UnityEngine.UI.Selectable>();
        originalScale = transform.localScale;
    }

    private bool Available => isActiveAndEnabled && (selectable == null || selectable.interactable);

    public static void Select(RectTransform target)
    {
        hoveredSelection = null;
        if (target == null) { keyboardSelection = null; return; }
        var effect = target.GetComponent<MenuSelectionScale>();
        if (effect == null) effect = target.gameObject.AddComponent<MenuSelectionScale>();
        keyboardSelection = effect;
    }

    private void LateUpdate() => Animate(Time.unscaledDeltaTime);

    private void Animate(float deltaTime)
    {
        if (rect == null) return;
        var selected = hoveredSelection != null && hoveredSelection.Available ? hoveredSelection : keyboardSelection;
        float target = selected == this && Available ? 1.16f : 1f;
        multiplier = Mathf.SmoothDamp(multiplier, target, ref velocity, .055f, Mathf.Infinity, deltaTime);
        if (Mathf.Abs(multiplier - target) < .0001f) multiplier = target;
        rect.localScale = originalScale * multiplier;
    }

    private void OnDisable()
    {
        if (rect != null) rect.localScale = originalScale;
        multiplier = 1f;
        velocity = 0;
        if (keyboardSelection == this) keyboardSelection = null;
        if (hoveredSelection == this) hoveredSelection = null;
    }

    public void OnPointerEnter(PointerEventData eventData) { if (Available) hoveredSelection = this; }
    public void OnPointerExit(PointerEventData eventData) { if (hoveredSelection == this) hoveredSelection = null; }
    public void OnSelect(BaseEventData eventData) => Select(GetComponent<RectTransform>());
    public void OnDeselect(BaseEventData eventData) { if (keyboardSelection == this) keyboardSelection = null; }
}
