using System.Collections.Generic;
using UnityEngine;

// 메인게임씬의 맵 위를 잠깐 지나가는 측면 도트 갈매기입니다. UI와 충돌판정을 사용하지 않습니다.
[DefaultExecutionOrder(100)]
public sealed class AmbientSeagullSpawner : MonoBehaviour
{
    [Header("월드 오브젝트 연결")]
    [SerializeField] Camera viewCamera;
    [SerializeField] Move player;
    [SerializeField] SpriteRenderer gullPrefab;
    [Header("출현 확률과 간격")]
    [SerializeField] Vector2 checkInterval = new Vector2(6f, 12f);
    [SerializeField, Range(0f, 1f)] float spawnChance = .4f;
    [SerializeField, Min(1)] int maximumGulls = 4;
    [Header("가끔 나타나는 갈매기 무리")]
    [Tooltip("출현에 성공했을 때 한 마리 대신 무리로 나타날 확률입니다.")]
    [SerializeField, Range(0f, 1f)] float flockChance = .15f;
    [SerializeField] Vector2Int flockSize = new Vector2Int(2, 4);
    [SerializeField, Min(.1f)] float flockSpacing = 1f;
    [Header("화면을 지나는 시간과 경로")]
    [SerializeField] Vector2 flightSeconds = new Vector2(2f, 2f);
    [SerializeField, Range(.05f, .5f)] float screenMargin = .12f;
    [SerializeField, Min(0f)] float pathCurve = .25f;

    sealed class Flight
    {
        public SpriteRenderer renderer;
        public Animator animator;
        public Vector3 start, end, normal;
        public float elapsed, duration, curve;
    }

    readonly List<Flight> flights = new List<Flight>();
    float untilNextCheck;

    void OnEnable() { untilNextCheck = Random.Range(3f, 6f); }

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
        foreach (var flight in flights)
            if (flight.animator != null) flight.animator.speed = paused ? 0f : 1f;
        if (paused) return;

