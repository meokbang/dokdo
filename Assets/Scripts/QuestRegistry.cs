using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>퀘스트의 현재 진행 상태입니다. 새 게임 시작 시 모든 퀘스트는 NotStarted가 됩니다.</summary>
public enum QuestState
{
    NotStarted,
    Active,
    Completed
}

/// <summary>위치 찾기에서 표시할 대상 종류입니다. 퀘스트 목록에서 지정합니다.</summary>
public enum QuestTrackingTarget { None, FieldTrash, RockyTrash, Storage, SeaLion }

/// <summary>
/// 퀘스트 하나를 구성하는 데이터입니다.
/// QuestDefinitions 목록에 이 구조와 같은 항목을 추가하면 퀘스트 메뉴에 자동으로 표시됩니다.
/// </summary>
public sealed class QuestDefinition
{
    public readonly string Id;
    public readonly string Title;
    public readonly string RewardText;
    public readonly string LocationText;
    public readonly string Description;
    public readonly int RewardRelicIndex;
    /// <summary>청소형 퀘스트에서 정리해야 하는 오브젝트 수입니다. 0이면 일반 퀘스트입니다.</summary>
    public readonly int RequiredCleanupCount;
    public readonly QuestTrackingTarget TrackingTarget;

    public QuestDefinition(
        string id,
        string title,
        string rewardText,
        string locationText,
        string description,
        int rewardRelicIndex = -1,
        int requiredCleanupCount = 0,
        QuestTrackingTarget trackingTarget = QuestTrackingTarget.None)
    {
        Id = id;
        Title = title;
        RewardText = rewardText;
        LocationText = locationText;
        Description = description;
        RewardRelicIndex = rewardRelicIndex;
        RequiredCleanupCount = Mathf.Max(0, requiredCleanupCount);
        TrackingTarget = trackingTarget;
    }
}

/// <summary>
/// 모든 퀘스트 정의와 실행 중 진행 상태를 한곳에서 관리합니다.
/// 새 퀘스트는 QuestDefinitions 목록에 추가합니다. 대사와 수락/완료 트리거는 DialogueDatabase에서 관리합니다.
/// </summary>
public static class QuestRegistry
{
    // 퀘스트 데이터 목록입니다. 앞으로 새 퀘스트를 추가할 때 이 목록에 QuestDefinition 한 줄만 추가합니다.
    private static readonly List<QuestDefinition> QuestDefinitions = new()
    {
        new QuestDefinition("protect_samguksagi", "삼국사기 지키기", "", "위치: 마을 창고", "창고에 있는 삼국사기를 확보하자", trackingTarget: QuestTrackingTarget.Storage),
        new QuestDefinition(SeaLionEncounter.QuestId, "강치 찾아가기", "", "위치: 해변", "해변에 있는 강치를 찾아 서도로 가는 방법을 알아보자.", trackingTarget: QuestTrackingTarget.SeaLion),
        new QuestDefinition("chief_cleanup", "청소 도와주기", "", "위치: 전차바위", "마을 사람들을 도와 전차바위 주변 길을 뚫자", requiredCleanupCount: TrashCollection.Maximum, trackingTarget: QuestTrackingTarget.FieldTrash),
        new QuestDefinition(
            id: "rocky_cleanup",
            title: "Rocky의 청소 부탁",
            rewardText: "보상: 화산암",
            locationText: "위치: Rocky",
            description: "독도 주변에 버려진 쓰레기를 모두 청소하자.",
            rewardRelicIndex: 0,
            requiredCleanupCount: 4,
            trackingTarget: QuestTrackingTarget.RockyTrash)
    };

    // 저장/불러오기 구현 전까지는 실행 중에만 상태를 보관합니다.
    private static readonly Dictionary<string, QuestState> States = new();
    // 청소 퀘스트의 완료 수입니다. 저장 기능을 만들기 전까지는 실행 중에만 보관합니다.
    private static readonly Dictionary<string, int> CleanupCounts = new();

    /// <summary>다른 시스템이 목록을 수정하지 못하도록 읽기 전용 퀘스트 목록만 공개합니다.</summary>
    public static void ResetQuest(string id) { States.Remove(id); CleanupCounts.Remove(id); }

    public static IReadOnlyList<QuestDefinition> Definitions => QuestDefinitions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeStates()
    {
        // 도메인 새로고침을 끈 상태에서도 새 Play 시작 시 모든 퀘스트를 미수락으로 초기화합니다.
        States.Clear();
        CleanupCounts.Clear();
    }

