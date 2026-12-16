using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// experiment: 타이틀에서 새 게임을 선택했을 때만 실행합니다.
public sealed class OpeningSequence : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public string speaker;
        [TextArea(2, 5)] public string text;
        public Line(string who, string words) { speaker = who; text = words; }
    }
    [SerializeField] GameObject dialoguePrefab;
    [SerializeField] string schoolScene = "Assets/Scenes/StartingSchoolScene.unity";
    [SerializeField] string mainScene = "Assets/Scenes/MainGameScene.unity";
    [Min(0.01f)] [SerializeField] float fadeSeconds = 1f;
    [Min(0f)] [SerializeField] float nightHoldSeconds = 1f;
    [Header("독도 도착 시 플레이어 자세")]
    [SerializeField] Sprite islandLyingSprite;
    [SerializeField] Sprite islandSittingSprite;
    [Min(0f)] [SerializeField] float islandLyingHoldSeconds = 0.5f;
    PlayerSpriteAnimation islandPlayerAnimation;
    [SerializeField] Line[] schoolLines = {
        new Line("선생님", "내일은 독도 쪽지시험을 하는 날이에요"),
        new Line("선생님", "다들 공부해서 오도록 해요"),
        new Line("플레이어", "(벌써 내일이 쪽지시험 날이라니)"),
        new Line("플레이어", "(아직 공부를 시작하지도 않았는데)"),
        new Line("플레이어", "(오늘은 학교에 남아서 공부를 해야겠어)"),
        new Line("선생님", "오늘 수업은 여기까지예요. 내일 봐요.")
    };
    [SerializeField] Line[] islandLines = {
        new Line("플레이어", "으..... 여긴 어디지?"),
        new Line("플레이어", "여긴 섬? 역사시간에 배운 독도와 비슷하게 생겼는데?"),
        new Line("플레이어", "일단 사람을 찾아야겠어"),
        new Line("", "ESC를 눌러 저장 및 불러오기를 할 수 있습니다."),
        new Line("", "z를 눌러 상호작용할 수 있습니다")
    };
    public static bool IsRunning { get; private set; }
    Image black;
    GameObject namePanel;
    TMP_InputField input;
    TMP_Text validation;
    bool nameConfirmed;
    Canvas overlay;
    static OpeningSequence instance;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    public static void BeginNewGame()
    {
        if (IsRunning) return;
        if (instance == null) { Debug.LogError("OpeningSequence가 시작 씬에 연결되지 않았습니다."); return; }
        instance.StartCoroutine(instance.Run());
    }
    IEnumerator Run()
    {
        if (dialoguePrefab == null || !Application.CanStreamedLevelBeLoaded(schoolScene) || !Application.CanStreamedLevelBeLoaded(mainScene))
        { Debug.LogError("시작 연출의 대화창 또는 빌드 씬 연결을 확인해주세요."); yield break; }
        GameSessionManager.Instance?.BeginNewGameSession();
        IsRunning = true;
        PlayTimeManager.Instance?.SetPaused("OpeningSequence", true);
        BuildOverlay();
        namePanel.SetActive(false);
        yield return Fade(0, 1);
        PlayerIdentity.SetName(null);
        input.text = "";
        validation.text = "";
        nameConfirmed = false;
        namePanel.SetActive(true);
        // 이름을 쓰는 동안 메뉴의 Z/Space 확인 이벤트를 전달하지 않습니다.
        // TMP의 문자 입력과 Enter 제출, 마우스 버튼 클릭은 그대로 사용합니다.
        var nameEventSystem = EventSystem.current;
        bool navigationWasEnabled = nameEventSystem != null && nameEventSystem.sendNavigationEvents;
        if (nameEventSystem != null) nameEventSystem.sendNavigationEvents = false;
        try
        {
            input.Select(); input.ActivateInputField();
            while (!nameConfirmed) yield return null;
        }
        finally
        {
            if (nameEventSystem != null) nameEventSystem.sendNavigationEvents = navigationWasEnabled;
        }
        namePanel.SetActive(false);
        yield return SceneLoadingScreen.Load(schoolScene, waitForSetup: true);
        yield return null;
        var dialogue = EnsureDialogue();
        if (dialogue != null) SceneLoadingScreen.SetupComplete();
        while (SceneLoadingScreen.Busy) yield return null;
        if (dialogue == null) { FinishOpening(); yield break; }
        yield return Fade(1, 0);
        yield return Speak(dialogue, schoolLines);
        // 수업이 끝나면 완전히 암전된 동안에만 교실 구성을 교체합니다.
        yield return Fade(0, 1);
        SchoolSleepSequence schoolEnding = null;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            schoolEnding = root.GetComponentInChildren<SchoolSleepSequence>(true);
            if (schoolEnding != null) break;
        }
        if (schoolEnding != null && schoolEnding.PrepareSleepingClassroom())
        {
            yield return new WaitForSecondsRealtime(.2f);
            yield return Fade(1, schoolEnding.NightDarkness);
            yield return schoolEnding.ShowSleeping(Fade(schoolEnding.NightDarkness, 1));
        }
        else
        {
            Debug.LogError("학교씬의 SchoolSleepSequence 연결을 확인하세요.");
            yield return new WaitForSecondsRealtime(nightHoldSeconds);
        }
        yield return SceneLoadingScreen.Load(mainScene, waitForSetup: true);
        yield return null;
        dialogue = EnsureDialogue();
        if (dialogue != null) SceneLoadingScreen.SetupComplete();
        while (SceneLoadingScreen.Busy) yield return null;
        if (dialogue == null) { FinishOpening(); yield break; }
        yield return ShowIslandArrival(dialogue);
        FinishOpening();
    }

    void FinishOpening()
    {
        DialogueHistoryView.ClearConversation();
        IsRunning = false;
        PlayTimeManager.Instance?.SetPaused("OpeningSequence", false);
        if (overlay != null) Destroy(overlay.gameObject);
    }

    /// <summary>학교에서 독도로 처음 도착한 경우에만 누운 자세 → 앉은 대화 → 일반 자세로 전환합니다.</summary>
    IEnumerator ShowIslandArrival(DialogueSystem dialogue)
    {
        var session = GameSessionManager.Instance;
        bool playIntroduction = session == null || session.ShouldPlayMainGameIntroduction;
        if (playIntroduction)
        {
            foreach (var move in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (move.gameObject.scene == SceneManager.GetActiveScene())
                {
                    islandPlayerAnimation = move.GetComponent<PlayerSpriteAnimation>();
                    break;
                }
        }
        try
        {
            if (playIntroduction) islandPlayerAnimation?.SetPoseOverride(islandLyingSprite);
            yield return Fade(1, 0);
            if (playIntroduction)
            {
                yield return new WaitForSecondsRealtime(islandLyingHoldSeconds);
                islandPlayerAnimation?.SetPoseOverride(islandSittingSprite);
                yield return Speak(dialogue, islandLines);
                session?.CompleteMainGameIntroduction();
            }
        }
        finally
        {
            // 연출이 취소되거나 종료돼도 일반 플레이어 자세를 복원합니다.
            islandPlayerAnimation?.ClearPoseOverride();
            islandPlayerAnimation = null;
        }
    }
    DialogueSystem EnsureDialogue()
    {
        if (EventSystem.current == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var found = root.GetComponentInChildren<DialogueSystem>(true);
            if (found != null) return found;
        }
        return Instantiate(dialoguePrefab).GetComponent<DialogueSystem>();
    }
    IEnumerator Speak(DialogueSystem dialogue, Line[] lines)
    {
        foreach (var line in lines)
        {
            while (dialogue.IsOpen) yield return null;
            bool completed = false;
            if (!dialogue.ShowConversation(line.speaker, new[] { line.text }, () => completed = true,
                line.speaker == "플레이어", true))
            { Debug.LogError("시작 대화를 표시할 수 없습니다."); yield break; }
            while (!completed) yield return null;
            // 다음 대사에 같은 확인 입력이 전달되지 않도록 한 프레임 분리합니다.
            yield return null;
        }
    }
    IEnumerator Fade(float from, float to)
    {
        black.raycastTarget = true;
        for (float elapsed = 0; elapsed < fadeSeconds; elapsed += Time.unscaledDeltaTime)
        {
            black.color = new Color(0, 0, 0, Mathf.Lerp(from, to, elapsed / fadeSeconds));
            yield return null;
        }
        black.color = new Color(0, 0, 0, to);
        black.raycastTarget = to > 0;
    }
    void ConfirmName()
    {
        var value = input.text.Trim();
        if (string.IsNullOrWhiteSpace(value)) { validation.text = "이름을 입력해주세요."; input.ActivateInputField(); return; }
        PlayerIdentity.SetName(value);
        nameConfirmed = true;
    }
    void BuildOverlay()
    {
        var go = new GameObject("OpeningOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        overlay = go.GetComponent<Canvas>(); overlay.renderMode = RenderMode.ScreenSpaceOverlay; overlay.sortingOrder = 32000;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1366, 768);
        black = Rect("Black", go.transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        black.rectTransform.anchorMin = Vector2.zero; black.rectTransform.anchorMax = Vector2.one;
        black.color = new Color(0,0,0,0);
        namePanel = Rect("NameEntry", go.transform, new Vector2(1000, 340), Vector2.zero).gameObject;
        var title = Text("Prompt", namePanel.transform, "오늘 독도에 대해 공부할 학생의 이름을 입력해주세요", new Vector2(1000, 80), new Vector2(0, 110)); title.fontSize = 30;
        var field = Rect("NameInput", namePanel.transform, new Vector2(500, 70), Vector2.zero);
        field.gameObject.AddComponent<Image>().color = new Color(.94f,.94f,.9f,1);
        input = field.gameObject.AddComponent<TMP_InputField>(); input.characterLimit = 16; input.richText = false; input.lineType = TMP_InputField.LineType.SingleLine;
        var viewport = Rect("Viewport", field, new Vector2(460, 60), Vector2.zero);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value = Text("Text", viewport, "", new Vector2(460,60), Vector2.zero); value.color = Color.black; value.richText = false;
        var placeholder = Text("Placeholder", viewport, "이름 입력 (최대 16자)", new Vector2(460,60), Vector2.zero); placeholder.color = Color.gray;
        input.textViewport = viewport; input.textComponent = value; input.placeholder = placeholder;
        input.onSubmit.AddListener(_ => ConfirmName());
        var button = Rect("Confirm", namePanel.transform, new Vector2(180, 60), new Vector2(0,-100));
        button.gameObject.AddComponent<Image>().color = new Color(.25f,.3f,.4f,1);
        button.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(ConfirmName);
        Text("Label", button, "확인", new Vector2(180,60), Vector2.zero);
        validation = Text("Validation", namePanel.transform, "", new Vector2(700,40), new Vector2(0,-160)); validation.fontSize = 22;
    }
    static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false); rect.sizeDelta=size; rect.anchoredPosition=position; return rect;
    }
    TextMeshProUGUI Text(string name, Transform parent, string words, Vector2 size, Vector2 position)
    {
        var text = Rect(name,parent,size,position).gameObject.AddComponent<TextMeshProUGUI>();
        var sample = dialoguePrefab.GetComponentInChildren<TextMeshProUGUI>(true);
        text.font = sample.font; text.fontSharedMaterial = sample.font.material;
        text.text=words; text.fontSize=28; text.color=Color.white; text.alignment=TextAlignmentOptions.Center; text.raycastTarget=false;
        return text;
    }
    void OnDestroy()
    {
        if (instance != this) return;
        islandPlayerAnimation?.ClearPoseOverride();
        instance = null;
        IsRunning = false;
        PlayTimeManager.Instance?.SetPaused("OpeningSequence", false);
    }
}