        AdvanceFlights(Time.deltaTime);
        untilNextCheck -= Time.deltaTime;
        if (untilNextCheck > 0f) return;
        untilNextCheck = Random.Range(Mathf.Max(.1f, checkInterval.x), Mathf.Max(.1f, checkInterval.x, checkInterval.y));
        TrySpawnByChance();
    }

    bool TrySpawnByChance() => flights.Count == 0 && Random.value < spawnChance && TrySpawn();

    bool TrySpawn()
    {
        // 한 무리가 지나가는 동안에는 새 무리가 겹쳐서 생기지 않습니다.
        if (viewCamera == null || gullPrefab == null || flights.Count > 0) return false;
        int capacity = Mathf.Max(1, maximumGulls);
        int count = 1;
        if (capacity >= 2 && Random.value < flockChance)
        {
            int minimum = Mathf.Clamp(flockSize.x, 2, capacity);
            int maximum = Mathf.Clamp(Mathf.Max(flockSize.x, flockSize.y), minimum, capacity);
            count = Random.Range(minimum, maximum + 1);
        }
        return CreateFlightGroup(count);
    }

    bool CreateFlightGroup(int count)
    {
        if (viewCamera == null || gullPrefab == null || flights.Count > 0) return false;
        PlanFlightPath(Random.Range(0, 4), Random.Range(-90f, 90f), count,
            out var start, out var end, out var direction);
        var normal = new Vector3(-direction.y, direction.x, 0f);
        float duration = Random.Range(Mathf.Max(.1f, flightSeconds.x), Mathf.Max(.1f, flightSeconds.x, flightSeconds.y));
        float curve = Random.Range(-pathCurve, pathCurve);
        // 모든 개체가 같은 방향·속도로 비행하면서 V자에 가까운 간격을 유지합니다.
        for (int i = 0; i < count; i++)
        {
            int row = (i + 1) / 2;
            float side = i == 0 ? 0f : (i % 2 == 1 ? -1f : 1f);
            var offset = normal * (row * side * flockSpacing) - direction * (row * flockSpacing * .6f);
            var gull = Instantiate(gullPrefab, start + offset, Quaternion.identity, transform);
            SeagullSideView.Face(gull, direction);
            gull.name = count == 1 ? "지나가는 갈매기" : "갈매기 무리 " + (i + 1);
            var animator = gull.GetComponent<Animator>();
            if (animator != null)
            {
                animator.Update(0f);
                animator.Play(0, 0, Random.value);
            }
            flights.Add(new Flight {
                renderer = gull, animator = animator, start = start + offset, end = end + offset,
                normal = normal, curve = curve, duration = duration
            });
        }
        return true;
    }

    void PlanFlightPath(int heading, float angle, int count,
        out Vector3 start, out Vector3 end, out Vector3 direction)
    {
        // 네 방향의 안쪽을 향하는 기준 축에서 좌우 90도까지 비행 방향을 고릅니다.
        Vector3 inward;
        switch (heading)
        {
            case 0: inward = viewCamera.transform.right; break;
            case 1: inward = -viewCamera.transform.right; break;
            case 2: inward = viewCamera.transform.up; break;
            default: inward = -viewCamera.transform.up; break;
        }
        direction = Quaternion.Euler(0f, 0f, Mathf.Clamp(angle, -90f, 90f)) * inward;
        direction.z = 0f;
        direction.Normalize();

        float depth = Vector3.Dot(-viewCamera.transform.position, viewCamera.transform.forward);
        var lower = viewCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        var upper = viewCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
        var focus = viewCamera.ViewportToWorldPoint(new Vector3(Random.Range(.35f, .65f), Random.Range(.35f, .65f), depth));
        lower.z = upper.z = focus.z = 0f;

        // 화면 안의 지점을 통과하는 직선을 화면 바깥까지 연장합니다.
        // 거의 평행한 각도도 화면 가장자리 밖으로만 지나가거나 구석에서 사라지지 않습니다.
        int rows = Mathf.CeilToInt(Mathf.Max(0, count - 1) * .5f);
        float formationRadius = rows * flockSpacing * Mathf.Sqrt(1f + .6f * .6f);
        float spriteRadius = gullPrefab.sprite != null ? gullPrefab.sprite.bounds.extents.magnitude : .5f;
        float padding = Mathf.Min(Mathf.Abs(upper.x - lower.x), Mathf.Abs(upper.y - lower.y)) * screenMargin +
            formationRadius + spriteRadius;
        var minimum = Vector3.Min(lower, upper) - Vector3.one * padding;
        var maximum = Vector3.Max(lower, upper) + Vector3.one * padding;
        start = focus - direction * DistanceToEdge(focus, -direction, minimum, maximum);
        end = focus + direction * DistanceToEdge(focus, direction, minimum, maximum);
        start.z = end.z = 0f;
    }

    static float DistanceToEdge(Vector3 point, Vector3 direction, Vector3 minimum, Vector3 maximum)
    {
        float horizontal = Mathf.Abs(direction.x) < .00001f ? float.PositiveInfinity :
            ((direction.x > 0f ? maximum.x : minimum.x) - point.x) / direction.x;
        float vertical = Mathf.Abs(direction.y) < .00001f ? float.PositiveInfinity :
            ((direction.y > 0f ? maximum.y : minimum.y) - point.y) / direction.y;
        return Mathf.Min(horizontal, vertical);
    }

    void AdvanceFlights(float deltaTime)
    {
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var flight = flights[i];
            if (flight.renderer == null) { flights.RemoveAt(i); continue; }
            flight.elapsed += Mathf.Max(0f, deltaTime);
            float progress = flight.elapsed / Mathf.Max(.1f, flight.duration);
            var tangent = flight.end - flight.start + flight.normal *
                (Mathf.Cos(Mathf.Min(1f, progress) * Mathf.PI) * Mathf.PI * flight.curve);
            // 시간이 끝나도 보이고 있으면 마지막 비행 속도로 화면 밖까지 계속 갑니다.
            flight.renderer.transform.position = progress < 1f
                ? Vector3.LerpUnclamped(flight.start, flight.end, progress) +
                    flight.normal * (Mathf.Sin(progress * Mathf.PI) * flight.curve)
                : flight.end + tangent * (progress - 1f);
            SeagullSideView.Face(flight.renderer, tangent);
        }
    }

    void LateUpdate()
    {
        // CameraFollow가 이동한 뒤 실제 게임 카메라에 보이는지 확인합니다.
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var flight = flights[i];
            if (flight.renderer == null) { flights.RemoveAt(i); continue; }
            if (flight.elapsed < flight.duration || SeagullSideView.IsOnScreen(viewCamera, flight.renderer)) continue;
            Destroy(flight.renderer.gameObject);
            flights.RemoveAt(i);
        }
    }

    void OnDisable() => ClearFlights();

    void ClearFlights()
    {
        foreach (var flight in flights)
            if (flight.renderer != null) Destroy(flight.renderer.gameObject);
        flights.Clear();
    }
}
