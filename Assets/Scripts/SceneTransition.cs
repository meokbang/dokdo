using System.Collections.Generic;
using UnityEngine;

// 이 스크립트를 추가할 때 BoxCollider2D도 함께 추가됩니다.
[RequireComponent(typeof(BoxCollider2D))]
public class SceneTransition : MonoBehaviour
{
    // 이 문이 입구인지 출구인지 구분합니다.
    public enum DoorMode
    {
        Enter, // 내부 맵으로 입장
        Exit   // 저장된 외부 맵으로 복귀
    }

    [SerializeField] DoorMode mode;

    // Enter 모드에서 불러올 내부 씬입니다.
    // 예: HouseInterior 또는 Assets/Scenes/HouseInterior.unity
    [Tooltip("입장할 내부 씬 이름 또는 경로")]
    [SerializeField] string destinationScene;

    // 내부 씬에서 찾을 MapSpawnPoint의 ID입니다.
    [SerializeField] string destinationSpawnId = "Entrance";

    // 지정하면 퇴장할 때 이 위치로 돌아옵니다.
    // 비워두면 입장 직전 플레이어의 위치를 저장합니다.
    [Tooltip("비워두면 입장 직전 플레이어 위치로 복귀")]
    [SerializeField] Transform returnPoint;

    // 문을 사용하는 키입니다.
    [SerializeField] KeyCode interactionKey = KeyCode.E;
    [SerializeField] bool exitOnContact;
    [SerializeField] string fallbackReturnScene;
    [SerializeField] Vector3 fallbackReturnPosition;

    // 문 영역 안에 들어온 Collider와 해당 플레이어를 저장합니다.
    // 플레이어에 Collider가 여러 개 있어도 각각 추적할 수 있습니다.
    readonly Dictionary<Collider2D, Move> nearbyPlayers =
        new Dictionary<Collider2D, Move>();

    // Inspector에서 컴포넌트를 처음 추가하거나 Reset할 때 호출됩니다.
    void Reset()
    {
        // 문을 통과할 수 있는 감지 영역으로 설정합니다.
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    // 다른 Collider2D가 문 영역에 들어오면 호출됩니다.
    void OnTriggerEnter2D(Collider2D other)
    {
        // Collider가 플레이어의 자식 오브젝트에 있어도
        // 부모에서 Move 컴포넌트를 찾아 플레이어인지 확인합니다.
        Move player = other.GetComponentInParent<Move>();

        if (player != null)
            nearbyPlayers[other] = player;
    }

    // 다른 Collider2D가 문 영역을 벗어나면 호출됩니다.
    void OnTriggerExit2D(Collider2D other)
    {
        nearbyPlayers.Remove(other);
    }

    // 문 오브젝트나 컴포넌트가 비활성화되면 감지 기록을 지웁니다.
    void OnDisable()
    {
        nearbyPlayers.Clear();
    }

    void Update()
    {
        if (!exitOnContact && !Input.GetKeyDown(interactionKey)) return;
        foreach (var pair in nearbyPlayers)
        {
            if (pair.Key == null || !pair.Key.enabled || !pair.Key.gameObject.activeInHierarchy) continue;
            if (TryInteract(pair.Value)) break;
        }
    }

    // 플레이어의 정면 상호작용에서도 같은 씬 이동 기능을 사용합니다.
    public bool TryInteract(Move player)
    {
        if (player == null || !player.isActiveAndEnabled || player.InputBlocked || MapTransitionManager.IsTravelInProgress) return false;
        if (mode == DoorMode.Enter)
        {
            Vector3 returnPosition = returnPoint != null ? returnPoint.position : player.transform.position;
            MapTransitionManager.Instance.Enter(player, destinationScene, destinationSpawnId, returnPosition);
        }
        else MapTransitionManager.Instance.Exit(player, fallbackReturnScene, fallbackReturnPosition);
        return MapTransitionManager.IsTravelInProgress;
    }
}