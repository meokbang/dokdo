using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ClimbingEntrance : MonoBehaviour
{
    [SerializeField] RockClimbingBoard board;
    [SerializeField] DialogueDatabase dialogueDatabase;
    [SerializeField] string missingAxeDialogueId = "climbing_requires_axe";

    public bool TryInteract(Move player)
    {
        if (player == null || player.InputBlocked || board == null) return false;
        if (!PlayerTools.HasClimbingAxe)
        {
            // 보유하지 않은 경우에도 기존 확인키와 대화창으로 필요한 도구를 안내합니다.
            var dialogue = DialogueSystem.FindFor(gameObject);
            if (dialogue != null)
                dialogue.TryStart(gameObject, player, dialogueDatabase, missingAxeDialogueId);
            return false;
        }
        return board != null && board.TryEnter(player);
    }
}
