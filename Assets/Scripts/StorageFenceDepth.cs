using UnityEngine;

// 울타리 밑면보다 뒤에 서면 울타리를 플레이어 앞에 그립니다.
public sealed class StorageFenceDepth : MonoBehaviour
{
    [SerializeField] SpriteRenderer[] fences;
    [SerializeField] int frontSortingOrder = 1;
    [SerializeField] int behindSortingOrder = 11;
    Move player;
    Collider2D playerBody;

    void LateUpdate()
    {
        if (player == null)
        {
            foreach (var candidate in Object.FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene)
                {
                    player = candidate;
                    playerBody = player.GetComponent<Collider2D>();
                    break;
                }
        }
        if (player == null || fences == null || fences.Length == 0) return;
        float baseline = float.PositiveInfinity;
        foreach (var fence in fences)
            if (fence != null) baseline = Mathf.Min(baseline, fence.bounds.min.y);
        if (float.IsPositiveInfinity(baseline)) return;
        float feet = playerBody != null ? playerBody.bounds.min.y : player.transform.position.y;
        int order = feet > baseline ? behindSortingOrder : frontSortingOrder;
        foreach (var fence in fences)
            if (fence != null) fence.sortingOrder = order;
    }
}