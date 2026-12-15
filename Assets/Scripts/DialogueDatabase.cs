using System;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueDatabase", menuName = "Dokdo/Dialogue Database")]
public class DialogueDatabase : ScriptableObject
{
    [Serializable]
    public class Choice
    {
        [TextArea(1, 3)] public string text;
        [Tooltip("이동할 대화의 Dialogue Id. 비워두면 현재 대화의 다음 줄로 진행합니다.")]
        public string nextDialogueId;
        public bool changeProgress;
        public int progressAfterChoice;
    }
    [Serializable]
    public class ChoicePoint
    {
        [Min(1)] [Tooltip("몇 번째 대사를 모두 표시한 뒤 선택지를 띄울지 지정합니다. 첫 줄은 1입니다.")]
        public int afterLine = 1;
        public Choice[] choices = new Choice[0];
    }
    [Serializable]
    public class Entry
    {
        [Tooltip("상호작용 오브젝트의 이름과 정확하게 일치해야 합니다.")]
        public string objectName;
        [Tooltip("선택지에서 연결할 고유 ID입니다. 예: girl_help")]
        public string dialogueId;
        [Tooltip("선택지로만 진입하는 대화입니다. NPC와 처음 상호작용할 때는 선택되지 않습니다.")]
        public bool branchOnly;
        [Tooltip("이 진행도일 때 대화합니다. -1은 모든 진행도에서 사용하는 기본 대사입니다.")]
        public int requiredProgress;
        [Tooltip("이 퀘스트 ID의 상태일 때만 이 대사를 사용합니다. 비워 두면 퀘스트 상태를 검사하지 않습니다.")]
        public string requiredQuestId;
        [Tooltip("Required Quest Id에 지정한 퀘스트가 이 상태일 때 대사를 표시합니다.")]
        public QuestState requiredQuestState = QuestState.NotStarted;
        [Min(-1)] [Tooltip("남은 청소 대상 수가 이 값일 때만 표시합니다. -1이면 수를 검사하지 않습니다.")]
        public int requiredCleanupRemaining = -1;
        public bool narration;
        [Tooltip("이 항목의 대사가 끝나면 자동으로 이어질 Dialogue Id입니다.")]
        public string nextDialogueIdOnFinish;
        public string speakerName;
        [TextArea(2, 6)] public string[] lines;
        public ChoicePoint[] choicePoints = new ChoicePoint[0];
        public bool changeProgressOnFinish;
        public int progressAfterFinish;
        [Min(-1)] [Tooltip("대화를 끝까지 완료했을 때 보유 처리할 유물 번호입니다. -1이면 보상을 지급하지 않습니다.")]
        public int rewardRelicIndex = -1;
        [Tooltip("이 대화를 끝까지 완료하면 등반용 도끼를 지급합니다.")]
        public bool rewardClimbingAxe;
        public bool hideInteractionTargetOnFinish;
        [Tooltip("대화를 끝까지 완료했을 때 수락 처리할 QuestRegistry의 퀘스트 ID입니다. 비워 두면 수락하지 않습니다.")]
        public string startQuestId;
        [Tooltip("대화를 끝까지 완료했을 때 완료 처리할 QuestRegistry의 퀘스트 ID입니다. 비워 두면 완료하지 않습니다.")]
        public string completeQuestId;
        [Tooltip("대화를 끝까지 완료했을 때 쓰레기 하나를 정리 처리할 QuestRegistry의 퀘스트 ID입니다.")]
        public string cleanupQuestId;
    }
    public Entry[] entries = new Entry[0];

    public Entry FindById(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || entries == null) return null;
        foreach (var entry in entries)
            if (entry != null && string.Equals(entry.dialogueId, id, StringComparison.Ordinal)) return entry;
        return null;
    }

    public Entry Find(string objectName, int progress)
    {
        if (entries == null) return null;
        Entry fallback = null;
        foreach (var entry in entries)
        {
            if (entry == null || entry.branchOnly || !string.Equals(entry.objectName, objectName, StringComparison.Ordinal)) continue;
            // 퀘스트 조건이 있는 대사는 현재 상태가 정확히 맞을 때만 후보가 됩니다.
            if (!string.IsNullOrWhiteSpace(entry.requiredQuestId) &&
                QuestRegistry.GetState(entry.requiredQuestId) != entry.requiredQuestState)
                continue;
            if (entry.requiredCleanupRemaining >= 0 &&
                (string.IsNullOrWhiteSpace(entry.requiredQuestId) ||
                 QuestRegistry.GetRemainingCleanupCount(entry.requiredQuestId) != entry.requiredCleanupRemaining))
                continue;
            if (entry.requiredProgress == progress) return entry;
            if (entry.requiredProgress == -1 && fallback == null) fallback = entry;
        }
        return fallback;
    }
}
