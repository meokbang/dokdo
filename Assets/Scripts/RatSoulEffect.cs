using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class RatSoulEffect : MonoBehaviour
{
    [SerializeField] Sprite[] frames = new Sprite[0];
    [Header("영혼 애니메이션")]
    [Min(0.01f)] [SerializeField] float duration = 1.2f;
    [Min(0.1f)] [SerializeField] float framesPerSecond = 8f;
    [Min(0.001f)] [SerializeField] float startScale = 0.15f;
    [Min(0.001f)] [SerializeField] float endScale = 1.2f;
    [Header("영혼 이동 (초당 월드 거리)")]
    [SerializeField] Vector2 driftVelocity = new Vector2(0.35f, 0.35f);
    Vector3 startPosition;
    SpriteRenderer spriteRenderer;
    Color tint;
    float elapsed;

    void OnEnable()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        tint = spriteRenderer.color;
        elapsed = 0f;
        startPosition = transform.position;
        RenderFrame();
    }

    void Update() => Advance(Time.deltaTime);

    void Advance(float deltaTime)
    {
        elapsed += Mathf.Max(0f, deltaTime);
        RenderFrame();
        if (elapsed >= Mathf.Max(0.01f, duration)) Destroy(gameObject);
    }

    void RenderFrame()
    {
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        transform.position = startPosition + (Vector3)(driftVelocity * Mathf.Min(elapsed, Mathf.Max(0.01f, duration)));
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
        spriteRenderer.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - t));
        if (frames == null || frames.Length == 0) return;
        int index = Mathf.FloorToInt(elapsed * Mathf.Max(0.1f, framesPerSecond)) % frames.Length;
        if (frames[index] != null) spriteRenderer.sprite = frames[index];
    }
}
