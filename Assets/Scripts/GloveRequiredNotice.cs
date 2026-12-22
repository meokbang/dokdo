using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class GloveRequiredNotice : MonoBehaviour
{
    [SerializeField, TextArea] string narration = "(지금은 돌을 움직일 수 없을 것 같다. 위쪽 계단을 올라가 마을 사람들에게 도움을 요청해 보자.)";
    public static bool HasShown { get; private set; }
    BoxCollider2D area;
    Move player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() => Restore(false);
    public static void Restore(bool shown) => HasShown = shown;

    void Awake() => area = GetComponent<BoxCollider2D>();

    void Update()
    {
        if (HasShown || PlayerTools.HasCarpentryGloves) return;
        if (player == null)
            foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        if (player == null || !area.OverlapPoint(player.transform.position)) return;
        // 메뉴나 다른 대화를 보는 시간에는 안내를 끼워 넣지 않습니다.
        if (player.InputBlocked || MapTransitionManager.IsTravelInProgress ||
            (GameSessionManager.Instance != null && GameSessionManager.Instance.IsLoading)) return;
        var dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null || !dialogue.ShowConversation("", new[] { narration }, null, speakerPlayer: player)) return;
        HasShown = true;
    }
}
