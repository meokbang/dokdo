using UnityEngine;
using UnityEngine.Audio;

/// <summary>타이틀과 게임 내 음향 설정을 공유하고 믹서 그룹의 음량을 조절합니다.</summary>
public static class GameAudioSettings
{
    // 전체음향, 배경음악, 효과음 순서이며 씬을 바꿔도 현재 실행의 설정을 유지합니다.
    private static readonly int[] percentages = { 50, 50, 50 };
    private static readonly string[] parameters = { "MasterVolume", "MusicVolume", "EffectsVolume" };
    private static AudioMixer mixer;
    private static AudioMixerGroup masterGroup;
    private static AudioMixerGroup musicGroup;
    private static AudioMixerGroup effectsGroup;

    public static AudioMixerGroup MasterGroup => GetGroup(ref masterGroup, "Master");
    public static AudioMixerGroup MusicGroup => GetGroup(ref musicGroup, "Music");
    public static AudioMixerGroup EffectsGroup => GetGroup(ref effectsGroup, "SFX");

    // 믹서의 음량 변경은 Awake/OnEnable 이후에 실행해야 정상적으로 적용됩니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize() => ApplyVolumes();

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

    public static int GetPercentage(int index) => percentages[index];

    public static void SetPercentage(int index, int value)
    {
        value = Mathf.Clamp(value, 0, 100);
        percentages[index] = value;
        ApplyVolumes();
    }

    private static void ApplyVolumes()
    {
        if (Mixer == null) return;
        for (int i = 0; i < percentages.Length; i++)
        {
            // 백분율을 데시벨로 변환합니다. 0%는 믹서의 최소 음량으로 처리합니다.
            float decibels = percentages[i] == 0 ? -80f : 20f * Mathf.Log10(percentages[i] / 100f);
            Mixer.SetFloat(parameters[i], decibels);
        }
        // Music/SFX는 Master의 자식이므로 전체음향 배율을 별도로 곱하지 않습니다.
    }
}
