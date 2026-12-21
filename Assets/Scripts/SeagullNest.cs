using UnityEngine;

// 둥지마다 독립적으로 찾아온 갈매기가 오래 머물고, 플레이어가 다가오면 도망갑니다.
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
    [Header("방문 확률과 간격")]
    [SerializeField] Vector2 firstVisitDelay = new Vector2(4f, 24f);
    [SerializeField] Vector2 checkInterval = new Vector2(8f, 14f);
    [SerializeField, Range(0f, 1f)] float visitChance = .45f;
    [Header("착지 / 휴식 / 이륙")]
    [SerializeField, Min(.1f)] float approachSeconds = 2.5f;
    [SerializeField] Vector2 restSeconds = new Vector2(300f, 600f);
    [SerializeField, Min(.1f)] float departureSeconds = 2f;
    [Header("플레이어가 다가오면 도망가기")]
    [SerializeField, Min(.1f)] float scareDistance = 1.8f;
    [SerializeField, Min(.1f)] float fleeSeconds = .65f;

    VisitPhase phase;
    SpriteRenderer visitor;
    Animator visitorAnimator;
    SpriteRenderer nestRenderer;
    Vector3 flightFrom, flightTo, flightNormal;
    float elapsed, restingDuration, untilNextCheck, activeDepartureSeconds;
    bool fleeing;

    Vector3 LandingPoint => transform.position + (Vector3)landingOffset;

    void Awake() { nestRenderer = GetComponent<SpriteRenderer>(); }
    void OnEnable()
    {
        phase = VisitPhase.Waiting;
        // 각 둥지는 자기 타이머를 가지며 첫 방문도 서로 다른 시간에 확인합니다.
        untilNextCheck = Random.Range(Mathf.Max(.1f, firstVisitDelay.x),
            Mathf.Max(.1f, firstVisitDelay.x, firstVisitDelay.y));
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
        if (phase != VisitPhase.Waiting && visitor == null) FinishVisit();
        if ((phase == VisitPhase.Arriving || phase == VisitPhase.Resting) &&
            PlayerNear(visitor.transform.position, scareDistance)) BeginDeparture(true);
        switch (phase)
        {
            case VisitPhase.Waiting:
                if (!NestOnScreen()) return;
                untilNextCheck -= deltaTime;
                if (untilNextCheck > 0f) return;
                ScheduleNextCheck();
                if (Random.value < visitChance) TryBeginVisit();
                break;
            case VisitPhase.Arriving:
                elapsed += deltaTime;
                float arrival = Mathf.Clamp01(elapsed / Mathf.Max(.1f, approachSeconds));
                float slowing = 1f - (1f - arrival) * (1f - arrival);
                visitor.transform.position = Vector3.Lerp(flightFrom, LandingPoint, slowing) +
                    flightNormal * (Mathf.Sin(arrival * Mathf.PI) * .18f);
                float direction = Mathf.Atan2((LandingPoint - flightFrom).y, (LandingPoint - flightFrom).x) * Mathf.Rad2Deg;
                visitor.transform.rotation = Quaternion.Euler(0f, 0f, direction);
                if (arrival >= 1f) Land();
                break;
            case VisitPhase.Resting:
                elapsed += deltaTime;
                visitor.transform.position = LandingPoint;
                if (elapsed >= restingDuration) BeginDeparture(false);
                break;
            case VisitPhase.Leaving:
                elapsed += deltaTime;
                float departure = Mathf.Clamp01(elapsed / Mathf.Max(.1f, activeDepartureSeconds));
                // 놀라서 도망갈 때는 지체 없이 빠르게, 평소에는 천천히 이륙합니다.
                float movement = fleeing ? departure : departure * departure;
                visitor.transform.position = Vector3.Lerp(flightFrom, flightTo, movement);
                if (departure >= 1f) FinishVisit();
                break;
        }
    }

    public bool TryExamine(Move examiner)
    {
        if (examiner == null || examiner.InputBlocked) return false;
        var dialogue = DialogueSystem.FindFor(gameObject);
        return dialogue != null && dialogue.ShowConversation("", new[] { "아무것도 없다" },
            null, speakerPlayer: examiner);
    }

    bool NestOnScreen()
    {
        if (viewCamera == null) return false;
        Vector3 point = viewCamera.WorldToViewportPoint(LandingPoint);
        return point.z > 0f && point.x > .05f && point.x < .95f && point.y > .05f && point.y < .95f;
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
        Vector3 outward = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector3.right;
        flightFrom = OutsidePoint(LandingPoint, outward);
        Vector3 inward = (LandingPoint - flightFrom).normalized;
        flightNormal = new Vector3(-inward.y, inward.x, 0f);
        visitor = Instantiate(flyingGullPrefab, flightFrom,
            Quaternion.Euler(0f, 0f, Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg), transform);
        visitor.name = "둥지를 찾아온 갈매기";
        visitorAnimator = visitor.GetComponent<Animator>();
        if (visitorAnimator != null)
        {
            visitorAnimator.Update(0f);
            visitorAnimator.Play(0, 0, Random.value);
        }
        visitor.sortingOrder = 100;
        fleeing = false;
        elapsed = 0f;
        phase = VisitPhase.Arriving;
        return true;
    }

    void Land()
    {
        visitor.transform.position = LandingPoint;
        if (visitorAnimator != null) visitorAnimator.enabled = false;
        visitor.sprite = restingSprite;
        visitor.sortingOrder = nestRenderer.sortingOrder + 1;
        restingDuration = Random.Range(Mathf.Max(.1f, restSeconds.x), Mathf.Max(.1f, restSeconds.x, restSeconds.y));
        elapsed = 0f;
        phase = VisitPhase.Resting;
    }

    void BeginDeparture(bool startled)
    {
        flightFrom = visitor.transform.position;
        fleeing = startled;
        activeDepartureSeconds = startled ? fleeSeconds : departureSeconds;
        Vector3 direction;
        if (startled && player != null)
        {
            direction = flightFrom - player.transform.position;
            direction.z = 0f;
            direction = direction.sqrMagnitude > .0001f ? direction.normalized : visitor.transform.right;
        }
        else direction = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector3.right;
        flightTo = OutsidePoint(flightFrom, direction);
        visitor.sortingOrder = 100;
        visitor.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        if (visitorAnimator != null)
        {
            visitorAnimator.enabled = true;
            visitorAnimator.speed = 1f;
            visitorAnimator.Play(0, 0, 0f);
            visitorAnimator.Update(0f);
        }
        elapsed = 0f;
        phase = VisitPhase.Leaving;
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

    void ScheduleNextCheck()
    {
        untilNextCheck = Random.Range(Mathf.Max(.1f, checkInterval.x), Mathf.Max(.1f, checkInterval.x, checkInterval.y));
    }

    void FinishVisit()
    {
        if (visitor != null) Destroy(visitor.gameObject);
        visitor = null;
        visitorAnimator = null;
        phase = VisitPhase.Waiting;
        fleeing = false;
        elapsed = 0f;
        ScheduleNextCheck();
    }

    void OnDisable() { FinishVisit(); }
}
