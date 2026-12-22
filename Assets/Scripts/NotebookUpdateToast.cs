using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>새 메모를 배운 뒤 오른쪽 아래에서 들어왔다 나가는 수첩 알림입니다.</summary>
public sealed class NotebookUpdateToast : MonoBehaviour
{
    [SerializeField, Min(.05f)] float slideSeconds = .35f;
    [SerializeField, Min(.1f)] float holdSeconds = 2.5f;
    const float Width = 360f;
    const float Margin = 24f;
    enum Phase { Hidden, Entering, Holding, Leaving }
    Phase phase;
    float elapsed;
    bool pending;
    Canvas canvas;
    RectTransform panel;
    TMP_FontAsset font;
    static NotebookUpdateToast instance;
    static readonly Color Ink = new Color(.15f, .12f, .04f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() { instance = null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        SceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    static bool GameplayScene(Scene scene) => scene.path == StorageBookState.MainScenePath ||
        scene.path == "Assets/Scenes/a.unity" || scene.path == StorageBookState.StorageScenePath ||
        scene.path == "Assets/Scenes/ChiefHouseScene.unity";
    static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance == null && GameplayScene(scene))
            new GameObject("NotebookUpdateToast").AddComponent<NotebookUpdateToast>();
        if (instance != null && !GameplayScene(scene)) instance.Clear();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        NotebookProgress.ContentAdded += Notify;
        NotebookProgress.NotificationsCleared += Clear;
    }
    void Notify()
    {
        if (!GameplayScene(SceneManager.GetActiveScene())) return;
        // 같은 대화에서 여러 문장을 배우면 알림 한 번으로 모읍니다.
        if (phase == Phase.Hidden || phase == Phase.Leaving) pending = true;
        else if (phase == Phase.Holding) elapsed = 0f;
    }
    void Clear()
    {
        pending = false; phase = Phase.Hidden; elapsed = 0f;
        if (panel != null) panel.gameObject.SetActive(false);
    }
    bool CanPresent => GameplayScene(SceneManager.GetActiveScene()) &&
        !OpeningSequence.IsRunning && !MapTransitionManager.IsTravelInProgress &&
        (GameSessionManager.Instance == null || !GameSessionManager.Instance.IsLoading) &&
        !DialogueSystem.AnyDialogueOpen && !NotebookController.IsBlocking &&
        !ActionQuickSlotController.IsBlocking && Time.timeScale > 0f;

    void Update()
    {
        if (phase == Phase.Hidden && !pending)
        {
            if (canvas != null) canvas.enabled = false;
            return;
        }
        if (!EnsureView()) return;
        canvas.enabled = CanPresent;
        if (canvas.enabled) Advance(Time.unscaledDeltaTime);
    }
    void Advance(float deltaTime)
    {
        Vector2 shown = new Vector2(-Margin, Margin);
        Vector2 hidden = new Vector2(Width + 12f, Margin);
        if (phase == Phase.Hidden)
        {
            if (!pending) return;
            pending = false; elapsed = 0f; phase = Phase.Entering;
            panel.anchoredPosition = hidden;
            panel.gameObject.SetActive(true);
        }
        elapsed += Mathf.Max(0f, deltaTime);
        switch (phase)
        {
            case Phase.Entering:
                float entering = Mathf.Clamp01(elapsed / slideSeconds);
                panel.anchoredPosition = Vector2.Lerp(hidden, shown, 1f - Mathf.Pow(1f - entering, 3f));
                if (entering >= 1f) { phase = Phase.Holding; elapsed = 0f; }
                break;
            case Phase.Holding:
                if (elapsed >= holdSeconds) { phase = Phase.Leaving; elapsed = 0f; }
                break;
            case Phase.Leaving:
                float leaving = Mathf.Clamp01(elapsed / slideSeconds);
                panel.anchoredPosition = Vector2.Lerp(shown, hidden, leaving * leaving * leaving);
                if (leaving >= 1f)
                {
                    phase = Phase.Hidden; elapsed = 0f;
                    panel.gameObject.SetActive(false);
                }
                break;
        }
    }

    bool EnsureView()
    {
        if (panel != null) return true;
        // 현재 씬에서 이미 사용하는 한글 폰트를 그대로 사용합니다.
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                if (label.font != null) { font = label.font; break; }
            if (font != null) break;
        }
        if (font == null) return false;
        Build();
        return true;
    }
    RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = size; rect.anchoredPosition = position;
        return rect;
    }
    RectTransform Shape(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        var rect = Rect(name, parent, size, position);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color; image.raycastTarget = false;
        return rect;
    }
    void Label(string name, Transform parent, Vector2 size, Vector2 position, string text, float sizeInPixels)
    {
        var label = Rect(name, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.fontSize = sizeInPixels; label.text = text;
        label.color = Ink; label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false; label.richText = false;
    }
    void Build()
    {
        var root = Rect("NotificationCanvas", transform, Vector2.zero, Vector2.zero);
        canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 31100;
        var scaler = root.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false; group.blocksRaycasts = false;
        panel = Rect("SlidingNotebook", root, new Vector2(Width, 128), Vector2.zero);
        panel.anchorMin = panel.anchorMax = new Vector2(1, 0);
        panel.pivot = new Vector2(1, 0);
        Shape("MessageShadow", panel, new Vector2(244, 98), new Vector2(50, -3), new Color(.2f, .13f, .04f, .16f));
        var message = Shape("MessagePaper", panel, new Vector2(240, 94), new Vector2(48, 0), new Color(1f, .96f, .75f, .97f));
        Label("NewContent", message, new Vector2(214, 50), new Vector2(0, 13), "메모장에 새 내용이\n생겼습니다", 20);
        Label("OpenHint", message, new Vector2(214, 20), new Vector2(0, -30), "C키 → 행동 창 → 메모장", 14);

        Shape("NotebookShadow", panel, new Vector2(92, 112), new Vector2(-123, -3), new Color(.2f, .13f, .04f, .18f));
        var cover = Shape("NotebookCover", panel, new Vector2(90, 110), new Vector2(-126, 0), new Color(.52f, .29f, .1f));
        var paper = Shape("NotebookPaper", cover, new Vector2(82, 102), new Vector2(1, 0), new Color(1f, .91f, .49f));
        Shape("Spine", cover, new Vector2(5, 104), new Vector2(-39, 0), new Color(.67f, .35f, .1f));
        Shape("PaperMargin", paper, new Vector2(1.5f, 98), new Vector2(-23, 0), new Color(.82f, .32f, .06f, .45f));
        for (int i = 0; i < 5; i++)
            Shape("PaperRule", paper, new Vector2(76, 1.5f), new Vector2(0, 22 - i * 13), new Color(.82f, .32f, .06f, .27f));
        for (int i = 0; i < 3; i++)
            Shape("Binding", cover, new Vector2(12, 3), new Vector2(-43, 28 - i * 24), new Color(.35f, .22f, .08f));
        Label("NotebookTitle", paper, new Vector2(56, 20), new Vector2(-1, 36), "메모", 16);
        NotebookNoticeBadge.Create(paper, font, 34f).SetActive(true);
        panel.anchoredPosition = new Vector2(Width + 12f, Margin);
        panel.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        NotebookProgress.ContentAdded -= Notify;
        NotebookProgress.NotificationsCleared -= Clear;
        if (instance == this) instance = null;
    }
}
