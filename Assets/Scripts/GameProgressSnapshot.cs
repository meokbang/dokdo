using System;
using UnityEngine;

/// <summary>실제 저장 데이터와 같은 상태를 비교해 저장하지 않은 진행을 감지합니다.</summary>
public static class GameProgressSnapshot
{
    private static string savedFingerprint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => savedFingerprint = null;

    public static SaveData Capture(Move player, double playTimeSeconds = 0)
    {
        if (player == null) return null;
        var data = new SaveData
        {
            scenePath = player.gameObject.scene.path,
            playerName = PlayerIdentity.Name,
            hasCarpentryGloves = PlayerTools.HasCarpentryGloves,
            hasClimbingAxe = PlayerTools.HasClimbingAxe,
            gloveRequiredNoticeShown = GloveRequiredNotice.HasShown,
            chiefDialogueStage = (int)ChiefDialogue.Progress,
            villageArrivalNarrationShown = ChiefDialogue.VillageArrivalNarrationShown,
            protectSamguksagiQuestStarted = QuestRegistry.GetState("protect_samguksagi") != QuestState.NotStarted,
            collectedTrashCount = TrashCollection.Count,
            collectedTrashIds = TrashCollection.CollectedIds,
            playerPosition = player.transform.position,
            playTimeSeconds = playTimeSeconds
        };
        StorageBookState.Capture(data);
        return data;
    }

    public static bool HasUnsavedChanges(Move player) => player != null &&
        (savedFingerprint == null || savedFingerprint != Fingerprint(Capture(player)));

    public static void MarkSaved(SaveData data) => savedFingerprint = data == null ? null : Fingerprint(data);
    public static void MarkLoaded(Move player) => MarkSaved(Capture(player));

    private static string Fingerprint(SaveData data)
    {
        // 원본 데이터를 보존하고 시간 경과만으로는 경고하지 않는 비교용 사본을 만듭니다.
        var copy = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
        copy.playTimeSeconds = 0;
        var p = copy.playerPosition;
        copy.playerPosition = new Vector3(Mathf.Round(p.x * 1000) / 1000, Mathf.Round(p.y * 1000) / 1000, Mathf.Round(p.z * 1000) / 1000);
        if (copy.ownedEvidenceIndices != null) Array.Sort(copy.ownedEvidenceIndices);
        if (copy.collectedTrashIds != null) Array.Sort(copy.collectedTrashIds, StringComparer.Ordinal);
        return JsonUtility.ToJson(copy);
    }
}
