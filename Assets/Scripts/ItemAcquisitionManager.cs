using System;
using System.Collections.Generic;
using UnityEngine;

// 아이템 하나를 획득한 기록입니다.
// 나중에 게임 저장 데이터에 이 기록 목록을 포함할 수 있습니다.
[Serializable]
public class ItemAcquisitionRecord
{
    // 맵에 배치된 개별 아이템의 고유 ID
    public string pickupId;

    // 아이템 종류: Coin, Key, Wood 등
    public string itemId;

    // 이 아이템에서 획득한 수량
    public int amount;
}

public class ItemAcquisitionManager : MonoBehaviour
{
    // 씬이 바뀌어도 사용할 관리자 한 개를 기억합니다.
    static ItemAcquisitionManager instance;

    // 모든 획득 기록을 보관합니다.
    readonly List<ItemAcquisitionRecord> records =
        new List<ItemAcquisitionRecord>();

    // 이미 획득한 개별 아이템인지 빠르게 확인합니다.
    readonly HashSet<string> collectedPickupIds =
        new HashSet<string>();

    // 아이템 종류별 누적 획득 수량을 보관합니다.
    // 현재 인벤토리 수량이 아니라 "지금까지 획득한 총수량"입니다.
    readonly Dictionary<string, int> acquiredTotals =
        new Dictionary<string, int>();

    public static ItemAcquisitionManager Instance
    {
        get
        {
            // 처음 사용할 때 관리자를 자동으로 생성합니다.
            if (instance == null)
            {
                instance = new GameObject(
                    nameof(ItemAcquisitionManager)
                ).AddComponent<ItemAcquisitionManager>();
            }

            return instance;
        }
    }

    // Play 시작 시 이전 실행의 static 참조를 초기화합니다.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic()
    {
        instance = null;
    }

    void Awake()
    {
        // 관리자가 두 개 생기면 중복된 오브젝트를 제거합니다.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 씬이 바뀌어도 관리자와 획득 기록을 유지합니다.
        DontDestroyOnLoad(gameObject);
    }

    // 특정 위치의 아이템을 이미 획득했는지 확인합니다.
    public bool HasCollected(string pickupId)
    {
        return !string.IsNullOrWhiteSpace(pickupId)
            && collectedPickupIds.Contains(pickupId);
    }

    // 새 획득 기록을 추가합니다.
    // 처음 획득했다면 true, 중복이거나 정보가 잘못됐다면 false입니다.
    public bool TryRecordPickup(
        string pickupId,
        string itemId,
        int amount)
    {
        if (string.IsNullOrWhiteSpace(pickupId) ||
            string.IsNullOrWhiteSpace(itemId) ||
            amount <= 0)
        {
            Debug.LogError(
                "획득 기록에 유효한 Pickup ID, Item ID, 수량이 필요합니다.",
                this
            );

            return false;
        }

        // 같은 아이템이 여러 Collider와 접촉해도 한 번만 기록합니다.
        if (!collectedPickupIds.Add(pickupId))
            return false;

        records.Add(new ItemAcquisitionRecord
        {
            pickupId = pickupId,
            itemId = itemId,
            amount = amount
        });

        // 아이템 종류별 누적 획득 수량을 증가시킵니다.
        acquiredTotals.TryGetValue(itemId, out int previousAmount);
        acquiredTotals[itemId] = previousAmount + amount;

        return true;
    }

    // 특정 종류의 아이템을 지금까지 얼마나 획득했는지 반환합니다.
    public int GetTotalAcquired(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return 0;

        return acquiredTotals.TryGetValue(itemId, out int total)
            ? total
            : 0;
    }

    // Save 기능에서 사용할 획득 기록의 복사본을 반환합니다.
    // 외부에서 수정해도 관리자 내부 기록은 바뀌지 않습니다.
    public List<ItemAcquisitionRecord> ExportRecords()
    {
        var copy = new List<ItemAcquisitionRecord>();

        foreach (ItemAcquisitionRecord record in records)
        {
            copy.Add(new ItemAcquisitionRecord
            {
                pickupId = record.pickupId,
                itemId = record.itemId,
                amount = record.amount
            });
        }

        return copy;
    }

    // Load 기능에서 저장 파일의 획득 기록을 복원할 때 사용합니다.
    // 맵 아이템들의 Start가 실행되기 전에 호출해야 합니다.
    public void RestoreRecords(List<ItemAcquisitionRecord> savedRecords)
    {
        ClearRecords();

        if (savedRecords == null)
            return;

        foreach (ItemAcquisitionRecord record in savedRecords)
        {
            // 잘못되거나 중복된 저장 기록은 건너뜁니다.
            if (record == null ||
                string.IsNullOrWhiteSpace(record.pickupId) ||
                string.IsNullOrWhiteSpace(record.itemId) ||
                record.amount <= 0)
                continue;

            TryRecordPickup(
                record.pickupId,
                record.itemId,
                record.amount
            );
        }
    }

    // 새 게임을 시작할 때 기존 획득 기록을 초기화합니다.
    // 씬에 이미 사라진 아이템을 다시 만들지는 않으므로
    // 초기화 후 해당 맵을 다시 불러와야 합니다.
    public void ClearRecords()
    {
        records.Clear();
        collectedPickupIds.Clear();
        acquiredTotals.Clear();
    }
}