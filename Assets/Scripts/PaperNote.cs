using TMPro;
using UnityEngine;

public sealed class PaperNote : MonoBehaviour
{
    [TextArea(4, 10)] [SerializeField] string noteText = "경비대가 보관 중인 책 가운데 우산도의 역사에 관한 기록이 있다고 한다.\n그 기록은 우리의 주장에 걸림돌이 될 것이다.\n반드시 찾아내어 바다에 버려라.\n누구에게도 들켜서는 안 된다.";
    [TextArea(2, 5)] [SerializeField] string thought = "이건…! 나쁜 어부들이 남획만 하러 온 건 아니었어. 이 사실을 촌장님께 알려야 해.";
    [SerializeField] string pickupId;
    [SerializeField] Sprite noteBackground;
    bool collected;
    static PaperNote active;
    public static bool IsBlocking => active != null;
    DialogueSystem dialogue;
    Move reader;
    GameObject screen;
    bool reading;
    RectTransform continueArrow;
    int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => active = null;
    void Awake()
    {
        if (string.IsNullOrEmpty(pickupId)) pickupId = "paper:" + gameObject.scene.path + ":" + transform.position.ToString("R");
        var collider = GetComponent<BoxCollider2D>();
        if (collider != null) collider.isTrigger = true;
    }
    void OnEnable() { TrashCollection.Changed += RestoreCollection; RestoreCollection(); }
    void RestoreCollection()
    {
        if (!collected && Application.isPlaying && TrashCollection.Contains(pickupId))
        {
            RatPuzzleManager.GetOrCreateFor(gameObject).SetPaperCheckpoint(transform.position);
            HideWorldPaper();
            Destroy(gameObject);
        }
    }
    void HideWorldPaper()
    {
        foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true)) renderer.enabled = false;
        foreach (var collider in GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
    }
    public bool TryRead(Move player)
    {
        if (collected || TrashCollection.Contains(pickupId) || IsBlocking || player == null) return false;
        dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue == null || dialogue.IsOpen) return false;
        reader = player;
        reader.SetDialogueInputBlocked(true);
        active = this;
        reading = true;
        openedFrame = Time.frameCount;
        BuildPage();
        InteractionSparkle.MarkInteracted(gameObject);
        collected = true;
        TrashCollection.Collect(pickupId);
        HideWorldPaper();
        var puzzle = RatPuzzleManager.GetOrCreateFor(gameObject);
        puzzle.SetPaperCheckpoint(transform.position);
        puzzle.ResetPuzzle(false);
        return true;
    }
    void Update()
    {
        if (!reading || Time.frameCount <= openedFrame) return;
        if (continueArrow != null)
            continueArrow.anchoredPosition = new Vector2(-58, 46 + Mathf.Sin(Time.unscaledTime * 4f) * 2f);
        if (GameplayInput.DialoguePressed || GameplayInput.ConfirmPressed)
            ShowThought();
    }
    void ShowThought()
    {
        reading = false;
        if (screen != null) { screen.SetActive(false); Destroy(screen); }
        if (!dialogue.ShowConversation("플레이어", new[] { thought }, Release, true)) Release();
    }
    void Release()
    {
        reading = false;
        if (screen != null) { screen.SetActive(false); Destroy(screen); }
        if (reader != null) reader.SetDialogueInputBlocked(false);
        reader = null;
        if (active == this) active = null;
        if (collected && Application.isPlaying) Destroy(gameObject);
    }
    void BuildPage()
    {
        screen = new GameObject("PaperNoteCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(screen, gameObject.scene);
        var canvas = screen.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20000;
        var scaler = screen.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1366, 768); scaler.matchWidthOrHeight = .5f;
        var page = new GameObject("A4Page", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
        page.SetParent(screen.transform, false); page.anchorMin = page.anchorMax = new Vector2(.5f,.5f); page.sizeDelta = new Vector2(420,594);
        var background = page.GetComponent<UnityEngine.UI.Image>();
        if (noteBackground == null) noteBackground = Resources.Load<Sprite>("PaperNoteBackground");
        background.sprite = noteBackground;
        var paperMaterial = Resources.Load<Material>("PaperNoteBackgroundMaterial");
        if (paperMaterial != null) background.material = paperMaterial;
        background.color = Color.white;
        background.preserveAspect = false;
        var text = new GameObject("NoteText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(page,false); text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(52,68); text.rectTransform.offsetMax = new Vector2(-52,-60);
        foreach (var sample in dialogue.GetComponentsInChildren<TMP_Text>(true))
            if(sample.font != null) { text.font = sample.font; text.fontSharedMaterial = sample.font.material; break; }
        text.color = Color.black; text.fontSize = 26; text.enableAutoSizing = true; text.fontSizeMin = 18; text.fontSizeMax = 26;
        text.textWrappingMode = TextWrappingModes.Normal; text.alignment = TextAlignmentOptions.TopLeft; text.richText = false;
        text.raycastTarget = false; text.text = noteText;
        var arrow = new GameObject("ContinueArrow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        continueArrow = (RectTransform)arrow.transform;
        continueArrow.SetParent(page, false);
        continueArrow.anchorMin = continueArrow.anchorMax = new Vector2(1, 0);
        continueArrow.anchoredPosition = new Vector2(-58, 46);
        continueArrow.sizeDelta = new Vector2(26, 20);
        var image = arrow.GetComponent<UnityEngine.UI.Image>();
        image.sprite = dialogue.ContinueArrowSprite;
        image.preserveAspect = true;
        image.color = Color.black;
        image.raycastTarget = false;
    }
    void OnDisable() { TrashCollection.Changed -= RestoreCollection; if (active == this) Release(); }
}
