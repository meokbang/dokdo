using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapTransitionManager : MonoBehaviour
{
    public const string TimePeriodTwoScenePath = "Assets/Scenes/MainGameScene_TimePeriod2.unity";
    public static bool IsTimePeriodScene(string path) =>
        path == StorageBookState.MainScenePath || path == TimePeriodTwoScenePath;

    // 퀵슬롯을 연 상태에서 요청하므로 UI 입력 차단과 별도로 전환 가능 여부를 검사합니다.
    public bool ChangeTimePeriod(Move player, int period)
    {
        string scene = period == 1 ? StorageBookState.MainScenePath : period == 2 ? TimePeriodTwoScenePath : null;
        if (IsTransitioning || player == null || string.IsNullOrEmpty(scene)) return false;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"시간대 씬을 Scene List에 등록해주세요: {scene}", this);
            return false;
        }
        var origin = new ReturnLocation { scenePath = player.gameObject.scene.path, position = player.transform.position };
        StartCoroutine(Travel(player, scene, null, origin, false, true));
        return true;
    }
    // 건물에서 나올 때 필요한 정보를 묶어서 저장합니다.
    struct ReturnLocation
    {
        public string scenePath; // 돌아갈 씬의 경로
        public Vector3 position; // 돌아갈 위치
    }

    // 게임에서 사용할 관리자 한 개를 기억합니다.
    static MapTransitionManager instance;

    // 마지막으로 들어간 장소부터 돌아오도록 Stack을 사용합니다.
    // 예: 외부 → 건물 → 방에 들어갔다면 방 → 건물 → 외부로 복귀합니다.
    readonly Stack<ReturnLocation> returnLocations =
        new Stack<ReturnLocation>();

    // 이미 전환 중인지 나타냅니다.
    // 다른 스크립트는 읽을 수 있지만 값 변경은 관리자만 가능합니다.
    [Header("건물 출입 화면 전환")]
    [SerializeField, Min(0f)] float fadeDuration = .4f;

    public bool IsTransitioning { get; private set; }
    public static bool IsTravelInProgress => instance != null && instance.IsTransitioning;

    // 다른 스크립트가 관리자에 접근할 때 사용합니다.
    public static MapTransitionManager Instance
    {
        get
        {
            // 관리자가 없으면 자동으로 생성합니다.
            // 별도로 씬에 관리자 오브젝트를 배치하지 않아도 됩니다.
            if (instance == null)
            {
                instance = new GameObject(
                    nameof(MapTransitionManager)
                ).AddComponent<MapTransitionManager>();
            }

            return instance;
        }
    }

    // Domain Reload를 꺼둔 경우에도 Play 시작 시
    // 이전 실행에서 사용한 static 참조를 초기화합니다.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic()
    {
        instance = null;
    }

    void Awake()
    {
        // 이미 관리자가 있으면 중복 생성된 오브젝트를 제거합니다.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 씬이 바뀌어도 관리자를 유지합니다.
        // 관리자 안에 있는 복귀 기록도 함께 유지됩니다.
        DontDestroyOnLoad(gameObject);
    }

    // 별도 플레이어/입장 지점이 없는 토론 씬에도 같은 암전 효과를 사용합니다.
    public bool TransitionToScene(Move player, string scene, Action onFailure = null)
    {
        if (!CanTravel(player, scene)) return false;
        StartCoroutine(TransitionSceneWithFade(player, scene, onFailure));
        return true;
    }

    // 토론 종료처럼 출발 씬에 조작 가능한 플레이어가 없어도 같은 암전을 사용합니다.
    public bool TransitionToScene(string scene, Action onFailure = null)
    {
        if (IsTransitioning) return false;
        if (string.IsNullOrWhiteSpace(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"씬 '{scene}'을 불러올 수 없습니다. Scene List를 확인해주세요.", this);
            return false;
        }
        StartCoroutine(TransitionSceneWithFade(null, scene, onFailure));
        return true;
    }

    IEnumerator TransitionSceneWithFade(Move oldPlayer, string scene, Action onFailure)
    {
        IsTransitioning = true;
        if (oldPlayer != null) oldPlayer.SetInputBlocked(true);
        PlayTimeManager.Instance?.SetPaused("MapTransition", true);
        SceneManager.sceneLoaded += BlockLoadedPlayers;
        UnityEngine.UI.Image black = null;
        try
        {
            black = CreateTransitionOverlay(transform);
            yield return FadeBlack(black, 0f, 1f);
            AsyncOperation operation = null;
            try { operation = SceneLoadingScreen.Load(scene); }
            catch (Exception error) { Debug.LogException(error, this); }
            if (operation == null)
            {
                onFailure?.Invoke();
                yield return FadeBlack(black, 1f, 0f);
                yield break;
            }
            yield return operation;
            PlayTimeManager.Instance?.SetGameplayActive(false);
            // 새 씬의 Start에서 복귀 위치와 카메라를 복원한 다음 암전을 걷습니다.
            yield return null;
            while (SceneLoadingScreen.Busy) yield return null;
            yield return FadeBlack(black, 1f, 0f);
        }
        finally
        {
            SceneManager.sceneLoaded -= BlockLoadedPlayers;
            if (oldPlayer != null) oldPlayer.SetInputBlocked(false);
            var loadedPlayers = GetSceneComponents<Move>(SceneManager.GetActiveScene());
            foreach (var loadedPlayer in loadedPlayers) loadedPlayer.SetInputBlocked(false);
            RemoveTransitionOverlay(black);
            IsTransitioning = false;
            PlayTimeManager.Instance?.SetGameplayActive(loadedPlayers.Count > 0);
            PlayTimeManager.Instance?.SetPaused("MapTransition", false);
        }
    }

    // 외부 문에서 호출하는 입장 함수입니다.
    public void Enter(
        Move player,
        string destinationScene,
        string spawnId,
        Vector3 returnPosition)
    {
        // 전환 가능한 상태인지 먼저 확인합니다.
        if (!CanTravel(player, destinationScene))
            return;

        // 내부 입장 지점의 ID가 없으면 전환하지 않습니다.
        if (string.IsNullOrWhiteSpace(spawnId))
        {
            Debug.LogError("입장 지점 ID를 지정해주세요.", this);
            return;
        }

        // 현재 플레이어가 속한 씬과 복귀 위치를 저장할 준비를 합니다.
        ReturnLocation origin = new ReturnLocation
        {
            scenePath = player.gameObject.scene.path,
            position = returnPosition
        };

        // 외부 씬도 등록되어 있어야 나중에 돌아올 수 있습니다.
        if (!Application.CanStreamedLevelBeLoaded(origin.scenePath))
        {
            Debug.LogError(
                "외부 씬도 Build Profiles의 Scene List에 등록해주세요.",
                this
            );
            return;
        }

        // 실제 씬 전환을 시작합니다.
        // 마지막 false는 입장이라는 뜻입니다.
        StartCoroutine(Travel(
            player,
            destinationScene,
            spawnId,
            origin,
            false
        ));
    }

    // 내부 출구에서 호출하는 퇴장 함수입니다.
    public void ClearReturnHistory() => returnLocations.Clear();

    public void Exit(Move player, string fallbackScene = null, Vector3 fallbackPosition = default)
    {
        // 전환 중에는 추가 요청을 받지 않습니다.
        if (IsTransitioning)
            return;

        // 창고에서 저장한 파일을 불러왔거나 내부 씬을 직접 실행해도 출구를 사용할 수 있습니다.
        if (returnLocations.Count == 0)
        {
            if (!CanTravel(player, fallbackScene)) return;
            returnLocations.Push(new ReturnLocation { scenePath = fallbackScene, position = fallbackPosition });
        }
        // 가장 최근의 복귀 정보를 읽습니다.
        // 아직 기록을 제거하지는 않습니다.
        ReturnLocation origin = returnLocations.Peek();

        if (!CanTravel(player, origin.scenePath))
            return;

        // 마지막 true는 퇴장이라는 뜻입니다.
        // 퇴장할 때는 저장한 좌표를 사용하므로 spawnId는 필요 없습니다.
        StartCoroutine(Travel(
            player,
            origin.scenePath,
            null,
            origin,
            true
        ));
    }

    // 씬 전환을 시작해도 되는지 확인합니다.
    bool CanTravel(Move player, string scene)
    {
        // 전환 중이거나 플레이어 입력이 차단돼 있으면 거절합니다.
        if (IsTransitioning ||
            player == null ||
            player.InputBlocked)
            return false;

        // 씬 이름이 없거나 Scene List에서 불러올 수 없으면 거절합니다.
        if (string.IsNullOrWhiteSpace(scene) ||
            !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError(
                $"씬 '{scene}'을 불러올 수 없습니다. Scene List를 확인해주세요.",
                this
            );
            return false;
        }

        return true;
    }

    // 로딩 완료를 기다려야 하므로 코루틴으로 처리합니다.
    IEnumerator Travel(
        Move oldPlayer,
        string scene,
        string spawnId,
        ReturnLocation origin,
        bool exiting,
        bool changingTimePeriod = false)
    {
        IsTransitioning = true;
        PlayTimeManager.Instance?.SetPaused("MapTransition", true);

        // 로딩을 시작하기 전에 기존 플레이어를 멈춥니다.
        oldPlayer.SetInputBlocked(true);

        // 새 씬의 첫 Update 전에 플레이어 입력을 막기 위해
        // 씬 로딩 완료 이벤트를 등록합니다.
        SceneManager.sceneLoaded += BlockLoadedPlayers;

        // 중간에 오류가 발생해도 finally에서 입력과 상태를 정리합니다.
        UnityEngine.UI.Image black = null;
        try
        {
            black = CreateTransitionOverlay(transform);
            if (changingTimePeriod) black.color = new Color(1f, 1f, 1f, 0f);
            yield return FadeBlack(black, 0f, 1f);

            AsyncOperation loading = null;

            try
            {
                // Single은 기존 씬을 내리고 새 씬을 불러오는 방식입니다.
                // 기존 플레이어는 없어지고 새 씬의 플레이어를 사용합니다.
                loading = SceneLoadingScreen.Load(
                    scene,
                    waitForSetup: true
                );
            }
            catch (Exception exception)
            {
                // 씬 로딩 시작에 실패하면 오류를 콘솔에 출력합니다.
                Debug.LogException(exception, this);
            }

            if (loading == null)
            {
                yield return FadeBlack(black, 1f, 0f);
                yield break;
            }

            // 로딩이 끝날 때까지 다음 프레임으로 실행을 넘깁니다.
            while (!loading.isDone)
                yield return null;

            Scene loadedScene = SceneManager.GetActiveScene();

            // 씬 전환에 성공했으므로 복귀 기록을 갱신합니다.
            if (changingTimePeriod)
            {
                // 시간대 이동은 건물 출입이 아니므로 복귀 기록을 추가하거나 꺼내지 않습니다.
            }
            else if (exiting)
            {
                // 사용한 복귀 기록을 제거합니다.
                returnLocations.Pop();
            }
            else
            {
                // 내부에서 나올 때 사용할 외부 정보를 추가합니다.
                returnLocations.Push(origin);
            }

            // 새 씬에 배치된 활성 Move 컴포넌트를 찾습니다.
            List<Move> players =
                GetSceneComponents<Move>(loadedScene);

            // 이 구조는 씬마다 플레이어 한 명을 사용합니다.
            if (players.Count != 1)
            {
                Debug.LogError(
                    $"씬 '{loadedScene.name}'에 활성 Move 플레이어가 " +
                    $"정확히 한 명 필요합니다. 현재 {players.Count}명입니다.",
                    this
                );
                yield break;
            }

            Move newPlayer = players[0];

            // 퇴장 시에는 저장된 외부 좌표를 사용합니다.
            Vector3 targetPosition = origin.position;

            if (!exiting && !changingTimePeriod)
            {
                // 입장 시에는 내부 씬의 MapSpawnPoint를 찾습니다.
                List<MapSpawnPoint> spawnPoints =
                    GetSceneComponents<MapSpawnPoint>(loadedScene);

                // 외부 문에 설정한 ID와 일치하는 지점을 찾습니다.
                List<MapSpawnPoint> matches = spawnPoints.FindAll(
                    point => point.SpawnId == spawnId
                );

                // ID가 없거나 중복되면 설정 오류를 알려줍니다.
                // 복귀 기록은 유지되므로 정상적인 출구로 돌아갈 수 있습니다.
                if (matches.Count != 1)
                {
                    Debug.LogError(
                        $"ID '{spawnId}'인 활성 MapSpawnPoint가 " +
                        "정확히 하나 필요합니다.",
                        this
                    );
                    yield break;
                }

                targetPosition = matches[0].transform.position;
            }

            // 플레이어를 입장 위치 또는 외부 복귀 위치로 옮깁니다.
            newPlayer.transform.position = targetPosition;

            Rigidbody2D body =
                newPlayer.GetComponent<Rigidbody2D>();

            if (body != null)
            {
                // 물리 시스템에서도 같은 위치를 사용하도록 맞춥니다.
                body.position = new Vector2(
                    targetPosition.x,
                    targetPosition.y
                );

                // 이동·회전 속도를 초기화합니다.
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            // 변경한 Transform 위치를 물리 시스템에 반영합니다.
            Physics2D.SyncTransforms();

            // 새 씬의 카메라가 새 플레이어를 추적하도록 연결합니다.
            foreach (CameraFollow camera
                     in GetSceneComponents<CameraFollow>(loadedScene))
            {
                camera.SetTarget(newPlayer.transform);
            }

            // 입장에 사용한 키가 새 씬에서도 처리되는 것을 막기 위해
            // 잠깐 입력 차단 상태를 유지합니다.
            // Time.timeScale이 0이어도 실제 시간으로 기다립니다.
            SceneLoadingScreen.SetupComplete();
            yield return new WaitForSecondsRealtime(0.2f);
            while (SceneLoadingScreen.Busy) yield return null;
            yield return FadeBlack(black, 1f, 0f);
        }
        finally
        {
            // 이번 전환을 위해 등록한 이벤트를 해제합니다.
            SceneManager.sceneLoaded -= BlockLoadedPlayers;

            // 로딩 실패로 기존 플레이어가 남아 있다면 입력을 복구합니다.
            if (oldPlayer != null)
                oldPlayer.SetInputBlocked(false);

            // 정상 완료 또는 설정 오류 이후 새 씬의 입력을 복구합니다.
            foreach (Move player in GetSceneComponents<Move>(
                         SceneManager.GetActiveScene()))
            {
                player.SetInputBlocked(false);
            }

            RemoveTransitionOverlay(black);
            IsTransitioning = false;
            PlayTimeManager.Instance?.SetPaused("MapTransition", false);
            PlayTimeManager.Instance?.SetGameplayActive(true);
        }
    }

    internal static UnityEngine.UI.Image CreateTransitionOverlay(Transform owner)
    {
        var transitionCanvas = new GameObject("BuildingTransitionFade", typeof(RectTransform),
            typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        // 관리자의 자식이므로 씬을 교체하는 동안에도 검정 화면을 유지합니다.
        transitionCanvas.transform.SetParent(owner, false);
        var canvas = transitionCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        black.transform.SetParent(transitionCanvas.transform, false);
        var transitionBlack = black.GetComponent<UnityEngine.UI.Image>();
        transitionBlack.rectTransform.anchorMin = Vector2.zero;
        transitionBlack.rectTransform.anchorMax = Vector2.one;
        transitionBlack.rectTransform.offsetMin = Vector2.zero;
        transitionBlack.rectTransform.offsetMax = Vector2.zero;
        transitionBlack.color = new Color(0f, 0f, 0f, 0f);
        transitionBlack.raycastTarget = true;
        return transitionBlack;
    }

    internal static void RemoveTransitionOverlay(UnityEngine.UI.Image black)
    {
        if (black != null) Destroy(black.transform.parent.gameObject);
    }

    internal IEnumerator FadeBlack(UnityEngine.UI.Image black, float from, float to)
    {
        Color tint = black != null ? black.color : Color.black;
        float duration = Mathf.Max(0f, fadeDuration);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (black == null) yield break;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            black.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(from, to, progress));
            yield return null;
        }
        if (black != null) black.color = new Color(tint.r, tint.g, tint.b, to);
    }

    // 씬 로딩 직후 호출되는 이벤트 함수입니다.
    void BlockLoadedPlayers(Scene scene, LoadSceneMode mode)
    {
        // 위치 배치가 끝나기 전까지 새 플레이어의 이동을 막습니다.
        foreach (Move player in GetSceneComponents<Move>(scene))
            player.SetInputBlocked(true);
    }

    // 특정 씬 안에서 활성화된 컴포넌트를 찾는 공통 함수입니다.
    // T에는 Move, CameraFollow, MapSpawnPoint 등이 들어갑니다.
    static List<T> GetSceneComponents<T>(Scene scene)
        where T : Behaviour
    {
        List<T> result = new List<T>();

        // 유효하지 않거나 로딩되지 않은 씬은 검색하지 않습니다.
        if (!scene.IsValid() || !scene.isLoaded)
            return result;

        // 씬의 최상위 오브젝트부터 자식 오브젝트까지 검색합니다.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (T component in root.GetComponentsInChildren<T>())
            {
                if (component.isActiveAndEnabled)
                    result.Add(component);
            }
        }

        return result;
    }

}
