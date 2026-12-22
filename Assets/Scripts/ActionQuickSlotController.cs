using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>C로 여는 행동 창. 해금 상태는 저장되는 촌장 퀘스트 진행도를 따릅니다.</summary>
[DefaultExecutionOrder(-400)]
public sealed class ActionQuickSlotController : MonoBehaviour
{
    public GameObject panel;
    public UnityEngine.UI.Button lookButton, noiseButton, closeButton;
    public UnityEngine.UI.Button notebookButton;
    public TMPro.TMP_Text emptyText, statusText;
    public TMPro.TMP_Text selectionText;
    int selectedSlot;
    int openedFrame;
    RectTransform wheel;
    GameObject notebookUnreadBadge;
    [Tooltip("행동창에 시간대 변경을 표시합니다.")]
    [SerializeField] bool showTimePeriodAction;
    bool timeMenuOpen, timeTransitionRunning;
    GameObject timeFadeCanvas;
    [SerializeField, Min(0.05f)] float timeFadeDuration = 0.4f;
    ButtonView lookView, rightView, notebookView;
    public bool IsTimeMenuOpen => IsOpen && timeMenuOpen;
    public bool IsTimeTransitionRunning => timeTransitionRunning;
    public int SelectedSlot => selectedSlot;
    public Move player;
    public QuestGuideController guide;
    public RatPuzzleManager puzzle;
    public Collider2D ratPuzzleArea;
    static ActionQuickSlotController current;
    static int closedFrame = -1;
    public bool IsOpen { get; private set; }
    public static bool IsBlocking => (current != null && (current.IsOpen || current.timeTransitionRunning)) || closedFrame == Time.frameCount;
    RockClimbingBoard Climb => RockClimbingBoard.ForPlayer(player);
    public bool LookUnlocked => guide != null && ChiefDialogue.Progress >= ChiefDialogue.Stage.Accepted;
    public bool NoiseUnlocked => Climb != null || ChiefDialogue.Progress >= ChiefDialogue.Stage.GlovesGiven;
    bool NotebookAvailable => notebookButton != null && NotebookController.FindFor(gameObject)?.IsReady == true;
    public bool InRatPuzzle => player != null && ratPuzzleArea != null && ratPuzzleArea.OverlapPoint(player.transform.position);
    // 퍼즐에서 사용할 수 있는 소음 행동만 표시하고 시간대 변경은 기본으로 숨깁니다.
    public bool RightActionAvailable => Climb != null || NoiseUnlocked && InRatPuzzle && puzzle != null && !puzzle.IsCatchingPlayer;
    bool RightSlotAvailable => RightActionAvailable || showTimePeriodAction;

    sealed class ButtonView
    {
        readonly TMPro.TMP_Text label;
        readonly Vector2 originalPosition, originalSize;
        readonly GameObject icon;
        public ButtonView(UnityEngine.UI.Button button)
        {
            if (button == null) return;
            label = button.transform.Find("Label")?.GetComponent<TMPro.TMP_Text>();
            icon = button.transform.Find("Icon")?.gameObject;
            if (label != null) { originalPosition = label.rectTransform.anchoredPosition; originalSize = label.rectTransform.sizeDelta; }
        }
        public void Show(string text, bool textOnly)
        {
            if (icon != null) icon.SetActive(!textOnly);
            if (label == null) return;
            label.text = text;
            label.rectTransform.anchoredPosition = textOnly ? Vector2.zero : originalPosition;
            label.rectTransform.sizeDelta = textOnly ? new Vector2(88, 36) : originalSize;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { current = null; closedFrame = -1; }

    void Awake()
    {
        current = this;
        wheel = panel.transform.Find("Window") as RectTransform;
        lookButton.onClick.AddListener(Look);
        noiseButton.onClick.AddListener(MakeNoise);
        closeButton.onClick.AddListener(Close);
        if (notebookButton != null)
        {
            notebookButton.onClick.AddListener(OpenNotebook);
            notebookUnreadBadge = NotebookNoticeBadge.Create(notebookButton.transform, selectionText != null ? selectionText.font : null);
        }
        NotebookProgress.Changed += RefreshNotebookNotice;
        RefreshNotebookNotice();
        lookView = new ButtonView(lookButton);
        rightView = new ButtonView(noiseButton);
        notebookView = new ButtonView(notebookButton);
        panel.SetActive(false);
    }

    void RefreshNotebookNotice()
    {
        if (notebookUnreadBadge != null) notebookUnreadBadge.SetActive(NotebookProgress.HasUnread && !timeMenuOpen);
    }

    void OnDestroy() { NotebookProgress.Changed -= RefreshNotebookNotice; }

    void Update()
    {
        if (timeTransitionRunning) return;
        if (IsOpen)
        {
            if (DialogueSystem.AnyDialogueOpen || MapTransitionManager.IsTravelInProgress ||
                puzzle != null && puzzle.IsCatchingPlayer) { Close(); return; }
            if (GameplayInput.QuickSlotPressed || GameplayInput.MenuPressed || GameplayInput.CancelPressed) Close();
            else
            {
                Refresh();
                HandleWheelInput();
            }
        }
        else if (GameplayInput.QuickSlotPressed && closedFrame != Time.frameCount) Open();
    }

    public void Open()
    {
        if (IsOpen || timeTransitionRunning || player == null || DialogueSystem.AnyDialogueOpen ||
            DialogueHistoryView.IsBlocking || NotebookController.IsBlocking ||
            MapTransitionManager.IsTravelInProgress || Time.timeScale == 0 ||
            puzzle != null && puzzle.IsCatchingPlayer) return;
        var board = Climb;
        if (board != null ? board.IsBusy || !player.CanControlClimbing : player.InputBlocked) return;
        var label = noiseButton.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label != null) label.text = board != null ? "갈매기 부르기" : "시끄럽게 하기";
        current = this;
        timeMenuOpen = false;
        IsOpen = true;
        openedFrame = Time.frameCount;
        panel.SetActive(true);
        selectedSlot = board != null ? 1 : LookUnlocked ? 0 : NotebookAvailable ? 3 : 2;
        Refresh();
        // 방향 선택과 확인은 직접 처리해 EventSystem의 기본 Submit과 중복되지 않게 합니다.
        EventSystem.current?.SetSelectedGameObject(null);
    }

