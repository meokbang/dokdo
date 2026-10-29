using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class GloveRequiredNotice : MonoBehaviour
{
    [SerializeField, Min(0f)] float waitSeconds = 5f;
    [SerializeField, TextArea] string narration = "이곳은 아직 지나갈 수 없는 모양이다";
    public static bool HasShown { get; private set; }
    BoxCollider2D area;
    Move player;
    float elapsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() => Restore(false);
    public static void Restore(bool shown) => HasShown = shown;

    void Awake() => area = GetComponent<BoxCollider2D>();
    void OnDisable() => elapsed = 0f;

    void Update()
    {
        if (HasShown || PlayerTools.HasCarpentryGloves)
        { elapsed = 0f; return; }
        if (player == null)
            foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        if (player == null || !area.OverlapPoint(player.transform.position))
        { elapsed = 0f; return; }
        // 메뉴나 다른 대화를 보는 시간에는 안내를 끼워 넣지 않습니다.
        if (player.InputBlocked || MapTransitionManager.IsTravelInProgress ||
            (GameSessionManager.Instance != null && GameSessionManager.Instance.IsLoading)) return;
        elapsed += Time.deltaTime;
        if (elapsed < waitSeconds) return;
        var dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null || !dialogue.ShowConversation("", new[] { narration }, null, speakerPlayer: player)) return;
        HasShown = true;
        elapsed = 0f;
    }
}