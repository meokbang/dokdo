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
    float nextCheck;
    bool fadingOut;

    internal bool IsPlaying => source != null && source.isPlaying;

    internal void ReplacePlayer(Transform original, Transform replacement)
    {
        if (player == original) player = replacement;
    }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        fullVolume = source.volume;
    }

    void OnEnable()
    {
        ScheduleNextCheck();
    }

    void OnDisable()
    {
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
            float volumeStep = fullVolume * Time.unscaledDeltaTime / InterruptedFadeSeconds;
            source.volume = Mathf.MoveTowards(source.volume, 0f, volumeStep);
            if (source.volume == 0f) source.Stop();
            return;
        }

        float elapsed = (float)source.timeSamples / source.clip.frequency;
        float remaining = source.clip.length - elapsed - SilentTailSeconds;
        float fadeIn = Mathf.Clamp01(elapsed / fadeInSeconds);
        float fadeOut = Mathf.Clamp01(remaining / fadeOutSeconds);
        source.volume = fullVolume * Mathf.Min(fadeIn, fadeOut);
    }

    void ScheduleNextCheck()
    {
        nextCheck = Time.time + checkInterval;
    }
}