    /// <summary>지정한 퀘스트의 상태를 반환합니다. 아직 기록이 없으면 NotStarted입니다.</summary>
    public static QuestState GetState(QuestDefinition quest)
    {
        // Dictionary에 없는 항목은 아직 어느 대화도 시작하지 않은 새 퀘스트입니다.
        if (quest == null || string.IsNullOrEmpty(quest.Id)) return QuestState.NotStarted;
        return States.TryGetValue(quest.Id, out QuestState state) ? state : QuestState.NotStarted;
    }

    /// <summary>DialogueDatabase가 퀘스트 ID만으로 표시 조건을 검사할 때 사용합니다.</summary>
    public static QuestState GetState(string questId)
    {
        return FindById(questId) is QuestDefinition quest ? GetState(quest) : QuestState.NotStarted;
    }

    /// <summary>퀘스트 ID로 정의 데이터를 찾습니다. 월드 오브젝트가 목표 수를 확인할 때 사용합니다.</summary>
    public static QuestDefinition GetDefinition(string questId) => FindById(questId);

    /// <summary>현재까지 정리한 청소 대상 수를 반환합니다.</summary>
    public static int GetCleanupCount(string questId)
    {
        if (questId == ChiefDialogue.QuestId) return TrashCollection.Count;
        return CleanupCounts.TryGetValue(questId, out int count) ? count : 0;
    }

    /// <summary>아직 정리하지 않은 청소 대상 수를 반환합니다.</summary>
    public static int GetRemainingCleanupCount(string questId)
    {
        QuestDefinition quest = FindById(questId);
        if (quest == null) return 0;
        return Mathf.Max(0, quest.RequiredCleanupCount - GetCleanupCount(questId));
    }

    /// <summary>현재 진행 중인 퀘스트 수를 반환합니다. 메뉴 페이지 수 계산에 사용합니다.</summary>
    public static int ActiveQuestCount
    {
        get
        {
            int count = 0;
            foreach (QuestDefinition quest in QuestDefinitions)
                if (GetState(quest) == QuestState.Active) count++;
            return count;
        }
    }

    /// <summary>활성 퀘스트 목록에서 지정한 순번의 퀘스트를 찾습니다.</summary>
    public static QuestDefinition GetActiveQuest(int activeIndex)
    {
        if (activeIndex < 0) return null;
        // 전체 정의 목록 중 Active 상태인 항목만 세어 메뉴의 페이지 번호와 대응시킵니다.
        int currentIndex = 0;
        foreach (QuestDefinition quest in QuestDefinitions)
        {
            if (GetState(quest) != QuestState.Active) continue;
            if (currentIndex == activeIndex) return quest;
            currentIndex++;
        }
        return null;
    }

    /// <summary>DialogueDatabase의 Start Quest Id가 가리키는 퀘스트를 수락 처리합니다.</summary>
    public static bool StartQuest(string questId)
    {
        QuestDefinition quest = FindById(questId);
        if (quest == null || GetState(quest) != QuestState.NotStarted) return false;
        States[quest.Id] = QuestState.Active;
        CleanupCounts[quest.Id] = 0;
        return true;
    }

    /// <summary>쓰레기 하나를 정리했을 때 진행도를 하나 올립니다. 목표 수를 넘겨 기록하지 않습니다.</summary>
    public static bool RecordCleanup(string questId)
    {
        QuestDefinition quest = FindById(questId);
        if (quest == null || GetState(quest) != QuestState.Active || quest.RequiredCleanupCount <= 0)
            return false;

        int current = GetCleanupCount(questId);
        if (current >= quest.RequiredCleanupCount) return false;
        CleanupCounts[questId] = current + 1;
        return true;
    }

    /// <summary>DialogueDatabase의 Complete Quest Id가 가리키는 활성 퀘스트를 완료하고 보상을 지급합니다.</summary>
    public static bool CompleteQuest(string questId)
    {
        QuestDefinition quest = FindById(questId);
        if (quest == null || GetState(quest) != QuestState.Active) return false;

        // 청소 퀘스트는 모든 쓰레기를 정리하기 전에는 Rocky에게 돌아가도 완료되지 않습니다.
        if (GetRemainingCleanupCount(questId) > 0) return false;

        // 퀘스트 데이터에 연결된 유물 번호가 있을 때만 보상을 지급합니다.
        if (quest.RewardRelicIndex >= 0)
            RelicInventoryController.SetOwned(quest.RewardRelicIndex, true);
        States[quest.Id] = QuestState.Completed;
        return true;
    }

    /// <summary>중복 ID를 방지하기 위해 모든 퀘스트 ID 조회는 이 메서드를 통합니다.</summary>
    private static QuestDefinition FindById(string questId)
    {
        if (string.IsNullOrWhiteSpace(questId)) return null;
        foreach (QuestDefinition quest in QuestDefinitions)
            if (string.Equals(quest.Id, questId, StringComparison.Ordinal)) return quest;
        return null;
    }
}
