using UnityEngine;

/// <summary>플레이어는 통과하지만 돌은 들어갈 수 없는 경계 타일 영역입니다.</summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class RockPushBlocker : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnDrawGizmosSelected()
    {
        var collider = GetComponent<BoxCollider2D>();
        if (collider == null) return;
        Gizmos.color = new Color(1f, .5f, 0f, 1f);
        Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
    }
}
