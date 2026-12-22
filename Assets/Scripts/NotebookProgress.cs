using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>메모의 해금과 읽음 상태를 씬 이동 동안 유지합니다.</summary>
public static class NotebookProgress
{
    // 9번 역사 카테고리는 옛 5번의 저장 슬롯을 재사용해 기존 기록을 보존합니다.
    public const int HistoryTopicIndex = 4;
    static readonly HashSet<int> unlocked = new HashSet<int>();
    static readonly HashSet<int> read = new HashSet<int>();
    static readonly HashSet<int> drawnTopics = new HashSet<int>();
    static readonly int[] entryCounts = { 4, 2, 1, 3, 2, 4, 3, 2 };
    public static event Action Changed;
    public static event Action ContentAdded;
    public static event Action NotificationsCleared;
    static bool suppressNotifications;
    public static bool HasUnread
    {
        get { foreach (int key in unlocked) if (!read.Contains(key)) return true; return false; }
    }

    static int Key(int topic, int entry, bool additional) => topic * 16 + entry * 2 + (additional ? 1 : 0);
    static bool Valid(int topic, int entry) => topic >= 0 && topic < entryCounts.Length && entry >= 0 && entry < entryCounts[topic];
    static bool ValidKey(int key) => key >= 0 && Valid(key / 16, key % 16 / 2);
    public static bool IsUnlocked(int topic, int entry, bool additional = false) => unlocked.Contains(Key(topic, entry, additional));
    public static bool IsUnread(int topic, int entry, bool additional = false)
    {
        int key = Key(topic, entry, additional);
        return unlocked.Contains(key) && !read.Contains(key);
    }
    public static bool TopicHasUnread(int topic)
    {
        if (topic < 0 || topic >= entryCounts.Length) return false;
        for (int i = 0; i < entryCounts[topic]; i++)
            if (IsUnread(topic, i) || IsUnread(topic, i, true)) return true;
        return false;
    }

    // 같은 사건을 다시 처리해도 읽은 메모가 새 내용으로 돌아가지 않습니다.
    public static void Unlock(int topic, int entry, bool additional = false)
    {
        if (!Valid(topic, entry)) return;
        bool changed = unlocked.Add(Key(topic, entry, false));
        if (additional) changed |= unlocked.Add(Key(topic, entry, true));
        if (changed)
        {
            Changed?.Invoke();
            if (!suppressNotifications) ContentAdded?.Invoke();
        }
    }
    public static void MarkRead(int topic, int entry)
    {
        bool changed = false;
        for (int i = 0; i < 2; i++)
        {
            int key = Key(topic, entry, i == 1);
            if (unlocked.Contains(key)) changed |= read.Add(key);
        }
        if (changed) Changed?.Invoke();
    }

    public static bool IsTopicDrawn(int topic) => drawnTopics.Contains(topic);
    public static void MarkTopicDrawn(int topic)
    {
        if (topic < 0 || topic >= entryCounts.Length) return;
        for (int entry = 0; entry < entryCounts[topic]; entry++)
            if (IsUnlocked(topic, entry)) { drawnTopics.Add(topic); return; }
    }

    public static void ArrivedOnIsland() { Unlock(0, 0); Unlock(1, 0); }
    public static void VisitedVillage() { Unlock(0, 1); Unlock(7, 0); }
    static void HeardFishingReason() { Unlock(2, 0); Unlock(6, 2); }
    public static void CompletedDialogue(string id)
    {
        if (id == "chief_first_cleanup_request") HeardFishingReason();
        else if (id == "tank_rock_observation") Unlock(5, 0);
        else if (id == "korean_territory_rock_observation") Unlock(HistoryTopicIndex, 1);
    }
    public static void AcquiredEvidence(int index)
    {
        if (index == 0) Unlock(6, 0);
        else if (index == 1) Unlock(6, 1);
        else if (index == 5) Unlock(5, 2); // 괭이갈매기의 알
        else if (index == RelicInventoryController.HoneysuckleFruitRelicIndex) Unlock(5, 3);
        else if (index == StorageBookState.SamguksagiRelicIndex) Unlock(HistoryTopicIndex, 0);
    }

    public static void ReconcileExistingProgress()
    {
        bool previous = suppressNotifications;
        suppressNotifications = true;
        try
        {
            foreach (int index in RelicInventoryController.GetOwnedIndices()) AcquiredEvidence(index);
            // 저장 복원이나 소유 상태 동기화는 새로 발견한 내용으로 알리지 않습니다.
            if (ChiefDialogue.Progress >= ChiefDialogue.Stage.Accepted)
            {
                VisitedVillage();
                HeardFishingReason();
            }
            else if (QuestGuideState.TalkedVillagersMask != 0) VisitedVillage();
        }
        finally { suppressNotifications = previous; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime()
    {
        unlocked.Clear(); read.Clear();
        drawnTopics.Clear();
        Changed = null; ContentAdded = null; NotificationsCleared = null;
        suppressNotifications = false;
    }
    public static void BeginNewGame()
    {
        unlocked.Clear(); read.Clear(); drawnTopics.Clear();
        NotificationsCleared?.Invoke();
        Changed?.Invoke();
    }
    public static void Capture(SaveData data)
    {
        ReconcileExistingProgress();
        data.notebookStateSaved = true;
        data.notebookUnlockedEntries = new List<int>(unlocked).ToArray();
        data.notebookReadEntries = new List<int>(read).ToArray();
        data.notebookDrawnTopics = new List<int>(drawnTopics).ToArray();
    }
    public static void Restore(SaveData data)
    {
        NotificationsCleared?.Invoke();
        bool previous = suppressNotifications;
        suppressNotifications = true;
        try
        {
            unlocked.Clear(); read.Clear(); drawnTopics.Clear();
            if (data.notebookStateSaved)
            {
                if (data.notebookUnlockedEntries != null)
                    foreach (int key in data.notebookUnlockedEntries) if (ValidKey(key)) unlocked.Add(key);
                if (data.notebookReadEntries != null)
                    foreach (int key in data.notebookReadEntries) if (unlocked.Contains(key)) read.Add(key);
            }
            else ArrivedOnIsland();
            ReconcileExistingProgress();
            // 오래된 저장에는 이 항목이 없으므로 첫 열기에서 한 번만 그립니다.
            if (data.notebookDrawnTopics != null)
                foreach (int topic in data.notebookDrawnTopics) MarkTopicDrawn(topic);
            Changed?.Invoke();
        }
        finally { suppressNotifications = previous; }
    }
}
