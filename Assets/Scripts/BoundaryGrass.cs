using UnityEngine;

// 플레이어는 통과하는 Trigger. 돌 밀기와 쥐 이동에서만 장애물로 취급한다.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class BoundaryGrass : MonoBehaviour
{
    [Header("랜덤으로 사용할 잔디 이미지")]
    public Sprite[] grassSprites;
    public bool randomizeOnStart = true;

    void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        if (randomizeOnStart) RandomizeAppearance();
    }

    [ContextMenu("잔디 이미지 랜덤 선택")]
    public void RandomizeAppearance()
    {
        if (grassSprites == null || grassSprites.Length == 0) return;
        var sprite = grassSprites[Random.Range(0, grassSprites.Length)];
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }

    void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        GetComponent<BoxCollider2D>().size = Vector2.one;
        GetComponent<SpriteRenderer>().sortingOrder = -10;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        var collider = GetComponent<BoxCollider2D>();
        if (collider != null) Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
    }
}
