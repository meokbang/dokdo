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
        public string speakerName;
        [TextArea(2, 6)] public string[] lines;
        public ChoicePoint[] choicePoints = new ChoicePoint[0];
        public bool changeProgressOnFinish;
        public int progressAfterFinish;
        [Min(-1)] [Tooltip("대화를 끝까지 완료했을 때 보유 처리할 유물 번호입니다. -1이면 보상을 지급하지 않습니다.")]
        public int rewardRelicIndex = -1;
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
            if (entry.requiredProgress == progress) return entry;
            if (entry.requiredProgress == -1 && fallback == null) fallback = entry;
        }
        return fallback;
    }
}
