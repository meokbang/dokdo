using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Each supported scene owns its own notebook UI.
[DefaultExecutionOrder(-300)]
public class NotebookController : MonoBehaviour
{
    [System.Serializable]
    public class Note
    {
        public string title;
        [TextArea(2, 6)] public string description;
        public bool unlocked;
    }

    [SerializeField] string openingSpeaker = "플레이어";
    [TextArea] [SerializeField] string openingLine = "어 여긴 독도?!";
    [SerializeField] Note[] notes = {
        new Note { title = "아마도 독도?", description = "일어나 보니 어떤 섬에 있다.\n오늘 학교에서 배운 ‘독도’랑 같은데..." },
        new Note(), new Note(), new Note()
    };
    const string PrototypeScenePath = "Assets/Scenes/a.unity";
    const string MainScenePath = "Assets/Scenes/MainGameScene.unity";
    const string TestScenePath = "Assets/Scenes/b.unity";

    static NotebookController current;
    static int blockedFrame = -1;
    public static bool IsBlocking => (current != null && current.isOpen) || blockedFrame == Time.frameCount;
    public static bool BlocksPlayer => IsBlocking || (current != null && current.introRunning);
    public bool IsOpen => isOpen;
    public int KnownCount { get { int n = 0; foreach (var note in notes) if (note.unlocked) n++; return n; } }
    bool isOpen, introRunning;
    Canvas canvas;
    RectTransform viewport, paper, circle, details;
    bool dragging;
    Vector2 previousPointer;
    TextMeshProUGUI counter;
    TextMeshProUGUI[] labels;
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
        if (scene.path != PrototypeScenePath && scene.path != MainScenePath && scene.path != TestScenePath) return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<NotebookController>(true) != null) return;
        var owner = new GameObject("Notebook");
        SceneManager.MoveGameObjectToScene(owner, scene);
        owner.AddComponent<NotebookController>();
    }

    void Awake()
    {
        current = this;
        introRunning = gameObject.scene.path == PrototypeScenePath;
    }

    IEnumerator Start()
    {
        // Let the existing dialogue canvas finish Awake before using its typewriter UI.
        yield return null;
        dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null)
        {
            Debug.LogError("메모장에서 현재 씬의 DialogueSystem을 찾을 수 없습니다.", this);
            introRunning = false;
            enabled = false;
            yield break;
        }
        foreach (var text in dialogue.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (text.font != null) { font = text.font; break; }
        Build();

        if (gameObject.scene.path == MainScenePath || gameObject.scene.path == TestScenePath)
        {
            // 새 게임은 기존 섬 도착 연출이 끝난 뒤 해금합니다. 불러오기와 씬 복귀는 바로 표시합니다.
            while (OpeningSequence.IsRunning) yield return null;
            Unlock(0);
            yield break;
        }

        while (dialogue.IsOpen) yield return null;
        if (!dialogue.ShowConversation(openingSpeaker, new[] { openingLine }, FinishIntroduction, true))
        {
            introRunning = false;
            Debug.LogError("메모장 시작 대화를 열지 못했습니다.", this);
        }
    }

    void FinishIntroduction() { Unlock(0); introRunning = false; }

    public void Unlock(int index)
    {
        if (index < 0 || index >= notes.Length) return;
        notes[index].unlocked = true;
        Refresh();
    }

    void Update()
    {
        if (MenuNavigationController.IsExitConfirmationBlocking) return;
        if (canvas == null) return;
        // 같은 프레임에 갱신이 다시 호출돼도 열기/닫기 전환은 한 번만 처리합니다.
        if (GameplayInput.NotebookPressed && blockedFrame != Time.frameCount)
        {
            // The two modal windows cannot compete for the same dialogue inputs.
            if ((DialogueHistoryView.IsBlocking || RockClimbingBoard.IsTransitioning) && !isOpen) return;
            SetOpen(!isOpen);
        }
        if (!isOpen) return;
        Vector2 pointer = GameplayInput.PointerPosition;
        UpdatePan(pointer);
        bool inside = !dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(circle, pointer, null, out Vector2 local)
            && local.sqrMagnitude <= Mathf.Pow(circle.rect.width * 0.5f, 2f);
        details.gameObject.SetActive(inside);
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

        Vector2 limit = (paper.rect.size - viewport.rect.size) * 0.5f;
        paper.anchoredPosition = new Vector2(
            Mathf.Clamp(position.x, -limit.x, limit.x),
            Mathf.Clamp(position.y, -limit.y, limit.y));
    }

    public void SetOpen(bool value)
    {
        if (canvas == null) return;
        isOpen = value;
        dragging = false;
        blockedFrame = Time.frameCount;
        canvas.gameObject.SetActive(value);
        details.gameObject.SetActive(false);
        if (value) Refresh();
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
        var help = Label("Help", root, new Vector2(900, 42), new Vector2(0, -302), 20);
        help.text = "좌클릭으로 끌어 이동  ·  원에 마우스를 올려 내용 확인  ·  " + (gameObject.scene.path == MainScenePath ? "B" : "C") + "키로 닫기";
        help.alignment = TextAlignmentOptions.Center;
        circle = Rect("NoteCircle", paper, new Vector2(112, 112), Vector2.zero);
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
        var image = circle.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = circleSprite; image.raycastTarget = false;
        var islandIcon = Rect("DokdoIcon", circle, new Vector2(100, 100), Vector2.zero)
            .gameObject.AddComponent<UnityEngine.UI.Image>();
        islandIcon.sprite = Resources.Load<Sprite>("Notebook/Dokdo");
        islandIcon.preserveAspect = true;
        islandIcon.raycastTarget = false;
        counter = Label("KnownCount", paper, new Vector2(130, 46), new Vector2(0, 88), 27);
        counter.alignment = TextAlignmentOptions.Center;
        details = Rect("NoteDetails", paper, Vector2.zero, Vector2.zero);
        labels = new TextMeshProUGUI[4];
        var positions = new[] { new Vector2(-212, 96), new Vector2(212, 96), new Vector2(-212, -110), new Vector2(212, -110) };
        for (int i = 0; i < labels.Length; i++)
        {
            var panel = Rect("NoteBackground " + (i + 1), details, new Vector2(270, 170), positions[i]);
            var panelImage = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            panelImage.color = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            panelImage.raycastTarget = false;

            labels[i] = Label("Note " + (i + 1), panel, Vector2.zero, Vector2.zero, 21);
            var labelRect = labels[i].rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12, 10);
            labelRect.offsetMax = new Vector2(-12, -10);
        }
        Refresh();
        details.gameObject.SetActive(false);
        canvas.gameObject.SetActive(false);
    }

    void Refresh()
    {
        if (counter == null) return;
        counter.text = KnownCount + " / " + notes.Length;
        for (int i = 0; i < labels.Length; i++)
            labels[i].text = notes[i].unlocked ? notes[i].title + "\n" + notes[i].description : "???\n아직 알아내지 못하였다.";
    }

    void OnDisable()
    {
        isOpen = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
        if (current == this) current = null;
    }
    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        if (circleSprite != null) Destroy(circleSprite);
        if (circleTexture != null) Destroy(circleTexture);
    }
}
