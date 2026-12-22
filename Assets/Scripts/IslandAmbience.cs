using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(AudioSource))]
public sealed class IslandAmbience : MonoBehaviour
{
    const float InterruptedFadeSeconds = 0.25f;
    const float SilentTailSeconds = 0.05f;

    [SerializeField] Transform player;
    [SerializeField] Tilemap beachTilemap;
    [SerializeField] TileBase descentTile;
    [SerializeField] AudioClip waveClip;
    [SerializeField] AudioClip gullClip;
    [SerializeField, Min(0.1f)] float checkInterval = 4f;
    [SerializeField, Range(0f, 1f)] float playChance = 0.35f;
    [SerializeField, Min(0.05f)] float fadeInSeconds = 0.6f;
    [SerializeField, Min(0.05f)] float fadeOutSeconds = 0.8f;

    AudioSource source;
    AudioClip areaClip;
    float fullVolume;
    float volumeEnvelope;
    float nextCheck;
    bool fadingOut;

    internal bool IsPlaying => source != null && source.isPlaying;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        fullVolume = source.volume;
        if (!GameAudioSettings.PlaybackEnabled)
        {
            source.playOnAwake = false;
            source.Stop();
            source.enabled = false;
            enabled = false;
        }
    }

    void OnEnable()
    {
        if (!GameAudioSettings.PlaybackEnabled)
        {
            source.Stop();
            source.enabled = false;
            enabled = false;
            return;
        }
        ApplyVolume();
        ScheduleNextCheck();
    }

    void OnDisable()
    {
        volumeEnvelope = 0f;
        source.volume = 0f;
        source.Stop();
        source.clip = null;
    }

    void Update()
    {
        AudioClip desiredClip = GetAreaClip();
        if (areaClip != desiredClip)
        {
            areaClip = desiredClip;
            fadingOut = IsPlaying;
            ScheduleNextCheck();
        }

        if (IsPlaying)
        {
            UpdateVolume();
            return;
        }

        if (source.clip != null)
        {
            source.clip = null;
            ScheduleNextCheck();
        }

        if (areaClip == null || Time.time < nextCheck) return;

        ScheduleNextCheck();
        if (Random.value >= playChance) return;

        fadingOut = false;
        source.clip = areaClip;
        // 기존 분류를 유지합니다. 새소리는 효과음, 파도는 전체음향 그룹을 사용합니다.
        source.outputAudioMixerGroup = areaClip == gullClip
            ? GameAudioSettings.EffectsGroup : GameAudioSettings.MasterGroup;
        volumeEnvelope = 0f;
        source.volume = 0f;
        source.Play();
    }

    AudioClip GetAreaClip()
    {
        if (player == null || beachTilemap == null ||
            GameSessionManager.Instance?.IsLoading == true || MapTransitionManager.IsTravelInProgress)
            return null;

        Vector3 position = player.position;
        position.z = beachTilemap.transform.position.z;
        TileBase tile = beachTilemap.GetTile(beachTilemap.WorldToCell(position));
        return tile != null && tile != descentTile ? waveClip : gullClip;
    }

    void UpdateVolume()
    {
        if (fadingOut)
        {
            volumeEnvelope = Mathf.MoveTowards(volumeEnvelope, 0f, Time.unscaledDeltaTime / InterruptedFadeSeconds);
            ApplyVolume();
            if (volumeEnvelope == 0f) source.Stop();
            return;
        }

        float elapsed = (float)source.timeSamples / source.clip.frequency;
        float remaining = source.clip.length - elapsed - SilentTailSeconds;
        float fadeIn = Mathf.Clamp01(elapsed / fadeInSeconds);
        float fadeOut = Mathf.Clamp01(remaining / fadeOutSeconds);
        volumeEnvelope = Mathf.Min(fadeIn, fadeOut);
        ApplyVolume();
    }

    void ApplyVolume()
    {
        if (source == null) return;
        // 기존 전체음향/효과음 분류와 원래 소스 음량을 유지하며 환경음 배율을 추가합니다.
        source.volume = fullVolume * volumeEnvelope * (GameAudioSettings.GetPercentage(3) / 100f);
    }

    void ScheduleNextCheck()
    {
        nextCheck = Time.time + checkInterval;
    }
}
