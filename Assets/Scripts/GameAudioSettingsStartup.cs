using UnityEngine;

// 소리가 재생되기 전, Unity 믹서 초기화가 완료되는 Start에서 저장된 음량을 복원합니다.
[DefaultExecutionOrder(-10000)]
public sealed class GameAudioSettingsStartup : MonoBehaviour
{
    private void Start()
    {
        GameAudioSettings.ApplyVolumes();
        Destroy(gameObject);
    }
}
