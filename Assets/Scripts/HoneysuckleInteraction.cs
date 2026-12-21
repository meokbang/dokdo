using UnityEngine;

// 나무는 남겨 두고, 시식 대화를 끝낸 뒤 열매 증거품을 한 번 획득합니다.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(BushDepth))]
public sealed class HoneysuckleInteraction : MonoBehaviour
{
    [SerializeField] DialogueDatabase dialogueDatabase;

    public bool TryTaste(Move player)
    {
        if (player == null || player.InputBlocked || dialogueDatabase == null) return false;
        var dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null || dialogue.IsOpen) return false;
        if (RelicInventoryController.IsOwned(RelicInventoryController.HoneysuckleFruitRelicIndex))
            return dialogue.ShowConversation("플레이어", new[] { "(다시 먹고 싶지 않다)" }, null,
                isPlayerLine: true, speakerPlayer: player);
        return dialogue.TryStart(gameObject, player, dialogueDatabase, "honeysuckle_taste_01");
    }
}
