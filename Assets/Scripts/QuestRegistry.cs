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

    public QuestDefinition(
        string id,
        string title,
        string rewardText,
        string locationText,
        string description,
        int rewardRelicIndex = -1)
    {
        Id = id;
        Title = title;
        RewardText = rewardText;
        LocationText = locationText;
        Description = description;
        RewardRelicIndex = rewardRelicIndex;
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
        new QuestDefinition(
            id: "rocky_talk_again",
            title: "Rocky의 부탁",
            rewardText: "보상: 화산암",
            locationText: "위치: Rocky",
            description: "Rocky에게 다시 말을 걸자.",
            rewardRelicIndex: 0)
    };

    // 저장/불러오기 구현 전까지는 실행 중에만 상태를 보관합니다.
    private static readonly Dictionary<string, QuestState> States = new();

    /// <summary>다른 시스템이 목록을 수정하지 못하도록 읽기 전용 퀘스트 목록만 공개합니다.</summary>
    public static IReadOnlyList<QuestDefinition> Definitions => QuestDefinitions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeStates()
    {
        // 도메인 새로고침을 끈 상태에서도 새 Play 시작 시 모든 퀘스트를 미수락으로 초기화합니다.
        States.Clear();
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
        return true;
    }

    /// <summary>DialogueDatabase의 Complete Quest Id가 가리키는 활성 퀘스트를 완료하고 보상을 지급합니다.</summary>
    public static bool CompleteQuest(string questId)
    {
        QuestDefinition quest = FindById(questId);
        if (quest == null || GetState(quest) != QuestState.Active) return false;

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