    void Refresh()
    {
        RefreshNotebookNotice();
        FitWheel();
        lookButton.gameObject.SetActive(timeMenuOpen || LookUnlocked);
        noiseButton.gameObject.SetActive(timeMenuOpen || RightSlotAvailable);
        noiseButton.interactable = timeMenuOpen || RightSlotAvailable;
        if (notebookButton != null) notebookButton.gameObject.SetActive(timeMenuOpen || NotebookAvailable);
        emptyText.gameObject.SetActive(false);
        lookView.Show(timeMenuOpen ? "시간대 1" : "살펴보기", timeMenuOpen);
        rightView.Show(timeMenuOpen ? "시간대 3" : Climb != null ? "갈매기 부르기" : RightActionAvailable ? "시끄럽게 하기" : "시간대 변경", timeMenuOpen);
        notebookView.Show(timeMenuOpen ? "시간대 2" : "메모장", timeMenuOpen);
        var rightIcon = noiseButton.transform.Find("Icon")?.GetComponent<ActionWheelGraphic>();
        if (rightIcon != null)
        {
            var shape = RightActionAvailable ? ActionWheelGraphic.Shape.Sound : ActionWheelGraphic.Shape.Clock;
            if (rightIcon.shape != shape) { rightIcon.shape = shape; rightIcon.SetVerticesDirty(); }
        }
        statusText.text = "방향키 선택 · 확인키 실행 · 마우스 클릭\nC / ESC 닫기";
        if (!timeMenuOpen && (selectedSlot == 0 && !LookUnlocked ||
            selectedSlot == 1 && !RightSlotAvailable ||
            selectedSlot == 3 && !NotebookAvailable)) selectedSlot = 2;
        UpdateSelection();
    }

    void FitWheel()
    {
        if (wheel == null) return;
        var viewport = Camera.main != null ? Camera.main.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
        var parent = wheel.parent as RectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, viewport.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, viewport.max, null, out var max);
        wheel.anchoredPosition = (min + max) * .5f;
        float scale = Mathf.Clamp(Mathf.Min((max.x - min.x) / 640f, (max.y - min.y) / 660f), .1f, 1f);
        wheel.localScale = Vector3.one * scale;
    }

    public void SelectSlot(int slot)
    {
        if (!IsOpen || slot < 0 || slot > 3 || !timeMenuOpen &&
            (slot == 0 && !LookUnlocked || slot == 1 && !RightSlotAvailable || slot == 3 && !NotebookAvailable)) return;
        selectedSlot = slot;
        UpdateSelection();
    }

    void UpdateSelection()
    {
        MarkSelection(lookButton, selectedSlot == 0);
        MarkSelection(noiseButton, selectedSlot == 1);
        MarkSelection(closeButton, selectedSlot == 2);
        MarkSelection(notebookButton, selectedSlot == 3);
        if (selectionText == null) return;
        selectionText.gameObject.SetActive(true);
        if (timeMenuOpen)
        {
            int period = selectedSlot == 0 ? 1 : selectedSlot == 3 ? 2 : 3;
            selectionText.text = selectedSlot == 2 ? "<size=26>닫기</size>\n\n모험으로 돌아가기" :
                $"<size=26>시간대 {period}</size>\n\n확인키로 선택";
            return;
        }
        if (selectedSlot == 1 && Climb != null)
        {
            selectionText.text = "<size=25>갈매기 부르기</size>\n\n등반 시작점에서\n다시하기";
            return;
        }
        selectionText.text = selectedSlot == 0 ? "<size=26>살펴보기</size>\n\n퀘스트 방향을\n5초 동안 표시" :
            selectedSlot == 1 ? (RightActionAvailable ? "<size=25>시끄럽게 하기</size>\n\n쥐를 불러\n퍼즐 다시하기" : "<size=25>시간대 변경</size>\n\n시간대 선택하기") :
            selectedSlot == 3 ? "<size=26>메모장</size>\n\n알아낸 내용을\n확인하기" :
            "<size=26>닫기</size>\n\n모험으로 돌아가기";
    }

