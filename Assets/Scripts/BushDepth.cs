using UnityEngine;

// 플레이어가 덤불 밑동보다 위쪽에 있으면 덤불에 가려지도록 표시 순서를 바꿉니다.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class BushDepth : MonoBehaviour
{
    [SerializeField] float baselineOffset;
    SpriteRenderer bush;
    SpriteRenderer playerSprite;
    Collider2D playerBody;
    Transform player;
    int originalOrder;

    void Awake()
    {
        bush = GetComponent<SpriteRenderer>();
        originalOrder = bush.sortingOrder;
    }

    void LateUpdate()
    {
        if (player == null)
        {
            // 다른 씬의 플레이어가 함께 존재해도 현재 덤불이 있는 씬만 참조합니다.
            foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene != gameObject.scene) continue;
                player = candidate.transform;
                playerBody = candidate.GetComponent<Collider2D>();
                playerSprite = candidate.GetComponent<SpriteRenderer>();
                break;
            }
        }
        if (player == null || playerSprite == null) return;

        // 걷기 애니메이션의 이미지 크기 대신 몸체 콜라이더의 발 위치를 기준으로 삼습니다.
        float feet = playerBody != null ? playerBody.bounds.min.y : player.position.y;
        float baseline = transform.position.y + baselineOffset;
        bush.sortingOrder = playerSprite.sortingOrder + (feet > baseline ? 1 : -1);
    }

    void OnDisable()
    {
        if (bush != null) bush.sortingOrder = originalOrder;
    }
}
