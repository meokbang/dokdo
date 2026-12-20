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
    public int SelectedSlot => selectedSlot;
    public Move player;
    public QuestGuideController guide;
    public RatPuzzleManager puzzle;
    public Collider2D ratPuzzleArea;
    static ActionQuickSlotController current;
    static int closedFrame = -1;
    public bool IsOpen { get; private set; }
    public static bool IsBlocking => (current != null && current.IsOpen) || closedFrame == Time.frameCount;
    RockClimbingBoard Climb => RockClimbingBoard.ForPlayer(player);
    public bool LookUnlocked => guide != null && ChiefDialogue.Progress >= ChiefDialogue.Stage.Accepted;
    public bool NoiseUnlocked => Climb != null || ChiefDialogue.Progress >= ChiefDialogue.Stage.GlovesGiven;
    bool NotebookAvailable => notebookButton != null && NotebookController.FindFor(gameObject)?.IsReady == true;
    public bool InRatPuzzle => player != null && ratPuzzleArea != null && ratPuzzleArea.OverlapPoint(player.transform.position);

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
        panel.SetActive(false);
    }

    void RefreshNotebookNotice()
    {
        if (notebookUnreadBadge != null) notebookUnreadBadge.SetActive(NotebookProgress.HasUnread);
    }

    void OnDestroy() { NotebookProgress.Changed -= RefreshNotebookNotice; }

    void Update()
    {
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
        if (IsOpen || player == null || DialogueSystem.AnyDialogueOpen ||
            DialogueHistoryView.IsBlocking || NotebookController.IsBlocking ||
            MapTransitionManager.IsTravelInProgress || Time.timeScale == 0 ||
            puzzle != null && puzzle.IsCatchingPlayer) return;
        var board = Climb;
        if (board != null ? board.IsBusy || !player.CanControlClimbing : player.InputBlocked) return;
        var label = noiseButton.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label != null) label.text = board != null ? "갈매기 부르기" : "시끄럽게 하기";
        current = this;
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
        FitWheel();
        lookButton.gameObject.SetActive(LookUnlocked);
        noiseButton.gameObject.SetActive(NoiseUnlocked);
        noiseButton.interactable = Climb != null || InRatPuzzle;
        if (notebookButton != null) notebookButton.gameObject.SetActive(NotebookAvailable);
        emptyText.gameObject.SetActive(!LookUnlocked && !NoiseUnlocked && !NotebookAvailable);
        statusText.text = "방향키 선택 · 확인키 실행 · 마우스 클릭\nC / ESC 닫기";
        if (selectedSlot == 0 && !LookUnlocked || selectedSlot == 1 && !NoiseUnlocked ||
            selectedSlot == 3 && !NotebookAvailable) selectedSlot = 2;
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
        if (!IsOpen || slot < 0 || slot > 3 || slot == 0 && !LookUnlocked ||
            slot == 1 && !NoiseUnlocked || slot == 3 && !NotebookAvailable) return;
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
        selectionText.gameObject.SetActive(LookUnlocked || NoiseUnlocked || NotebookAvailable);
        if (selectedSlot == 1 && Climb != null)
        {
            selectionText.text = "<size=25>갈매기 부르기</size>\n\n등반 시작점에서\n다시하기";
            return;
        }
        selectionText.text = selectedSlot == 0 ? "<size=26>살펴보기</size>\n\n퀘스트 방향을\n5초 동안 표시" :
            selectedSlot == 1 ? (InRatPuzzle ? "<size=25>시끄럽게 하기</size>\n\n쥐를 불러\n퍼즐 다시하기" : "<size=25>시끄럽게 하기</size>\n\n쥐 퍼즐 안에서만\n사용할 수 있어요") :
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
        else if (up) SelectSlot(NotebookAvailable ? 3 : 2);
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
        if (!IsOpen || !LookUnlocked || guide == null) return;
        Close();
        guide.ShowLocationGuide();
    }

    public void MakeNoise()
    {
        var board = Climb;
        if (IsOpen && board != null && !board.IsBusy)
        {
            Close();
            board.TryResetClimb();
            return;
        }
        if (!IsOpen || !NoiseUnlocked || !InRatPuzzle || puzzle == null || puzzle.IsCatchingPlayer) return;
        Close();
        puzzle.MakeNoise();
    }

    public void OpenNotebook()
    {
        if (!IsOpen || !NotebookAvailable) return;
        var notebook = NotebookController.FindFor(gameObject);
        Close();
        // 닫기와 열기를 한 번에 처리해 같은 확인 입력이 다른 UI로 전달되지 않게 합니다.
        notebook.OpenFromQuickSlot();
    }

    void OnDisable()
    {
        Close();
        if (current == this) current = null;
    }
}
