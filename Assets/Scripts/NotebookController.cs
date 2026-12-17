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
        public bool unlocked;
    }

    [SerializeField] string openingSpeaker = "플레이어";
    [TextArea] [SerializeField] string openingLine = "어 여긴 독도?!";
    [SerializeField] Note[] notes = {
        new Note { title = "아마도 독도?", description = "일어나 보니 어떤 섬에 있다.\n오늘 학교에서 배운 ‘독도’랑 같은데..." },
        new Note(), new Note(), new Note()
    };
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
    public int KnownCount { get { int n = 0; foreach (var note in notes) if (note.unlocked) n++; return n; } }
    bool isOpen, introRunning;
    Canvas canvas;
    RectTransform circle, details;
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
        if (scene.path != "Assets/Scenes/a.unity" && !MapTransitionManager.IsTimePeriodScene(scene.path)) return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<NotebookController>(true) != null) return;
        var owner = new GameObject("Notebook");
        SceneManager.MoveGameObjectToScene(owner, scene);
        owner.AddComponent<NotebookController>();
    }

    void Awake() { current = this; introRunning = gameObject.scene.path == "Assets/Scenes/a.unity"; }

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
        if (MapTransitionManager.IsTimePeriodScene(gameObject.scene.path))
        {
            // 메인씬의 기존 도착 연출을 유지하고 메모장용 시작 대사는 다시 출력하지 않습니다.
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
        if (canvas == null || ActionQuickSlotController.IsBlocking) return;
        if (blockedFrame != Time.frameCount && (GameplayInput.NotebookPressed || (isOpen && GameplayInput.MenuPressed)))
        {
            // The two modal windows cannot compete for the same dialogue inputs.
            if (DialogueHistoryView.IsBlocking && !isOpen) return;
            SetOpen(!isOpen);
        }
        if (!isOpen) return;
        Vector2 local;
        bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(circle, GameplayInput.PointerPosition, null, out local)
            && local.sqrMagnitude <= Mathf.Pow(circle.rect.width * 0.5f, 2f);
        details.gameObject.SetActive(inside);
    }

    public void SetOpen(bool value)
    {
        if (canvas == null || ActionQuickSlotController.IsBlocking) return;
        if (value && (!IsReady || DialogueSystem.AnyDialogueOpen || OpeningSequence.IsRunning ||
            DialogueHistoryView.IsBlocking || MapTransitionManager.IsTravelInProgress)) return;
        ApplyOpen(value);
    }

    /// <summary>퀵슬롯을 닫은 프레임의 입력 차단은 유지하면서 메모장으로 직접 전환합니다.</summary>
    public bool OpenFromQuickSlot()
    {
        if (!IsReady || DialogueSystem.AnyDialogueOpen || OpeningSequence.IsRunning ||
            DialogueHistoryView.IsBlocking || MapTransitionManager.IsTravelInProgress) return false;
        ApplyOpen(true);
        return true;
    }

    void ApplyOpen(bool value)
    {
        if (isOpen == value) return;
        isOpen = value;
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
        var background = root.gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = new Color(1f, 0.91f, 0.49f, 1f);
        var title = Label("Title", root, new Vector2(500, 55), new Vector2(0, 292), 32);
        title.text = "메모장"; title.alignment = TextAlignmentOptions.Center;
        var help = Label("Help", root, new Vector2(900, 42), new Vector2(0, -302), 20);
        help.text = "원에 마우스를 올려 내용 확인  ·  N / 메뉴 키로 닫기";
        help.alignment = TextAlignmentOptions.Center;
        circle = Rect("NoteCircle", root, new Vector2(112, 112), Vector2.zero);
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
        counter = Label("KnownCount", root, new Vector2(130, 46), new Vector2(0, 88), 27);
        counter.alignment = TextAlignmentOptions.Center;
        details = Rect("NoteDetails", root, Vector2.zero, Vector2.zero);
        labels = new TextMeshProUGUI[4];
        var positions = new[] { new Vector2(-212, 96), new Vector2(212, 96), new Vector2(-212, -110), new Vector2(212, -110) };
        for (int i = 0; i < labels.Length; i++)
        {
            // 메모별 이미지 대신 반투명 사각형을 사용하고, 글자는 그 위에 표시합니다.
            var card = Rect("NoteCard " + (i + 1), details, new Vector2(294, 186), positions[i]);
            var cardImage = card.gameObject.AddComponent<UnityEngine.UI.Image>();
            cardImage.color = new Color(1f, 1f, 1f, 0.35f);
            cardImage.raycastTarget = false;
            labels[i] = Label("Note " + (i + 1), card, new Vector2(270, 170), Vector2.zero, 21);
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
