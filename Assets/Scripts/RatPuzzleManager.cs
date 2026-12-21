using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 플레이 시작 전 배치한 위치를 저장하고, 쥐가 플레이어를 발견하면 복원한다.
[DefaultExecutionOrder(-200)]
public class RatPuzzleManager : MonoBehaviour
{
    public Move player;
    [Header("발견 시 플레이어 이동 위치")]
    public Transform playerRespawnPoint;
    public Vector2 playerRespawnPosition = new Vector2(-1f, 0f);
    [Header("쥐 도망 한 칸 크기")]
    [Min(0.01f)] public float cellSize = 1f;
    [Min(0f)] public float detectionCooldown = 0.5f;
    [Header("잡혔을 때 암전")]
    [SerializeField, Min(0f)] float catchStopDistance = 0.8f;
    [SerializeField, Min(0f)] float catchFadeDuration = 0.4f;
    bool returningAfterCatch;
    GameObject catchFadeCanvas;
    UnityEngine.UI.Image catchBlack;

    class RockState { public PushableRock rock; public Vector3 position; public Quaternion rotation; }
    class RatState { public RatController rat; public Vector3 position; public RatController.Facing facing; public bool active; }
    readonly List<RockState> rocks = new List<RockState>();
    readonly List<RatState> rats = new List<RatState>();
    readonly List<SpriteRenderer> ground = new List<SpriteRenderer>();
    readonly List<UnityEngine.Tilemaps.Tilemap> groundTilemaps = new List<UnityEngine.Tilemaps.Tilemap>();
    float nextDetectionTime;
    bool initialized;
    public bool IsInitialized => initialized;

    [Header("시끄럽게 하기")]
    [SerializeField, Min(1f)] float chargeDistance = 8f;
    [SerializeField, Min(.1f)] float chargeDuration = .75f;
    readonly List<GameObject> knockedAway = new();
    GameObject chargeEffects;

    public void MakeNoise()
    {
        if (player == null || IsCatchingPlayer) return;
        BeginReturn(resetPuzzle: true, summonRat: true);
    }

    public Vector2 CatchStopPoint(Vector2 start, Vector2 target, float extraRadius = 0f)
    {
        // 이미 가까우면 뒤로 튕기지 않고 그 자리에서 암전한다.
        return Vector2.MoveTowards(target, start, catchStopDistance + extraRadius);
    }

