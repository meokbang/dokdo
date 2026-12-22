using UnityEngine;

// 둥지가 화면에 들어오면 갈매기가 찾아와 머물고, 플레이어가 다가오면 도망갑니다.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SeagullNest : MonoBehaviour
{
    enum VisitPhase { Waiting, Arriving, Resting, Leaving }

    [Header("갈매기와 카메라")]
    [SerializeField] SpriteRenderer flyingGullPrefab;
    [SerializeField] Sprite restingSprite;
    [SerializeField] Camera viewCamera;
    [SerializeField] Move player;
    [SerializeField] Vector2 landingOffset;
    [Tooltip("갈매기가 둥지에 앉아 있는 동안 숨기는 반짝임입니다.")]
    [SerializeField] GameObject sparkleVisual;
    [Header("둥지 조사 대사")]
    [SerializeField] DialogueDatabase examinationDialogue;
    const int EggRelicIndex = 5;
    [Header("착지")]
    [SerializeField, Min(.1f)] float approachSeconds = 2.5f;
    [Header("착지 중이거나 앉아 있을 때 도망가기")]
    [SerializeField, Min(.1f)] float scareDistance = 1.8f;
    [SerializeField, Min(.1f)] float fleeSeconds = .65f;

    VisitPhase phase;
    SpriteRenderer visitor;
    Animator visitorAnimator;
    SpriteRenderer nestRenderer;
    readonly Plane[] viewPlanes = new Plane[6];
    Vector3 flightFrom, flightTo, flightNormal;
    float elapsed;
    bool wasOnScreen, arrivalRequested;

    Vector3 LandingPoint => transform.position + (Vector3)landingOffset;

    void Awake() { nestRenderer = GetComponent<SpriteRenderer>(); }

    void OnEnable()
    {
        phase = VisitPhase.Waiting;
        wasOnScreen = arrivalRequested = false;
        ShowSparkle(true);
    }

    void Update()
    {
        if (viewCamera == null || !viewCamera.isActiveAndEnabled) viewCamera = Camera.main;
        if (player == null)
            foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }

        bool paused = Time.timeScale <= 0f || MapTransitionManager.IsTravelInProgress ||
            GameSessionManager.Instance?.IsLoading == true || OpeningSequence.IsRunning ||
            NotebookController.IsBlocking || ActionQuickSlotController.IsBlocking ||
            DialogueHistoryView.IsBlocking || player != null && player.InputBlocked;
        if (visitorAnimator != null) visitorAnimator.speed = paused ? 0f : 1f;
        if (!paused) Tick(Time.deltaTime);
    }

    void Tick(float deltaTime)
    {
        deltaTime = Mathf.Max(0f, deltaTime);
        bool onScreen = NestOnScreen();
        if (onScreen && !wasOnScreen && phase == VisitPhase.Waiting) arrivalRequested = true;
        if (!onScreen) arrivalRequested = false;
        wasOnScreen = onScreen;

        if (phase != VisitPhase.Waiting && visitor == null) FinishVisit();
        // 둥지로 날아오는 도중에는 플레이어를 지나쳐도 비행을 유지합니다.
        // 둥지 가까이 도착해 착지하려는 때와 앉아 있는 동안에만 놀라서 도망갑니다.
        bool settlingAtNest = phase == VisitPhase.Resting ||
            (phase == VisitPhase.Arriving && visitor != null &&
             ((Vector2)(visitor.transform.position - LandingPoint)).sqrMagnitude <= scareDistance * scareDistance);
        if (settlingAtNest && PlayerNear(visitor.transform.position, scareDistance)) BeginDeparture();
        switch (phase)
        {
            case VisitPhase.Waiting:
                // 화면 밖에서는 방문하지 않고, 가까운 플레이어가 멀어지면 접근합니다.
                if (onScreen && arrivalRequested && TryBeginVisit()) arrivalRequested = false;
                break;
            case VisitPhase.Arriving:
                elapsed += deltaTime;
                float arrival = Mathf.Clamp01(elapsed / Mathf.Max(.1f, approachSeconds));
                float slowing = 1f - (1f - arrival) * (1f - arrival);
                visitor.transform.position = Vector3.Lerp(flightFrom, LandingPoint, slowing) +
                    flightNormal * (Mathf.Sin(arrival * Mathf.PI) * .18f);
                float landingTilt = 22f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, arrival)));
                SeagullSideView.Face(visitor, LandingPoint - flightFrom, landingTilt);
                if (arrival >= 1f) Land();
                break;
            case VisitPhase.Resting:
                visitor.transform.position = LandingPoint;
                break;
            case VisitPhase.Leaving:
                elapsed += deltaTime;
                float departure = elapsed / Mathf.Max(.1f, fleeSeconds);
                visitor.transform.position = Vector3.LerpUnclamped(flightFrom, flightTo, departure);
                break;
        }
    }

    void LateUpdate()
    {
        if (phase == VisitPhase.Leaving && elapsed >= fleeSeconds && visitor != null &&
            !SeagullSideView.IsOnScreen(viewCamera, visitor)) FinishVisit();
    }

    public bool TryExamine(Move examiner)
    {
        if (examiner == null || examiner.InputBlocked) return false;
        var dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null || examinationDialogue == null) return false;
        // 저장되는 유물 보유 기록으로 판정해 다른 둥지나 씬 재입장에서도 중복 지급하지 않습니다.
        string entryId = RelicInventoryController.IsOwned(EggRelicIndex) ? "seagull_nest_empty" : "seagull_nest_egg";
        return dialogue.TryStart(gameObject, examiner, examinationDialogue, entryId);
    }

    bool NestOnScreen()
    {
        if (viewCamera == null || nestRenderer == null || !nestRenderer.enabled ||
            (viewCamera.cullingMask & (1 << gameObject.layer)) == 0) return false;
        GeometryUtility.CalculateFrustumPlanes(viewCamera, viewPlanes);
        return GeometryUtility.TestPlanesAABB(viewPlanes, nestRenderer.bounds);
    }

    bool PlayerNear(Vector3 position, float distance)
    {
        return player != null && player.isActiveAndEnabled &&
            ((Vector2)(position - player.transform.position)).sqrMagnitude < distance * distance;
    }

    bool TryBeginVisit()
    {
        if (phase != VisitPhase.Waiting || visitor != null || flyingGullPrefab == null ||
            restingSprite == null || !NestOnScreen() ||
            PlayerNear(LandingPoint, scareDistance * 1.5f)) return false;
        // 접근 방향과 날갯짓의 시작 프레임만 다르게 합니다. 방문 여부는 확률로 정하지 않습니다.
        Vector3 outward = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector3.right;
        flightFrom = OutsidePoint(LandingPoint, outward);
        Vector3 inward = (LandingPoint - flightFrom).normalized;
        flightNormal = new Vector3(-inward.y, inward.x, 0f);
        visitor = Instantiate(flyingGullPrefab, flightFrom, Quaternion.identity, transform);
        SeagullSideView.Face(visitor, inward);
        visitor.name = "둥지를 찾아온 갈매기";
        visitorAnimator = visitor.GetComponent<Animator>();
        if (visitorAnimator != null)
        {
            visitorAnimator.Update(0f);
            visitorAnimator.Play(0, 0, Random.value);
        }
        visitor.sortingLayerID = nestRenderer.sortingLayerID;
        visitor.sortingOrder = 100;
        elapsed = 0f;
        phase = VisitPhase.Arriving;
        return true;
    }

    void Land()
    {
        visitor.transform.position = LandingPoint;
        if (visitorAnimator != null) visitorAnimator.enabled = false;
        visitor.sprite = restingSprite;
        visitor.transform.rotation = Quaternion.identity;
        visitor.sortingOrder = nestRenderer.sortingOrder + 1;
        elapsed = 0f;
        phase = VisitPhase.Resting;
        ShowSparkle(false);
    }

    void BeginDeparture()
    {
        flightFrom = visitor.transform.position;
        Vector3 direction = player != null ? flightFrom - player.transform.position : visitor.transform.right;
        direction.z = 0f;
        direction = direction.sqrMagnitude > .0001f ? direction.normalized : visitor.transform.right;
        flightTo = OutsidePoint(flightFrom, direction);
        visitor.sortingOrder = 100;
        SeagullSideView.Face(visitor, direction);
        if (visitorAnimator != null)
        {
            visitorAnimator.enabled = true;
            visitorAnimator.speed = 1f;
            visitorAnimator.Play(0, 0, 0f);
            visitorAnimator.Update(0f);
        }
        elapsed = 0f;
        phase = VisitPhase.Leaving;
        arrivalRequested = false;
        ShowSparkle(true);
    }

    Vector3 OutsidePoint(Vector3 origin, Vector3 direction)
    {
        float depth = Vector3.Dot(origin - viewCamera.transform.position, viewCamera.transform.forward);
        Vector3 lower = viewCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth)) - Vector3.one;
        Vector3 upper = viewCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth)) + Vector3.one;
        float horizontal = Mathf.Abs(direction.x) < .00001f ? float.PositiveInfinity :
            ((direction.x > 0f ? upper.x : lower.x) - origin.x) / direction.x;
        float vertical = Mathf.Abs(direction.y) < .00001f ? float.PositiveInfinity :
            ((direction.y > 0f ? upper.y : lower.y) - origin.y) / direction.y;
        float distance = Mathf.Min(horizontal, vertical);
        if (distance <= 0f)
            distance = Vector3.Distance(origin, viewCamera.transform.position) + viewCamera.orthographicSize * 2f * Mathf.Max(1f, viewCamera.aspect);
        Vector3 result = origin + direction * distance;
        result.z = origin.z;
        return result;
    }

    void ShowSparkle(bool visible)
    {
        if (sparkleVisual != null) sparkleVisual.SetActive(visible);
        if (visible) InteractionSparkle.RefreshTarget(gameObject);
    }

    void FinishVisit()
    {
        if (visitor != null) Destroy(visitor.gameObject);
        visitor = null;
        visitorAnimator = null;
        phase = VisitPhase.Waiting;
        arrivalRequested = false;
        elapsed = 0f;
        ShowSparkle(true);
    }

    void OnDisable() { FinishVisit(); }
}
