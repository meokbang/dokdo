using System;
using UnityEngine;

// Unity가 이 클래스의 필드들을 JSON으로 변환할 수 있게 합니다.
[Serializable]
public class SaveData
{
    // 저장 데이터 형식의 버전입니다.
    // 나중에 저장 항목이 바뀌었을 때 구분하기 위해 사용합니다.
    public int version = 1;

    // 저장한 씬의 경로입니다.
    // 예: "Assets/Scenes/SampleScene.unity"
    public string scenePath;
    public string playerName;
    public bool hasCarpentryGloves;
    // 이전 저장 파일에 이 필드가 없으면 미보유(false)로 읽습니다.
    public bool hasClimbingAxe;
    public bool gloveRequiredNoticeShown;
    public int chiefDialogueStage;
    public bool villageArrivalNarrationShown;
    public bool protectSamguksagiQuestStarted;
    public int[] ownedEvidenceIndices;
    public bool evidenceTutorialShown;
    public int questGuideVillagerMask;
    public bool cleanupNoticeCompleted;
    public string trackedQuestId;
    public bool villageDiscussionEntered;
    public int discussionVictoryStage;
    public int chapter;
    // 챕터가 저장되기 전의 파일은 강치 안내 완료 여부로 표시합니다.
    public int SavedChapter => chapter > 0 ? chapter : VillageDiscussionEncounter.ChapterForVictoryStage(discussionVictoryStage);
    public int discussionCrowdMask;
    public bool discussionCrowdSelected;
    public bool seaLionEncounterCompleted;
    public bool storageBookStateSaved;
    public int[] storageBookOrder;
    public int carriedStorageBook = -1;
    public int samguksagiQuestState;
    public int collectedTrashCount;
    public string[] collectedTrashIds;
    public bool notebookStateSaved;
    public int[] notebookUnlockedEntries;
    public int[] notebookReadEntries;
    public int[] notebookDrawnTopics;
    // 한 번 조사한 대상의 반짝임은 씬 이동/불러오기 뒤에도 숨깁니다.
    public string[] inspectedInteractionIds;

    // 저장 당시 플레이어의 월드 좌표입니다.
    // x, y, z 위치를 함께 보관합니다.
    public Vector3 playerPosition;

    // 누적 플레이 시간입니다. 단위는 초입니다.
    // 메뉴·일시정지·로딩 시간을 제외하는 처리는 별도 시간 관리자에서 합니다.
    public double playTimeSeconds;
}
