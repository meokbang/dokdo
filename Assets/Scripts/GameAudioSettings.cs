using UnityEngine;
using UnityEngine.Audio;

/// <summary>타이틀과 게임 내 음향 설정을 공유하고 믹서 그룹의 음량을 조절합니다.</summary>
public static class GameAudioSettings
{
    // 임시 재생 중지입니다. 다시 사용하려면 이 값만 true로 바꿉니다.
    // 사용자 음량 설정은 변경하지 않습니다.
    public static bool PlaybackEnabled => false;
    // 전체음향, 배경음악, 효과음 순서이며 저장 슬롯과 별도로 유지됩니다.
    private static readonly string[] parameters = { "MasterVolume", "MusicVolume", "EffectsVolume" };
    private static AudioMixer mixer;
    private static AudioMixerGroup masterGroup;
    private static AudioMixerGroup musicGroup;
    private static AudioMixerGroup effectsGroup;

    public static AudioMixerGroup MasterGroup => GetGroup(ref masterGroup, "Master");
    public static AudioMixerGroup MusicGroup => GetGroup(ref musicGroup, "Music");
    public static AudioMixerGroup EffectsGroup => GetGroup(ref effectsGroup, "SFX");

    // 믹서가 기본 스냅샷을 준비한 뒤 Start에서 적용해야 저장 음량이 덮어써지지 않습니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize() => new GameObject("GameAudioSettingsStartup").AddComponent<GameAudioSettingsStartup>();

    private static AudioMixer Mixer => mixer != null ? mixer : (mixer = Resources.Load<AudioMixer>("GameAudio"));

    private static AudioMixerGroup GetGroup(ref AudioMixerGroup cached, string name)
    {
        if (cached == null && Mixer != null)
        {
            foreach (var group in Mixer.FindMatchingGroups(name))
                if (group.name == name) { cached = group; break; }
        }
        return cached;
    }

    public static int GetPercentage(int index) => GameSettings.GetVolume(index);

    public static void SetPercentage(int index, int value)
    {
        value = Mathf.Clamp(value, 0, 100);
        GameSettings.SetVolume(index, value);
        ApplyVolumes();
    }

    internal static void ApplyVolumes()
    {
        if (Mixer == null) return;
        for (int i = 0; i < parameters.Length; i++)
        {
            // 백분율을 데시벨로 변환합니다. 0%는 믹서의 최소 음량으로 처리합니다.
            int percentage = GetPercentage(i);
            float decibels = percentage == 0 ? -80f : 20f * Mathf.Log10(percentage / 100f);
            Mixer.SetFloat(parameters[i], decibels);
        }
        // Music/SFX는 Master의 자식이므로 전체음향 배율을 별도로 곱하지 않습니다.
    }
}
