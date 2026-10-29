using System.Collections;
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
    [Header("토론 승리 후")]
    [SerializeField] GameObject victoryChief;
    [SerializeField] GameObject fisherman;
    [SerializeField] GameObject[] spectators;
    [SerializeField, Min(.01f)] float departureFadeDuration = .6f;
    [SerializeField, TextArea(2, 4)] string[] victoryDialogue = {
        "우릴 대신해서 이겨주었구나",
        "이제 너가 우산도를 나갈 수 있게 도와주마",
        "지금은 마을 사람이 배를 타고 서도로 가 있단다. 배를 타려면 먼저 서도로 건너가야 해.",
        "강치가 서도로 건너가는 방법을 알고 있을 거란다.",
        "강치는 해변에 있단다. 지금 갈 수 있는 해변은 한 곳뿐이니, 그곳으로 가보렴.",
        "거기로 가면 강치를 만날 수 있단다",
        "하지만 요즘 강치가 경계심이 높은 모양이니 잘 달래주렴"
    };
    // 0: 토론 전/진행 중, 1: 승리 후 촌장 대기, 2: 모두 귀가.
    public static int VictoryStage { get; private set; }
    static int remainingSpectatorMask;
    static bool crowdSelected;
    static Vector3 returnPosition;
    static bool returnPending;
    public static bool IsReturningFromDiscussion => returnPending;
    bool departing;
    int displayedStage = -1;
    public static bool HasEnteredDiscussion { get; private set; }
    Move player;
    DialogueSystem dialogue;
    bool conversationStarted;
    bool loading;
    bool ordinaryChiefWasActive;
    bool readyLastFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() => RestoreProgress(false);
    public static void RestoreProgress(bool entered)
    {
        HasEnteredDiscussion = entered;
        VictoryStage = 0;
        remainingSpectatorMask = 0;
        crowdSelected = false;
        returnPosition = default;
        returnPending = false;
    }
    public static void CaptureVictory(SaveData data)
    {
        data.discussionVictoryStage = VictoryStage;
        data.discussionCrowdMask = remainingSpectatorMask;
        data.discussionCrowdSelected = crowdSelected;
    }
    public static void RestoreVictory(SaveData data)
    {
        VictoryStage = Mathf.Clamp(data.discussionVictoryStage, 0, 2);
        remainingSpectatorMask = data.discussionCrowdMask;
        crowdSelected = data.discussionCrowdSelected;
    }
    public static void CompleteVictory()
    {
        if (!Application.CanStreamedLevelBeLoaded(StorageBookState.MainScenePath))
        {
            Debug.LogError("메인게임씬을 빌드 목록에 등록하세요.");
            return;
        }
        VictoryStage = 1;
        HasEnteredDiscussion = true;
        returnPending = true;
        SceneManager.LoadSceneAsync(StorageBookState.MainScenePath);
    }
    void Start()
    {
        if (!returnPending) return;
        FindPlayer();
        if (player == null) return;
        player.transform.position = returnPosition;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.position = returnPosition; body.linearVelocity = Vector2.zero; }
        Physics2D.SyncTransforms();
        foreach (var camera in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            if (camera.gameObject.scene == gameObject.scene) camera.SetTarget(player.transform);
        returnPending = false;
    }
    void FindPlayer()
    {
        if (player != null) return;
        foreach (var candidate in Object.FindObjectsByType<Move>(FindObjectsSortMode.None))
            if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
    }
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
        displayedStage = VictoryStage;
        bool atEncounter = VictoryStage == 1 || (VictoryStage == 0 && readyLastFrame);
        if (participants != null) participants.SetActive(atEncounter);
        if (victoryChief != null) victoryChief.SetActive(atEncounter);
        if (fisherman != null) fisherman.SetActive(VictoryStage == 0);
        if (VictoryStage == 1 && !crowdSelected)
        {
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; spectators != null && i < spectators.Length; i++)
                if (spectators[i] != null && spectators[i].activeSelf) indices.Add(i);
            // 빈 자리였던 구경꾼은 제외하고 실제 사람 수의 절반을 남깁니다.
            int keep = indices.Count / 2;
            remainingSpectatorMask = 0;
            for (int i = 0; i < keep; i++)
            {
                int selected = Random.Range(i, indices.Count);
                int old = indices[i]; indices[i] = indices[selected]; indices[selected] = old;
                remainingSpectatorMask |= 1 << indices[i];
            }
            crowdSelected = true;
        }
        if (VictoryStage > 0 && spectators != null)
            for (int i = 0; i < spectators.Length; i++)
                if (spectators[i] != null) spectators[i].SetActive(VictoryStage == 1 && (remainingSpectatorMask & (1 << i)) != 0);
        if (ordinaryChief != null)
        {
            // 촌장 진행도 컴포넌트의 초기화는 유지하고 겹치는 모습·충돌만 숨깁니다.
            foreach (var renderer in ordinaryChief.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = ordinaryChiefWasActive && !atEncounter;
            foreach (var collider in ordinaryChief.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = ordinaryChiefWasActive && !atEncounter;
        }
    }

    void Update()
    {
        if (readyLastFrame != StoryReady || displayedStage != VictoryStage) RefreshParticipants();
        if (!StoryReady || HasEnteredDiscussion || conversationStarted || loading) return;
        FindPlayer();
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
        returnPosition = player.transform.position;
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

    public bool TryTalkAfterVictory(GameObject target, Move speakerPlayer)
    {
        if (VictoryStage == 0 || target == null ||
            (target != victoryChief && target != ordinaryChief)) return false;
        if (departing || speakerPlayer == null || speakerPlayer.InputBlocked) return true;
        var view = DialogueSystem.FindFor(gameObject);
        if (view == null || view.IsOpen) return true;
        player = speakerPlayer;
        // 귀가 뒤에는 안내만 반복하고 퇴장 연출을 재실행하지 않습니다.
        string[] lines = VictoryStage == 1 ? victoryDialogue : new[] { victoryDialogue[victoryDialogue.Length - 1] };
        view.ShowConversation("김석돌", lines, () => {
            if (VictoryStage == 1) StartCoroutine(DepartAfterVictory());
        }, speakerPlayer: player);
        return true;
    }
    IEnumerator DepartAfterVictory()
    {
        departing = true;
        player.SetInputBlocked(true);
        PlayTimeManager.Instance?.SetPaused("VillageVictoryDeparture", true);
        var screen = new GameObject("VillageVictoryFade", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        var canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        black.transform.SetParent(screen.transform, false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
        black.color = Color.clear;
        try
        {
            yield return Fade(black, 0, 1);
            VictoryStage = 2;
            RefreshParticipants();
            yield return null;
            yield return Fade(black, 1, 0);
        }
        finally
        {
            if (screen != null) Destroy(screen);
            if (player != null) player.SetInputBlocked(false);
            departing = false;
            PlayTimeManager.Instance?.SetPaused("VillageVictoryDeparture", false);
        }
    }
    IEnumerator Fade(UnityEngine.UI.Image image, float from, float to)
    {
        float duration = Mathf.Max(.01f, departureFadeDuration);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            image.color = new Color(0, 0, 0, Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / duration)));
            yield return null;
        }
        image.color = new Color(0, 0, 0, to);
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