    IEnumerator ChargeAtPlayer()
    {
        // 원래 쥐가 모두 사라져도 초기 배치의 방향별 그림은 사용할 수 있습니다.
        var template = rats.Find(s => s.rat != null)?.rat;
        if (template == null) yield break;
        Vector3 target = player.transform.position;
        Vector3 direction = target.x < EntrancePosition.x + 10f ? Vector3.left : Vector3.right;
        Vector3 start = target - direction * chargeDistance;
        chargeEffects = new GameObject("NoiseCharge");
        chargeEffects.transform.SetParent(transform, false);
        var runner = CreateEffect("SummonedRat", start);
        runner.sprite = direction.x < 0 ? template.westSprite : template.eastSprite;
        var source = template.GetComponentInChildren<SpriteRenderer>(true);
        const float chargeScale = 1.6f;
        runner.transform.localScale = source.transform.lossyScale * chargeScale;
        runner.sortingLayerID = source.sortingLayerID;
        runner.sortingOrder = 30000;

        // 한 프레임에 여러 칸을 이동해도 지나간 경로 전체를 검사합니다.
        Physics2D.SyncTransforms();
        Vector2 size = runner.bounds.size;
        // 소환 쥐는 일반 쥐보다 1.6배 커서 늘어난 반폭만큼 더 일찍 멈춘다.
        Vector2 stop = CatchStopPoint(start, target, size.x * (1f - 1f / chargeScale) * 0.5f);
        target = new Vector3(stop.x, stop.y, target.z);
        float duration = chargeDuration * Vector3.Distance(start, target) / chargeDistance;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Vector3 next = Vector3.Lerp(start, target, elapsed / duration);
            Vector3 previous = runner.transform.position;
            foreach (var hit in Physics2D.BoxCastAll(runner.bounds.center, size, 0f, direction, (next - previous).magnitude))
                KnockAway(hit.collider, direction);
            runner.transform.position = next;
            if (elapsed < duration) yield return null;
        }
    }

    SpriteRenderer CreateEffect(string effectName, Vector3 position)
    {
        var effect = new GameObject(effectName, typeof(SpriteRenderer));
        effect.transform.SetParent(chargeEffects.transform, false);
        effect.transform.position = position;
        return effect.GetComponent<SpriteRenderer>();
    }

    void KnockAway(Collider2D hit, Vector3 direction)
    {
        if (hit == null || hit.gameObject.scene != gameObject.scene) return;
        // 지형, NPC, 체크포인트는 통과만 합니다.
        Component obstacle = hit.GetComponentInParent<PushableRock>();
        if (obstacle == null) obstacle = hit.GetComponentInParent<RatObstacle>();
        if (obstacle == null) obstacle = hit.GetComponentInParent<TrashPickup>();
        if (obstacle == null) obstacle = hit.GetComponentInParent<RatController>();
        if (obstacle == null || !obstacle.gameObject.activeInHierarchy) return;
        knockedAway.Add(obstacle.gameObject);
        foreach (var source in obstacle.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!source.enabled || source.sprite == null) continue;
            var copy = CreateEffect("Knockback", source.transform.position);
            copy.sprite = source.sprite;
            copy.color = source.color;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            copy.transform.rotation = source.transform.rotation;
            copy.transform.localScale = source.transform.lossyScale;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = 29999;
            StartCoroutine(FlyAway(copy, direction));
        }
        obstacle.gameObject.SetActive(false);
    }

    IEnumerator FlyAway(SpriteRenderer copy, Vector3 direction)
    {
        Vector3 origin = copy.transform.position;
        Color color = copy.color;
        for (float elapsed = 0; elapsed < .35f && copy != null; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / .35f;
            copy.transform.position = origin + direction * (2f * t) + Vector3.up * (3f * t * (2f - t));
            copy.transform.Rotate(0, 0, -direction.x * 720f * Time.unscaledDeltaTime);
            copy.color = Color.Lerp(color, Color.clear, t * t);
            yield return null;
        }
        if (copy != null) Destroy(copy.gameObject);
    }

    void ClearCharge()
    {
        if (chargeEffects != null) Destroy(chargeEffects);
        chargeEffects = null;
        foreach (var obstacle in knockedAway)
            if (obstacle != null) obstacle.SetActive(true);
        knockedAway.Clear();
    }
    /// <summary>한 쥐가 포획 연출 중이면 다른 쥐의 중복 발견을 막습니다.</summary>
    public bool IsCatchingPlayer => returningAfterCatch || rats.Exists(state => state.rat != null && state.rat.IsCatchingPlayer);
    bool hasPaperCheckpoint;
    Vector2 paperCheckpoint;

    Vector2 EntrancePosition => playerRespawnPoint != null ? (Vector2)playerRespawnPoint.position : playerRespawnPosition;

    public Vector2 CurrentRespawnPosition
{
    get
    {
        // 마을로 올라가자는 대화를 완료했다면 퍼즐 입구로 복귀
        if (ChiefDialogue.Progress >= ChiefDialogue.Stage.CleanupCompleted)
            return EntrancePosition;

        return hasPaperCheckpoint ? paperCheckpoint : EntrancePosition;
    }
}
    public void SetPaperCheckpoint(Vector2 position)
    {
        paperCheckpoint = position;
        hasPaperCheckpoint = true;
    }

    public static RatPuzzleManager FindFor(GameObject target)
    {
        foreach (var manager in FindObjectsByType<RatPuzzleManager>(FindObjectsSortMode.None))
            if (manager.gameObject.scene == target.scene) return manager;
        return null;
    }

    // 쥐만 다른 씬으로 복사해도 같은 씬의 퍼즐 관리자를 연결합니다.
    public static RatPuzzleManager GetOrCreateFor(GameObject target)
    {
        var manager = FindFor(target);
        if (manager != null) return manager;
        var owner = new GameObject("RatPuzzle");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner, target.scene);
        manager = owner.AddComponent<RatPuzzleManager>();
        foreach (var item in FindObjectsByType<Move>(FindObjectsSortMode.None))
            if (item.gameObject.scene == target.scene)
            {
                manager.player = item;
                manager.playerRespawnPosition = item.transform.position;
                break;
            }
        manager.CaptureInitialState();
        return manager;
    }
    void Start() { if (!initialized) CaptureInitialState(); }
    public void CaptureInitialState()
    {
        rocks.Clear(); rats.Clear(); ground.Clear(); groundTilemaps.Clear();
        if (player == null)
            foreach (var item in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (item.gameObject.scene == gameObject.scene) { player = item; break; }
        foreach (var rock in FindObjectsByType<PushableRock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rock.gameObject.scene == gameObject.scene)
                rocks.Add(new RockState { rock = rock, position = rock.transform.position, rotation = rock.transform.rotation });
        foreach (var rat in FindObjectsByType<RatController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rat.gameObject.scene == gameObject.scene)
            {
                rat.manager = this;
                rats.Add(new RatState { rat = rat, position = rat.transform.position, facing = rat.facing, active = rat.gameObject.activeSelf });
            }
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sprite.gameObject.scene == gameObject.scene && sprite.sprite != null &&
                sprite.sprite.name.StartsWith("TX Tileset Grass_"))
                ground.Add(sprite);
        foreach (var tilemap in FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None))
            if (tilemap.gameObject.scene == gameObject.scene) groundTilemaps.Add(tilemap);
        initialized = true;
    }

    public bool IsEscapeCellFree(RatController rat, Vector2 position)
    {
        if (!initialized) CaptureInitialState();
        bool onGrass = false;
        foreach (var tile in ground)
        {
            if (tile == null || !tile.gameObject.activeInHierarchy) continue;
            Bounds bounds = tile.bounds;
            if (bounds.Contains(new Vector3(position.x, position.y, bounds.center.z))) { onGrass = true; break; }
        }
        if (!onGrass)
            foreach (var tilemap in groundTilemaps)
            {
                if (tilemap == null || !tilemap.gameObject.activeInHierarchy) continue;
                var cell = tilemap.WorldToCell(new Vector3(position.x, position.y, tilemap.transform.position.z));
                var sprite = tilemap.GetSprite(cell);
                if (sprite != null && sprite.name.StartsWith("TX Tileset Grass_"))
                { onGrass = true; break; }
            }
        if (!onGrass) return false;
        foreach (var state in rats)
            if (state.rat != null && state.rat != rat && state.rat.IsAlive && state.rat.IsBusy &&
                (state.rat.ReservedPosition - position).sqrMagnitude < cellSize * cellSize * 0.5f) return false;
        Physics2D.SyncTransforms();
        var bodyCollider = rat.GetComponent<BoxCollider2D>();
        Vector2 size = bodyCollider != null ? (Vector2)bodyCollider.bounds.size : Vector2.one * cellSize * 0.8f;
        float tolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
        size = new Vector2(Mathf.Max(0.01f, size.x - tolerance * 2), Mathf.Max(0.01f, size.y - tolerance * 2));
        Vector2 offset = bodyCollider != null ? (Vector2)bodyCollider.bounds.center - (Vector2)rat.transform.position : Vector2.zero;
        foreach (var hit in Physics2D.OverlapBoxAll(position + offset, size, 0f))
            if (IsRatObstacle(rat, hit)) return false;
        return IsEscapePathClear(rat, position);
    }

    public static bool IsRatObstacle(RatController rat, Collider2D hit)
    {
        if (hit == null || hit.gameObject.scene != rat.gameObject.scene ||
            hit.transform == rat.transform || hit.transform.IsChildOf(rat.transform)) return false;
        if (hit.GetComponentInParent<TrashPickup>() != null ||
            hit.GetComponentInParent<RatObstacle>() != null ||
            hit.GetComponentInParent<BoundaryGrass>() != null ||
            hit.GetComponentInParent<PushableRock>() != null) return true;
        var otherRat = hit.GetComponentInParent<RatController>();
        if (otherRat != null && otherRat.IsAlive) return true;
        for (var owner = hit.transform; owner != null; owner = owner.parent)
            if (owner.CompareTag("Block") || owner.CompareTag("rock") || owner.CompareTag("PushableRock")) return true;
        return false;
    }

    public bool IsEscapePathClear(RatController rat, Vector2 destination)
    {
        Vector2 delta = destination - (Vector2)rat.transform.position;
        float distance = delta.magnitude;
        if (distance < 0.00001f) return true;
        var collider = rat.GetComponent<BoxCollider2D>();
        if (collider == null) return false;
        Physics2D.SyncTransforms();
        Vector2 direction = delta / distance;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(~0);
        filter.useTriggers = true;
        var hits = new List<RaycastHit2D>();
        collider.Cast(direction, filter, hits, distance);
        float tolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
        Bounds bounds = collider.bounds;
        Vector2 sideways = new Vector2(-direction.y, direction.x);
        float ownCenter = Vector2.Dot(bounds.center, sideways);
        float ownRadius = Mathf.Abs(sideways.x) * bounds.extents.x + Mathf.Abs(sideways.y) * bounds.extents.y;
        foreach (var hit in hits)
        {
            if (!IsRatObstacle(rat, hit.collider) || Vector2.Dot(hit.normal, direction) >= -0.001f) continue;
            Bounds other = hit.collider.bounds;
            float center = Vector2.Dot(other.center, sideways);
            float radius = Mathf.Abs(sideways.x) * other.extents.x + Mathf.Abs(sideways.y) * other.extents.y;
            float overlap = Mathf.Min(ownCenter + ownRadius, center + radius) - Mathf.Max(ownCenter - ownRadius, center - radius);
            if (overlap > tolerance && hit.distance < distance - tolerance) return false;
        }
        return true;
    }

    void LateUpdate()
    {
        if (SceneLoadingScreen.Busy || ActionQuickSlotController.IsBlocking || PaperNote.IsBlocking || ChiefDialogue.IsTransitioning || VillageDiscussionEncounter.IsAftermathRunning || IsCatchingPlayer || !initialized || player == null || Time.unscaledTime < nextDetectionTime) return;
        foreach (var state in rats)
            if (state.rat != null && state.rat.IsAlive && state.rat.gameObject.activeInHierarchy &&
                state.rat.CanSeePlayer(player))
            { state.rat.CatchPlayer(player); break; }
    }

    /// <summary>쥐의 돌진 또는 직접 상호작용이 끝나면 암전 중에 복귀시킵니다.</summary>
    public void ReturnPlayerAfterCatch() => BeginReturn(resetPuzzle: true);

    public void ReturnPlayerAfterCleanup() => BeginReturn(resetPuzzle: false);

    void BeginReturn(bool resetPuzzle, bool summonRat = false)
    {
        if (returningAfterCatch || player == null) return;
        returningAfterCatch = true;
        StartCoroutine(ReturnWithFade(resetPuzzle, summonRat));
    }

    IEnumerator ReturnWithFade(bool resetPuzzle, bool summonRat)
    {
        player.SetRatInteractionBlocked(true);
        PlayTimeManager.Instance?.SetPaused("RatCatch", true);
        catchFadeCanvas = new GameObject("RatCatchFade", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        catchFadeCanvas.transform.SetParent(transform, false);
        var canvas = catchFadeCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        black.transform.SetParent(catchFadeCanvas.transform, false);
        catchBlack = black.GetComponent<UnityEngine.UI.Image>();
        catchBlack.rectTransform.anchorMin = Vector2.zero;
        catchBlack.rectTransform.anchorMax = Vector2.one;
        catchBlack.rectTransform.offsetMin = catchBlack.rectTransform.offsetMax = Vector2.zero;
        catchBlack.color = Color.clear;
        catchBlack.raycastTarget = true;
        try
        {
            if (summonRat) yield return ChargeAtPlayer();
            yield return FadeAfterCatch(0f, 1f);
            ClearCharge();
            // 청소를 마쳤을 때는 종이 체크포인트 대신 퍼즐 입구로 돌아갑니다.
            if (resetPuzzle)
                ResetPuzzle();
            else
            {
                player.GetComponent<PlayerInteraction>()?.ResetPushInteraction();
                player.ResetAfterTeleport(EntrancePosition);
                Physics2D.SyncTransforms();
            }
            foreach (var camera in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (camera.gameObject.scene == gameObject.scene) camera.SetTarget(player.transform);
            // ResetAfterTeleport가 쥐 입력 잠금을 해제하므로 밝아지는 동안 다시 잠급니다.
            player.SetRatInteractionBlocked(true);
            yield return null;
            yield return FadeAfterCatch(1f, 0f);
        }
        finally { ClearCatchFade(); }
    }

    IEnumerator FadeAfterCatch(float from, float to)
    {
        // 건물 입장과 같은 0.4초 SmoothStep 암전을 사용합니다.
        for (float elapsed = 0f; elapsed < catchFadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            if (catchBlack == null) yield break;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / catchFadeDuration);
            catchBlack.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, progress));
            yield return null;
        }
        if (catchBlack != null) catchBlack.color = new Color(0f, 0f, 0f, to);
    }

    void ClearCatchFade()
    {
        ClearCharge();
        if (returningAfterCatch)
        {
            if (player != null) player.SetRatInteractionBlocked(false);
            nextDetectionTime = Time.unscaledTime + detectionCooldown;
        }
        returningAfterCatch = false;
        PlayTimeManager.Instance?.SetPaused("RatCatch", false);
        if (catchFadeCanvas != null) Destroy(catchFadeCanvas);
        catchFadeCanvas = null;
        catchBlack = null;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        ClearCatchFade();
    }

    public void ResetPuzzle(bool resetPlayer = true)
    {
        if (!initialized) CaptureInitialState();
        foreach (var state in rocks)
            if (state.rock != null) state.rock.ResetToPosition(state.position, state.rotation);
        foreach (var state in rats)
            if (state.rat != null) state.rat.Restore(state.position, state.facing, state.active);
        if (player != null)
        {
            var interaction = player.GetComponent<PlayerInteraction>();
            if (interaction != null) interaction.ResetPushInteraction();
            if (resetPlayer)
            {
                var dialogue = DialogueSystem.FindFor(player.gameObject);
                if (dialogue != null && dialogue.IsOpen) dialogue.Close(false);
                player.ResetAfterTeleport(CurrentRespawnPosition);
            }
        }
        Physics2D.SyncTransforms();
        nextDetectionTime = Time.unscaledTime + detectionCooldown;
    }
}
