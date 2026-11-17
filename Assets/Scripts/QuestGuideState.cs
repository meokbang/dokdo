using UnityEngine;

/// <summary>슬롯별 퀘스트 안내 진행과 공통 표시 설정입니다.</summary>
public static class QuestGuideState
{
    const string PreferenceKey = "QuestGuide.Visible";
    public static int TalkedVillagersMask { get; private set; }
    public static bool CleanupNoticeCompleted { get; private set; }
    public static bool Visible => PlayerPrefs.GetInt(PreferenceKey, 1) != 0;

    public static void SetVisible(bool visible)
    {
        PlayerPrefs.SetInt(PreferenceKey, visible ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void MarkVillagerTalked(int index)
    {
        if (index >= 0 && index < 3) TalkedVillagersMask |= 1 << index;
    }

    public static void CompleteCleanupNotice()
    {
        CleanupNoticeCompleted = true;
        QuestRegistry.CompleteQuest(ChiefDialogue.QuestId);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        TalkedVillagersMask = 0;
        CleanupNoticeCompleted = false;
    }

    public static void Capture(SaveData data)
    {
        data.questGuideVillagerMask = TalkedVillagersMask;
        data.cleanupNoticeCompleted = CleanupNoticeCompleted;
    }

    public static void Restore(SaveData data)
    {
        TalkedVillagersMask = data.questGuideVillagerMask & 7;
        CleanupNoticeCompleted = data.cleanupNoticeCompleted ||
            data.chiefDialogueStage >= (int)ChiefDialogue.Stage.CleanupCompleted;
        if (CleanupNoticeCompleted) QuestRegistry.CompleteQuest(ChiefDialogue.QuestId);
    }
}
