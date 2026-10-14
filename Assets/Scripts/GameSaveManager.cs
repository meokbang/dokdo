using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSaveManager : MonoBehaviour
{
    static GameSaveManager instance;

    // 파일을 읽어 씬을 전환하는 동안 중복 작업을 막습니다.
    public bool IsLoading { get; private set; }

    // 현재 불러오는 저장 데이터입니다.
    GameSaveData pendingData;

    // 불러온 씬에서 입력을 차단한 플레이어 목록입니다.
    readonly List<Move> blockedPlayers = new List<Move>();

    bool loadApplied;

    // Unity가 제공하는 영구 저장 폴더를 사용합니다.
    // 게임을 종료해도 파일이 유지됩니다.
    public string SavePath =>
        Path.Combine(Application.persistentDataPath, "save.json");

    public static GameSaveManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject(
                    nameof(GameSaveManager)
                ).AddComponent<GameSaveManager>();
            }

            return instance;
        }
    }

    // Play 시작 시 이전 실행의 static 참조를 초기화합니다.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic()
    {
        instance = null;
    }

    // 첫 씬이 로딩되면 관리자를 자동 생성합니다.
    // 별도로 씬에 배치하지 않아도 F5/F9를 사용할 수 있습니다.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateManager()
    {
        GameSaveManager manager = Instance;
    }

    void Awake()
    {
        // 중복 관리자는 제거합니다.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 씬이 바뀌어도 파일 저장·로드 관리자를 유지합니다.
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        // 테스트용 단축키입니다.
        // 나중에 UI 버튼에서 SaveGame/LoadGame을 호출해도 됩니다.
        if (Input.GetKeyDown(KeyCode.F5))
            SaveGame();

        if (Input.GetKeyDown(KeyCode.F9))
            LoadGame();
    }

    // 저장 파일이 존재하는지 확인합니다.
    // 나중에 이어하기 버튼 활성화 여부에 사용할 수 있습니다.
    public bool HasSaveFile()
    {
        return File.Exists(SavePath);
    }

    // 현재 맵, 위치, 아이템 기록, 건물 복귀 정보를 저장합니다.
    public void SaveGame()
    {
        // 씬 전환 중에는 불완전한 상태를 저장하지 않습니다.
        if (IsLoading ||
            MapTransitionManager.Instance.IsTransitioning)
        {
            Debug.LogWarning("맵 전환 중에는 저장할 수 없습니다.", this);
            return;
        }

        Scene currentScene = SceneManager.GetActiveScene();
        List<Move> players = FindPlayers(currentScene);

        // 현재 구조는 활성 씬에 플레이어 한 명을 사용합니다.
        if (players.Count != 1)
        {
            Debug.LogError(
                "저장하려면 현재 씬에 활성 Move 플레이어가 " +
                "정확히 한 명 필요합니다.",
                this
            );
            return;
        }

        Move player = players[0];

        if (player.InputBlocked)
        {
            Debug.LogWarning(
                "플레이어 입력이 차단된 상태에서는 저장할 수 없습니다.",
                this
            );
            return;
        }

        // 이어하기 때 불러올 수 있도록 씬이 등록되어 있어야 합니다.
        if (string.IsNullOrWhiteSpace(currentScene.path) ||
            !Application.CanStreamedLevelBeLoaded(currentScene.path))
        {
            Debug.LogError(
                "현재 씬을 저장하고 Build Profiles의 Scene List에 등록해주세요.",
                this
            );
            return;
        }

        Vector3 position = player.transform.position;

        GameSaveData data = new GameSaveData
        {
            version = 1,
            currentScenePath = currentScene.path,

            playerPosition = new Vector3SaveData
            {
                x = position.x,
                y = position.y,
                z = position.z
            },

            itemRecords =
                ItemAcquisitionManager.Instance.ExportRecords(),

            returnLocations =
                MapTransitionManager.Instance.ExportReturnLocations()
        };

        // 현재 씬뿐 아니라 건물 복귀 씬도 확인합니다.
        if (!ValidateData(data))
            return;

        string temporaryPath = SavePath + ".tmp";
        string backupPath = SavePath + ".bak";

        try
        {
            // 저장 폴더가 없다면 생성합니다.
            Directory.CreateDirectory(
                Application.persistentDataPath
            );

            string json = JsonUtility.ToJson(data, true);

            // 우선 임시 파일에 전체 내용을 작성합니다.
            File.WriteAllText(
                temporaryPath,
                json,
                new UTF8Encoding(false)
            );

            if (File.Exists(SavePath))
            {
                // 기존 파일을 새 파일로 교체하고 이전 파일은 백업합니다.
                File.Replace(
                    temporaryPath,
                    SavePath,
                    backupPath
                );
            }
            else
            {
                // 첫 저장에서는 임시 파일을 정식 저장 파일로 이동합니다.
                File.Move(temporaryPath, SavePath);
            }

            Debug.Log($"게임 저장 완료: {SavePath}", this);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"게임 저장 실패: {exception.Message}",
                this
            );
        }
    }

    // 파일을 읽고 저장한 맵으로 이동합니다.
    public void LoadGame()
    {
        if (IsLoading ||
            MapTransitionManager.Instance.IsTransitioning)
        {
            Debug.LogWarning("맵 전환 중에는 불러올 수 없습니다.", this);
            return;
        }

        if (!HasSaveFile())
        {
            Debug.LogWarning("저장 파일이 없습니다.", this);
            return;
        }

        GameSaveData data;

        try
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"저장 파일 읽기 실패: {exception.Message}",
                this
            );
            return;
        }

        if (!ValidateData(data))
            return;

        // 다른 기능이 입력을 막고 있는 동안에는 로드를 시작하지 않습니다.
        foreach (Move player in FindPlayers(
                     SceneManager.GetActiveScene()))
        {
            if (player.InputBlocked)
            {
                Debug.LogWarning(
                    "플레이어 입력이 차단된 상태에서는 불러올 수 없습니다.",
                    this
                );
                return;
            }
        }

        StartCoroutine(LoadRoutine(data));
    }

    // 로딩 완료를 기다려야 하므로 코루틴으로 처리합니다.
    IEnumerator LoadRoutine(GameSaveData data)
    {
        IsLoading = true;
        pendingData = data;
        loadApplied = false;
        blockedPlayers.Clear();

        // 기존 맵에서 플레이어가 움직이거나 문을 사용하는 것을 막습니다.
        BlockPlayers(SceneManager.GetActiveScene());

        // 아이템의 Start가 실행되기 전에 획득 기록을 복원해야 하므로
        // sceneLoaded 이벤트에서 저장 데이터를 적용합니다.
        SceneManager.sceneLoaded += ApplyLoadedData;

        try
        {
            AsyncOperation loading = null;

            try
            {
                loading = SceneManager.LoadSceneAsync(
                    data.currentScenePath,
                    LoadSceneMode.Single
                );
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"저장 맵 로딩 실패: {exception.Message}",
                    this
                );
            }

            if (loading == null)
                yield break;

            while (!loading.isDone)
                yield return null;

            if (loadApplied)
            {
                // 전환 직후의 중복 입력을 막기 위해 잠깐 기다립니다.
                yield return new WaitForSecondsRealtime(0.2f);

                Debug.Log("게임 불러오기 완료.", this);
            }
            else
            {
                Debug.LogError(
                    "맵은 로딩됐지만 저장 데이터를 적용하지 못했습니다. " +
                    "해당 씬의 플레이어 설정을 확인해주세요.",
                    this
                );
            }
        }
        finally
        {
            SceneManager.sceneLoaded -= ApplyLoadedData;

            // 실패한 경우에도 플레이어 입력은 다시 허용합니다.
            foreach (Move player in blockedPlayers)
            {
                if (player != null)
                    player.SetInputBlocked(false);
            }

            blockedPlayers.Clear();
            pendingData = null;
            IsLoading = false;
        }
    }

    // 새 씬의 Awake/OnEnable 이후, Start 이전에 호출됩니다.
    void ApplyLoadedData(Scene scene, LoadSceneMode mode)
    {
        if (pendingData == null ||
            scene.path != pendingData.currentScenePath)
            return;

        BlockPlayers(scene);

        List<Move> players = FindPlayers(scene);

        if (players.Count != 1)
        {
            Debug.LogError(
                $"씬 '{scene.name}'에 활성 Move 플레이어가 " +
                "정확히 한 명 필요합니다.",
                this
            );
            return;
        }

        // 코인의 Start에서 HasCollected를 확인하기 전에
        // 저장 파일의 획득 기록을 먼저 복원합니다.
        ItemAcquisitionManager.Instance.RestoreRecords(
            pendingData.itemRecords
        );

        // 건물 안에서 저장한 경우 외부 복귀 정보도 복원합니다.
        MapTransitionManager.Instance.RestoreReturnLocations(
            pendingData.returnLocations
        );

        Move player = players[0];
        Vector3SaveData savedPosition = pendingData.playerPosition;

        Vector3 position = new Vector3(
            savedPosition.x,
            savedPosition.y,
            savedPosition.z
        );

        // 저장한 위치로 새 씬의 플레이어를 옮깁니다.
        player.transform.position = position;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();

        if (body != null)
        {
            body.position = new Vector2(position.x, position.y);
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        Physics2D.SyncTransforms();

        // 카메라를 새 플레이어에 연결하고 즉시 위치를 맞춥니다.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (CameraFollow camera
                     in root.GetComponentsInChildren<CameraFollow>())
            {
                if (camera.isActiveAndEnabled)
                    camera.SetTarget(player.transform);
            }
        }

        loadApplied = true;
    }

    // 전환 중 플레이어 입력을 막고 나중에 복구할 대상으로 기록합니다.
    void BlockPlayers(Scene scene)
    {
        foreach (Move player in FindPlayers(scene))
        {
            player.SetInputBlocked(true);

            if (!blockedPlayers.Contains(player))
                blockedPlayers.Add(player);
        }
    }

    // 특정 씬의 활성 플레이어를 찾습니다.
    static List<Move> FindPlayers(Scene scene)
    {
        var result = new List<Move>();

        if (!scene.IsValid() || !scene.isLoaded)
            return result;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Move player
                     in root.GetComponentsInChildren<Move>())
            {
                if (player.isActiveAndEnabled)
                    result.Add(player);
            }
        }

        return result;
    }

    // 저장 데이터가 현재 게임에서 사용 가능한지 확인합니다.
    bool ValidateData(GameSaveData data)
    {
        if (data == null || data.version != 1)
        {
            Debug.LogError(
                "저장 데이터가 없거나 지원하지 않는 저장 버전입니다.",
                this
            );
            return false;
        }

        if (string.IsNullOrWhiteSpace(data.currentScenePath) ||
            !Application.CanStreamedLevelBeLoaded(
                data.currentScenePath))
        {
            Debug.LogError(
                "저장된 현재 맵을 불러올 수 없습니다. Scene List를 확인해주세요.",
                this
            );
            return false;
        }

        if (!IsValidPosition(data.playerPosition))
        {
            Debug.LogError("저장된 플레이어 위치가 올바르지 않습니다.", this);
            return false;
        }

        // 기록이 없는 새 게임 데이터도 사용할 수 있도록 초기화합니다.
        if (data.itemRecords == null)
            data.itemRecords = new List<ItemAcquisitionRecord>();

        if (data.returnLocations == null)
            data.returnLocations = new List<MapReturnData>();

        foreach (MapReturnData location in data.returnLocations)
        {
            if (location == null ||
                !IsValidPosition(location.position) ||
                string.IsNullOrWhiteSpace(location.scenePath) ||
                !Application.CanStreamedLevelBeLoaded(location.scenePath))
            {
                Debug.LogError(
                    "건물 복귀 정보가 잘못됐거나 복귀 씬이 등록되지 않았습니다.",
                    this
                );
                return false;
            }
        }

        return true;
    }

    // NaN이나 Infinity처럼 사용할 수 없는 좌표를 거릅니다.
    static bool IsValidPosition(Vector3SaveData position)
    {
        if (position == null)
            return false;

        return IsFinite(position.x)
            && IsFinite(position.y)
            && IsFinite(position.z);
    }

    static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}