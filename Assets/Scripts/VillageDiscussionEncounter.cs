using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VillageDiscussionEncounter : MonoBehaviour
{
    public const string FirstDialogueId = "village_dispute_01";
    public const string LastDialogueId = "village_dispute_04";
    [SerializeField] GameObject participants;
    [SerializeField] GameObject ordinaryChief;
    [Tooltip("비워 두면 이 씬의 최상위 마을주민- 오브젝트를 자동으로 찾습니다.")]
    [SerializeField] GameObject[] ordinaryVillagers;
    bool[] villagerWasActive;
    [SerializeField] Transform approachCenter;
    [SerializeField, Min(.1f)] float approachDistance = 3f;
    [SerializeField] DialogueDatabase dialogueDatabase;
    [SerializeField] string discussionScene = "Assets/Scenes/DiscussionScene.unity";
    [Header("청소 후 마을로 돌아가기")]
    [SerializeField] Vector2 missingChiefPosition = new Vector2(-1, 3);
    [SerializeField, Min(.1f)] float missingChiefDistance = 1.75f;
    [SerializeField, TextArea] string missingChiefLine = "위에서 시끄러운 소리가 난다. 마을에 무슨 일이 생긴 것 같으니 올라가보자.";
    [SerializeField] float villageArrivalY = 24f;
    [SerializeField, TextArea] string villageArrivalLine = "마을에 올라와 보니 나쁜 어부들이 난리를 치고 있다.";
    [Header("토론 승리 후")]
    [SerializeField] GameObject victoryChief;
    [SerializeField] GameObject fisherman;
    [SerializeField] GameObject[] spectators;
    [SerializeField, Min(.01f)] float departureFadeDuration = .6f;
    [SerializeField, TextArea(2, 4)] string[] fishermanDepartureDialogue = {
        "오늘은 돌아가도록 하지",
        "하지만 우산국이 신라에 복속했다는 이유만으로 이 땅이 너희 땅일까?",
        "나중엔 진짜 우리 땅이라는 증거를 가져올 테니 두고 보자."
    };
    [SerializeField, TextArea(2, 4)] string[] victoryDialogue = {
        "도와줘서 고맙구나. 적절한 증거를 잘 찾아와주었어. ",
        "너는 섬을 빠져나가고 싶다고 했지? 하지만 말했들이 우리 배들이 전부 서쪽 섬인 서도에 있단다.",
        "저녁에야 돌아올텐데… 아! 강치라면 여기 동도에서 서도로 건너가는 방법을 알거야. 다만 요새 강치가 사람을 좀 무서워하는구나.",
        "그래도 이맘 때면 해변에서 먹이활동을 하고 있을 테니 해변으로 찾아가보렴."
    };
    // 기존 저장과 호환: 0 토론 전, 1 어부 대사 대기, 2 모두 귀가, 3 어부 퇴장 후 촌장 대사 대기.
    public static int VictoryStage { get; private set; }
    static int remainingSpectatorMask;
    static bool crowdSelected;
    static Vector3 returnPosition;
    static bool returnPending;
    public static bool IsReturningFromDiscussion => returnPending;
    public static bool IsAftermathRunning { get; private set; }
    public static bool HasEnteredDiscussion { get; private set; }
    int displayedStage = -1;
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
        QuestRegistry.ResetQuest(SeaLionEncounter.QuestId);
        remainingSpectatorMask = 0;
        crowdSelected = false;
        returnPosition = default;
        returnPending = false;
        IsAftermathRunning = false;
    }
    public static void CaptureVictory(SaveData data)
    {
        data.discussionVictoryStage = VictoryStage;
        data.chapter = ChapterForVictoryStage(VictoryStage);
        data.discussionCrowdMask = remainingSpectatorMask;
        data.discussionCrowdSelected = crowdSelected;
        data.seaLionEncounterCompleted = QuestRegistry.GetState(SeaLionEncounter.QuestId) == QuestState.Completed;
    }

    internal static int ChapterForVictoryStage(int stage) => stage == 2 ? 2 : 1;
    public static void RestoreVictory(SaveData data)
    {
        VictoryStage = Mathf.Clamp(data.discussionVictoryStage, 0, 3);
        remainingSpectatorMask = data.discussionCrowdMask;
        crowdSelected = data.discussionCrowdSelected;
        if (VictoryStage != 2) return;
        QuestRegistry.StartQuest(SeaLionEncounter.QuestId);
        if (data.seaLionEncounterCompleted) QuestRegistry.CompleteQuest(SeaLionEncounter.QuestId);
    }
    public static void CompleteVictory()
    {
        if (!Application.CanStreamedLevelBeLoaded(StorageBookState.MainScenePath))
        {
            Debug.LogError("메인게임씬을 빌드 목록에 등록하세요.");
            return;
        }
        if (MapTransitionManager.IsTravelInProgress) return;
        int previousStage = VictoryStage;
        bool previousEntered = HasEnteredDiscussion, previousPending = returnPending;
        System.Action restore = () => {
            VictoryStage = previousStage;
            HasEnteredDiscussion = previousEntered;
            returnPending = previousPending;
        };
        VictoryStage = 1;
        HasEnteredDiscussion = true;
        returnPending = true;
        if (!MapTransitionManager.Instance.TransitionToScene(StorageBookState.MainScenePath, restore)) restore();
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
    bool CleanupReady => ChiefDialogue.Progress == ChiefDialogue.Stage.GlovesGiven &&
        QuestGuideState.CleanupNoticeCompleted &&
        QuestRegistry.GetRemainingCleanupCount(ChiefDialogue.QuestId) == 0;
    public bool StoryReady => CleanupReady || ChiefDialogue.Progress == ChiefDialogue.Stage.CleanupCompleted ||
        QuestRegistry.GetState(StorageBookState.QuestId) != QuestState.NotStarted;
    bool HasCorrectBook => StorageBookState.CarriedBook == 0 &&
        QuestRegistry.GetState(StorageBookState.QuestId) == QuestState.Completed;

    void Awake()
    {
        ordinaryChiefWasActive = ordinaryChief != null && ordinaryChief.activeSelf;
        if (ordinaryVillagers == null || ordinaryVillagers.Length == 0)
            ordinaryVillagers = System.Array.FindAll(gameObject.scene.GetRootGameObjects(),
                root => root.name.StartsWith("마을주민-", System.StringComparison.Ordinal));
        villagerWasActive = System.Array.ConvertAll(ordinaryVillagers, villager => villager != null && villager.activeSelf);
        RefreshParticipants();
    }
    void RefreshParticipants()
    {
        readyLastFrame = StoryReady;
        displayedStage = VictoryStage;
        bool aftermath = VictoryStage == 1 || VictoryStage == 3;
        bool atEncounter = aftermath || (VictoryStage == 0 && readyLastFrame);
        for (int i = 0; i < ordinaryVillagers.Length; i++)
            if (ordinaryVillagers[i] != null && villagerWasActive[i])
                ordinaryVillagers[i].SetActive(!atEncounter);
        if (participants != null) participants.SetActive(atEncounter);
        if (victoryChief != null) victoryChief.SetActive(atEncounter);
        if (fisherman != null) fisherman.SetActive(VictoryStage == 0 || VictoryStage == 1);
        if (aftermath && !crowdSelected)
        {
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; spectators != null && i < spectators.Length; i++)
                if (spectators[i] != null && spectators[i].activeSelf) indices.Add(i);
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
                if (spectators[i] != null) spectators[i].SetActive(aftermath && (remainingSpectatorMask & (1 << i)) != 0);
        if (ordinaryChief != null)
        {
            foreach (var renderer in ordinaryChief.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = ordinaryChiefWasActive && !atEncounter;
            foreach (var collider in ordinaryChief.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = ordinaryChiefWasActive && !atEncounter;
        }
    }
    void Update()
    {
        if (readyLastFrame != StoryReady || displayedStage != VictoryStage) RefreshParticipants();
        FindPlayer();
        if (conversationStarted && !DialogueSystem.AnyDialogueOpen) conversationStarted = false;
        if (player == null || MapTransitionManager.IsTravelInProgress) return;
        if (player.transform.position.y > villageArrivalY) NotebookProgress.VisitedVillage();
        if (VictoryStage == 1 || VictoryStage == 3)
        {
            if (!IsAftermathRunning && !player.InputBlocked) StartCoroutine(AfterVictory());
            return;
        }
        if (VictoryStage != 0 || !StoryReady || HasEnteredDiscussion || conversationStarted || loading || player.InputBlocked) return;
        if (CleanupReady && Vector2.Distance(player.transform.position, missingChiefPosition) <= missingChiefDistance)
        {
            var view = DialogueSystem.FindFor(gameObject);
            if (view == null || view.IsOpen) return;
            conversationStarted = true;
            if (!view.ShowConversation("플레이어", new[] { missingChiefLine }, () => {
                ChiefDialogue.RestoreProgress((int)ChiefDialogue.Stage.CleanupCompleted);
                conversationStarted = false;
            }, isPlayerLine: true, speakerPlayer: player)) conversationStarted = false;
            return;
        }
        if (ChiefDialogue.Progress == ChiefDialogue.Stage.CleanupCompleted &&
            !ChiefDialogue.VillageArrivalNarrationShown && player.transform.position.y > villageArrivalY)
        {
            var view = DialogueSystem.FindFor(gameObject);
            if (view == null || view.IsOpen) return;
            conversationStarted = true;
            if (!view.ShowConversation("", new[] { villageArrivalLine }, () => {
                ChiefDialogue.RestoreVillageArrivalNarration(true);
                conversationStarted = false;
            }, speakerPlayer: player)) conversationStarted = false;
            return;
        }
        Vector2 center = approachCenter != null ? approachCenter.position : transform.position;
        if (Vector2.Distance(player.transform.position, center) <= approachDistance) TryBegin(player);
    }
    public bool TryBegin(Move approachingPlayer)
    {
        if (!StoryReady || HasEnteredDiscussion || conversationStarted || approachingPlayer == null ||
            approachingPlayer.InputBlocked || dialogueDatabase == null) return false;
        player = approachingPlayer;
        DialogueDatabase nextDatabase = dialogueDatabase;
        string entryId;
        if (StorageBookState.HasWrongBook)
        {
            nextDatabase = Resources.Load<DialogueDatabase>("ChiefDialogueDatabase");
            entryId = "chief_wrong_storage_book";
        }
        else if (HasCorrectBook) entryId = "village_correct_book";
        else if (QuestRegistry.GetState(StorageBookState.QuestId) == QuestState.NotStarted) entryId = FirstDialogueId;
        else return false;
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return false;
        if (CleanupReady) ChiefDialogue.RestoreProgress((int)ChiefDialogue.Stage.CleanupCompleted);
        if (dialogue != null) dialogue.DialogueCompleted -= Completed;
        dialogue = next;
        dialogue.DialogueCompleted += Completed;
        conversationStarted = dialogue.TryStart(gameObject, player, nextDatabase, entryId);
        if (!conversationStarted) dialogue.DialogueCompleted -= Completed;
        return conversationStarted;
    }
    void Completed(GameObject target)
    {
        if (target != gameObject) return;
        if (dialogue.LastCompletedDialogueId == "chief_wrong_storage_book") StorageBookState.ReturnWrongBook();
        conversationStarted = false;
        if (dialogue.LastCompletedDialogueId == "village_correct_book" && HasCorrectBook && !loading)
            EnterDiscussion();
    }
    bool EnterDiscussion()
    {
        if (!Application.CanStreamedLevelBeLoaded(discussionScene))
        {
            Debug.LogError("토론 씬을 빌드 목록에 등록하세요.", this);
            return false;
        }
        returnPosition = player.transform.position;
        loading = true;
        if (!MapTransitionManager.Instance.TransitionToScene(player, discussionScene, () =>
            { loading = false; HasEnteredDiscussion = false; }))
        {
            loading = false;
            return false;
        }
        HasEnteredDiscussion = true;
        return true;
    }
    public bool TryTalkAfterVictory(GameObject target, Move speakerPlayer)
    {
        if (target == null || (target != victoryChief && target != ordinaryChief)) return false;
        if (VictoryStage == 0 && (target != victoryChief || !StoryReady)) return false;
        if (IsAftermathRunning || speakerPlayer == null || speakerPlayer.InputBlocked) return true;
        player = speakerPlayer;
        var view = DialogueSystem.FindFor(gameObject);
        if (view == null || view.IsOpen) return true;
        if (VictoryStage == 0)
        {
            if (!TryBegin(player))
                view.ShowConversation("김석돌", new[] { "창고에서 삼국사기를 찾아오렴. 창고는 마을에서 가장 높은 곳에 있단다." }, null, speakerPlayer: player);
        }
        else if (VictoryStage == 2)
            view.ShowConversation("김석돌", new[] { victoryDialogue[victoryDialogue.Length - 1] }, null, speakerPlayer: player);
        else StartCoroutine(AfterVictory());
        return true;
    }
    IEnumerator AfterVictory()
    {
        IsAftermathRunning = true;
        player.SetInputBlocked(true);
        PlayTimeManager.Instance?.SetPaused("VillageVictoryDeparture", true);
        var screen = new GameObject("VillageVictoryFade", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        screen.GetComponent<Canvas>().sortingOrder = 32760;
        var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        black.transform.SetParent(screen.transform, false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
        black.color = Color.clear;
        black.raycastTarget = false;
        try
        {
            var view = DialogueSystem.FindFor(gameObject);
            if (view == null) yield break;
            if (VictoryStage == 1)
            {
                bool done = false;
                if (!view.ShowConversation("나쁜 어부", fishermanDepartureDialogue, () => done = true, speakerPlayer: player)) yield break;
                while (!done && view.IsOpen) yield return null;
                if (!done) yield break;
                yield return Fade(black, 0, 1);
                VictoryStage = 3;
                RefreshParticipants();
                yield return null;
                yield return Fade(black, 1, 0);
            }
            bool adviceDone = false;
            if (!view.ShowConversation("김석돌", victoryDialogue, () => adviceDone = true, speakerPlayer: player)) yield break;
            while (!adviceDone && view.IsOpen) yield return null;
            if (!adviceDone) yield break;
            yield return Fade(black, 0, 1);
            yield return ShowChapterComplete(screen, view);
            // 계속하기를 확인한 뒤부터 챕터 2의 진행 상태와 퀘스트를 적용합니다.
            VictoryStage = 2;
            QuestRegistry.StartQuest(SeaLionEncounter.QuestId);
            RefreshParticipants();
            yield return null;
            yield return Fade(black, 1, 0);
        }
        finally
        {
            if (screen != null) Destroy(screen);
            if (player != null) player.SetInputBlocked(false);
            IsAftermathRunning = false;
            PlayTimeManager.Instance?.SetPaused("VillageVictoryDeparture", false);
        }
    }

    IEnumerator ShowChapterComplete(GameObject screen, DialogueSystem view)
    {
        var scaler = screen.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
        var content = new GameObject("ChapterComplete", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(screen.transform, false);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        var dialogueText = view.GetComponentInChildren<TMPro.TMP_Text>(true);
        var title = CreateChapterText("Title", content, dialogueText, "챕터 1 완료!", 36);
        title.rectTransform.anchoredPosition = new Vector2(0, 40);
        title.rectTransform.sizeDelta = new Vector2(600, 80);

        var button = new GameObject("Continue", typeof(RectTransform), typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button)).GetComponent<UnityEngine.UI.Button>();
        button.transform.SetParent(content, false);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0, -70);
        rect.sizeDelta = new Vector2(220, 58);
        button.targetGraphic = button.GetComponent<UnityEngine.UI.Image>();
        button.targetGraphic.color = new Color(0.24f, 0.19f, 0.12f, 1);
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        var label = CreateChapterText("Label", rect, dialogueText, "계속하기", 24);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(8, 4);
        label.rectTransform.offsetMax = new Vector2(-8, -4);

        bool continued = false;
        button.onClick.AddListener(() => continued = true);
        button.interactable = false;
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        // 마지막 대사를 넘긴 확인 키나 클릭을 완료 화면에서 다시 사용하지 않습니다.
        yield return null;
        while (GameplayInput.ConfirmHeld ||
            (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed))
            yield return null;
        button.interactable = true;
        while (!continued && !GameplayInput.ConfirmPressed) yield return null;
        content.gameObject.SetActive(false);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
    }

    static TMPro.TextMeshProUGUI CreateChapterText(string name, Transform parent, TMPro.TMP_Text template,
        string text, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
            .GetComponent<TMPro.TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        if (template != null) label.font = template.font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = TMPro.FontStyles.Bold;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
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
