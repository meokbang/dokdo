using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ClimbingEntrance : MonoBehaviour
{
    [SerializeField] RockClimbingBoard board;

    public bool TryInteract(Move player)
    {
        return board != null && board.TryEnter(player);
    }
}
