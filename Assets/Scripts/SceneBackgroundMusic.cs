using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>씬에 맞는 배경음악을 하나의 소스로 반복 재생합니다.</summary>
[RequireComponent(typeof(AudioSource))]
public sealed class SceneBackgroundMusic : MonoBehaviour
{
    private static SceneBackgroundMusic instance;
    private AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        // 임시 중지 중에는 배경음악 스크립트와 소스를 생성하지 않습니다.
        if (!GameAudioSettings.PlaybackEnabled) return;
        // 타이틀을 거치지 않고 특정 씬을 직접 실행해도 음악을 준비합니다.
        if (instance == null)
            new GameObject("Scene Background Music").AddComponent<SceneBackgroundMusic>();
    }

    private void Awake()
    {
        if (!GameAudioSettings.PlaybackEnabled)
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.Stop();
            source.enabled = false;
            enabled = false;
            return;
        }
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 1f;
        // 전체음향과 배경음악 설정은 믹서에서 함께 적용합니다.
        source.outputAudioMixerGroup = GameAudioSettings.MusicGroup;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 첫 실행에서는 오디오 소스 초기화가 끝난 다음 음악을 시작합니다.
    private void Start() => PlayForScene(SceneManager.GetActiveScene());

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayForScene(scene);

    private void PlayForScene(Scene scene)
    {
        string resourceName;
        switch (scene.path)
        {
            case "Assets/Scenes/MainGameScene.unity":
                resourceName = "국악 BGM #107";
                break;
            case "Assets/Scenes/DiscussionScene.unity":
                resourceName = "LP1607180001_민지영_한국의 미래";
                break;
            default:
                // 지정하지 않은 씬으로 이동하면 이전 씬의 음악이 남지 않게 합니다.
                source.Stop();
                source.clip = null;
                return;
        }

        AudioClip clip = Resources.Load<AudioClip>(resourceName);
        if (clip == null)
            Debug.LogWarning($"배경음악을 찾을 수 없습니다: {resourceName}", this);
        if (source.clip == clip && source.isPlaying) return;
        source.Stop();
        source.clip = clip;
        if (clip != null) source.Play();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}
