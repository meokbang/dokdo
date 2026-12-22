using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 탐험 씬과 메인게임씬에서 사용하는 메모장입니다.
[DefaultExecutionOrder(-300)]
public class NotebookController : MonoBehaviour
{
    [System.Serializable]
    public class Note
    {
        public string title;
        [TextArea(2, 6)] public string description;
        [Tooltip("메모의 해금 시점입니다. 아직 없는 게임 조건은 연결하지 않습니다.")]
        public string unlockCondition;
        public bool unlocked;
        [TextArea(2, 6)] public string additionalDescription;
        public string additionalUnlockCondition;
        public bool additionalUnlocked;
    }

    [System.Serializable]
    public class Topic
    {
        [Tooltip("표시할 카테고리 번호입니다. 0이면 기존 순서를 사용합니다.")]
        public int number;
        public string title;
        public Note[] notes;
        public int KnownCount
        {
            get
            {
                int count = 0;
                foreach (var note in notes) if (note.unlocked) count++;
                return count;
            }
        }
    }

    [SerializeField] string openingSpeaker = "플레이어";
    [TextArea] [SerializeField] string openingLine = "어 여긴 독도?!";
    [SerializeField] Topic[] topics = CreateDefaultTopics();
    [Tooltip("메모장 1번 원 안의 독도 그림 표시 여부입니다. 임시로 숨겨 둡니다.")]
    [SerializeField] bool showDokdoIcon = false;

