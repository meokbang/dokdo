using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }

    // 로딩 중 중복 입력을 막는 데 사용합니다.
    public bool IsLoading { get; private set; }

    // 실제 플레이 씬 경로입니다.
    private const string GameplayScenePath = "Assets/a.unity";

    private const string TitleScenePath = "Assets/StartScene.unity";

    // 씬을 이동하는 동안 보관할 저장 데이터입니다.
    private SaveData pendingData;

    // 새 게임을 생성할 슬롯입니다.
    // 0은 슬롯 생성 요청이 없다는 의미입니다.
    private int pendingNewGameSlot;

    // 빈 슬롯에 새 게임을 시작하도록 요청합니다.
public void StartNewGameInSlot(int slot)
{
    if (IsLoading)
        return;

    if (PlayTimeManager.Instance == null)
    {
        Debug.LogError("PlayTimeManager가 없습니다.");
        return;
    }

    if (!Application.CanStreamedLevelBeLoaded(GameplayScenePath))
    {
        Debug.LogError("플레이 씬이 빌드 목록에 없습니다.");
        return;
    }

    // 요청 직전에 다시 확인합니다.
    // 정상 파일뿐 아니라 손상된 파일도 덮어쓰지 않습니다.
    SaveFileManager.LoadResult result =
        SaveFileManager.Load(slot, out SaveData existingData);

    if (result != SaveFileManager.LoadResult.Empty)
    {
        Debug.LogWarning("빈 슬롯에만 새 게임을 만들 수 있습니다.");
        return;
    }

    // null은 불러올 기존 데이터가 없다는 의미입니다.
    StartCoroutine(LoadRoutine(null, slot));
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
        if (SceneManager.GetActiveScene().path == GameplayScenePath &&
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

        // 현재 구현은 a 씬의 플레이어만 복원합니다.
        if (data.scenePath != GameplayScenePath ||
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

 private IEnumerator LoadRoutine(SaveData data, int newGameSlot = 0)
{
    IsLoading = true;

    pendingData = data;
    pendingNewGameSlot = newGameSlot;

    Move oldPlayer = FindPlayer(SceneManager.GetActiveScene());
    oldPlayer?.SetInputBlocked(true);

    PlayTimeManager.Instance.SetGameplayActive(false);

    // 기존 데이터가 있으면 저장된 씬으로,
    // 새 게임이면 기본 플레이 씬으로 이동합니다.
    string scenePath = data != null
        ? data.scenePath
        : GameplayScenePath;

    AsyncOperation operation = null;

    try
    {
        operation = SceneManager.LoadSceneAsync(scenePath);
    }
    catch (System.Exception exception)
    {
        Debug.LogError($"씬 로딩 실패: {exception.Message}");
    }

    if (operation == null)
    {
        pendingData = null;
        pendingNewGameSlot = 0;
        IsLoading = false;

        oldPlayer?.SetInputBlocked(false);

        PlayTimeManager.Instance.SetGameplayActive(
            SceneManager.GetActiveScene().path == GameplayScenePath);

        yield break;
    }

    yield return operation;

    // 이후 처리는 OnSceneLoaded에서 이어갑니다.
}

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 타이틀 등 플레이 씬이 아닌 곳에서는 시간을 세지 않습니다.
        PlayTimeManager.Instance?.SetGameplayActive(false);

        if (scene.path != GameplayScenePath)
    {
        // 타이틀에 도착했으므로 로딩 상태를 해제합니다.
        IsLoading = false;

        // 이전 게임의 메뉴 중단 상태를 정리합니다.
        // gameplayActive는 이미 false이므로 타이틀에서 시간은 흐르지 않습니다.
        PlayTimeManager.Instance?.SetPaused("Menu", false);

        return;
    }

        IsLoading = true;

        // 새 플레이어가 첫 Update를 실행하기 전에 입력을 차단합니다.
        Move player = FindPlayer(scene);
        player?.SetInputBlocked(true);

        SaveData data = pendingData;
        int newGameSlot = pendingNewGameSlot;

        // 다음 씬 진입에 이전 요청이 남지 않도록 비웁니다.
        pendingData = null;
        pendingNewGameSlot = 0;

        StartCoroutine(PrepareGameplay(scene, data, newGameSlot));
    }

    // 변경
    private IEnumerator PrepareGameplay(
    Scene scene,
    SaveData data,
    int newGameSlot = 0)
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
        }
else
{
    // 새 게임은 플레이 시간을 0초로 초기화합니다.
    timeManager.BeginNewGame();

    // 시작 화면에서 빈 슬롯을 선택한 경우에만 초기 저장 파일을 만듭니다.
    // a 씬을 직접 실행한 경우에는 파일을 자동 생성하지 않습니다.
    if (newGameSlot != 0)
    {
        // 씬을 로딩하는 사이 파일이 생겼다면 덮어쓰지 않습니다.
        SaveFileManager.LoadResult result =
            SaveFileManager.Load(newGameSlot, out SaveData existingData);

        if (result != SaveFileManager.LoadResult.Empty)
        {
            Debug.LogError(
                "새 게임 생성 중단: 해당 슬롯이 더 이상 비어 있지 않습니다.");

            // 생성 실패 상태에서 플레이를 시작하지 않습니다.
            // 테스트 중이라면 Play 모드를 종료하고 원인을 확인하세요.
            yield break;
        }

        // 씬에 배치된 플레이어의 초기 위치를 저장합니다.
        SaveData initialData = new SaveData
        {
            scenePath = scene.path,
            playerPosition = player.transform.position,
            playTimeSeconds = 0
        };

        bool success =
            SaveFileManager.Save(newGameSlot, initialData);

        if (!success)
        {
            Debug.LogError(
                "새 게임 초기 저장 실패. 플레이를 시작하지 않습니다.");

            yield break;
        }

        Debug.Log($"슬롯 {newGameSlot} 새 게임 생성 완료");
    }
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

    // 게임 내 메뉴에서 호출하는 타이틀 복귀 함수입니다.
public void ReturnToTitle()
{
    if (IsLoading)
        return;

    if (!Application.CanStreamedLevelBeLoaded(TitleScenePath))
    {
        Debug.LogError("StartScene이 빌드 목록에 없습니다.");
        return;
    }

    StartCoroutine(ReturnToTitleRoutine());
}

private IEnumerator ReturnToTitleRoutine()
{
    IsLoading = true;

    Move player = FindPlayer(SceneManager.GetActiveScene());
    player?.SetInputBlocked(true);

    // 로딩과 타이틀 화면에서는 플레이 시간을 세지 않습니다.
    PlayTimeManager.Instance?.SetGameplayActive(false);

    // 이전 새 게임·불러오기 요청을 정리합니다.
    pendingData = null;
    pendingNewGameSlot = 0;

    AsyncOperation operation = null;

    try
    {
        operation = SceneManager.LoadSceneAsync(TitleScenePath);
    }
    catch (System.Exception exception)
    {
        Debug.LogError($"타이틀 이동 실패: {exception.Message}");
    }

    if (operation == null)
    {
        IsLoading = false;
        player?.SetInputBlocked(false);

        // 이동 실패 시 기존 게임으로 돌아갑니다.
        // 메뉴의 시간 중단 상태는 그대로 유지합니다.
        PlayTimeManager.Instance?.SetGameplayActive(
            SceneManager.GetActiveScene().path == GameplayScenePath);

        yield break;
    }

    yield return operation;

    Debug.Log("타이틀로 돌아왔습니다.");
}
}