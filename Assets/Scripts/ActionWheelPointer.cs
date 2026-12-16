using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ActionWheelPointer : MonoBehaviour, IPointerEnterHandler
{
    public ActionQuickSlotController controller;
    public int slot;
    public void OnPointerEnter(PointerEventData eventData) => controller.SelectSlot(slot);
}