    static Topic[] CreateDefaultTopics()
    {
        // 현재 존재하는 사건은 NotebookProgress에서 연결하고, 이후 챕터의 조건은 잠긴 채로 둡니다.
        return new[] {
            new Topic { title = "독도", notes = new[] {
                new Note { title = "낯익은 섬", description = "여기는 아마 독도인 것 같아", unlockCondition = "처음 왔을 때" },
                new Note { title = "이상한 시대", description = "주변 풍경을 보면 아마 현대는 아닌 것 같은데, 옛날이라기엔 건물 모양도 좀 이상한 것 같고...", unlockCondition = "처음 마을에 오고" },
                new Note(), new Note()
            } },
            new Topic { title = "왜 이곳에 왔는가", notes = new[] {
                new Note { title = "마지막 기억", description = "분명 학교에서 공부하고 있었는데", unlockCondition = "처음 왔을 때" },
                new Note { title = "이곳에 온 이유", description = "내 시간이동 능력으로 이곳에 온 건가?", unlockCondition = "시간이동으로 19세기로 돌아왔을 때" }
            } },
            new Topic { title = "왜 나쁜 어부들이 독도에 들어오는걸까?", notes = new[] {
                new Note { title = "나쁜 어부들의 목적", description = "독도의 어류를 잡아서 팔기 위해", unlockCondition = "나쁜 어부가 독도에 오는 이유를 들었을 때" }
            } },
            new Topic { title = "내 능력은 뭐지?", notes = new[] {
                new Note { title = "바다에서 살아남은 이유", description = "바다에 빠졌는데도 어떻게 살아있을 수 있던거지?", unlockCondition = "처음 12세기로 진입 시",
                    additionalDescription = "나한테 시간이동 능력이 있어서 살아남았구나", additionalUnlockCondition = "시간이동으로 19세기로 돌아왔을 때" },
                new Note { title = "시간을 넘는 능력", description = "원하는 시간대를 생각하면 그 시간대로 이동할 수 있구나", unlockCondition = "시간이동으로 19세기로 돌아왔을 때" },
                new Note { title = "장소를 정하는 능력", description = "원하는 장소까지 생각하면 그 장소로도 이동할 수 있구나", unlockCondition = "나중에 3챕터에서" }
            } },
            new Topic { number = 9, title = "독도의 역사", notes = new[] {
                new Note { title = "삼국사기", description = "12세기에 우산도를 신라가 복속시켰다는 내용이 있으니 옛날 사람들이 12세기부터 독도를 인지하고 있었구나", unlockCondition = "삼국사기를 얻고" },
                new Note { title = "바위에 새긴 한국령", description = "한국령은 대한민국의 영토라는 뜻이야. 역사 시간에 1954년 독도의용수비대 등이 독도를 지키려는 뜻을 담아 바위에 새긴 글씨라고 배웠어.", unlockCondition = "한국령바위 조사 대화를 끝까지 읽었을 때" }
            } },
            new Topic { title = "독도의 자연환경", notes = new[] {
                new Note { title = "전차를 닮은 바위", description = "전차바위는 진짜 전차처럼 생겨서 전차바위구나", unlockCondition = "전차바위와 상호작용하면" },
                new Note { title = "가파른 섬", description = "독도는 평지가 잘 없고 높은 지형이 많네", unlockCondition = "처음 암벽등반을 하면" },
                new Note { title = "괭이갈매기의 둥지", description = "둥지에서 괭이갈매기의 알을 발견했어. 울음소리가 고양이 같아서 이런 이름이 붙었다고 해. 독도는 괭이갈매기가 알을 낳고 새끼를 키우는 곳이구나.", unlockCondition = "처음 둥지 조사 대화를 끝내고 괭이갈매기의 알을 획득했을 때" },
                new Note { title = "섬괴불나무의 열매", description = "빨간 열매가 달린 이 나무는 섬괴불나무구나. 울릉도와 독도에서 볼 수 있는 우리나라 고유 식물이래. 열매는 맛있어 보였는데… 다시 먹고 싶지는 않다.", unlockCondition = "첫 상호작용 대화를 끝내고 섬괴불나무의 열매를 획득했을 때" }
            } },
            new Topic { title = "독도의 자원", notes = new[] {
                new Note { title = "독도의 돌", description = "독도의 돌은 전부 화산암으로 이루어져 있구나", unlockCondition = "돌맹이를 얻고" },
                new Note { title = "차가운 자원", description = "독도에는 메탄하이드레이트라는 물질이 있나보네", unlockCondition = "메탄하이드레이트를 얻고",
                    additionalDescription = "메탄하이드레이트는 깊은 땅에 묻혀 있나보네.. 그럼 내가 땅에서 주운건 뭐지?", additionalUnlockCondition = "서브 퀘스트를 클리어하고" },
                new Note { title = "풍요로운 바다", description = "독도에는 다양한 해양생물이 많구나.. 근데 왜 많은 거지?", unlockCondition = "나쁜 어부들이 독도에 오는 이유를 들었을 때",
                    additionalDescription = "독도에 다양한 해양생물이 생기는 이유는 이곳이 난류와 한류가 교차하는 지점이라서 그러나봐", additionalUnlockCondition = "서브 퀘스트를 클리어하고" }
            } },
            new Topic { title = "독도의 주민", notes = new[] {
                new Note { title = "섬에서 만난 사람들", description = "독도에 사람이 어떻게 있는거지?", unlockCondition = "마을에 처음 도착하고",
                    additionalDescription = "독도에서 사는게 아니라 울릉도랑 왔다갔다 하면서 물고기를 잡는 건가봐" },
                new Note { title = "옛 주민들의 이야기", description = "독도에는 옛날에 주민이 진짜로 살았대", unlockCondition = "주민에게 이야기를 듣고" }
            } }
        };
    }
    static NotebookController current;
    static int blockedFrame = -1;
    public static bool IsBlocking => (current != null && current.isOpen) || blockedFrame == Time.frameCount;
    public static bool BlocksPlayer => IsBlocking || (current != null && current.introRunning);
    public bool IsOpen => isOpen;
    public bool IsReady => canvas != null && !introRunning && isActiveAndEnabled;
    public static NotebookController FindFor(GameObject context)
    {
        if (current != null && current.gameObject.scene == context.scene) return current;
        foreach (var notebook in FindObjectsByType<NotebookController>(FindObjectsSortMode.None))
            if (notebook.gameObject.scene == context.scene) return notebook;
        return null;
    }
    public int KnownCount { get { int count = 0; foreach (var topic in topics) count += topic.KnownCount; return count; } }
    bool isOpen, introRunning;
    Canvas canvas;
    RectTransform viewport, paper, connections;
    RectTransform[] topicNodes, circles, details;
    static readonly Vector2Int[] TopicLinks = {
        new Vector2Int(7, 0), new Vector2Int(7, 2), new Vector2Int(0, 1),
        new Vector2Int(1, 3), new Vector2Int(0, 5), new Vector2Int(5, 6)
    };
    RectTransform[][] cards;
    GameObject[] unreadBadges;
    float[][] revealTimes;
    static readonly Color CardColor = new Color(1f, 1f, 1f, .35f);
    const float RevealDuration = 2f;
    const float CircleDrawDuration = 1f;
    const float InitialZoom = .5f, MinZoom = .5f, MaxZoom = 3f;
    float zoom = InitialZoom;
    float[] circleDrawTimes;
    UnityEngine.UI.Image[] circleImages;
    bool dragging;
    Vector2 previousPointer;
    TextMeshProUGUI[] counters;
    TextMeshProUGUI[][] labels;
    TMP_FontAsset font;
    DialogueSystem dialogue;
    Sprite circleSprite;
    Texture2D circleTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { current = null; blockedFrame = -1; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        Install(SceneManager.GetActiveScene());
    }