    static void MarkSelection(UnityEngine.UI.Button button, bool selected)
    {
        if (button == null) return;
        var ring = button.transform.Find("SelectionRing");
        if (ring != null) ring.gameObject.SetActive(selected);
    }

    void HandleWheelInput()
    {
        if (Time.frameCount <= openedFrame) return;
        bool left = false, right = false, up = false, down = false;
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null)
        {
            left = k.leftArrowKey.wasPressedThisFrame;
            right = k.rightArrowKey.wasPressedThisFrame;
            up = k.upArrowKey.wasPressedThisFrame;
            down = k.downArrowKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        left |= Input.GetKeyDown(KeyCode.LeftArrow);
        right |= Input.GetKeyDown(KeyCode.RightArrow);
        up |= Input.GetKeyDown(KeyCode.UpArrow);
        down |= Input.GetKeyDown(KeyCode.DownArrow);
#endif
        if (left) SelectSlot(0);
        else if (right) SelectSlot(1);
        else if (down) SelectSlot(2);
        else if (up) SelectSlot(timeMenuOpen || NotebookAvailable ? 3 : 2);
        if (!GameplayInput.ConfirmPressed) return;
        if (selectedSlot == 0) Look();
        else if (selectedSlot == 1) MakeNoise();
        else if (selectedSlot == 3) OpenNotebook();
        else Close();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        closedFrame = Time.frameCount;
        panel.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void Look()
    {
        if (IsTimeMenuOpen) { SelectTimePeriod(1); return; }
        if (!IsOpen || !LookUnlocked || guide == null) return;
        Close();
        guide.ShowLocationGuide();
    }

    public void MakeNoise()
    {
        if (IsTimeMenuOpen) { SelectTimePeriod(3); return; }
        if (!IsOpen) return;
        if (!RightActionAvailable) { OpenTimeMenu(); return; }
        var board = Climb;
        if (board != null)
        {
            if (board.IsBusy) return;
            Close();
            board.TryResetClimb();
            return;
        }
        Close();
        puzzle.MakeNoise();
    }

    public void OpenNotebook()
    {
        if (IsTimeMenuOpen) { SelectTimePeriod(2); return; }
        if (!IsOpen || !NotebookAvailable) return;
        var notebook = NotebookController.FindFor(gameObject);
        Close();
        // 닫기와 열기를 한 번에 처리해 같은 확인 입력이 다른 UI로 전달되지 않게 합니다.
        notebook.OpenFromQuickSlot();
    }

    public void OpenTimeMenu()
    {
        if (!showTimePeriodAction || !IsOpen || timeMenuOpen || RightActionAvailable) return;
        timeMenuOpen = true;
        selectedSlot = 0;
        // 상위 메뉴의 확인 입력으로 시간대까지 바로 선택되지 않게 합니다.
        openedFrame = Time.frameCount;
        EventSystem.current?.SetSelectedGameObject(null);
        Refresh();
    }

    public void SelectTimePeriod(int period)
    {
        if (!IsTimeMenuOpen || timeTransitionRunning || Time.frameCount <= openedFrame || period < 1 || period > 3) return;
        if (period <= 2)
        {
            // 씬이 바뀌어도 남아 있는 관리자가 흰색 전환과 플레이어 배치를 마무리합니다.
            if (MapTransitionManager.Instance.ChangeTimePeriod(player, period)) Close();
            return;
        }
        timeTransitionRunning = true;
        Close();
        StartCoroutine(ShowTimeTransition());
    }

    IEnumerator ShowTimeTransition()
    {
        // 화면 전체를 흰색으로 덮고 다시 걷어 내는 임시 전환 효과입니다.
        timeFadeCanvas = new GameObject("TimePeriodWhiteFade", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.Image));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(timeFadeCanvas, gameObject.scene);
        var canvas = timeFadeCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var image = timeFadeCanvas.GetComponent<UnityEngine.UI.Image>();
        image.raycastTarget = true;
        try
        {
            for (int phase = 0; phase < 2; phase++)
            {
                for (float elapsed = 0; elapsed < timeFadeDuration; elapsed += Time.unscaledDeltaTime)
                {
                    float t = Mathf.SmoothStep(0, 1, elapsed / timeFadeDuration);
                    image.color = new Color(1, 1, 1, phase == 0 ? t : 1 - t);
                    yield return null;
                }
                image.color = new Color(1, 1, 1, phase == 0 ? 1 : 0);
                yield return null;
            }
        }
        finally { ClearTimeTransition(); }
    }

    void ClearTimeTransition()
    {
        if (timeFadeCanvas != null) { timeFadeCanvas.SetActive(false); Destroy(timeFadeCanvas); }
        timeFadeCanvas = null;
        timeTransitionRunning = false;
        closedFrame = Time.frameCount;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        ClearTimeTransition();
        Close();
        if (current == this) current = null;
    }
}
