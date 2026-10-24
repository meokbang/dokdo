using UnityEngine;

// 건물 내부 씬의 입장 위치를 표시하는 컴포넌트입니다.
// 빈 GameObject에 붙이고 원하는 위치에 배치하세요.
public class MapSpawnPoint : MonoBehaviour
{
    // 외부 문이 찾을 입장 지점의 이름입니다.
    // 같은 씬 안에서는 중복되지 않도록 설정합니다.
    [SerializeField] string spawnId = "Entrance";

    // 다른 스크립트가 입장 지점의 ID를 읽도록 제공합니다.
    public string SpawnId => spawnId;

    // 게임 실행 여부와 관계없이 Scene 창에 위치 표시를 그립니다.
    // 실제 게임 화면에는 표시되지 않습니다.
    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.25f);
    }
}