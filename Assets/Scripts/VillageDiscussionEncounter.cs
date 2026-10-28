using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VillageDiscussionEncounter : MonoBehaviour
{
    public const string FirstDialogueId = "village_dispute_01";
    public const string LastDialogueId = "village_dispute_05";
    [SerializeField] GameObject participants;
    [SerializeField] GameObject ordinaryChief;
    [SerializeField] Transform approachCenter;
    [SerializeField, Min(.1f)] float approachDistance = 3f;
    [SerializeField] DialogueDatabase dialogueDatabase;
    [SerializeField] string discussionScene = "Assets/Scenes/DiscussionScene.unity";
    public static bool HasEnteredDiscussion { get; private set; }
    Move player;
    DialogueSystem dialogue;
    bool conversationStarted;
    bool loading;
    bool ordinaryChiefWasActive;
    bool readyLastFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() => HasEnteredDiscussion = false;
    public static void RestoreProgress(bool entered) => HasEnteredDiscussion = entered;
    public bool StoryReady => StorageBookState.CarriedBook == 0 &&
        QuestRegistry.GetState(StorageBookState.QuestId) == QuestState.Completed;

    void Awake()
    {
        ordinaryChiefWasActive = ordinaryChief != null && ordinaryChief.activeSelf;
        RefreshParticipants();
    }

    void RefreshParticipants()
    {
        readyLastFrame = StoryReady;
        if (participants != null) participants.SetActive(readyLastFrame);
        if (ordinaryChief != null)
        {
            // 촌장 진행도 컴포넌트의 초기화는 유지하고 겹치는 모습·충돌만 숨깁니다.
            foreach (var renderer in ordinaryChief.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = ordinaryChiefWasActive && !readyLastFrame;
            foreach (var collider in ordinaryChief.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = ordinaryChiefWasActive && !readyLastFrame;
        }
    }

    void Update()
    {
        if (readyLastFrame != StoryReady) RefreshParticipants();
        if (!StoryReady || HasEnteredDiscussion || conversationStarted || loading) return;
        if (player == null)
            foreach (var candidate in Object.FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        if (player == null || player.InputBlocked || MapTransitionManager.IsTravelInProgress) return;
        Vector2 center = approachCenter != null ? approachCenter.position : transform.position;
        if (Vector2.Distance(player.transform.position, center) > approachDistance) return;
        TryBegin(player);
    }

    public bool TryBegin(Move approachingPlayer)
    {
        if (!StoryReady || HasEnteredDiscussion || conversationStarted || approachingPlayer == null ||
            approachingPlayer.InputBlocked || dialogueDatabase == null) return false;
        if (!Application.CanStreamedLevelBeLoaded(discussionScene))
        {
            Debug.LogError("토론 씬을 빌드 목록에 등록하세요.", this);
            return false;
        }
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return false;
        if (dialogue != null) dialogue.DialogueCompleted -= Completed;
        player = approachingPlayer;
        dialogue = next;
        dialogue.DialogueCompleted += Completed;
        conversationStarted = dialogue.TryStart(gameObject, player, dialogueDatabase, FirstDialogueId);
        if (!conversationStarted) dialogue.DialogueCompleted -= Completed;
        return conversationStarted;
    }

    void Completed(GameObject target)
    {
        if (target != gameObject || dialogue.LastCompletedDialogueId != LastDialogueId || loading) return;
        player.SetInputBlocked(true);
        try
        {
            var operation = SceneManager.LoadSceneAsync(discussionScene);
            if (operation == null) throw new System.InvalidOperationException("토론 씬 로딩 요청 실패");
            loading = true;
            HasEnteredDiscussion = true;
        }
        catch (System.Exception error)
        {
            player.SetInputBlocked(false);
            conversationStarted = false;
            Debug.LogException(error, this);
        }
    }

    void OnDestroy()
    {
        if (dialogue != null) dialogue.DialogueCompleted -= Completed;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(approachCenter != null ? approachCenter.position : transform.position, approachDistance);
    }
}