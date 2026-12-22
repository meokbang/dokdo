using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class RockClimbingBoard : MonoBehaviour
{
    [SerializeField] ClimbingTile[] tiles;
    [SerializeField, Min(.05f)] float jumpDuration = .3f;
    [SerializeField, Min(0f)] float jumpArcHeight = .15f;
    [SerializeField, Min(.5f)] float fallDistance = 3.5f;
    [SerializeField, Min(.1f)] float fallAcceleration = 18f;
    [SerializeField, Min(.1f)] float fallSlowdown = 12f;
    [SerializeField] Vector2 playerOffset;
    [SerializeField] int climbingSortingOrder = 20;
    [SerializeField] Sprite climbingSprite;
    [Tooltip("위쪽 출발 연출을 미리 볼 때 켭니다. 진입 위치는 기존 시작 타일을 사용합니다.")]
    [SerializeField] bool startFromTop;
    ClimbingGull gull;
    public static RockClimbingBoard ForPlayer(Move target) =>
        activeBoard != null && target != null && activeBoard.player == target ? activeBoard : null;

    static readonly Vector2Int[] Directions = {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };
    static RockClimbingBoard activeBoard;
    readonly Dictionary<Vector2Int, ClimbingTile> grid = new();
    ClimbingTile startTile, currentTile;
    Move player;
    Rigidbody2D body;
    PlayerSpriteAnimation animationController;
    SpriteRenderer playerRenderer;
    UnityEngine.UI.Image black;
    Vector3 groundPosition;
    bool originalSimulated, inputReleased, busy, transitioning;
    int originalSortingOrder;

    public static bool IsTransitioning => activeBoard != null && activeBoard.transitioning;
    public bool IsClimbing => player != null;
    public bool IsBusy => busy;
    public ClimbingTile CurrentTile => currentTile;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { activeBoard = null; }

    void Awake()
    {
        foreach (var tile in tiles)
        {
            if (tile == null || grid.ContainsKey(tile.Cell))
            {
                Debug.LogError("등반 타일이 비어 있거나 칸 좌표가 중복되었습니다.", this);
                enabled = false;
                return;
            }
            grid.Add(tile.Cell, tile);
            if (tile.IsStart) startTile = tile;
        }
        if (startTile == null)
        {
            Debug.LogError("노란색 등반 시작 타일이 없습니다.", this);
            enabled = false;
            return;
        }
        ResetTiles();
    }

    void Update()
    {
        if (player == null) return;
        Vector2 input = GameplayInput.MovementAxes;
        if (input == Vector2.zero) inputReleased = true;
        if (busy || !player.CanControlClimbing || !inputReleased || input == Vector2.zero) return;
        inputReleased = false;
        if (input.x != 0f && input.y != 0f) return;
        var direction = input.x != 0f
            ? new Vector2Int(input.x > 0f ? 1 : -1, 0)
            : new Vector2Int(0, input.y > 0f ? 1 : -1);
        TryJump(direction);
    }

    public bool TryEnter(Move climber)
    {
        // 입구 외의 경로에서 호출해도 등반용 도끼 없이 등반을 시작할 수 없습니다.
        if (!PlayerTools.HasClimbingAxe || !isActiveAndEnabled || climber == null || climber.InputBlocked || activeBoard != null ||
            grid.Count == 0 || climber.gameObject.scene != gameObject.scene) return false;
        player = climber;
        body = player.GetComponent<Rigidbody2D>();
        animationController = player.GetComponent<PlayerSpriteAnimation>();
        playerRenderer = player.GetComponent<SpriteRenderer>();
        groundPosition = player.transform.position;
        originalSimulated = body.simulated;
        originalSortingOrder = playerRenderer.sortingOrder;
        activeBoard = this;
        player.SetClimbingInputBlocked(true);
        animationController?.SetPoseOverride(climbingSprite != null ? climbingSprite : playerRenderer.sprite);
        body.simulated = false;
        busy = transitioning = true;
        StartCoroutine(Enter());
        return true;
    }

    IEnumerator Enter()
    {
        black = MapTransitionManager.CreateTransitionOverlay(transform);
        yield return MapTransitionManager.Instance.FadeBlack(black, 0f, 1f);
        ResetTiles();
        currentTile = startTile;
        playerRenderer.sortingOrder = climbingSortingOrder;
        PositionPlayer(TilePosition(currentTile));
        SnapCamera();
        yield return MapTransitionManager.Instance.FadeBlack(black, 1f, 0f);
        CompleteTransition();
    }

    public bool TryJump(Vector2Int direction)
    {
        if (player == null || busy || !player.CanControlClimbing || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
            return false;
        if (currentTile == startTile && direction == Vector2Int.down)
        {
            busy = transitioning = true;
            StartCoroutine(Exit());
            return true;
        }
        if (!grid.TryGetValue(currentTile.Cell + direction, out var target)) return false;
        busy = true;
        inputReleased = false;
        StartCoroutine(Jump(target));
        return true;
    }

    IEnumerator Jump(ClimbingTile target)
    {
        var departureCell = currentTile.Cell;
        foreach (var direction in Directions)
            if (grid.TryGetValue(departureCell + direction, out var neighbour))
                neighbour.TakeImpact();

        Vector3 from = player.transform.position;
        Vector3 to = TilePosition(target);
        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            if (!player.CanControlClimbing) { yield return null; continue; }
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            var position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            position.y += Mathf.Sin(t * Mathf.PI) * jumpArcHeight;
            PositionPlayer(position);
            yield return null;
        }
        while (!player.CanControlClimbing) yield return null;
        PositionPlayer(to);
        currentTile = target;
        if (target.TakeImpact())
        {
            if (startFromTop) yield return GullReset(true);
            else yield return Fall();
        }
        busy = false;
    }

    public bool TryResetClimb()
    {
        if (player == null || busy || !isActiveAndEnabled) return false;
        busy = transitioning = true;
        inputReleased = false;
        StartCoroutine(GullReset(startFromTop));
        return true;
    }

    IEnumerator GullReset(bool lift)
    {
        transitioning = true;
        inputReleased = false;
        var origin = player.transform.position;
        var camera = Camera.main;
        float width = camera != null ? camera.orthographicSize * camera.aspect : 7f;
        float height = camera != null ? camera.orthographicSize : 5f;
        float unit = Mathf.Max(.4f, playerRenderer.bounds.size.y);
        // 발톱은 몸 중심보다 약간 왼쪽에 있으므로 들어 올릴 때 머리 위에 맞춥니다.
        var contact = playerRenderer.bounds.center + unit *
            (lift ? new Vector3(.12f, .61f, 0f) : Vector3.up * .15f);
        var from = contact + Vector3.left * (width + unit * 2) + Vector3.up * height * .65f;
        gull = ClimbingGull.Create(transform, playerRenderer, unit);
        yield return gull.Fly(from, contact, .72f);
        if (!lift)
        {
            PositionPlayer(origin + Vector3.right * unit * .18f);
            yield return new WaitForSecondsRealtime(.08f);
            PositionPlayer(origin);
            StartCoroutine(gull.Fly(contact, contact + new Vector3(width + unit * 2, height, 0), .55f));
            yield return Fall();
            yield break;
        }

        Vector3 grip = contact - origin;
        for (float elapsed = 0; elapsed < 1.1f; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / 1.1f;
            Vector3 offset = Vector3.up * height * 1.6f * t * t;
            PositionPlayer(origin + offset);
            gull.transform.position = origin + offset + grip;
            yield return null;
        }
        black = MapTransitionManager.CreateTransitionOverlay(transform);
        yield return MapTransitionManager.Instance.FadeBlack(black, 0f, 1f);
        ResetTiles();
        currentTile = startTile;
        Vector3 destination = TilePosition(startTile);
        PositionPlayer(destination);
        SnapCamera();
        var above = destination + Vector3.up * unit * 1.5f;
        PositionPlayer(above);
        gull.transform.position = above + grip;
        yield return MapTransitionManager.Instance.FadeBlack(black, 1f, 0f);
        for (float elapsed = 0; elapsed < .4f; elapsed += Time.unscaledDeltaTime)
        {
            var pos = Vector3.Lerp(above, destination, Mathf.SmoothStep(0, 1, elapsed / .4f));
            PositionPlayer(pos);
            gull.transform.position = pos + grip;
            yield return null;
        }
        PositionPlayer(destination);
        yield return gull.Fly(destination + grip, destination + grip + new Vector3(width + unit * 2, height, 0), .5f);
        SnapCamera();
        CompleteTransition();
    }

    void RemoveGull(bool immediate = false)
    {
        if (gull != null)
        {
            if (immediate) Destroy(gull.gameObject);
            else gull.DepartAndRemove();
        }
        gull = null;
    }

    IEnumerator Fall()
    {
        transitioning = true;
        inputReleased = false;
        float groundY = Mathf.Min(groundPosition.y, player.transform.position.y - fallDistance);
        float fadeY = Mathf.Lerp(player.transform.position.y, groundY, .7f);
        float velocity = 0f;
        while (player.transform.position.y > fadeY)
        {
            velocity += fallAcceleration * Time.deltaTime;
            var position = player.transform.position;
            position.y = Mathf.Max(fadeY, position.y - velocity * Time.deltaTime);
            PositionPlayer(position);
            yield return null;
        }

        black = MapTransitionManager.CreateTransitionOverlay(transform);
        var fade = StartCoroutine(MapTransitionManager.Instance.FadeBlack(black, 0f, 1f));
        while (black != null && black.color.a < 1f)
        {
            velocity *= Mathf.Exp(-fallSlowdown * Time.unscaledDeltaTime);
            var position = player.transform.position;
            position.y = Mathf.Max(groundY + .15f, position.y - velocity * Time.unscaledDeltaTime);
            PositionPlayer(position);
            yield return null;
        }
        yield return fade;
        RemoveGull();
        ResetTiles();
        currentTile = startTile;
        PositionPlayer(TilePosition(currentTile));
        SnapCamera();
        yield return MapTransitionManager.Instance.FadeBlack(black, 1f, 0f);
        CompleteTransition();
    }

    IEnumerator Exit()
    {
        black = MapTransitionManager.CreateTransitionOverlay(transform);
        yield return MapTransitionManager.Instance.FadeBlack(black, 0f, 1f);
        player.ResetAfterTeleport(groundPosition);
        player.transform.position = groundPosition;
        body.simulated = originalSimulated;
        playerRenderer.sortingOrder = originalSortingOrder;
        animationController?.ClearPoseOverride();
        SnapCamera();
        yield return MapTransitionManager.Instance.FadeBlack(black, 1f, 0f);
        player.SetClimbingInputBlocked(false);
        player = null;
        currentTile = null;
        CompleteTransition();
        activeBoard = null;
    }

    void ResetTiles()
    {
        foreach (var tile in tiles) if (tile != null) tile.ResetTile();
    }

    Vector3 TilePosition(ClimbingTile tile)
    {
        var position = tile.transform.position + (Vector3)playerOffset;
        position.z = groundPosition.z;
        return position;
    }

    void PositionPlayer(Vector3 position)
    {
        player.transform.position = position;
        body.position = position;
    }

    void SnapCamera()
    {
        foreach (var camera in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            if (camera.gameObject.scene == gameObject.scene) camera.SetTarget(player.transform);
    }

    void CompleteTransition()
    {
        RemoveGull();
        MapTransitionManager.RemoveTransitionOverlay(black);
        black = null;
        busy = transitioning = false;
        inputReleased = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        RemoveGull(true);
        MapTransitionManager.RemoveTransitionOverlay(black);
        black = null;
        if (player != null)
        {
            player.ResetAfterTeleport(groundPosition);
            body.simulated = originalSimulated;
            playerRenderer.sortingOrder = originalSortingOrder;
            animationController?.ClearPoseOverride();
            player.SetClimbingInputBlocked(false);
        }
        player = null;
        busy = transitioning = false;
        if (activeBoard == this) activeBoard = null;
    }
}