    static void SceneLoaded(Scene scene, LoadSceneMode mode) { Install(scene); }
    static void Install(Scene scene)
    {
        if (scene.path != "Assets/Scenes/a.unity" && !MapTransitionManager.IsTimePeriodScene(scene.path) && scene.path != "Assets/Scenes/b.unity") return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<NotebookController>(true) != null) return;
        var owner = new GameObject("Notebook");
        SceneManager.MoveGameObjectToScene(owner, scene);
        owner.AddComponent<NotebookController>();
    }

    void Awake()
    {
        ApplyDefaultNoteTitles();
        current = this;
        introRunning = gameObject.scene.path == "Assets/Scenes/a.unity";
        NotebookProgress.Changed += Refresh;
        NotebookProgress.NotificationsCleared += ResetCircleDrawAnimations;
    }

    IEnumerator Start()
    {
        // Let the existing dialogue canvas finish Awake before using its typewriter UI.
        yield return null;
        dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null)
        {
            Debug.LogError("현재 씬의 DialogueSystem을 찾을 수 없습니다.", this);
            introRunning = false;
            enabled = false;
            yield break;
        }
        foreach (var text in dialogue.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (text.font != null) { font = text.font; break; }
        Build();
        if (MapTransitionManager.IsTimePeriodScene(gameObject.scene.path) || gameObject.scene.path == "Assets/Scenes/b.unity")
        {
            // 메인씬의 기존 도착 연출을 유지하고 메모장용 시작 대사는 다시 출력하지 않습니다.
            while (OpeningSequence.IsRunning || GameSessionManager.Instance != null && GameSessionManager.Instance.IsLoading)
                yield return null;
            NotebookProgress.ArrivedOnIsland();
            NotebookProgress.ReconcileExistingProgress();
            yield break;
        }
        while (dialogue.IsOpen) yield return null;
        if (!dialogue.ShowConversation(openingSpeaker, new[] { openingLine }, FinishIntroduction, true))
        {
            introRunning = false;
            Debug.LogError("메모장 시작 대화를 열지 못했습니다.", this);
        }
    }

    void FinishIntroduction() { NotebookProgress.ArrivedOnIsland(); introRunning = false; }

    public void Unlock(int index)
    {
        // 기존 시작 처리에서 첫 번째 주제의 메모를 여는 동작만 유지합니다.
        if (index < 0 || index >= topics[0].notes.Length) return;
        NotebookProgress.Unlock(0, index);
    }

    void Update()
    {
        if (MenuNavigationController.IsExitConfirmationBlocking || RockClimbingBoard.IsTransitioning) return;
        // 행동창이 없는 등반 씬에서만 C로 메모장을 바로 엽니다.
        if (!isOpen && gameObject.scene.path == "Assets/Scenes/b.unity" && FindFirstObjectByType<ActionQuickSlotController>() == null && GameplayInput.QuickSlotPressed && blockedFrame != Time.frameCount) SetOpen(true);
        if (canvas == null || ActionQuickSlotController.IsBlocking) return;
        if (isOpen && blockedFrame != Time.frameCount && GameplayInput.QuickSlotPressed)
            SetOpen(false);
        if (!isOpen) return;
        Vector2 pointer = GameplayInput.PointerPosition;
        UpdateZoom(pointer, GameplayInput.ScrollDelta);
        UpdatePan(pointer);
        UpdateCircleDrawAnimations(Time.unscaledDeltaTime);
        for (int i = 0; i < circles.Length; i++)
        {
            var circle = circles[i];
            bool inside = circle.gameObject.activeInHierarchy && NotebookProgress.IsTopicDrawn(i) && !dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(circle, pointer, null, out Vector2 local)
                && local.sqrMagnitude <= Mathf.Pow(circle.rect.width * 0.5f, 2f);
            details[i].gameObject.SetActive(inside);
            if (inside) RevealUnreadTopic(i);
        }
        UpdateRevealAnimations(Time.unscaledDeltaTime);
    }

    void RevealUnreadTopic(int topicIndex)
    {
        for (int i = 0; i < topics[topicIndex].notes.Length; i++)
        {
            if (!NotebookProgress.IsUnread(topicIndex, i) && !NotebookProgress.IsUnread(topicIndex, i, true)) continue;
            revealTimes[topicIndex][i] = 0f;
            cards[topicIndex][i].GetComponent<UnityEngine.UI.Image>().color = Color.white;
            labels[topicIndex][i].alpha = 0f;
            NotebookProgress.MarkRead(topicIndex, i);
        }
    }

    void UpdateRevealAnimations(float deltaTime)
    {
        for (int i = 0; i < revealTimes.Length; i++)
            for (int j = 0; j < revealTimes[i].Length; j++)
            {
                if (revealTimes[i][j] < 0f) continue;
                float elapsed = revealTimes[i][j] += Mathf.Max(0f, deltaTime);
                float amount = Mathf.SmoothStep(0f, 1f, elapsed / RevealDuration);
                cards[i][j].GetComponent<UnityEngine.UI.Image>().color = Color.Lerp(Color.white, CardColor, amount);
                labels[i][j].alpha = Mathf.Clamp01(elapsed / .3f);
                if (elapsed >= RevealDuration) revealTimes[i][j] = -1f;
            }
    }

    void FinishRevealAnimations()
    {
        if (revealTimes == null) return;
        for (int i = 0; i < revealTimes.Length; i++)
            for (int j = 0; j < revealTimes[i].Length; j++)
            {
                revealTimes[i][j] = -1f;
                // 씬 종료 시 별도 Canvas가 먼저 파괴될 수 있습니다.
                if (cards[i][j] != null)
                    cards[i][j].GetComponent<UnityEngine.UI.Image>().color = CardColor;
                if (labels[i][j] != null) labels[i][j].alpha = 1f;
            }
    }

    void ResetCircleDrawAnimations()
    {
        if (circleDrawTimes == null) return;
        for (int i = 0; i < circleDrawTimes.Length; i++) circleDrawTimes[i] = 0f;
    }

    void ResetIncompleteCircleDraws()
    {
        if (circleImages == null) return;
        for (int i = 0; i < circleImages.Length; i++)
        {
            bool drawn = NotebookProgress.IsTopicDrawn(i);
            if (!drawn) circleDrawTimes[i] = 0f;
            if (circleImages[i] != null) circleImages[i].fillAmount = drawn ? 1f : 0f;
        }
    }

    void UpdateCircleDrawAnimations(float deltaTime)
    {
        if (!isOpen) return;
        for (int i = 0; i < circleImages.Length; i++)
        {
            if (!topicNodes[i].gameObject.activeInHierarchy || NotebookProgress.IsTopicDrawn(i)) continue;
            // 화면 밖의 원을 미리 완료하지 않고, 끌어서 실제로 볼 때 그립니다.
            Vector2 center = viewport.InverseTransformPoint(circles[i].position);
            if (!viewport.rect.Contains(center)) continue;
            circleDrawTimes[i] += Mathf.Max(0f, deltaTime);
            float amount = Mathf.Clamp01(circleDrawTimes[i] / CircleDrawDuration);
            circleImages[i].fillAmount = Mathf.SmoothStep(0f, 1f, amount);
            if (amount >= 1f) NotebookProgress.MarkTopicDrawn(i);
        }
    }

    void UpdateZoom(Vector2 pointer, float scroll)
    {
        if (Mathf.Approximately(scroll, 0f) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, pointer, null, out Vector2 local) ||
            !viewport.rect.Contains(local)) return;
        float next = Mathf.Clamp(zoom * Mathf.Pow(101f, Mathf.Clamp(scroll, -4f, 4f)), MinZoom, MaxZoom);
        Vector2 contentPoint = (local - paper.anchoredPosition) / zoom;
        paper.anchoredPosition = local - contentPoint * next;
        zoom = next;
        paper.localScale = Vector3.one * zoom;
        ClampPaperPosition();
        // 드래그 중 확대해도 이전 포인터 위치 때문에 종이가 튀지 않습니다.
        previousPointer = local;
    }

    void ClampPaperPosition()
    {
        Vector2 limit = Vector2.Max(Vector2.zero, (paper.rect.size * zoom - viewport.rect.size) * .5f);
        Vector2 position = paper.anchoredPosition;
        paper.anchoredPosition = new Vector2(
            Mathf.Clamp(position.x, -limit.x, limit.x),
            Mathf.Clamp(position.y, -limit.y, limit.y));
    }

    void UpdatePan(Vector2 pointer)
    {
        Vector2 position = paper.anchoredPosition;
        if (!GameplayInput.ClickHeld)
        {
            dragging = false;
        }
        else if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, pointer, null, out Vector2 local))
        {
            if (dragging)
                position += local - previousPointer;
            else if (GameplayInput.ClickPressed && viewport.rect.Contains(local))
                dragging = true;
            previousPointer = local;
        }

        paper.anchoredPosition = position;
        ClampPaperPosition();
    }

    public void SetOpen(bool value)
    {
        if (canvas == null || ActionQuickSlotController.IsBlocking) return;
        if (value && (!IsReady || DialogueSystem.AnyDialogueOpen || OpeningSequence.IsRunning ||
            DialogueHistoryView.IsBlocking || RockClimbingBoard.IsTransitioning || MapTransitionManager.IsTravelInProgress)) return;
        ApplyOpen(value);
    }

    /// <summary>퀵슬롯을 닫은 프레임의 입력 차단은 유지하면서 메모장으로 직접 전환합니다.</summary>
    public bool OpenFromQuickSlot()
    {
        if (!IsReady || DialogueSystem.AnyDialogueOpen || OpeningSequence.IsRunning ||
            DialogueHistoryView.IsBlocking || RockClimbingBoard.IsTransitioning || MapTransitionManager.IsTravelInProgress) return false;
        ApplyOpen(true);
        return true;
    }

    void ApplyOpen(bool value)
    {
        if (isOpen == value) return;
        isOpen = value;
        dragging = false;
        if (!value) { FinishRevealAnimations(); ResetIncompleteCircleDraws(); }
        blockedFrame = Time.frameCount;
        canvas.gameObject.SetActive(value);
        foreach (var detail in details) detail.gameObject.SetActive(false);
        if (value)
        {
            paper.anchoredPosition = Vector2.zero;
            paper.localScale = Vector3.one * zoom;
            Refresh();
            ResetIncompleteCircleDraws();
        }
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = position;
        return rt;
    }

    TextMeshProUGUI Label(string name, Transform parent, Vector2 size, Vector2 position, float fontSize)
    {
        var t = Rect(name, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSize = fontSize; t.color = new Color(0.15f, 0.12f, 0.04f);
        t.raycastTarget = false; t.richText = false;
        return t;
    }

    void ConnectTopics(Transform parent, int from, int to, bool aroundTitle = false)
    {
        Vector2 start = paper.InverseTransformPoint(circles[from].position);
        Vector2 end = paper.InverseTransformPoint(circles[to].position);
        if (aroundTitle)
        {
            // 위로 가는 선은 아래쪽 원의 제목과 개수를 피해 원의 왼쪽 위에서 이어집니다.
            var connection = Rect("TopicConnection " + (from + 1) + "-" + (to + 1), parent, Vector2.zero, Vector2.zero);
            Vector2 lowerCorner = start + new Vector2(-110, 110);
            Vector2 upperCorner = end + new Vector2(-110, -110);
            Vector2 lowerEdge = start + new Vector2(-1, 1).normalized * (circles[from].rect.width * 62f / 128f);
            Vector2 upperEdge = end + new Vector2(-1, -1).normalized * (circles[to].rect.width * 62f / 128f);
            ConnectionSegment("Lower", connection, lowerEdge, lowerCorner);
            ConnectionSegment("Middle", connection, lowerCorner, upperCorner);
            ConnectionSegment("Upper", connection, upperCorner, upperEdge);
            return;
        }
        Vector2 direction = (end - start).normalized;
        // 선은 원의 테두리까지만 이어서 원 안과 글씨 위를 지나가지 않게 합니다.
        start += direction * (circles[from].rect.width * 62f / 128f);
        end -= direction * (circles[to].rect.width * 62f / 128f);
        ConnectionSegment("TopicConnection " + (from + 1) + "-" + (to + 1), parent, start, end);
    }

    void ConnectionSegment(string name, Transform parent, Vector2 start, Vector2 end)
    {
        Vector2 direction = (end - start).normalized;
        var line = Rect(name, parent,
            new Vector2(Vector2.Distance(start, end), 3f), (start + end) * .5f);
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        var image = line.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(.15f, .12f, .04f, .75f);
        image.raycastTarget = false;
    }

    int TopicNumber(int index) => topics[index].number > 0 ? topics[index].number : index + 1;

    void ApplyDefaultNoteTitles()
    {
        // 저장 키와 원의 위치는 유지하고, 옛 5번을 표시 번호 9번 역사로 교체합니다.
        var defaults = CreateDefaultTopics();
        for (int i = 0; i < topics.Length && i < defaults.Length; i++)
        {
            if (i == NotebookProgress.HistoryTopicIndex)
            {
                topics[i].number = defaults[i].number;
                topics[i].title = defaults[i].title;
            }
            if ((i == 5 || i == NotebookProgress.HistoryTopicIndex) && topics[i].notes.Length < defaults[i].notes.Length)
            {
                int existingCount = topics[i].notes.Length;
                System.Array.Resize(ref topics[i].notes, defaults[i].notes.Length);
                for (int j = existingCount; j < topics[i].notes.Length; j++)
                    topics[i].notes[j] = defaults[i].notes[j];
            }
            for (int j = 0; j < topics[i].notes.Length && j < defaults[i].notes.Length; j++)
                if (string.IsNullOrWhiteSpace(topics[i].notes[j].title))
                    topics[i].notes[j].title = defaults[i].notes[j].title;
        }
    }

    void Build()
    {
        var root = Rect("NotebookCanvas", transform, Vector2.zero, Vector2.zero);
        // Root canvas uses screen coordinates, independent of the existing dialogue canvas.
        root.SetParent(null, false);
        SceneManager.MoveGameObjectToScene(root.gameObject, gameObject.scene);
        canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 31000;
        var scaler = root.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        root.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        viewport = root;
        paper = Rect("NotebookPaper", viewport, Vector2.zero, Vector2.zero);
        paper.anchorMin = -Vector2.one;
        paper.anchorMax = Vector2.one * 2f;
        var background = paper.gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = new Color(1f, 0.91f, 0.49f, 1f);
        var ruleColor = new Color(0.82f, 0.32f, 0.06f, 0.27f);
        const int rowCount = 48;
        for (int row = 1; row < rowCount; row++)
        {
            float height = (float)row / rowCount;
            var line = Rect("PaperRule", paper, Vector2.zero, Vector2.zero);
            line.anchorMin = new Vector2(0f, height);
            line.anchorMax = new Vector2(1f, height);
            line.sizeDelta = new Vector2(0f, 1.5f);
            var rule = line.gameObject.AddComponent<UnityEngine.UI.Image>();
            rule.color = ruleColor;
            rule.raycastTarget = false;
        }

        var margin = Rect("PaperMargin", paper, Vector2.zero, Vector2.zero);
        margin.anchorMin = new Vector2(0.3767f, 0f);
        margin.anchorMax = new Vector2(0.3767f, 1f);
        margin.sizeDelta = new Vector2(2f, 0f);
        var marginRule = margin.gameObject.AddComponent<UnityEngine.UI.Image>();
        marginRule.color = new Color(0.82f, 0.32f, 0.06f, 0.45f);
        marginRule.raycastTarget = false;
        var title = Label("Title", root, new Vector2(500, 55), new Vector2(0, 292), 32);
        title.text = "메모장"; title.alignment = TextAlignmentOptions.Center;
        var help = Label("Help", root, new Vector2(1140, 42), new Vector2(0, -302), 18);
        help.text = "좌클릭으로 끌어 이동  ·  휠로 확대/축소  ·  원에 마우스를 올려 내용 확인  ·  C키로 닫기";
        help.alignment = TextAlignmentOptions.Center;
        circleTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float radius = new Vector2(x - 63.5f, y - 63.5f).magnitude;
                pixels[y * 128 + x] = radius <= 62 && radius >= 58 ? new Color(0.15f, 0.12f, 0.04f) : Color.clear;
            }
        circleTexture.SetPixels(pixels); circleTexture.Apply();
        circleSprite = Sprite.Create(circleTexture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128);
        topicNodes = new RectTransform[topics.Length];
        circles = new RectTransform[topics.Length];
        circleImages = new UnityEngine.UI.Image[topics.Length];
        circleDrawTimes = new float[topics.Length];
        details = new RectTransform[topics.Length];
        counters = new TextMeshProUGUI[topics.Length];
        labels = new TextMeshProUGUI[topics.Length][];
        cards = new RectTransform[topics.Length][];
        unreadBadges = new GameObject[topics.Length];
        revealTimes = new float[topics.Length][];
        var anchors = new[] {
            new Vector2(.5f, .5f),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(.22f, .5f), new Vector2(.5f, .5f),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f)
        };
        // 연결선은 원과 설명 카드보다 뒤에 표시하고 종이와 함께 이동합니다.
        connections = Rect("TopicConnections", paper, Vector2.zero, Vector2.zero);
        for (int i = 0; i < topics.Length; i++)
        {
            var node = Rect("NoteTopic " + TopicNumber(i), paper, Vector2.zero, Vector2.zero);
            topicNodes[i] = node;
            node.anchorMin = node.anchorMax = anchors[i];
            if (i == 1) node.anchoredPosition = new Vector2(450, 0);
            else if (i == 2) node.anchoredPosition = new Vector2(-450, 500);
            else if (i == 3) node.anchoredPosition = new Vector2(900, 0);
            else if (i == 5) node.anchoredPosition = new Vector2(0, 500);
            else if (i == 6) node.anchoredPosition = new Vector2(450, 500);
            else if (i == 7) node.anchoredPosition = new Vector2(-450, 0);
            float titleWidth = i == 2 || i == 4 ? 480f : 400f;
            var heading = Label("TopicTitle", node, new Vector2(titleWidth, 76), new Vector2(0, 164), 26);
            heading.text = topics[i].title;
            heading.alignment = TextAlignmentOptions.Center;
            circles[i] = Rect("NoteCircle", node, new Vector2(112, 112), Vector2.zero);
            var image = circles[i].gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = circleSprite;
            image.type = UnityEngine.UI.Image.Type.Filled;
            image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            image.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = 0f;
            circleImages[i] = image;
            image.raycastTarget = false;
            if (i == 0)
            {
                var islandIcon = Rect("DokdoIcon", circles[i], new Vector2(100, 100), Vector2.zero)
                    .gameObject.AddComponent<UnityEngine.UI.Image>();
                islandIcon.sprite = Resources.Load<Sprite>("Notebook/Dokdo");
                islandIcon.preserveAspect = true;
                islandIcon.raycastTarget = false;
                islandIcon.gameObject.SetActive(showDokdoIcon);
            }
            unreadBadges[i] = NotebookNoticeBadge.Create(circles[i], font, 30f);
            counters[i] = Label("KnownCount", node, new Vector2(130, 46), new Vector2(0, 88), 27);
            counters[i].alignment = TextAlignmentOptions.Center;
            details[i] = Rect("NoteDetails", node, Vector2.zero, Vector2.zero);
            labels[i] = new TextMeshProUGUI[topics[i].notes.Length];
            cards[i] = new RectTransform[topics[i].notes.Length];
            revealTimes[i] = new float[topics[i].notes.Length];
            for (int j = 0; j < labels[i].Length; j++)
            {
                var card = Rect("NoteCard " + (j + 1), details[i], new Vector2(294, 186), Vector2.zero);
                // 같은 주제의 설명은 원 양옆에 놓고 긴 글은 아래로 늘립니다.
                card.pivot = new Vector2(.5f, 1f);
                var cardImage = card.gameObject.AddComponent<UnityEngine.UI.Image>();
                cardImage.color = CardColor;
                cardImage.raycastTarget = false;
                cards[i][j] = card;
                var label = Label("Note " + (j + 1), card, Vector2.zero, Vector2.zero, 21);
                label.richText = true;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12, 10);
                label.rectTransform.offsetMax = new Vector2(-12, -10);
                labels[i][j] = label;
                revealTimes[i][j] = -1f;
            }
        }
        foreach (var link in TopicLinks)
            ConnectTopics(connections, link.x, link.y, link.x == 7 && link.y == 2 || link.x == 0 && link.y == 5);
        Refresh();
        paper.localScale = Vector3.one * zoom;
        foreach (var detail in details) detail.gameObject.SetActive(false);
        canvas.gameObject.SetActive(false);
    }

    void Refresh()
    {
        if (counters == null) return;
        for (int i = 0; i < topics.Length; i++)
        {
            for (int j = 0; j < topics[i].notes.Length; j++)
            {
                topics[i].notes[j].unlocked = NotebookProgress.IsUnlocked(i, j);
                topics[i].notes[j].additionalUnlocked = NotebookProgress.IsUnlocked(i, j, true);
            }
            topicNodes[i].gameObject.SetActive(topics[i].KnownCount > 0);
            if (topics[i].KnownCount == 0) circleDrawTimes[i] = 0f;
            circleImages[i].fillAmount = NotebookProgress.IsTopicDrawn(i) ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(circleDrawTimes[i] / CircleDrawDuration));
            unreadBadges[i].SetActive(NotebookProgress.TopicHasUnread(i));
            counters[i].text = topics[i].KnownCount + " / " + topics[i].notes.Length;
            var nextTop = new[] { 56f, 56f };
            for (int j = 0; j < topics[i].notes.Length; j++)
            {
                var note = topics[i].notes[j];
                bool revealed = note.unlocked && !NotebookProgress.IsUnread(i, j) && !string.IsNullOrEmpty(note.description);
                string text = revealed ? note.description : "???\n아직 알아내지 못하였다.";
                if (revealed && !string.IsNullOrEmpty(note.title))
                    text = "<b><size=24>" + note.title + "</size></b>\n\n" + text;
                if (note.unlocked && !NotebookProgress.IsUnread(i, j) && !string.IsNullOrEmpty(note.additionalDescription))
                    text += "\n\n" + (note.additionalUnlocked && !NotebookProgress.IsUnread(i, j, true) ? note.additionalDescription : "???");
                var label = labels[i][j];
                label.text = text;
                var card = cards[i][j];
                float height = Mathf.Max(186f, label.GetPreferredValues(text, card.sizeDelta.x - 24f, Mathf.Infinity).y + 20f);
                card.sizeDelta = new Vector2(card.sizeDelta.x, height);
                int side = j % 2;
                card.anchoredPosition = new Vector2(side == 0 ? -224f : 224f, nextTop[side]);
                nextTop[side] -= height + 16f;
            }
        }
        foreach (var link in TopicLinks)
        {
            var line = connections.Find("TopicConnection " + (link.x + 1) + "-" + (link.y + 1));
            line.gameObject.SetActive(topicNodes[link.x].gameObject.activeSelf && topicNodes[link.y].gameObject.activeSelf);
        }
    }

    void OnDisable()
    {
        FinishRevealAnimations();
        ResetIncompleteCircleDraws();
        isOpen = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
        if (current == this) current = null;
    }
    void OnDestroy()
    {
        NotebookProgress.Changed -= Refresh;
        NotebookProgress.NotificationsCleared -= ResetCircleDrawAnimations;
        if (canvas != null) Destroy(canvas.gameObject);
        if (circleSprite != null) Destroy(circleSprite);
        if (circleTexture != null) Destroy(circleTexture);
    }
}
