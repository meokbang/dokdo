using UnityEngine;

// 뒤쪽 경사 통로에서만 언덕을 플레이어보다 앞에 표시합니다.
public sealed class HillPassageDepth : MonoBehaviour
{
    [SerializeField] Renderer[] hillRenderers;
    [SerializeField] Vector2 leftEnd = new Vector2(-2f, .5f);
    [SerializeField] Vector2 rightEnd = new Vector2(2f, -.5f);
    [SerializeField, Min(0f)] float entrancePadding = .4f;
    [SerializeField, Min(.05f)] float passageHalfWidth = .45f;
    [SerializeField] int foregroundOrder = 11;
    int[] originalOrders;
    int lowestOriginalOrder;
    Move player;

    void Awake()
    {
        originalOrders = new int[hillRenderers == null ? 0 : hillRenderers.Length];
        lowestOriginalOrder = int.MaxValue;
        for (int i = 0; i < originalOrders.Length; i++)
            if (hillRenderers[i] != null)
            {
                originalOrders[i] = hillRenderers[i].sortingOrder;
                lowestOriginalOrder = Mathf.Min(lowestOriginalOrder, originalOrders[i]);
            }
    }
    void LateUpdate()
    {
        if (player == null)
            foreach (var candidate in Object.FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        bool behind = false;
        if (player != null)
        {
            Vector2 left = transform.TransformPoint(leftEnd), right = transform.TransformPoint(rightEnd);
            Vector2 position = player.transform.position;
            float height = Mathf.Lerp(left.y, right.y, Mathf.InverseLerp(left.x, right.x, position.x));
            behind = position.x >= left.x - entrancePadding && position.x <= right.x + entrancePadding &&
                Mathf.Abs(position.y - height) <= passageHalfWidth;
        }
        if (originalOrders == null) return;
        for (int i = 0; i < originalOrders.Length; i++)
            if (hillRenderers[i] != null) hillRenderers[i].sortingOrder = behind ? foregroundOrder + originalOrders[i] - lowestOriginalOrder : originalOrders[i];
    }
    void OnDisable()
    {
        if (originalOrders == null) return;
        for (int i = 0; i < originalOrders.Length; i++)
            if (hillRenderers[i] != null) hillRenderers[i].sortingOrder = originalOrders[i];
    }
}
