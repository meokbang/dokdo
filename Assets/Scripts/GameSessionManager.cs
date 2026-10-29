using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }

    // 로딩 중 중복 입력을 막는 데 사용합니다.
    public bool IsLoading { get; private set; }
    // 저장 파일을 불러온 세션에서는 섬의 시작 대사를 재생하지 않습니다.
    public bool IsLoadedFromSave { get; private set; }
    public bool MainGameIntroductionPlayed { get; private set; }
    public bool ShouldPlayMainGameIntroduction => !IsLoadedFromSave && !MainGameIntroductionPlayed;

    public void BeginNewGameSession()
    {
        IsLoadedFromSave = false;
        MainGameIntroductionPlayed = false;
        PlayerTools.Restore(false);
        ChiefDialogue.RestoreProgress(0);
        ChiefDialogue.RestoreVillageArrivalNarration(false);
        RelicInventoryController.RestoreOwnedIndices(null);
        VillageDiscussionEncounter.RestoreProgress(false);
        StorageBookState.BeginNewGame();
        MapTransitionManager.Instance.ClearReturnHistory();
        TrashCollection.Restore(0, null);
    }

    public void CompleteMainGameIntroduction()
    {
        MainGameIntroductionPlayed = true;
        if (pendingInitialSaveSlot == 0) return;
        int slot = pendingInitialSaveSlot;
        var scene = SceneManager.GetActiveScene();
        var player = FindPlayer(scene);
        if (player == null || SaveFileManager.Load(slot, out _) != SaveFileManager.LoadResult.Empty)
        {
            Debug.LogError("새 게임 초기 저장 실패: 플레이어 또는 빈 슬롯을 확인하세요.");
            return;
        }
        var data = new SaveData
        {
            scenePath = scene.path,
            playerPosition = player.transform.position,
            playerName = PlayerIdentity.Name,
            hasCarpentryGloves = PlayerTools.HasCarpentryGloves,
            chiefDialogueStage = (int)ChiefDialogue.Progress,
            villageArrivalNarrationShown = ChiefDialogue.VillageArrivalNarrationShown,
            protectSamguksagiQuestStarted = QuestRegistry.GetState("protect_samguksagi") != QuestState.NotStarted,
            collectedTrashCount = TrashCollection.Count,
            collectedTrashIds = TrashCollection.CollectedIds,
            playTimeSeconds = PlayTimeManager.Instance != null ? PlayTimeManager.Instance.PlayTimeSeconds : 0
        };
        StorageBookState.Capture(data);
        if (SaveFileManager.Save(slot, data)) pendingInitialSaveSlot = 0;
    }

    public void StartNewGameInSlot(int slot)
    {
        if (IsLoading || OpeningSequence.IsRunning) return;
        if (SaveFileManager.Load(slot, out _) != SaveFileManager.LoadResult.Empty) return;
        pendingInitialSaveSlot = slot;
        OpeningSequence.BeginNewGame();
    }

    public void ReturnToTitle()
    {
        if (IsLoading || OpeningSequence.IsRunning) return;
        if (!Application.CanStreamedLevelBeLoaded(TitleScenePath))
        {
            Debug.LogError("타이틀 씬이 빌드 목록에 없습니다.");
            return;
        }
        StartCoroutine(ReturnToTitleRoutine());
    }

    private IEnumerator ReturnToTitleRoutine()
    {
        IsLoading = true;
        var player = FindPlayer(SceneManager.GetActiveScene());
        player?.SetInputBlocked(true);
        PlayTimeManager.Instance?.SetGameplayActive(false);
        pendingData = null;
        pendingInitialSaveSlot = 0;
        AsyncOperation operation = null;
        try { operation = SceneManager.LoadSceneAsync(TitleScenePath); }
        catch (System.Exception exception) { Debug.LogError($"타이틀 이동 실패: {exception.Message}"); }
        if (operation == null)
        {
            player?.SetInputBlocked(false);
            PlayTimeManager.Instance?.SetGameplayActive(IsGameplayScene(SceneManager.GetActiveScene().path));
        }
        else yield return operation;
        IsLoading = false;
    }

    private void MarkLoadedSession()
    {
        IsLoadedFromSave = true;
        MainGameIntroductionPlayed = true;
    }

    // 실제 플레이 씬 경로입니다.
    private const string GameplayScenePath = "Assets/Scenes/a.unity";

    // 두 탐험 씬은 같은 메뉴의 저장/불러오기와 시간 관리를 사용합니다.
    private static bool IsGameplayScene(string path) =>
        path == GameplayScenePath || path == "Assets/Scenes/MainGameScene.unity" || path == StorageBookState.StorageScenePath;

    // 씬을 이동하는 동안 보관할 저장 데이터입니다.
    private SaveData pendingData;
    private int pendingInitialSaveSlot;
    private const string TitleScenePath = "Assets/Scenes/StartScene.unity";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeDirectGameplay()
    {
        // Direct exploration entry still needs the same services as the title scene.
        if (!IsGameplayScene(SceneManager.GetActiveScene().path)) return;
        if (PlayTimeManager.Instance == null)
            new GameObject("PlayTimeManager").AddComponent<PlayTimeManager>();
        if (Instance == null)
            new GameObject("GameSessionManager").AddComponent<GameSessionManager>();
    }

    private void Awake()
    {
        // 관리자는 하나만 유지합니다.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 씬 로딩 직후 플레이어 입력과 시간 측정을 제어합니다.
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private IEnumerator Start()
    {
        // a 씬을 직접 실행한 경우에도 정식 진입 처리를 합니다.
        // 임시 테스트 스크립트가 아니라 실제 게임에서 사용할 처리입니다.
        if (IsGameplayScene(SceneManager.GetActiveScene().path) &&
            !IsLoading)
        {
            IsLoading = true;

            PlayTimeManager.Instance?.BeginNewGame();

            Move player = FindPlayer(SceneManager.GetActiveScene());
            player?.SetInputBlocked(true);

            yield return PrepareGameplay(
                SceneManager.GetActiveScene(), null);
        }
    }

    // 게임 내 메뉴와 시작 화면에서 공통으로 사용할 불러오기 함수입니다.
    public void LoadSlot(int slot)
    {
        if (IsLoading)
            return;

        SaveFileManager.LoadResult result =
            SaveFileManager.Load(slot, out SaveData data);

        if (result != SaveFileManager.LoadResult.Success)
        {
            if (result == SaveFileManager.LoadResult.Empty)
            {
                Debug.LogWarning("저장 데이터 없음");
            }
            else
            {
                Debug.LogError($"불러오기 실패: {result}");
            }

            // 읽기에 실패하면 현재 씬과 메뉴를 그대로 유지합니다.
            return;
        }

        // Preserve compatibility with saves made before the exploration scene was moved.
        if (data.scenePath == "Assets/a.unity") data.scenePath = GameplayScenePath;

        // 지원하는 탐험 씬의 플레이어를 복원합니다.
        if (!IsGameplayScene(data.scenePath) ||
            !Application.CanStreamedLevelBeLoaded(data.scenePath))
        {
            Debug.LogError("불러올 플레이 씬을 찾을 수 없습니다.");
            return;
        }

        if (PlayTimeManager.Instance == null)
        {
            Debug.LogError("PlayTimeManager가 없습니다.");
            return;
        }

        StartCoroutine(LoadRoutine(data));
    }

    private IEnumerator LoadRoutine(SaveData data)
    {
        IsLoading = true;
        pendingData = data;
        MapTransitionManager.Instance.ClearReturnHistory();

        // 현재 씬의 플레이어를 멈춥니다.
        Move oldPlayer = FindPlayer(SceneManager.GetActiveScene());
        oldPlayer?.SetInputBlocked(true);

        // 로딩 중에는 플레이 시간을 세지 않습니다.
        PlayTimeManager.Instance.SetGameplayActive(false);

        AsyncOperation operation = null;

        // 씬 로딩 요청 자체가 실패하는 경우를 처리합니다.
        try
        {
            operation = SceneManager.LoadSceneAsync(data.scenePath);
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"씬 로딩 실패: {exception.Message}");
        }

        if (operation == null)
        {
            pendingData = null;
            IsLoading = false;

            oldPlayer?.SetInputBlocked(false);

            // 기존 메뉴의 Menu 중단 상태는 그대로 유지합니다.
            PlayTimeManager.Instance.SetGameplayActive(
                IsGameplayScene(SceneManager.GetActiveScene().path));

            yield break;
        }

        MarkLoadedSession();
        yield return operation;

        // 위치·시간 복원은 OnSceneLoaded에서 이어서 진행합니다.
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Returning from another map must not restart a new game or reset play time.
        if (MapTransitionManager.IsTravelInProgress) return;
        if (VillageDiscussionEncounter.IsReturningFromDiscussion)
        {
            PlayTimeManager.Instance?.SetGameplayActive(true);
            return;
        }

        // 타이틀 등 플레이 씬이 아닌 곳에서는 시간을 세지 않습니다.
        PlayTimeManager.Instance?.SetGameplayActive(false);

        if (!IsGameplayScene(scene.path))
            return;

        IsLoading = true;

        // 새 플레이어가 첫 Update를 실행하기 전에 입력을 차단합니다.
        Move player = FindPlayer(scene);
        player?.SetInputBlocked(true);

        SaveData data = pendingData;
        pendingData = null;

        StartCoroutine(PrepareGameplay(scene, data));
    }

    private IEnumerator PrepareGameplay(Scene scene, SaveData data)
    {
        // 일반적인 씬 오브젝트의 Start 초기화가 끝날 때까지 기다립니다.
        yield return null;

        Move player = FindPlayer(scene);
        PlayTimeManager timeManager = PlayTimeManager.Instance;

        if (player == null || timeManager == null)
        {
            Debug.LogError(
                "플레이 준비 실패: Player 또는 PlayTimeManager가 없습니다.");

            // 복원이 안 된 상태에서 조작하거나 시간을 세지 않도록 유지합니다.
            yield break;
        }

        if (data != null)
        {
            // 기존 Move의 순간이동 초기화 함수를 사용합니다.
            // 이동 입력과 물리 속도도 함께 초기화됩니다.
            player.ResetAfterTeleport(
                new Vector2(
                    data.playerPosition.x,
                    data.playerPosition.y));

            // 기존 함수는 Z 좌표를 유지하므로 저장된 Z도 적용합니다.
            Vector3 position = player.transform.position;
            position.z = data.playerPosition.z;
            player.transform.position = position;

            // 저장 당시 누적 시간을 복원합니다.
            timeManager.RestoreTime(data.playTimeSeconds);
            PlayerIdentity.SetName(data.playerName);
            PlayerTools.Restore(data.hasCarpentryGloves);
            TrashCollection.Restore(data.collectedTrashCount, data.collectedTrashIds);
            ChiefDialogue.RestoreProgress(data.chiefDialogueStage);
            ChiefDialogue.RestoreVillageArrivalNarration(data.villageArrivalNarrationShown);
            StorageBookState.Restore(data);
            MarkLoadedSession();
        }
        else
        {
            // 현재 새 게임 버튼의 단순 씬 이동이나 직접 실행에 대응합니다.
            timeManager.BeginNewGame();
        }

        Physics2D.SyncTransforms();

        // 로딩과 복원이 모두 끝난 뒤에만 조작과 시간 측정을 시작합니다.
        player.SetInputBlocked(false);
        IsLoading = false;
        timeManager.SetGameplayActive(true);

        Debug.Log(data != null
            ? $"불러오기 완료: {timeManager.GetFormattedTime()}"
            : "플레이 준비 완료");
    }

    // 다른 씬의 Player와 혼동하지 않도록 지정한 씬 내부에서 찾습니다.
    private Move FindPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Move move in root.GetComponentsInChildren<Move>())
            {
                if (move.gameObject.name == "Player")
                    return move;
            }
        }

        return null;
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}
