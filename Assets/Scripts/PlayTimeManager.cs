using System.Collections.Generic;
using UnityEngine;

// 씬이 바뀌어도 누적 플레이 시간을 유지합니다.
public class PlayTimeManager : MonoBehaviour
{
    public static PlayTimeManager Instance { get; private set; }

    // 지금까지 누적한 플레이 시간입니다. 단위는 초입니다.
    public double PlayTimeSeconds { get; private set; }

    // 실제 플레이 씬에 진입해 준비가 끝났는지 나타냅니다.
    private bool gameplayActive;

    // 시간을 멈춰야 하는 이유들을 보관합니다.
    // 메뉴와 로딩이 동시에 걸려도 하나만 해제했다고 시간이 흐르지 않게 합니다.
    private readonly HashSet<string> pauseReasons = new HashSet<string>();

    private void Awake()
    {
        // 씬마다 같은 관리자가 생기더라도 하나만 유지합니다.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // 플레이 준비 전, 메뉴/로딩 중, Time.timeScale로 일시정지 중에는
        // 시간을 누적하지 않습니다.
        if (!gameplayActive ||
            pauseReasons.Count > 0 ||
            Time.timeScale <= 0f)
        {
            return;
        }

        // 슬로모션 배율과 관계없이 실제 경과한 초를 누적합니다.
        PlayTimeSeconds += Time.unscaledDeltaTime;
    }

    // 새 게임을 시작할 때 호출합니다.
    // 실제 플레이가 준비될 때까지 시간 측정은 시작하지 않습니다.
    public void BeginNewGame()
    {
        PlayTimeSeconds = 0;
        gameplayActive = false;
        pauseReasons.Clear();
    }

    // 저장 데이터를 불러올 때 기존 누적 시간을 복원합니다.
    public void RestoreTime(double savedSeconds)
    {
        if (double.IsNaN(savedSeconds) ||
            double.IsInfinity(savedSeconds) ||
            savedSeconds < 0)
        {
            Debug.LogError("불러온 플레이 시간이 올바르지 않습니다.");
            return;
        }

        PlayTimeSeconds = savedSeconds;
        gameplayActive = false;
        pauseReasons.Clear();
    }

    // 플레이 씬과 플레이어 준비가 끝났을 때 true를 전달합니다.
    // 타이틀 화면으로 돌아가거나 로딩을 시작하기 전에는 false로 설정합니다.
    public void SetGameplayActive(bool active)
    {
        gameplayActive = active;
    }

    // 메뉴, 로딩, 별도 일시정지 등의 시작/종료 시 호출합니다.
    // 같은 이유를 등록하고 해제할 때 동일한 문자열을 사용해야 합니다.
    public void SetPaused(string reason, bool paused)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return;

        if (paused)
            pauseReasons.Add(reason);
        else
            pauseReasons.Remove(reason);
    }

    // UI 표시용 문자열입니다. 예: 01:23:45
    // 파일에는 이 문자열이 아니라 PlayTimeSeconds 값을 저장합니다.
    public string GetFormattedTime()
    {
        long totalSeconds = (long)PlayTimeSeconds;

        long hours = totalSeconds / 3600;
        long minutes = (totalSeconds % 3600) / 60;
        long seconds = totalSeconds % 60;

        return $"{hours:00}:{minutes:00}:{seconds:00}";
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}