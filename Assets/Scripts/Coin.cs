using System;
using UnityEngine;

public class Coin : MonoBehaviour
{
    // 이 코인 오브젝트만의 고유 ID입니다.
    // 같은 종류의 코인이어도 각 오브젝트의 ID는 달라야 합니다.
    [SerializeField] string pickupId;

    // 획득할 아이템 종류입니다.
    // 다른 아이템 스크립트도 같은 관리자를 사용할 수 있습니다.
    [SerializeField] string itemId = "Coin";

    // 이 코인 하나를 주웠을 때 기록할 수량입니다.
    [SerializeField, Min(1)] int amount = 1;

    // Destroy가 프레임 끝에 처리되기 전 중복 접촉을 막습니다.
    bool collected;

    // 스크립트를 처음 붙이거나 Reset할 때 고유 ID를 생성합니다.
    void Reset()
    {
        GenerateNewPickupId();
    }

    // 기존 코인에 새 코드가 적용됐을 때 ID가 비어 있으면 생성합니다.
    // ID는 Inspector에 저장되므로 실행할 때마다 바뀌지 않습니다.
    void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(pickupId))
            GenerateNewPickupId();

        amount = Mathf.Max(1, amount);
    }

    // Inspector의 컴포넌트 메뉴에서 직접 실행할 수 있습니다.
    // 코인 오브젝트를 복제했을 때 새 ID를 부여하는 용도입니다.
    [ContextMenu("Generate New Pickup ID")]
    void GenerateNewPickupId()
    {
        pickupId = Guid.NewGuid().ToString("N");
    }

    void Start()
    {
        // 설정이 잘못된 아이템은 획득을 처리하지 않습니다.
        if (string.IsNullOrWhiteSpace(pickupId) ||
            string.IsNullOrWhiteSpace(itemId) ||
            amount <= 0)
        {
            Debug.LogError(
                "코인의 Pickup ID, Item ID, Amount를 확인해주세요.",
                this
            );

            enabled = false;
            return;
        }

        // 맵을 다시 불러왔을 때 이미 획득한 코인은 제거합니다.
        if (ItemAcquisitionManager.Instance.HasCollected(pickupId))
        {
            collected = true;
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 삭제 대기 중이거나 비활성화된 경우 처리하지 않습니다.
        if (collected || !isActiveAndEnabled)
            return;

        // 기존 프로젝트의 Move 컴포넌트로 플레이어를 확인합니다.
        // PlayCh 또는 Untagged처럼 태그가 달라도 감지할 수 있습니다.
        Move player = other.GetComponentInParent<Move>();

        if (player == null || !player.isActiveAndEnabled)
            return;

        // 맵 전환 중에는 아이템을 획득하지 않습니다.
        if (player.InputBlocked)
            return;

        ItemAcquisitionManager manager =
            ItemAcquisitionManager.Instance;

        // 획득 기록을 추가한 뒤 코인을 제거합니다.
        if (manager.TryRecordPickup(pickupId, itemId, amount))
        {
            collected = true;

            Debug.Log(
                $"{itemId} {amount}개 획득. " +
                $"누적 획득: {manager.GetTotalAcquired(itemId)}개",
                this
            );

            Destroy(gameObject);
        }
        else if (manager.HasCollected(pickupId))
        {
            // 같은 ID가 이미 기록됐다면 남아 있는 오브젝트도 제거합니다.
            collected = true;
            Destroy(gameObject);
        }
    }
}