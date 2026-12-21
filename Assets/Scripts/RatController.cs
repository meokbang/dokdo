using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public class RatController : MonoBehaviour
{
    public enum Facing { North, East, South, West }
    [Header("플레이 시작 시 바라보는 방향")]
    public Facing facing = Facing.East;
    public RatPuzzleManager manager;
    [Header("방향별 쥐 이미지 (선택 사항)")]
    public Sprite northSprite, eastSprite, southSprite, westSprite;
    public Transform directionMarker;
    public Transform directionVisual;
    [Header("사망 시 영혼 효과")]
    [SerializeField] RatSoulEffect deathEffectPrefab;
    RatSoulEffect activeSoul;
    [Header("보이는 움직임")]
    [Min(0.01f)] public float moveDuration = 0.25f;
    [Min(0.01f)] public float turnDuration = 0.2f;
    [Header("플레이어 발견 시 돌진")]
    [Min(0.01f)] public float catchSpeed = 28f;
    [Min(0.01f)] public float minimumCatchDuration = 0.075f;
    [Min(0.01f)] public float maximumCatchDuration = 0.375f;
    public bool IsCatchingPlayer { get; private set; }
    public bool IsBusy { get; private set; }
    public Vector2 ReservedPosition { get; private set; }
    Rigidbody2D body;
    bool interactionLockOwned;
    public bool IsAlive { get; private set; } = true;
    public Vector2 FacingDirection => facing == Facing.North ? Vector2.up :
        facing == Facing.East ? Vector2.right : facing == Facing.South ? Vector2.down : Vector2.left;

    void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = false;
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        ReservedPosition = transform.position;
        RefreshAppearance();
    }
    void Start() { if (manager == null) manager = RatPuzzleManager.GetOrCreateFor(gameObject); }
    void OnValidate() { RefreshAppearance(); }

    public void SetFacing(Vector2 direction)
    {
        facing = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
            ? (direction.x > 0 ? Facing.East : Facing.West)
            : (direction.y > 0 ? Facing.North : Facing.South);
        RefreshAppearance();
    }
    void RefreshAppearance()
    {
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer == null && directionVisual != null)
            renderer = directionVisual.GetComponentInChildren<SpriteRenderer>(true);
        Sprite sprite = facing == Facing.North ? northSprite : facing == Facing.East ? eastSprite :
            facing == Facing.South ? southSprite : westSprite;
        if (renderer != null && sprite != null) renderer.sprite = sprite;
        if (directionVisual != null)
            directionVisual.localRotation = Quaternion.Euler(0f, 0f,
                facing == Facing.North ? 0f : facing == Facing.East ? -90f : facing == Facing.South ? 180f : 90f);
        // 방향별 그림은 원래 그려진 방향을 사용하고, 부모 회전이 중복 적용되지 않게 한다.
        if (renderer != null && directionVisual != null &&
            renderer.transform != transform && renderer.transform.IsChildOf(directionVisual))
            renderer.transform.rotation = transform.rotation;
        if (directionMarker != null)
            directionMarker.localPosition = new Vector3(FacingDirection.x * 0.35f, FacingDirection.y * 0.35f, -0.01f);
    }

    public bool CanSeePlayer(Move player)
    {
        if (!IsAlive || IsBusy || player == null) return false;
        Physics2D.SyncTransforms();
        // 실제 앞쪽 직선 시야. 돌, Block, 살아 있는 다른 쥐는 그 뒤의 플레이어를 가린다.
        var hits = Physics2D.RaycastAll(transform.position, FacingDirection, Mathf.Infinity);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.collider.gameObject.scene != gameObject.scene) continue;
            if (hit.collider.GetComponentInParent<PushableRock>() != null ||
                hit.collider.GetComponentInParent<RatObstacle>() != null) return false;
            var otherRat = hit.collider.GetComponentInParent<RatController>();
            if (otherRat != null && otherRat != this && otherRat.IsAlive) return false;
            for (var owner = hit.transform; owner != null; owner = owner.parent)
                if (owner.CompareTag("Block")) return false;
            if (hit.collider.GetComponentInParent<Move>() == player) return true;
        }
        return false;
    }

    public void FleeFromPush(Vector2 pushDirection)
    {
        if (!IsAlive || IsBusy) return;
        if (manager == null) manager = RatPuzzleManager.GetOrCreateFor(gameObject);
        if (manager == null) return;
        Vector2 forward = pushDirection.normalized;
        Vector2 right = new Vector2(forward.y, -forward.x);
        // 시계 방향 오른쪽, 그 다음 남은 왼쪽. 밀려오는 쪽으로는 도망가지 않는다.
        foreach (var escape in new[] { forward, right, -right })
        {
            Vector2 destination = (Vector2)transform.position + escape * manager.cellSize;
            if (!manager.IsEscapeCellFree(this, destination)) continue;
            ReservedPosition = destination;
            IsBusy = true;
            // 도망 전 위치에서 실제로 이동한 방향을 바라본다.
            StartCoroutine(EscapeRoutine(destination, escape));
            return;
        }
        Die();
    }

    public void Die()
    {
        if (!IsAlive) return;
        IsAlive = false;
        if (deathEffectPrefab != null)
        {
            activeSoul = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(activeSoul.gameObject, gameObject.scene);
            var sourceRenderer = GetComponentInChildren<SpriteRenderer>();
            var effectRenderer = activeSoul.GetComponent<SpriteRenderer>();
            if (sourceRenderer != null && effectRenderer != null)
            {
                effectRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
                effectRenderer.sortingOrder = Mathf.Max(effectRenderer.sortingOrder, sourceRenderer.sortingOrder + 1);
            }
        }
        gameObject.SetActive(false);
    }

    public void Restore(Vector3 position, Facing initialFacing, bool active)
    {
        StopAllCoroutines();
        IsCatchingPlayer = false;
        if (activeSoul != null) Destroy(activeSoul.gameObject);
        activeSoul = null;
        IsBusy = false;
        if (interactionLockOwned && manager != null && manager.player != null)
            manager.player.SetRatInteractionBlocked(false);
        interactionLockOwned = false;
        transform.position = position;
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
        ReservedPosition = position;
        facing = initialFacing;
        IsAlive = true;
        gameObject.SetActive(active);
        RefreshAppearance();
    }

    IEnumerator RotateRoutine(Vector2 direction)
    {
        Facing target = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
            ? (direction.x > 0 ? Facing.East : Facing.West)
            : (direction.y > 0 ? Facing.North : Facing.South);
        Quaternion start = directionVisual != null ? directionVisual.localRotation : Quaternion.identity;
        float angle = target == Facing.North ? 0f : target == Facing.East ? -90f : target == Facing.South ? 180f : 90f;
        Quaternion goal = Quaternion.Euler(0f, 0f, angle);
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0.01f, turnDuration))
        {
            elapsed += Time.deltaTime;
            if (directionVisual != null)
                directionVisual.localRotation = Quaternion.Slerp(start, goal, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, turnDuration)));
            yield return null;
        }
        SetFacing(direction);
    }

    IEnumerator EscapeRoutine(Vector2 destination, Vector2 facingDirection)
    {
        // 도망갈 방향을 먼저 바라본 뒤, 부드럽게 이동한다.
        yield return RotateRoutine(facingDirection);
        Vector2 start = body.position;
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0.01f, moveDuration))
        {
            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
            Vector2 next = Vector2.Lerp(start, destination, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, moveDuration)));
            // 이동을 시작한 뒤 다른 돌이 경로에 들어와도 관통하지 않는다.
            if (manager != null && !manager.IsEscapePathClear(this, next))
            {
                ReservedPosition = body.position;
                IsBusy = false;
                yield break;
            }
            body.MovePosition(next);
        }
        // MovePosition이 마지막 물리 프레임에 반영될 때까지 기다린다.
        yield return new WaitForFixedUpdate();
        body.position = destination;
        IsBusy = false;
    }

    public void Interact(Move player)
    {
        if (!IsAlive || IsBusy || player == null) return;
        if (manager == null) manager = RatPuzzleManager.GetOrCreateFor(gameObject);
        if (manager == null) return;
        IsBusy = true;
        interactionLockOwned = true;
        player.SetRatInteractionBlocked(true);
        StartCoroutine(InteractRoutine(player));
    }

    /// <summary>발견 즉시 복귀시키지 않고, 쥐가 플레이어에게 도착하는 모습을 먼저 보여 줍니다.</summary>
    public void CatchPlayer(Move player)
    {
        if (!IsAlive || IsBusy || player == null) return;
        if (manager == null) manager = RatPuzzleManager.GetOrCreateFor(gameObject);
        if (manager == null) return;
        IsBusy = true;
        IsCatchingPlayer = true;
        interactionLockOwned = true;
        player.SetRatInteractionBlocked(true);
        StartCoroutine(CatchRoutine(player));
    }

    IEnumerator CatchRoutine(Move player)
    {
        Vector2 start = transform.position;
        Vector2 delta = (Vector2)player.transform.position - start;
        Vector2 target = manager.CatchStopPoint(start, player.transform.position);
        if (delta.sqrMagnitude > 0.0001f) SetFacing(delta);
        // 시야 판정이 끝난 뒤의 짧은 포획 연출입니다. 이동 중 물리 충돌로 플레이어를 밀지 않습니다.
        var collider = GetComponent<BoxCollider2D>();
        bool wasTrigger = collider.isTrigger;
        collider.isTrigger = true;
        float duration = Mathf.Clamp(delta.magnitude / Mathf.Max(.01f, catchSpeed),
            Mathf.Max(.01f, minimumCatchDuration), Mathf.Max(minimumCatchDuration, maximumCatchDuration));
        duration *= Vector2.Distance(start, target) / Mathf.Max(delta.magnitude, .0001f);
        float elapsed = 0f;
        try
        {
            while (elapsed < duration)
            {
                if (player == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                Vector2 position = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                body.position = position;
                if (elapsed < duration) yield return null;
            }
        }
        finally
        {
            collider.isTrigger = wasTrigger;
            IsCatchingPlayer = false;
            IsBusy = false;
            if (player != null) player.SetRatInteractionBlocked(false);
            interactionLockOwned = false;
        }
        // 실제 이동이 끝난 뒤 한 번만 플레이어와 퍼즐을 원래 위치로 되돌립니다.
        if (manager != null) manager.ReturnPlayerAfterCatch();
    }

    IEnumerator InteractRoutine(Move player)
    {
        Vector2 direction = (Vector2)player.transform.position - (Vector2)transform.position;
        if (direction.sqrMagnitude < 0.0001f) direction = -player.FacingDirection;
        yield return RotateRoutine(direction);
        // 돌아보는 모습이 끝난 후에 기존 목적지로 플레이어와 퍼즐을 초기화한다.
        manager.ReturnPlayerAfterCatch();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        IsCatchingPlayer = false;
        IsBusy = false;
        if (interactionLockOwned && manager != null && manager.player != null)
            manager.player.SetRatInteractionBlocked(false);
        interactionLockOwned = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + (Vector3)FacingDirection * 8f);
    }
}
