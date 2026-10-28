using UnityEngine;

/// <summary>어부에게 말을 걸어도 촌장과 동일한 말싸움 대화로 연결합니다.</summary>
public sealed class BadFishermanInteraction : MonoBehaviour
{
    public FishermanConfrontation Owner { get; set; }

    public bool TryTalk(Move player) => Owner != null && Owner.TryTalk(player);
}
