using System;
using UnityEngine;

// 책 배치와 가져온 책은 씬 이동 동안 유지하고 저장 파일에도 기록합니다.
public static class StorageBookState
{
    public const string QuestId = "protect_samguksagi";
    public const int SamguksagiRelicIndex = 16;
    public const string StorageScenePath = "Assets/Scenes/StorageScene.unity";
    public const string MainScenePath = "Assets/Scenes/MainGameScene.unity";
    public static event Action Changed;
    static int[] bookOrder;
    public static int CarriedBook { get; private set; } = -1;
    public static bool HasWrongBook => CarriedBook > 0;
    public static bool BooksAvailable => CarriedBook < 0 && QuestRegistry.GetState(QuestId) == QuestState.Active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime()
    {
        bookOrder = null;
        CarriedBook = -1;
        Changed = null;
    }

    static bool IsPermutation(int[] values)
    {
        if (values == null || values.Length != 4) return false;
        var seen = new bool[4];
        foreach (int value in values)
        {
            if (value < 0 || value >= 4 || seen[value]) return false;
            seen[value] = true;
        }
        return true;
    }

    static void EnsureOrder()
    {
        if (IsPermutation(bookOrder)) return;
        bookOrder = new[] { 0, 1, 2, 3 };
        for (int i = bookOrder.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int old = bookOrder[i]; bookOrder[i] = bookOrder[j]; bookOrder[j] = old;
        }
    }

    public static int BookAt(int slot)
    {
        EnsureOrder();
        return bookOrder[Mathf.Clamp(slot, 0, 3)];
    }

    public static void BeginNewGame()
    {
        VillageDiscussionEncounter.RestoreProgress(false);
        bookOrder = null;
        CarriedBook = -1;
        QuestRegistry.ResetQuest(QuestId);
        RelicInventoryController.SetOwned(SamguksagiRelicIndex, false);
        EnsureOrder();
        Changed?.Invoke();
    }

    public static bool Take(int book)
    {
        if (!BooksAvailable || book < 0 || book > 3) return false;
        CarriedBook = book;
        if (book == 0)
        {
            QuestRegistry.StartQuest(QuestId);
            QuestRegistry.CompleteQuest(QuestId);
            RelicInventoryController.SetOwned(SamguksagiRelicIndex, true);
        }
        Changed?.Invoke();
        return true;
    }

    public static void ReturnWrongBook()
    {
        if (!HasWrongBook) return;
        CarriedBook = -1;
        // 배치는 그대로 둡니다. 반납하거나 재입장해도 다시 섞지 않습니다.
        Changed?.Invoke();
    }

    public static void Capture(SaveData data)
    {
        EnsureOrder();
        data.ownedEvidenceIndices = RelicInventoryController.GetOwnedIndices();
        data.evidenceTutorialShown = DialogueSystem.EvidenceTutorialShown;
        NotebookProgress.Capture(data);
        InteractionSparkle.Capture(data);
        QuestGuideState.Capture(data);
        VillageDiscussionEncounter.CaptureVictory(data);
        data.villageDiscussionEntered = VillageDiscussionEncounter.HasEnteredDiscussion;
        data.storageBookStateSaved = true;
        data.storageBookOrder = (int[])bookOrder.Clone();
        data.carriedStorageBook = CarriedBook;
        data.samguksagiQuestState = (int)QuestRegistry.GetState(QuestId);
    }

    public static void Restore(SaveData data)
    {
        RelicInventoryController.RestoreOwnedIndices(data.ownedEvidenceIndices);
        DialogueSystem.RestoreEvidenceTutorial(data.evidenceTutorialShown);
        QuestGuideState.Restore(data);
        VillageDiscussionEncounter.RestoreProgress(data.villageDiscussionEntered);
        VillageDiscussionEncounter.RestoreVictory(data);
        bookOrder = IsPermutation(data.storageBookOrder) ? (int[])data.storageBookOrder.Clone() : null;
        EnsureOrder();
        CarriedBook = data.storageBookStateSaved && data.carriedStorageBook >= -1 && data.carriedStorageBook < 4 ? data.carriedStorageBook : -1;
        QuestRegistry.ResetQuest(QuestId);
        var state = (QuestState)Mathf.Clamp(data.samguksagiQuestState, 0, (int)QuestState.Completed);
        if (state != QuestState.NotStarted || data.protectSamguksagiQuestStarted || CarriedBook == 0)
            QuestRegistry.StartQuest(QuestId);
        if (state == QuestState.Completed || CarriedBook == 0)
            QuestRegistry.CompleteQuest(QuestId);
        RelicInventoryController.SetOwned(SamguksagiRelicIndex, CarriedBook == 0 || state == QuestState.Completed);
        InteractionSparkle.Restore(data);
        Changed?.Invoke();
    }
}