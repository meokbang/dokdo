using UnityEngine;
using UnityEngine.EventSystems;

public class MenuSelectionPointer : MonoBehaviour
{
    // Canvas 아래에 만든 SelectionPointer를 연결합니다.
    [SerializeField] private RectTransform pointer;

    // 버튼 왼쪽 끝과 삼각형 중심 사이의 거리입니다.
    [SerializeField] private float gap = 40f;

    [SerializeField, Min(0f)] private float animationDistance = 6f;
    [SerializeField, Min(0f)] private float animationSpeed = 4f;

    // 버튼의 네 모서리 위치를 담아 재사용합니다.
    private readonly Vector3[] corners = new Vector3[4];

    private void LateUpdate()
    {
        if (pointer == null)
            return;

        // EventSystem이 현재 선택하고 있는 오브젝트를 가져옵니다.
        GameObject selected = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;

        // 표시 중이고 조작 가능한 버튼인지 확인합니다.
        UnityEngine.UI.Button button = selected != null
            ? selected.GetComponent<UnityEngine.UI.Button>()
            : null;

        if (button == null ||
            !button.gameObject.activeInHierarchy ||
            !button.IsInteractable())
        {
            pointer.gameObject.SetActive(false);
            return;
        }

        RectTransform buttonRect = button.GetComponent<RectTransform>();
        RectTransform pointerParent = pointer.parent as RectTransform;

        if (buttonRect == null || pointerParent == null)
        {
            pointer.gameObject.SetActive(false);
            return;
        }

        pointer.gameObject.SetActive(true);

        // 모서리 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        buttonRect.GetWorldCorners(corners);

        // 왼쪽 아래와 왼쪽 위의 중간이 버튼 왼쪽 변의 중심입니다.
        Vector3 leftCenter = (corners[0] + corners[1]) * 0.5f;

        // 버튼 위치를 포인터 부모의 좌표로 변환합니다.
        Vector3 localPosition =
            pointerParent.InverseTransformPoint(leftCenter);

        // 버튼 왼쪽에서 gap만큼 떨어진 위치에 표시합니다.
        localPosition.x -= gap;
        localPosition.x += Mathf.Sin(Time.unscaledTime * animationSpeed) * animationDistance;
        localPosition.z = 0f;

        pointer.localPosition = localPosition;
    }
}