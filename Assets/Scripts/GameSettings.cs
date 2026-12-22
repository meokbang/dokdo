using UnityEngine;

/// <summary>저장 슬롯과 독립적인 사용자 설정입니다. 값이 바뀌는 즉시 디스크에 저장합니다.</summary>
public static class GameSettings
{
    private const string Prefix = "Dokdo.Settings.";

    public static int DialogueSpeed
    {
        get => Mathf.Clamp(Read("DialogueSpeed", 3), 1, 5);
        set => Write("DialogueSpeed", Mathf.Clamp(value, 1, 5));
    }

    public static bool AutoAcceleration
    {
        get => Read("AutoAcceleration", 0) != 0;
        set => Write("AutoAcceleration", value ? 1 : 0);
    }

    // 환경음을 포함한 모든 음량의 초기값은 50%이며, 직접 저장한 설정은 유지합니다.
    public static int GetVolume(int channel) => Mathf.Clamp(Read("Volume." + channel, 50), 0, 100);
    public static void SetVolume(int channel, int value) => Write("Volume." + channel, Mathf.Clamp(value, 0, 100));

    public static int TextSizePercent
    {
        get => Mathf.Clamp(Read("TextSizePercent", 100), 80, 120);
        set
        {
            Write("TextSizePercent", Mathf.Clamp(value, 80, 120));
            foreach (var dialogue in Object.FindObjectsByType<DialogueSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                dialogue.ApplyFontSize();
            foreach (var history in Object.FindObjectsByType<DialogueHistoryView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                history.RefreshFontSize();
        }
    }
    public static float TextScale => TextSizePercent / 100f;
    public static bool FullScreen => Read("FullScreen", Screen.fullScreen ? 1 : 0) != 0;
    private static FullScreenMode SavedScreenMode => PlayerPrefs.HasKey(Prefix + "FullScreen")
        ? (FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed) : Screen.fullScreenMode;

    public static void SetFullScreen(bool enabled)
    {
        Write("FullScreen", enabled ? 1 : 0);
        Screen.SetResolution(Read("ResolutionWidth", Screen.width), Read("ResolutionHeight", Screen.height), SavedScreenMode);
    }

    // 키 코드 0은 '없음'입니다. 설정하지 않은 슬롯만 기본 키를 사용합니다.
    public static int GetBinding(int action, int slot, int defaultKey) => Read($"Key.{action}.{slot}", defaultKey);
    public static void SaveBinding(int action, int slot, int key) => Write($"Key.{action}.{slot}", key);

    public static Vector2Int Resolution => new(
        Read("ResolutionWidth", Screen.width), Read("ResolutionHeight", Screen.height));

    public static void SetResolution(Vector2Int resolution)
    {
        if (resolution.x <= 0 || resolution.y <= 0) return;
        // 두 값을 모두 기록한 뒤 한 번만 저장해 너비와 높이를 한 쌍으로 유지합니다.
        PlayerPrefs.SetInt(Prefix + "ResolutionWidth", resolution.x);
        PlayerPrefs.SetInt(Prefix + "ResolutionHeight", resolution.y);
        PlayerPrefs.Save();
        Screen.SetResolution(resolution.x, resolution.y, SavedScreenMode);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplySavedResolution()
    {
        int width = Read("ResolutionWidth", 0), height = Read("ResolutionHeight", 0);
        if (width > 0 && height > 0)
            Screen.SetResolution(width, height, SavedScreenMode);
        else if (PlayerPrefs.HasKey(Prefix + "FullScreen"))
            Screen.SetResolution(Screen.width, Screen.height, SavedScreenMode);
    }

    private static int Read(string name, int defaultValue) => PlayerPrefs.GetInt(Prefix + name, defaultValue);

    private static void Write(string name, int value)
    {
        string key = Prefix + name;
        if (PlayerPrefs.HasKey(key) && PlayerPrefs.GetInt(key) == value) return;
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
