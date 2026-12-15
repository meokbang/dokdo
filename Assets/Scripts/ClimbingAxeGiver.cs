using UnityEngine;

// 임시 지급 NPC: 대사와 보상 설정은 DialogueDatabase에서 수정합니다.
public sealed class ClimbingAxeGiver : MonoBehaviour
{
    [SerializeField] DialogueDatabase database;
    [SerializeField] string giftDialogueId = "temporary_climbing_axe_gift";
    [SerializeField] string ownedDialogueId = "temporary_climbing_axe_owned";

    public bool TryTalk(Move player)
    {
        var dialogue = DialogueSystem.FindFor(gameObject);
        return dialogue != null && dialogue.TryStart(gameObject, player, database,
            PlayerTools.HasClimbingAxe ? ownedDialogueId : giftDialogueId);
    }
}
