using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UButton = UnityEngine.UI.Button;
using UnityEngine.SceneManagement;
/// <summary>
/// Canvas 아래에 배치된 일시정지 메뉴 창들을 제어합니다.
/// 기존 계층 이름으로 참조를 찾아 Canvas에만 부착하면 됩니다.
/// 메뉴가 열려 있는 동안에는 Move의 메뉴 입력 잠금으로 게임 조작을 막습니다.
/// </summary>
public sealed class MenuNavigationController : MonoBehaviour
{   
    

    // 현재 보이는 메뉴 종류입니다. 한 번에 한 창만 열립니다.
    private enum Window { None, Menu, SaveLoad, Relic, Quest, Settings, ExitWarning }
    // SaveLoadWindow는 공유하지만, 저장과 불러오기 중 어떤 경로인지 기록합니다.
    private enum SaveLoadMode { Save, Load }
    // 설정 화면 안에서 포인터가 머무는 열입니다.
    private enum SettingsStage { Left, Middle, Right, Back }
    // 퀘스트 창에서 포인터가 가리키는 카드 또는 하단 조작 버튼입니다.
    private enum QuestSelection { Card, PreviousPage, NextPage, Back, Location }

    // 키보드로 선택할 수 있는 각 창의 버튼 목록입니다.
    private readonly List<UButton> menuButtons = new();
    private readonly List<UButton> saveLoadButtons = new();
    private readonly List<UButton> settingsLeftButtons = new();
    // 가운데 열은 클릭 버튼이 아닌 기존 설정 설명 Text의 위치만 사용합니다.
    private readonly List<List<RectTransform>> settingsMiddleTexts = new();
    // 각 가운데 항목에 연결된 오른쪽 값 버튼 묶음입니다.
    private readonly List<List<List<UButton>>> settingsRightButtons = new();
    private readonly List<GameObject> settingsPanels = new();
    // 조작 설정 화면의 4행 × 3열 키 슬롯입니다.
    private readonly List<UButton> keyBindingButtons = new();

    private GameObject dimmer;
    private GameObject menu;
    private GameObject saveLoadWindow;
    private GameObject relicWindow;
    private GameObject relicDetailWindow;
    private GameObject questWindow;
    private GameObject settingsWindow;
    private GameObject exitWarningWindow;
    private GameObject exitWarningBackdrop;
    private bool resumeViewAfterExitCancel;
    private bool exitSaveFlowActive;
    private Canvas exitSaveCanvas;
    private int exitSaveCanvasOrder;
    private static MenuNavigationController exitWarningOwner;
    private static int exitWarningClosedFrame = -1;
    public static bool IsExitConfirmationBlocking =>
        (exitWarningOwner != null && (exitWarningOwner.currentWindow == Window.ExitWarning || exitWarningOwner.exitSaveFlowActive)) || exitWarningClosedFrame == Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetExitConfirmation() { exitWarningOwner = null; exitWarningClosedFrame = -1; }
    private readonly List<UButton> exitWarningButtons = new();
    private int exitWarningSelected, exitWarningOpenedFrame;
    private bool exitWarningAwaitRelease;
    private RectTransform menuPointer;
    private RectTransform savePointer;
    private RectTransform settingsPointer;
    private RectTransform questPointer;
    private RectTransform questCard;
    private Slider dialogueSpeedSlider;
    private readonly Slider[] soundSliders = new Slider[4];
    private Slider repeatingSoundSlider;
    private int soundRepeatDirection;
    private float nextSoundRepeatTime;
    private const float SoundRepeatDelay = .25f;
    private const float SoundRepeatInterval = 1f / 30f;
    private DialogueSystem dialogueSystem;
    private UButton dialogueAutoAccelerationButton;
    private Action closeTitleSettings;
    private const int GraphicsCategoryIndex = 3;
    private static readonly Vector2Int[] WindowResolutions =
    {
        new(1280, 720), new(1600, 900), new(1920, 1080)
    };
    private Move playerMove;
    private UButton questBackButton;
    private UButton settingsBackButton;
    private UButton questPreviousPageButton;
    private UButton questNextPageButton;
    private Text noQuestMessage;
    private Text questPageNumber;
    private Text questName;
    private Text questPrize;
    private Text questLocation;
    private Text questDescription;
    private GameObject showLocationButton;

    [Header("메뉴 열기 / 닫기 이동")]
    [Min(0f)] [SerializeField] private float menuSlideDuration = 0.25f;
    [Min(0f)] [SerializeField] private float menuSlideOffset = 28f;
    private RectTransform slideMenu;
    private Vector2 slideMenuPosition;
    private Vector3 slideMenuScale;
    private CanvasGroup slideGroup;
    private float menuVisibility;
    private bool menuClosing;
    private Window currentWindow;
    private SaveLoadMode saveLoadMode;
    private int selectedIndex;
    private int settingsLeftIndex;
    private int settingsMiddleIndex;
    private int settingsRightIndex;
    private int selectedKeyBindingIndex;
    private bool waitingForKeyBinding;
    private int keyBindingFinishedFrame = -1;
    private int keyBindingStartedFrame;
    // 새 게임이나 슬롯 불러오기도 사용자가 저장한 설정을 유지합니다. 최초 기본값은 3입니다.
    private static int dialogueSpeedValue { get => GameSettings.DialogueSpeed; set => GameSettings.DialogueSpeed = value; }
    // 자동 가속은 기본적으로 꺼져 있으며, 켜면 X 키 없이도 빠른 대사 표시를 사용합니다.
    private static bool dialogueAutoAccelerationEnabled { get => GameSettings.AutoAcceleration; set => GameSettings.AutoAcceleration = value; }
    private SettingsStage settingsStage;
    // 메뉴를 열지 않은 초기 상태에서 Awake/CloseAll이 이동 상태를 바꾸지 않게 합니다.
    private bool movementLocked;
    // 하위 창에서 Menu로 돌아오게 한 Enter/Space가 같은 프레임의 Menu 입력으로
    // 다시 처리되는 것을 막기 위한 입력 소거 플래그입니다.
    private bool ignoreSubmitUntilReleased;
    private int ignoreMenuInputFrame = -1;
    private QuestSelection questSelection;
    private int questPage;

    /// <summary>현재 선택된 대화 속도(1~5)입니다. 대화 시스템에서 필요할 때 읽을 수 있습니다.</summary>
    public int DialogueSpeed => dialogueSpeedValue;

    private void Awake()
    {
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        // 씬에 이미 배치된 오브젝트를 이름으로 한 번만 찾습니다.
        dimmer = Find("imagethatappearswhenthemenuisopen");
        if (dimmer?.transform is RectTransform background)
        {
            // Canvas 크기가 바뀌어도 반투명 배경이 화면 끝까지 닿도록 합니다.
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            background.localScale = Vector3.one;
            background.localRotation = Quaternion.identity;
        }
        menu = Find("Menu");
        saveLoadWindow = Find("SaveLoadWindow");
        relicWindow = Find("RelicInventoryWindow");
        relicDetailWindow = Find("RelicInventoryWindowDetail");
        questWindow = Find("QuestWindow");
        settingsWindow = Find("SettingsMenu");
        menuPointer = FindMenuPointer("Menu/MenuPointer", menu);
        savePointer = FindMenuPointer("SaveLoadWindow/SavePointer", saveLoadWindow);
        settingsPointer = FindMenuPointer("SettingsMenu/SettingsPointer", settingsWindow);
        questPointer = FindMenuPointer("QuestWindow/QuestPointer", questWindow);
        questCard = Find("QuestWindow/QuestFront")?.GetComponent<RectTransform>();
        dialogueSpeedSlider = Find("SettingsMenu/GeneralSettingsWindow/DialogueSpeedSlider")?.GetComponent<Slider>();
        dialogueAutoAccelerationButton = Find("SettingsMenu/GeneralSettingsWindow/OnOffbutton1")?.GetComponent<UButton>();
        dialogueSystem = FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
        if (closeTitleSettings != null)
        {
            AddBackButton("SettingsMenu/GoBacktoInv(Esc)");
            InitializeSettingsNavigation();
            return;
        }

        // 이동 컴포넌트를 끄지 않고 이동과 상호작용을 함께 잠급니다.
        GameObject player = GameObject.Find("Player");
        playerMove = player == null ? null : player.GetComponent<Move>();

        // 청소 퀘스트 월드 오브젝트는 메뉴와 무관하지만, 이 Canvas는 항상 씬에 있으므로
        // 별도 씬 배치 없이도 게임 실행 시 관리자를 한 번 생성할 수 있습니다.
        if (GetComponent<TrashCleanupQuestController>() == null)
            gameObject.AddComponent<TrashCleanupQuestController>();

        // 메인 메뉴의 이동 경로를 연결합니다.
        AddMenuButton("SaveMenuButton", OpenSave);
        AddMenuButton("LoadMenuButton", OpenLoad);
        AddMenuButton("RelicInventoryButton", OpenRelic);
        AddMenuButton("QuestMenuButton", OpenQuest);
        AddMenuButton("SettingsMenuButton", OpenSettings);
        AddMenuButton("GoToTitle(아직안씀)", ReturnToTitle);
        AddMenuButton("CloseMenu", CloseAll);

        // 저장/불러오기는 같은 창을 사용하며, 슬롯 버튼은 진입 방식을 유지합니다.
        AddSaveLoadButton("Save1", 1);
        AddSaveLoadButton("Save2", 2);
        AddSaveLoadButton("Save3", 3);
        AddSaveLoadBackButton("GoBackfromSave(Esc)");

        // 이 창들은 현재 요청대로 뒤로가기만 연결합니다.
        // 유물창의 뒤로가기는 RelicInventoryController가 직접 Menu로 되돌립니다.
        // 범용 GoBack에 연결하면 창 표시 상태와 currentWindow 상태가 어긋났을 때
        // 저장/불러오기 창의 이전 상태를 따라갈 수 있으므로 여기서는 연결하지 않습니다.
        AddBackButton("QuestWindow/GoBackfromQuests(Esc)");
        AddBackButton("SettingsMenu/GoBacktoInv(Esc)");
        InitializeQuestNavigation();
        InitializeSettingsNavigation();

        ConfigureExitWarning();
        InitializeMenuSlide();
        CloseAll();
    }

    private void Update()
    {
        if (SceneLoadingScreen.Busy) return;
        if (closeTitleSettings != null)
        {
            if (Time.frameCount != ignoreMenuInputFrame) UpdateSettingsInput();
            return;
        }
        UpdateMenuSlide();
        FitQuestWindow();
        if (currentWindow == Window.ExitWarning)
        {
            if (GameSessionManager.Instance?.IsLoading != true) UpdateExitWarningInput();
            return;
        }
        if (RockClimbingBoard.IsTransitioning || OpeningSequence.IsRunning || ChiefDialogue.IsTransitioning || VillageDiscussionEncounter.IsAftermathRunning || PaperNote.IsBlocking) return;
        // 포획 및 복귀 연출 중에는 암전 뒤에서 메뉴가 열리지 않도록 합니다.
        if (GameplayInput.MenuPressed && RatPuzzleManager.FindFor(gameObject)?.IsCatchingPlayer == true) return;
        if (!exitSaveFlowActive && (ActionQuickSlotController.IsBlocking || NotebookController.IsBlocking || DialogueHistoryView.IsBlocking)) return;
        if (SeaLionEncounter.IsEscaping || MapTransitionManager.IsTravelInProgress) return;
        // 불러오는 동안 Esc나 방향키로 메뉴를 조작하지 못하게 합니다.
        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        // 플레이 모드 중 스크립트를 다시 컴파일한 직후에는 Awake가 다시 호출되지 않을 수 있습니다.
        // 이 경우 비어 있는 버튼 목록을 즉시 다시 구성해 메뉴 입력이 끊기지 않게 합니다.
        EnsureButtonLists();
        EnsureSettingsNavigation();

        if (Keyboard.current == null) return;
        if (Time.frameCount == ignoreMenuInputFrame) return;

        // 대화 중에는 메뉴/뒤로가기 키가 대사 진행 또는 대화 조작에만 쓰이도록 합니다.
        // 종료 경고에서 저장을 선택한 경우에만 대화를 멈춘 채 저장 메뉴를 조작합니다.
        dialogueSystem ??= FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
        if (!exitSaveFlowActive && dialogueSystem != null && dialogueSystem.IsOpen) return;

        // 유물창의 뒤로가기 입력으로 Menu를 연 직후에는, 키를 뗄 때까지 Submit을
        // 받지 않습니다. 스크립트 Update 실행 순서는 보장되지 않으므로 이 처리가
        // 없으면 같은 Enter/Space가 Menu의 첫 번째 저장 버튼까지 눌러 버릴 수 있습니다.
        if (ignoreSubmitUntilReleased)
        {
            if (IsSubmitHeld()) return;
            ignoreSubmitUntilReleased = false;
        }

        // 유물 상세 창의 Esc는 인벤토리로 돌아가는 동작을 우선합니다.
        if (relicDetailWindow != null && relicDetailWindow.activeSelf) return;

        // 키를 새로 지정하는 동안에는 기존 메뉴 키도 단순한 '다음 입력'으로 받아야 합니다.
        // 이 처리가 없으면 Esc를 메뉴 키 슬롯에 지정하려 할 때 설정 창이 먼저 닫힙니다.
        if (currentWindow == Window.Settings)
        {
            UpdateSettingsInput();
            return;
        }

        // Esc는 모든 창에서 보이는 뒤로가기/닫기 버튼과 같은 역할을 합니다.
        if (GameplayInput.MenuPressed)
        {
            GoBack();
            return;
        }

        if (currentWindow == Window.Menu && menuVisibility < 1f) return;
        if (currentWindow == Window.Quest)
        {
            UpdateQuestNavigation();
            return;
        }

        if (currentWindow == Window.None || currentWindow == Window.Relic) return;

        // 메인 메뉴는 보이는 3×2 배치대로 움직입니다.
        // 저장/불러오기는 세로 목록이므로 위/왼쪽, 아래/오른쪽을 이전/다음으로 사용합니다.
        if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
            Navigate(-1, 0);
        else if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
            Navigate(1, 0);
        else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            Navigate(0, -1);
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            Navigate(0, 1);
        else if (GameplayInput.ConfirmPressed)
            ActivateSelectedButton();
    }

    private void OpenMenu()
    {
        SetWindow(Window.Menu);
        Select(0);
    }

    /// <summary>하위 메뉴가 Inspector 버튼 이벤트를 거치지 않고 Menu로 안전하게 돌아올 때 사용합니다.</summary>
    public void ReturnToMenu()
    {
        // 하위 창을 닫게 만든 Enter/Space를 Menu에서 다시 소비하지 않게 합니다.
        ignoreSubmitUntilReleased = true;
        OpenMenu();
    }

    /// <summary>정보창에서 사용한 뒤로가기 입력을 다시 처리하지 않고 유물 목록을 복원합니다.</summary>
    public void ReturnToRelicInventory()
    {
        ignoreMenuInputFrame = Time.frameCount;
        ignoreSubmitUntilReleased = true;
        SetWindow(Window.Relic);
    }

    private void OpenSave()
    {
        saveLoadMode = SaveLoadMode.Save;
        SetWindow(Window.SaveLoad);
        Select(0);
    }

    private void OpenLoad()
    {
        saveLoadMode = SaveLoadMode.Load;
        SetWindow(Window.SaveLoad);
        Select(0);
    }

    private void OpenRelic() => SetWindow(Window.Relic);
    private void OpenQuest()
    {
        SetWindow(Window.Quest);
        RefreshQuestPage();
        // 빈 퀘스트 창에서도 뒤로가기와 페이지 버튼을 선택할 수 있습니다.
        SelectQuest(HasActiveQuest ? QuestSelection.Card : QuestSelection.Back);
    }
    private void OpenSettings()
    {
        SetWindow(Window.Settings);
        SelectSettingsCategory(0);
    }

    public void OpenTitleSettings(Action onClose)
    {
        closeTitleSettings = onClose;
        gameObject.SetActive(true);
        ignoreMenuInputFrame = Time.frameCount;
        SetWindow(Window.Settings);
        SelectSettingsCategory(0);
    }

    private void UpdateSettingsInput()
    {
        if (!waitingForKeyBinding && GameplayInput.MenuPressed)
        {
            if (settingsStage == SettingsStage.Right) ReturnToSettingsMiddle();
            else if (settingsStage == SettingsStage.Middle) ReturnToSettingsLeft();
            else GoBack();
            return;
        }
        UpdateSettingsNavigation();
    }

    private void GoBack()
    {
        if (waitingForKeyBinding || Time.frameCount == keyBindingFinishedFrame) return;
        if (closeTitleSettings != null)
        {
            CloseAllImmediate();
            EventSystem.current?.SetSelectedGameObject(null);
            gameObject.SetActive(false);
            closeTitleSettings();
            return;
        }
        // 하위 창에서는 Menu로 돌아가고, Menu에서는 전체 메뉴를 닫습니다.
        if (currentWindow == Window.None) OpenMenu();
        else if (currentWindow == Window.Menu) CloseAll();
        else OpenMenu();
    }

    private void InitializeMenuSlide()
    {
        if (menu == null) return;
        slideMenu = menu.GetComponent<RectTransform>();
        if (slideMenu == null) return;
        slideMenuPosition = slideMenu.anchoredPosition;
        slideMenuScale = slideMenu.localScale;
        slideGroup = menu.GetComponent<CanvasGroup>();
        if (slideGroup == null) slideGroup = menu.AddComponent<CanvasGroup>();
        ApplyMenuSlide();
    }

    private void SetSlideInput(bool enabled)
    {
        if (slideGroup == null) return;
        slideGroup.interactable = enabled;
        slideGroup.blocksRaycasts = enabled;
    }

    private void ApplyMenuSlide()
    {
        if (slideMenu == null) return;
        float eased = menuVisibility * menuVisibility * (3f - 2f * menuVisibility);
        // 한 장의 창과 내부 버튼이 함께 움직이도록 같은 변환을 사용합니다.
        slideMenu.anchoredPosition = slideMenuPosition + Vector2.up * (menuSlideOffset * (1f - eased));
        slideMenu.localScale = slideMenuScale * Mathf.Lerp(0.97f, 1f, eased);
        if (slideGroup != null) slideGroup.alpha = eased;
    }

    private void UpdateMenuSlide()
    {
        if (slideMenu == null) return;
        float target = currentWindow == Window.Menu && !menuClosing ? 1f : 0f;
        menuVisibility = menuSlideDuration <= 0f ? target :
            Mathf.MoveTowards(menuVisibility, target, Time.unscaledDeltaTime / menuSlideDuration);
        ApplyMenuSlide();
        if (menuClosing && menuVisibility <= 0f)
        {
            menuClosing = false;
            CloseAllImmediate();
        }
        else if (target > 0f && menuVisibility >= 1f) SetSlideInput(true);
    }

    private void CloseAll()
    {
        if (slideMenu != null && menu != null && menu.activeSelf &&
            (currentWindow == Window.Menu || menuClosing) && menuVisibility > 0f && menuSlideDuration > 0f)
        {
            // 닫기 이동이 끝날 때까지 이동 잠금과 반투명 배경을 유지합니다.
            menuClosing = true;
            currentWindow = Window.None;
            SetSlideInput(false);
            EventSystem.current?.SetSelectedGameObject(null);
            return;
        }
        menuClosing = false;
        menuVisibility = 0f;
        ApplyMenuSlide();
        CloseAllImmediate();
    }
    private void CloseAllImmediate()
    {
        ResetSoundSliderRepeat();
        if (exitWarningOwner == this) { exitWarningOwner = null; exitWarningClosedFrame = Time.frameCount; }
        exitSaveFlowActive = false;
        resumeViewAfterExitCancel = false;
        if (exitSaveCanvas != null) exitSaveCanvas.sortingOrder = exitSaveCanvasOrder;
        exitSaveCanvas = null;
        SetActive(exitWarningBackdrop, false);
        // 모든 창과 반투명 배경을 함께 숨깁니다.
        SetActive(menu, false);
        SetActive(saveLoadWindow, false);
        SetActive(relicWindow, false);
        SetActive(relicDetailWindow, false);
        SetActive(questWindow, false);
        SetActive(settingsWindow, false);
        SetActive(exitWarningWindow, false);
        SetPointerVisibility(Window.None);
        SetActive(dimmer, false);
        SetPlayerMovementLocked(false);
        currentWindow = Window.None;

        // 모든 메뉴를 닫았으므로 메뉴에 의한 시간 중단을 해제합니다.
        PlayTimeManager.Instance?.SetPaused("Menu", false);
    }

    private void SetWindow(Window target)
    {
        if (target != Window.Settings) ResetSoundSliderRepeat();
        // 메뉴나 하위 창이 표시되는 동안 플레이 시간을 멈춥니다.
        PlayTimeManager.Instance?.SetPaused("Menu", target != Window.None);

        // 메뉴를 처음 열 때만 이동을 잠급니다. 메뉴 창 사이를 이동할 때는
        // 원래 이동 가능 상태를 다시 기록하지 않습니다.
        if (target != Window.None && currentWindow == Window.None)
            SetPlayerMovementLocked(true);

        // 이전 창은 항상 숨기고 다음 창만 보이게 합니다.
        SetActive(menu, target == Window.Menu);
        SetActive(saveLoadWindow, target == Window.SaveLoad);
        SetActive(relicWindow, target == Window.Relic);
        SetActive(relicDetailWindow, false);
        SetActive(questWindow, target == Window.Quest);
        SetActive(settingsWindow, target == Window.Settings);
        SetActive(exitWarningWindow, target == Window.ExitWarning);
        SetActive(exitWarningBackdrop, target == Window.ExitWarning);
        if (target == Window.ExitWarning)
        {
            // 비활성 상태의 중첩 Canvas는 활성화할 때 정렬값이 초기화될 수 있어 표시 후 지정합니다.
            var backdropCanvas = exitWarningBackdrop.GetComponent<Canvas>();
            backdropCanvas.overrideSorting = true;
            backdropCanvas.sortingOrder = 32759;
            var warningCanvas = exitWarningWindow.GetComponent<Canvas>();
            warningCanvas.overrideSorting = true;
            warningCanvas.sortingOrder = 32760;
        }
        if (target == Window.ExitWarning || (exitSaveFlowActive && target != Window.None)) exitWarningOwner = this;
        else if (exitWarningOwner == this) { exitWarningOwner = null; exitWarningClosedFrame = Time.frameCount; }
        SetPointerVisibility(target);
        SetActive(dimmer, target != Window.None && target != Window.ExitWarning);
        currentWindow = target;
        menuClosing = false;
        if (target == Window.Menu)
        {
            ApplyMenuSlide();
            SetSlideInput(menuVisibility >= 1f);
        }
        else
        {
            menuVisibility = 0f;
            ApplyMenuSlide();
        }
    }

    private void SelectRelative(int direction)
    {
        // 저장/불러오기 목록은 처음과 끝에서 순환합니다.
        List<UButton> buttons = GetCurrentButtons();
        Select((selectedIndex + direction + buttons.Count) % buttons.Count);
    }

    private void Navigate(int verticalDirection, int horizontalDirection)
    {
        if (currentWindow != Window.Menu)
        {
            // 저장/불러오기 슬롯은 세로로 배치되어 있어 왼쪽/위, 오른쪽/아래 모두
            // 이전/다음 슬롯 선택으로 처리합니다.
            SelectRelative(verticalDirection != 0 ? verticalDirection : horizontalDirection);
            return;
        }

        // menuButtons 인덱스 기준 메인 메뉴 배치:
        //   0 저장 | 1 불러오기 | 2 유물
        //   3 퀘스트 | 4 설정 | 5 타이틀
        //   6 닫기(타이틀 아래의 우측 하단 메모)
        int next = selectedIndex;
        if (verticalDirection < 0)
        {
            // 위쪽 끝에서는 같은 열의 아래쪽 버튼으로 순환합니다.
            if (selectedIndex >= 0 && selectedIndex <= 2) next = selectedIndex + 3;
            else if (selectedIndex >= 3 && selectedIndex <= 5) next = selectedIndex - 3;
            else if (selectedIndex == 6) next = 5;
        }
        else if (verticalDirection > 0)
        {
            // 우측 하단 닫기 버튼은 타이틀에서 아래로 이동해 선택합니다.
            if (selectedIndex == 5)
            {
                next = 6;
            }
            // 나머지 하단 버튼은 같은 열의 위쪽 버튼으로 순환합니다.
            else if (selectedIndex == 3 || selectedIndex == 4)
            {
                next = selectedIndex - 3;
            }
            // 상단 행에서는 같은 열의 하단 버튼으로 이동합니다.
            else if (selectedIndex >= 0 && selectedIndex <= 2) next = selectedIndex + 3;
            else if (selectedIndex == 6) next = 5;
        }
        else if (horizontalDirection < 0)
        {
            // 왼쪽 끝에서는 같은 행의 오른쪽 끝으로 순환합니다.
            if (selectedIndex == 0) next = 2;
            else if (selectedIndex == 3) next = 5;
            else if (selectedIndex == 1 || selectedIndex == 2 || selectedIndex == 4 || selectedIndex == 5)
                next = selectedIndex - 1;
        }
        else if (horizontalDirection > 0)
        {
            // 오른쪽 끝에서는 같은 행의 왼쪽 끝으로 순환합니다.
            if (selectedIndex == 2) next = 0;
            else if (selectedIndex == 5) next = 3;
            else if (selectedIndex == 0 || selectedIndex == 1 || selectedIndex == 3 || selectedIndex == 4)
                next = selectedIndex + 1;
        }

        // 바깥쪽에는 이웃 버튼이 없으므로 현재 선택을 유지합니다.
        if (next != selectedIndex) Select(next);
    }

    private void ActivateSelectedButton()
    {
        // SaveLoadWindow의 마지막 항목은 뒤로가기입니다. UI Button 이벤트와 별도로
        // 처리하여 Inspector의 이벤트 목록이 바뀌어도 키보드는 항상 Menu로 돌아갑니다.
        if (currentWindow == Window.SaveLoad && selectedIndex == saveLoadButtons.Count - 1)
        {
            GoBack();
            return;
        }

        // 나머지 항목은 마우스 클릭과 동일한 버튼 이벤트를 실행합니다.
        GetCurrentButtons()[selectedIndex].onClick.Invoke();
    }

    private void Select(int index)
    {
        List<UButton> buttons = GetCurrentButtons();
        // 재컴파일 직후 버튼 목록이 아직 없으면 다음 프레임에 재구성된 뒤 선택합니다.
        if (buttons.Count == 0) return;
        selectedIndex = Mathf.Clamp(index, 0, buttons.Count - 1);
        UButton selected = buttons[selectedIndex];

        // 이 컨트롤러가 포인터와 Enter를 직접 처리합니다. EventSystem에도 버튼을
        // 선택시켜 두면 같은 Enter가 Submit으로 한 번 더 전달되어, Menu로 돌아온
        // 직후 첫 번째 버튼(저장)이 다시 눌리는 문제가 생길 수 있습니다.
        EventSystem.current?.SetSelectedGameObject(null);

        // 현재 창의 포인터가 선택 버튼 위치를 따라갑니다.
        RectTransform pointer = currentWindow == Window.Menu ? menuPointer : savePointer;
        if (pointer != null)
            MovePointerToTarget(pointer, selected.GetComponent<RectTransform>(), GetPointerPadding(selected.GetComponent<RectTransform>()));
    }

    private List<UButton> GetCurrentButtons() => currentWindow == Window.Menu ? menuButtons : saveLoadButtons;

    private void EnsureButtonLists()
    {
        if (menuButtons.Count > 0 && saveLoadButtons.Count > 0) return;

        // Awake의 초기화는 이름으로 참조를 찾고 버튼을 다시 연결하는 작업만 수행하므로,
        // 런타임 재컴파일 뒤에 호출해도 안전합니다.
        Awake();
    }

    private void EnsureSettingsNavigation()
    {
        // 재컴파일 뒤에는 런타임 목록이 비어 있을 수 있으므로 설정 메뉴 참조도 다시 구성합니다.
        if (settingsLeftButtons.Count == 0) InitializeSettingsNavigation();
    }

    /// <summary>기존 QuestWindow의 카드·페이지 화살표·뒤로가기 버튼을 키보드 포인터 조작에 연결합니다.</summary>
    private void InitializeQuestNavigation()
    {
        questBackButton = Find("QuestWindow/GoBackfromQuests(Esc)")?.GetComponent<UButton>();
        questPreviousPageButton = Find("QuestWindow/PageLeft(LeftArrow)")?.GetComponent<UButton>();
        questNextPageButton = Find("QuestWindow/PageRight(RightArrow)")?.GetComponent<UButton>();
        noQuestMessage = Find("QuestWindow/NoQuestMessage")?.GetComponent<Text>();
        questPageNumber = Find("QuestWindow/PageNumber")?.GetComponent<Text>();
        questName = Find("QuestWindow/QuestName")?.GetComponent<Text>();
        questPrize = Find("QuestWindow/QuestPrize")?.GetComponent<Text>();
        questLocation = Find("QuestWindow/QuestLocation")?.GetComponent<Text>();
        questDescription = Find("QuestWindow/QuestDesc")?.GetComponent<Text>();
        showLocationButton = Find("QuestWindow/ShowLocation");

        EnsureQuestLocationButton();

        if (questPreviousPageButton != null)
        {
            questPreviousPageButton.onClick.AddListener(() =>
            {
                SelectQuest(QuestSelection.PreviousPage);
                ChangeQuestPage(-1);
            });
        }
        if (questNextPageButton != null)
        {
            questNextPageButton.onClick.AddListener(() =>
            {
                SelectQuest(QuestSelection.NextPage);
                ChangeQuestPage(1);
            });
        }

        RefreshQuestPage();
    }

    /// <summary>Hierarchy에 배치한 위치 찾기 버튼에 동작만 연결합니다.</summary>
    private void EnsureQuestLocationButton()
    {
        if (showLocationButton == null) return;
        var button = showLocationButton.GetComponent<UButton>();
        if (button == null) return;
        // 위치·크기·글자 스타일은 Inspector 값을 유지하고 중복 이벤트만 방지합니다.
        button.onClick.RemoveListener(TrackDisplayedQuest);
        button.onClick.AddListener(TrackDisplayedQuest);
    }

    private void TrackDisplayedQuest()
    {
        var quest = QuestRegistry.GetActiveQuest(questPage);
        if (quest == null || !QuestGuideState.TrackQuest(quest.Id)) return;
        foreach (var guide in FindObjectsByType<QuestGuideController>(FindObjectsSortMode.None))
            if (guide.gameObject.scene == gameObject.scene) guide.ShowLocationGuide();
        // 메뉴를 닫아 선택한 목표의 안내 화살표를 바로 확인할 수 있게 합니다.
        CloseAll();
    }

    private void FitQuestWindow()
    {
        if (questWindow == null || !questWindow.activeInHierarchy) return;
        var rect = questWindow.GetComponent<RectTransform>();
        var parent = rect.parent as RectTransform;
        if (parent == null || rect.rect.width <= 0f || rect.rect.height <= 0f) return;
        // 폭 기준 CanvasScaler를 쓰는 낮은 창에서도 하단 조작부가 잘리지 않게 한다.
        float scale = Mathf.Min(1f, Mathf.Max(1f, parent.rect.width - 24f) / rect.rect.width,
            Mathf.Max(1f, parent.rect.height - 24f) / rect.rect.height);
        rect.localScale = Vector3.one * scale;
    }

    /// <summary>현재 진행 중인 퀘스트 수는 QuestRegistry의 목록을 기준으로 계산합니다.</summary>
    private int ActiveQuestCount => QuestRegistry.ActiveQuestCount;
    private bool HasActiveQuest => ActiveQuestCount > 0;

    /// <summary>퀘스트 카드의 좌/우 방향키 또는 하단 화살표 클릭으로 페이지를 순환합니다.</summary>
    private void ChangeQuestPage(int direction)
    {
        int count = ActiveQuestCount;
        if (count == 0) return;
        // 음수 방향에서도 0 미만이 되지 않도록 더한 뒤 나머지 연산으로 순환합니다.
        questPage = (questPage + direction + count) % count;
        RefreshQuestPage();
    }

    /// <summary>활성 퀘스트 유무에 맞춰 기존 QuestWindow 텍스트와 카드 표시를 갱신합니다.</summary>
    private void RefreshQuestPage()
    {
        bool hasQuest = HasActiveQuest;
        // 빈 목록에서는 카드 상세만 숨기고 하단 조작부는 유지합니다.
        SetActive(noQuestMessage == null ? null : noQuestMessage.gameObject, !hasQuest);
        SetActive(questCard == null ? null : questCard.gameObject, hasQuest);
        SetActive(questPointer == null ? null : questPointer.gameObject, true);
        SetActive(questPreviousPageButton == null ? null : questPreviousPageButton.gameObject, true);
        SetActive(questNextPageButton == null ? null : questNextPageButton.gameObject, true);
        SetActive(questBackButton == null ? null : questBackButton.gameObject, true);
        SetActive(questPageNumber == null ? null : questPageNumber.gameObject, true);
        SetActive(questName == null ? null : questName.gameObject, hasQuest);
        SetActive(questPrize == null ? null : questPrize.gameObject, hasQuest);
        SetActive(questLocation == null ? null : questLocation.gameObject, hasQuest);
        SetActive(questDescription == null ? null : questDescription.gameObject, hasQuest);
        SetActive(showLocationButton, hasQuest);
        questPage = hasQuest ? Mathf.Clamp(questPage, 0, ActiveQuestCount - 1) : 0;
        if (questPageNumber != null) questPageNumber.text = hasQuest ? (questPage + 1) + " / " + ActiveQuestCount : "0 / 0";
        if (!hasQuest) return;

        QuestDefinition quest = QuestRegistry.GetActiveQuest(questPage);
        if (quest == null) return;

        // 퀘스트 정의에 지정된 대상이 있을 때만 위치 찾기를 사용할 수 있습니다.
        var locationButton = showLocationButton == null ? null : showLocationButton.GetComponent<UButton>();
        if (locationButton != null) locationButton.interactable = quest.TrackingTarget != QuestTrackingTarget.None;
        if (questName != null) questName.text = quest.Title;
        if (questPrize != null) questPrize.text = quest.RewardText;
        if (questLocation != null) questLocation.text = quest.LocationText;
        if (questDescription != null)
        {
            questDescription.text = quest.Description;
            if (quest.RequiredCleanupCount > 0)
                questDescription.text += "\n쓰레기 수집: " + QuestRegistry.GetCleanupCount(quest.Id) + " / " + quest.RequiredCleanupCount;
        }
    }

    /// <summary>퀘스트 카드와 세 하단 버튼 중 하나를 선택하고 포인터 크기를 대상에 맞춥니다.</summary>
    private void SelectQuest(QuestSelection target)
    {
        if ((target == QuestSelection.Card || target == QuestSelection.Location) && !HasActiveQuest)
            target = QuestSelection.Back;
        questSelection = target;
        EventSystem.current?.SetSelectedGameObject(null);
        RectTransform targetRect = target switch
        {
            QuestSelection.Card => questCard,
            QuestSelection.Location => showLocationButton == null ? null : showLocationButton.GetComponent<RectTransform>(),
            QuestSelection.PreviousPage => questPreviousPageButton == null ? null : questPreviousPageButton.GetComponent<RectTransform>(),
            QuestSelection.NextPage => questNextPageButton == null ? null : questNextPageButton.GetComponent<RectTransform>(),
            QuestSelection.Back => questBackButton == null ? null : questBackButton.GetComponent<RectTransform>(),
            _ => null
        };
        if (targetRect == null || questPointer == null) return;

        // 카드와 아이콘 버튼은 대상과 같은 크기로 포인터를 표시합니다.
        MovePointerToTarget(questPointer, targetRect, Vector2.zero);
    }

    /// <summary>퀘스트 카드에서는 좌/우로 페이지를 넘기고, 하단 버튼에서는 인접한 버튼 또는 카드로 이동합니다.</summary>
    private void UpdateQuestNavigation()
    {
        if (Keyboard.current == null) return;
        bool left = Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame;
        bool right = Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame;
        bool up = Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame;
        bool down = Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame;

        if (questSelection == QuestSelection.Card)
        {
            // 카드에 포인터가 있을 때는 좌우 키를 페이지 넘김으로 사용합니다.
            if (left) ChangeQuestPage(-1);
            else if (right) ChangeQuestPage(1);
            else if (down || GameplayInput.ConfirmPressed) SelectQuest(QuestSelection.Location);
            return;
        }

        if (questSelection == QuestSelection.Location)
        {
            if (up) SelectQuest(QuestSelection.Card);
            else if (down) SelectQuest(QuestSelection.Back);
            else if (left) ChangeQuestPage(-1);
            else if (right) ChangeQuestPage(1);
            else if (GameplayInput.ConfirmPressed) TrackDisplayedQuest();
            return;
        }

        // 페이지 버튼 아래에서도 뒤로가기를 바로 선택할 수 있습니다.
        if (down) { SelectQuest(QuestSelection.Back); return; }
        // 하단 버튼에서 위를 누르면 퀘스트 카드로, 퀘스트가 없으면 뒤로가기로 되돌립니다.
        if (up) { SelectQuest(HasActiveQuest ? QuestSelection.Location : QuestSelection.Back); return; }
        if (questSelection == QuestSelection.Back)
        {
            if (left) SelectQuest(QuestSelection.NextPage);
            else if (right) SelectQuest(QuestSelection.PreviousPage);
            else if (GameplayInput.ConfirmPressed) GoBack();
            return;
        }
        if (questSelection == QuestSelection.PreviousPage)
        {
            if (left) SelectQuest(QuestSelection.Back);
            else if (right) SelectQuest(QuestSelection.NextPage);
            else if (GameplayInput.ConfirmPressed) ChangeQuestPage(-1);
            return;
        }
        if (questSelection == QuestSelection.NextPage)
        {
            if (left) SelectQuest(QuestSelection.PreviousPage);
            else if (right) SelectQuest(QuestSelection.Back);
            else if (GameplayInput.ConfirmPressed) ChangeQuestPage(1);
        }
    }

    private void InitializeSettingsNavigation()
    {
        settingsLeftButtons.Clear();
        settingsMiddleTexts.Clear();
        settingsRightButtons.Clear();
        settingsPanels.Clear();
        settingsBackButton = Find("SettingsMenu/GoBacktoInv(Esc)")?.GetComponent<UButton>();
        EnsureExtraSettingsRows();

        // 기존 화면 패널을 그대로 사용합니다. 왼쪽 카테고리를 선택하는 즉시
        // 해당 패널(가운데 설명과 오른쪽 값 버튼)을 미리 표시합니다.
        AddSettingsCategory("GeneralSettings", "GeneralSettingsWindow");
        EnsureSoundSettings();
        AddSettingsCategory("SoundSettings", "SoundSettingsWindow");
        AddSettingsCategory("ControlSettings", "ControlSettingsWindow");
        SetActive(Find("SettingsMenu/GraphicSettings"), true);
        AddSettingsCategory("GraphicSettings", "GraphicSettingsWindow");
        AddSettingsCategory("OtherSettings", null);

        // 가운데에는 이미 씬에 있는 설명 텍스트를 사용합니다. 새 버튼 UI를 만들지 않습니다.
        AddSettingsItem(0, "GeneralSettingsName1");
        AddSettingsItem(0, "GeneralSettingsName1 (1)", "OnOffbutton1");
        EnsureQuestGuideSetting();
        AddSettingsItem(0, "FontSizeLabel", "FontSizeSmall", "FontSizeNormal", "FontSizeLarge");
        for (int i = 0; i < soundSliders.Length; i++)
            AddSettingsItem(1, "SoundLabel" + i);
        AddSettingsItem(2, "GeneralSettingsName1", "Key1", "Key2", "Key3");
        AddSettingsItem(2, "GeneralSettingsName1 (1)", "Key1 (1)", "Key2 (1)", "FastKey3");
        AddSettingsItem(2, "MenuSettingsName", "MenuKey1", "MenuKey2", "MenuKey3");
        AddSettingsItem(2, "HistorySettingsName", "HistoryKey1", "HistoryKey2", "HistoryKey3");
        // 프리팹에 남은 이전 행이 실제 키 설정 행 위에 겹치지 않도록 숨깁니다.
        SetActive(Find("SettingsMenu/ControlSettingsWindow/GeneralSettingsName1 (2)"), false);
        SetActive(Find("SettingsMenu/ControlSettingsWindow/Key1 (2)"), false);
        SetActive(Find("SettingsMenu/ControlSettingsWindow/Key2 (2)"), false);
        SetActive(Find("SettingsMenu/ControlSettingsWindow/Key3 (2)"), false);
        SetActive(Find("SettingsMenu/ControlSettingsWindow/Key3 (1)"), false);
        ConfigureResolutionOptions();
        AddSettingsItem(GraphicsCategoryIndex, "GeneralSettingsName1", "Key1", "Key2", "Key3");
        AddSettingsItem(GraphicsCategoryIndex, "ScreenModeLabel", "FullScreenButton", "WindowedButton");

        ConfigureDialogueSpeedSlider();
        ConfigureDialogueAutoAccelerationButton();
        ConfigureKeyBindingButtons();
        LayoutAdditionalSettingsRows();
    }

    // 기존 글자와 버튼 모양을 재사용하며 구버전 씬에는 같은 이름으로 보충합니다.
    private void EnsureExtraSettingsRows()
    {
        var general = Find("SettingsMenu/GeneralSettingsWindow")?.transform;
        var controls = Find("SettingsMenu/ControlSettingsWindow")?.transform;
        var graphics = Find("SettingsMenu/GraphicSettingsWindow")?.transform;
        if (general == null || controls == null || graphics == null) return;
        var textTemplate = general.Find("GeneralSettingsName1")?.GetComponent<Text>();
        var buttonTemplate = controls.Find("Key1")?.GetComponent<UButton>();
        if (textTemplate == null || buttonTemplate == null) return;
        EnsureSettingLabel(general, "FontSizeLabel", "글자 크기", textTemplate, -90f);
        string[] names = { "FontSizeSmall", "FontSizeNormal", "FontSizeLarge" };
        string[] captions = { "작게", "기본", "크게" };
        int[] percentages = { 80, 100, 120 };
        for (int i = 0; i < names.Length; i++)
        {
            var button = EnsureSettingButton(general, names[i], captions[i], buttonTemplate, -90f);
            int percentage = percentages[i];
            button.onClick.AddListener(() => GameSettings.TextSizePercent = percentage);
        }
        EnsureSettingLabel(controls, "HistorySettingsName", "대화 기록 보기", textTemplate, -90f);
        for (int i = 1; i <= 3; i++)
            EnsureSettingButton(controls, "HistoryKey" + i, i == 1 ? "V" : "없음", buttonTemplate, -90f);
        EnsureSettingLabel(graphics, "ScreenModeLabel", "화면 모드", textTemplate, 100f);
        EnsureSettingButton(graphics, "FullScreenButton", "전체화면", buttonTemplate, 100f)
            .onClick.AddListener(() => GameSettings.SetFullScreen(true));
        EnsureSettingButton(graphics, "WindowedButton", "창모드", buttonTemplate, 100f)
            .onClick.AddListener(() => GameSettings.SetFullScreen(false));
    }

    private static void EnsureSettingLabel(Transform parent, string name, string caption, Text template, float y)
    {
        var label = parent.Find(name)?.GetComponent<Text>();
        if (label == null) { label = Instantiate(template, parent); label.name = name; }
        label.gameObject.SetActive(true);
        label.text = caption;
        label.font = template.font;
        label.fontStyle = template.fontStyle;
        label.color = template.color;
        label.rectTransform.anchoredPosition = new Vector2(-190f, y);
        FitSettingsText(label, 18);
    }

    private static UButton EnsureSettingButton(Transform parent, string name, string caption, UButton template, float y)
    {
        var button = parent.Find(name)?.GetComponent<UButton>();
        if (button == null)
        {
            button = Instantiate(template, parent);
            button.name = name;
            button.onClick = new UButton.ButtonClickedEvent();
        }
        button.gameObject.SetActive(true);
        // 씬에서 덮어쓴 버튼 그림과 글자색도 새 항목에 반영합니다.
        var sourceImage = template.GetComponent<Image>();
        var targetImage = button.GetComponent<Image>();
        if (sourceImage != null && targetImage != null)
        {
            targetImage.sprite = sourceImage.sprite;
            targetImage.color = sourceImage.color;
            targetImage.type = sourceImage.type;
            targetImage.material = sourceImage.material;
        }
        button.colors = template.colors;
        var rect = button.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        var label = button.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.text = caption;
            var sourceLabel = template.GetComponentInChildren<Text>(true);
            if (sourceLabel != null) { label.font = sourceLabel.font; label.fontStyle = sourceLabel.fontStyle; label.color = sourceLabel.color; }
        }
        return button;
    }

    private void LayoutAdditionalSettingsRows()
    {
        var general = Find("SettingsMenu/GeneralSettingsWindow")?.transform;
        SetSettingRowY(general, 85f, "GeneralSettingsName1", "DialogueSpeedSlider", "EtcNumber");
        SetSettingRowY(general, 25f, "GeneralSettingsName1 (1)", "OnOffbutton1");
        SetSettingRowY(general, -35f, "QuestGuideLabel", "QuestGuideToggle");
        SetSettingRowY(general, -95f, "FontSizeLabel", "FontSizeSmall", "FontSizeNormal", "FontSizeLarge");
        var controls = Find("SettingsMenu/ControlSettingsWindow")?.transform;
        SetSettingRowY(controls, 85f, "GeneralSettingsName1", "Key1", "Key2", "Key3");
        SetSettingRowY(controls, 25f, "GeneralSettingsName1 (1)", "Key1 (1)", "Key2 (1)", "FastKey3");
        SetSettingRowY(controls, -35f, "MenuSettingsName", "MenuKey1", "MenuKey2", "MenuKey3");
        SetSettingRowY(controls, -95f, "HistorySettingsName", "HistoryKey1", "HistoryKey2", "HistoryKey3");
        var graphics = Find("SettingsMenu/GraphicSettingsWindow")?.transform;
        SetSettingRowY(graphics, 85f, "GeneralSettingsName1", "Key1", "Key2", "Key3");
        SetSettingRowY(graphics, 5f, "ScreenModeLabel", "FullScreenButton", "WindowedButton");
    }

    private static void SetSettingRowY(Transform panel, float y, params string[] names)
    {
        if (panel == null) return;
        foreach (string name in names)
        {
            var rect = panel.Find(name) as RectTransform;
            if (rect != null) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }
    }

    private void EnsureSoundSettings()
    {
        var general = Find("SettingsMenu/GeneralSettingsWindow")?.GetComponent<RectTransform>();
        var template = general?.Find("DialogueSpeedSlider")?.GetComponent<Slider>();
        var textTemplate = general?.Find("GeneralSettingsName1")?.GetComponent<Text>();
        if (template == null || textTemplate == null) return;
        var panel = Find("SettingsMenu/SoundSettingsWindow")?.GetComponent<RectTransform>();
        if (panel == null)
        {
            panel = Instantiate(general, general.parent);
            panel.name = "SoundSettingsWindow";
            foreach (Transform child in panel)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
        // 프리팹과 씬의 패널 크기가 달라도 현재 일반 설정 영역에 맞춥니다.
        panel.anchorMin = general.anchorMin;
        panel.anchorMax = general.anchorMax;
        panel.pivot = general.pivot;
        panel.anchoredPosition = general.anchoredPosition;
        panel.sizeDelta = general.sizeDelta;
        panel.localScale = general.localScale;
        var background = panel.GetComponent<Image>();
        if (background != null) background.enabled = false;
        var names = new[] { "전체음향", "배경음악", "효과음", "환경음" };
        for (int i = 0; i < names.Length; i++)
        {
            float y = 85f - i * 55f;
            var label = panel.Find("SoundLabel" + i)?.GetComponent<Text>();
            if (label == null)
            {
                label = Instantiate(textTemplate, panel);
                label.name = "SoundLabel" + i;
            }
            label.text = names[i];
            label.color = textTemplate.color;
            label.font = textTemplate.font;
            label.rectTransform.anchoredPosition = new Vector2(-150f, y);
            label.rectTransform.sizeDelta = new Vector2(120f, 36f);
            FitSettingsText(label, 18);
            var valueLabel = panel.Find("SoundValue" + i)?.GetComponent<Text>();
            if (valueLabel == null)
            {
                valueLabel = Instantiate(textTemplate, panel);
                valueLabel.name = "SoundValue" + i;
            }
            valueLabel.rectTransform.anchoredPosition = new Vector2(180f, y);
            valueLabel.color = textTemplate.color;
            valueLabel.font = textTemplate.font;
            valueLabel.rectTransform.sizeDelta = new Vector2(65f, 36f);
            FitSettingsText(valueLabel, 16);
            var slider = panel.Find("SoundSlider" + i)?.GetComponent<Slider>();
            if (slider == null)
            {
                slider = Instantiate(template, panel);
                slider.name = "SoundSlider" + i;
            }
            slider.GetComponent<RectTransform>().anchoredPosition = new Vector2(30f, y);
            slider.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 36f);
            ConfigureSoundSliderHandle(slider);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.onValueChanged = new Slider.SliderEvent();
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(GameAudioSettings.GetPercentage(i));
            valueLabel.text = GameAudioSettings.GetPercentage(i) + "%";
            int index = i;
            // 각 음량 채널에 변경을 적용하고 다음 실행에서도 유지하도록 저장합니다.
            slider.onValueChanged.AddListener(value =>
            {
                GameAudioSettings.SetPercentage(index, Mathf.RoundToInt(value));
                valueLabel.text = GameAudioSettings.GetPercentage(index) + "%";
                SelectSettingsItem(1, index, true);
            });
            soundSliders[i] = slider;
        }
    }

    private static void ConfigureSoundSliderHandle(Slider slider)
    {
        var handle = slider.handleRect;
        if (handle == null || handle.parent is not RectTransform area) return;
        // Slider가 값을 바꿀 때 손잡이를 세로로 다시 늘리므로 부모 영역의 높이를 고정합니다.
        var min = area.anchorMin;
        var max = area.anchorMax;
        min.y = max.y = .5f;
        area.anchorMin = min;
        area.anchorMax = max;
        area.sizeDelta = new Vector2(area.sizeDelta.x, 20f);
        area.anchoredPosition = new Vector2(area.anchoredPosition.x, 0f);
        min = handle.anchorMin;
        max = handle.anchorMax;
        min.y = 0f;
        max.y = 1f;
        handle.anchorMin = min;
        handle.anchorMax = max;
        handle.sizeDelta = new Vector2(12f, 0f);
        handle.anchoredPosition = new Vector2(handle.anchoredPosition.x, 0f);
        handle.localScale = Vector3.one;
    }

    private void ConfigureResolutionOptions()
    {
        var panel = Find("SettingsMenu/GraphicSettingsWindow")?.transform;
        if (panel == null) return;
        var label = panel.Find("GeneralSettingsName1")?.GetComponent<Text>();
        if (label != null) label.text = "해상도";
        var first = panel.Find("Key1")?.GetComponent<UButton>();
        var second = panel.Find("Key2")?.GetComponent<UButton>();
        if (first == null || second == null) return;

        var third = panel.Find("Key3")?.GetComponent<UButton>();
        if (third == null) { third = Instantiate(first, panel); third.name = "Key3"; }
        var buttons = new[] { first, second, third };
        var sourceImage = first.GetComponent<Image>();
        var sourceCaption = first.GetComponentInChildren<Text>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            // 씬에 미리 저장된 세 번째 버튼도 첫 버튼과 같은 이미지와 글자색을 사용합니다.
            var image = button.GetComponent<Image>();
            if (image != null && sourceImage != null && button != first)
            {
                image.sprite = sourceImage.sprite;
                image.overrideSprite = null;
                image.color = sourceImage.color;
                image.type = sourceImage.type;
                image.preserveAspect = sourceImage.preserveAspect;
                image.material = sourceImage.material;
                button.targetGraphic = image;
                button.transition = first.transition;
                button.colors = first.colors;
                button.spriteState = first.spriteState;
            }
            var resolution = WindowResolutions[i];
            var caption = button.GetComponentInChildren<Text>(true);
            if (button != first) CopySettingTextStyle(caption, sourceCaption);
            if (caption != null) caption.text = $"{resolution.x}×{resolution.y}";
            // 화면비에 맞춰 카메라를 자르는 대신 실제 출력 해상도를 바꿉니다.
            button.onClick.AddListener(() => GameSettings.SetResolution(resolution));
        }
        if (label != null) LayoutThreeButtonRow((RectTransform)panel, label.rectTransform, new List<UButton>(buttons), 13);
    }

    // 해상도와 키 설정의 세 버튼을 같은 열에 놓고 행 사이 여백을 유지합니다.
    private static void LayoutThreeButtonRow(RectTransform panel, RectTransform label, List<UButton> buttons, int captionSize)
    {
        // 해상도는 숫자가 길어 이름 열의 여백을 줄이고 종이 버튼을 더 크게 배치합니다.
        bool resolutionRow = panel.name == "GraphicSettingsWindow" && label.name == "GeneralSettingsName1" && buttons.Count == 3;
        float padding = resolutionRow ? 2f : 6f;
        float gap = resolutionRow ? 4f : 8f;
        float labelWidth = resolutionRow ? 80f : 104f;
        float buttonHeight = resolutionRow ? 72f : 56f;
        float width = (panel.rect.width - padding * 2 - labelWidth - gap * 3) / buttons.Count;
        float left = -panel.rect.width * 0.5f + padding;
        float y = label.anchoredPosition.y;
        label.anchorMin = label.anchorMax = label.pivot = new Vector2(0.5f, 0.5f);
        label.sizeDelta = new Vector2(labelWidth, label.sizeDelta.y);
        label.anchoredPosition = new Vector2(left + labelWidth * 0.5f, y);
        FitSettingsText(label.GetComponent<Text>(), 18);

        for (int i = 0; i < buttons.Count; i++)
        {
            var rect = (RectTransform)buttons[i].transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, buttonHeight);
            rect.anchoredPosition = new Vector2(left + labelWidth + gap + width * 0.5f + i * (width + gap), y);
            var caption = buttons[i].GetComponentInChildren<Text>(true);
            if (caption == null) continue;
            var captionRect = caption.rectTransform;
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(8f, 6f);
            captionRect.offsetMax = new Vector2(-8f, -6f);
            if (resolutionRow)
            {
                // 원본 종이 이미지의 바깥 투명 여백을 제외한 영역 안에만 숫자를 표시합니다.
                captionRect.anchorMin = new Vector2(.18f, .25f);
                captionRect.anchorMax = new Vector2(.82f, .70f);
                captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
                caption.alignment = TextAnchor.MiddleCenter;
            }
            FitSettingsText(caption, captionSize);
        }
    }

    private static void FitSettingsText(Text label, int maxSize)
    {
        if (label == null) return;
        label.fontSize = maxSize;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = maxSize;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
    }

    // 퀘스트 안내 항목도 현재 씬의 일반 설정 디자인을 그대로 사용합니다.
    private UButton questGuideToggle;
    private void EnsureQuestGuideSetting()
    {
        var parent = Find("SettingsMenu/GeneralSettingsWindow")?.transform;
        if (parent == null) return;
        var label = parent.Find("QuestGuideLabel")?.GetComponent<Text>();
        questGuideToggle = parent.Find("QuestGuideToggle")?.GetComponent<UButton>();
        if (questGuideToggle == null) return;
        questGuideToggle.onClick.RemoveListener(ToggleQuestGuide);
        questGuideToggle.onClick.AddListener(ToggleQuestGuide);
        // 위치 안내는 행동 창의 살펴보기로 표시합니다.
        if (label != null) label.gameObject.SetActive(false);
        questGuideToggle.gameObject.SetActive(false);
    }

    private static void CopySettingTextStyle(Text target, Text source)
    {
        if (target == null || source == null) return;
        target.font = source.font;
        target.fontSize = source.fontSize;
        target.fontStyle = source.fontStyle;
        target.color = source.color;
        target.alignment = source.alignment;
        target.lineSpacing = source.lineSpacing;
        target.resizeTextForBestFit = source.resizeTextForBestFit;
        target.resizeTextMinSize = source.resizeTextMinSize;
        target.resizeTextMaxSize = source.resizeTextMaxSize;
        target.horizontalOverflow = source.horizontalOverflow;
        target.verticalOverflow = source.verticalOverflow;
        var rect = target.rectTransform;
        var sourceRect = source.rectTransform;
        rect.anchorMin = sourceRect.anchorMin;
        rect.anchorMax = sourceRect.anchorMax;
        rect.pivot = sourceRect.pivot;
        rect.sizeDelta = sourceRect.sizeDelta;
        rect.anchoredPosition = sourceRect.anchoredPosition;
    }

    private void ToggleQuestGuide()
    {
        QuestGuideState.SetVisible(!QuestGuideState.Visible);
        RefreshQuestGuideLabel();
    }

    private void RefreshQuestGuideLabel()
    {
        var label = questGuideToggle == null ? null : questGuideToggle.GetComponentInChildren<Text>(true);
        if (label != null) label.text = QuestGuideState.Visible ? "켜짐" : "꺼짐";
    }

    private void ConfigureDialogueSpeedSlider()
    {
        dialogueSpeedSlider ??= Find("SettingsMenu/GeneralSettingsWindow/DialogueSpeedSlider")?.GetComponent<Slider>();
        if (dialogueSpeedSlider == null) return;

        var rowLabel = Find("SettingsMenu/GeneralSettingsWindow/GeneralSettingsName1")?.GetComponent<RectTransform>();
        float rowY = rowLabel != null ? rowLabel.anchoredPosition.y : 85f;
        var sliderRect = dialogueSpeedSlider.GetComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(30f, rowY);
        sliderRect.sizeDelta = new Vector2(210f, 36f);
        var valueLabel = Find("SettingsMenu/GeneralSettingsWindow/EtcNumber")?.GetComponent<Text>();
        if (valueLabel != null)
        {
            valueLabel.rectTransform.anchoredPosition = new Vector2(180f, rowY);
            valueLabel.rectTransform.sizeDelta = new Vector2(65f, 36f);
            FitSettingsText(valueLabel, 16);
        }
        dialogueSpeedSlider.wholeNumbers = true;
        dialogueSpeedSlider.minValue = 1;
        dialogueSpeedSlider.maxValue = 5;
        dialogueSpeedSlider.onValueChanged.RemoveListener(OnDialogueSpeedSliderChanged);
        dialogueSpeedSlider.onValueChanged.AddListener(OnDialogueSpeedSliderChanged);
        dialogueSpeedSlider.SetValueWithoutNotify(dialogueSpeedValue);
        ApplyDialogueSpeed();
    }

    /// <summary>마우스 드래그 등으로 슬라이더가 바뀌면 값을 1~5 정수로 보정해 대화 시스템에 적용합니다.</summary>
    private void OnDialogueSpeedSliderChanged(float value)
    {
        dialogueSpeedValue = Mathf.Clamp(Mathf.RoundToInt(value), 1, 5);
        // wholeNumbers가 켜져 있어도 외부 코드가 소수 값을 넣을 수 있으므로 정수로 되돌립니다.
        if (!Mathf.Approximately(dialogueSpeedSlider.value, dialogueSpeedValue))
            dialogueSpeedSlider.SetValueWithoutNotify(dialogueSpeedValue);
        ApplyDialogueSpeed();
    }

    /// <summary>대화 자동 가속 버튼을 기본 꺼짐 상태로 준비하고 마우스 클릭을 연결합니다.</summary>
    private void ConfigureDialogueAutoAccelerationButton()
    {
        dialogueAutoAccelerationButton ??= Find("SettingsMenu/GeneralSettingsWindow/OnOffbutton1")?.GetComponent<UButton>();
        if (dialogueAutoAccelerationButton == null) return;

        dialogueAutoAccelerationButton.onClick.RemoveListener(ToggleDialogueAutoAcceleration);
        dialogueAutoAccelerationButton.onClick.AddListener(ToggleDialogueAutoAcceleration);
        ApplyDialogueAutoAcceleration();
        UpdateDialogueAutoAccelerationLabel();
    }

    /// <summary>자동 가속 상태를 반전하고, 실제 대화 시스템과 버튼 표시를 함께 갱신합니다.</summary>
    private void ToggleDialogueAutoAcceleration()
    {
        dialogueAutoAccelerationEnabled = !dialogueAutoAccelerationEnabled;
        ApplyDialogueAutoAcceleration();
        UpdateDialogueAutoAccelerationLabel();
    }

    /// <summary>대화창이 현재 비활성 상태여도 찾아 두어, 다음 대화부터 자동 가속이 적용되게 합니다.</summary>
    private void ApplyDialogueAutoAcceleration()
    {
        dialogueSystem ??= FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
        if (dialogueSystem != null) dialogueSystem.AutoFastForward = dialogueAutoAccelerationEnabled;
    }

    /// <summary>버튼의 기존 Text를 켜짐/꺼짐 상태 표시로 사용합니다.</summary>
    private void UpdateDialogueAutoAccelerationLabel()
    {
        if (dialogueAutoAccelerationButton == null) return;
        Text label = dialogueAutoAccelerationButton.GetComponentInChildren<Text>(true);
        if (label != null) label.text = dialogueAutoAccelerationEnabled ? "켜짐" : "꺼짐";
    }

    /// <summary>조작 설정의 12개 슬롯을 키 표시와 클릭 기반 키 캡처에 연결합니다.</summary>
    private void ConfigureKeyBindingButtons()
    {
        keyBindingButtons.Clear();
        string[] names =
        {
            "Key1", "Key2", "Key3",
            "Key1 (1)", "Key2 (1)", "FastKey3",
            "MenuKey1", "MenuKey2", "MenuKey3",
            "HistoryKey1", "HistoryKey2", "HistoryKey3"
        };

        foreach (string name in names)
        {
            UButton button = Find("SettingsMenu/ControlSettingsWindow/" + name)?.GetComponent<UButton>();
            // 버튼이 누락돼도 나머지 슬롯의 동작과 번호가 밀리지 않아야 합니다.
            keyBindingButtons.Add(button);
        }

        for (int i = 0; i < keyBindingButtons.Count; i++)
        {
            int bindingIndex = i;
            var button = keyBindingButtons[i];
            if (button != null) button.onClick.AddListener(() => BeginKeyBinding(bindingIndex));
        }
        RefreshKeyBindingLabels();
    }

    /// <summary>선택한 슬롯의 다음 키보드 입력을 기다립니다. 마우스 클릭은 슬롯을 비웁니다.</summary>
    private void BeginKeyBinding(int bindingIndex)
    {
        if (waitingForKeyBinding || Time.frameCount == keyBindingFinishedFrame ||
            bindingIndex < 0 || bindingIndex >= keyBindingButtons.Count || keyBindingButtons[bindingIndex] == null) return;
        SelectKeyBinding(bindingIndex);
        waitingForKeyBinding = true;
        keyBindingStartedFrame = Time.frameCount;
        SetKeyBindingLabel(bindingIndex, "입력 대기...");
    }

    private void UpdateKeyBindingCapture()
    {
        // 슬롯을 눌러 키 캡처를 시작한 클릭/확인 키는 다음 입력으로 처리하지 않습니다.
        if (Time.frameCount <= keyBindingStartedFrame) return;

        GameplayInput.ConfigurableAction action = (GameplayInput.ConfigurableAction)(selectedKeyBindingIndex / 3);
        int slot = selectedKeyBindingIndex % 3;
        // 버튼 클릭도 마우스를 뗄 때 발생하므로 같은 클릭으로 다른 슬롯이 열리지 않게 합니다.
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            GameplayInput.SetBinding(action, slot, null);
            FinishKeyBindingCapture();
            return;
        }

        if (GameplayInput.TryGetPressedKey(out UnityEngine.InputSystem.Key key))
        {
            // 다른 슬롯에 이미 있는 키는 현재 슬롯을 '없음'으로 만들고 기존 키는 유지합니다.
            GameplayInput.SetBinding(action, slot, key);
            FinishKeyBindingCapture();
        }
    }

    /// <summary>키 입력 대기 상태를 끝내고, 중복 키 검사 결과를 포함한 모든 슬롯 표시를 새로 고칩니다.</summary>
    private void FinishKeyBindingCapture()
    {
        waitingForKeyBinding = false;
        keyBindingFinishedFrame = Time.frameCount;
        RefreshKeyBindingLabels();
        SelectKeyBinding(selectedKeyBindingIndex);
    }

    /// <summary>12개 버튼 인덱스를 동작 4종×각 3슬롯 구조로 변환해 표시 문자열을 갱신합니다.</summary>
    private void RefreshKeyBindingLabels()
    {
        for (int i = 0; i < keyBindingButtons.Count; i++)
        {
            GameplayInput.ConfigurableAction action = (GameplayInput.ConfigurableAction)(i / 3);
            SetKeyBindingLabel(i, GameplayInput.GetBindingLabel(action, i % 3));
        }
    }

    private void SetKeyBindingLabel(int bindingIndex, string label)
    {
        if (bindingIndex < 0 || bindingIndex >= keyBindingButtons.Count) return;
        Text text = keyBindingButtons[bindingIndex]?.GetComponentInChildren<Text>(true);
        if (text != null) text.text = label;
    }

    /// <summary>조작 키 행 수에 맞춰 포인터를 상하좌우로 이동합니다.</summary>
    private void UpdateKeyBindingNavigation(bool moveUp, bool moveDown, bool confirm)
    {
        if (keyBindingButtons.Count < 9) return;
        if (confirm)
        {
            BeginKeyBinding(selectedKeyBindingIndex);
            return;
        }

        int row = selectedKeyBindingIndex / 3;
        int column = selectedKeyBindingIndex % 3;
        int rows = keyBindingButtons.Count / 3;
        if (moveUp) row = (row + rows - 1) % rows;
        else if (moveDown)
        {
            if (row == rows - 1) { SelectSettingsBack(); return; }
            row++;
        }
        else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
        {
            if (column == 0) { ReturnToSettingsLeft(); return; }
            column--;
        }
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
        {
            if (column == 2) { SelectSettingsBack(); return; }
            column++;
        }
        else return;

        SelectKeyBinding(row * 3 + column);
    }

    private void SelectKeyBinding(int bindingIndex)
    {
        if (bindingIndex < 0 || bindingIndex >= keyBindingButtons.Count || keyBindingButtons[bindingIndex] == null) return;
        selectedKeyBindingIndex = bindingIndex;
        settingsStage = SettingsStage.Right;
        settingsMiddleIndex = bindingIndex / 3;
        settingsRightIndex = bindingIndex % 3;
        ShowSettingsPanels();
        MoveSettingsPointerTo(keyBindingButtons[bindingIndex]);
    }

    /// <summary>왼쪽 카테고리 버튼과, 선택 시 미리 보일 가운데/오른쪽 패널을 같은 인덱스로 묶습니다.</summary>
    private void AddSettingsCategory(string leftButtonName, string panelName)
    {
        UButton leftButton = Find("SettingsMenu/" + leftButtonName)?.GetComponent<UButton>();
        GameObject panel = string.IsNullOrEmpty(panelName) ? null : Find("SettingsMenu/" + panelName);
        if (leftButton == null) return;

        int categoryIndex = settingsLeftButtons.Count;
        // 마우스로 카테고리를 클릭해도 가운데 단계를 강제하지 않습니다.
        // 오른쪽에 미리 보이는 값 버튼을 곧바로 누를 수 있습니다.
        leftButton.onClick.AddListener(() => SelectSettingsCategory(categoryIndex));
        settingsLeftButtons.Add(leftButton);
        settingsMiddleTexts.Add(new List<RectTransform>());
        settingsRightButtons.Add(new List<List<UButton>>());
        settingsPanels.Add(panel);
    }

    /// <summary>가운데 설명 텍스트와 그 설명에 속한 오른쪽 값 버튼을 연결합니다.</summary>
    private void AddSettingsItem(int categoryIndex, string middleTextName, params string[] rightButtonNames)
    {
        if (categoryIndex < 0 || categoryIndex >= settingsPanels.Count) return;
        GameObject panel = settingsPanels[categoryIndex];
        RectTransform middleText = panel == null ? null : panel.transform.Find(middleTextName)?.GetComponent<RectTransform>();
        if (middleText == null) return;

        int itemIndex = settingsMiddleTexts[categoryIndex].Count;
        List<UButton> rightButtons = new();
        foreach (string buttonName in rightButtonNames)
        {
            UButton rightButton = panel.transform.Find(buttonName)?.GetComponent<UButton>();
            if (rightButton != null) rightButtons.Add(rightButton);
        }
        if (rightButtons.Count >= 2 && rightButtons.Count <= 3)
            LayoutThreeButtonRow((RectTransform)panel.transform, middleText, rightButtons,
                categoryIndex == GraphicsCategoryIndex ? 13 : 16);
        for (int i = 0; i < rightButtons.Count; i++)
        {
            int controlIndex = i;
            if (categoryIndex != 2)
                rightButtons[i].onClick.AddListener(() => SelectSettingsControl(categoryIndex, itemIndex, controlIndex));
        }

        settingsMiddleTexts[categoryIndex].Add(middleText);
        settingsRightButtons[categoryIndex].Add(rightButtons);
    }

    /// <summary>설정의 왼쪽 카테고리 → 가운데 항목 → 오른쪽 값이라는 3단계 포인터 이동을 처리합니다.</summary>
    private void UpdateSettingsNavigation()
    {
        if (settingsLeftButtons.Count == 0 || Keyboard.current == null)
        {
            ResetSoundSliderRepeat();
            return;
        }
        if (settingsStage != SettingsStage.Right || settingsLeftIndex != 1 || waitingForKeyBinding)
            ResetSoundSliderRepeat();

        bool moveUp = Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame;
        bool moveDown = Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame;
        bool moveLeft = Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame;
        bool moveRight = Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame;
        bool confirm = GameplayInput.ConfirmPressed;

        if (waitingForKeyBinding)
        {
            UpdateKeyBindingCapture();
            return;
        }

        if (settingsStage == SettingsStage.Left)
        {
            if (moveUp)
            {
                if (settingsLeftIndex == 0) SelectSettingsBack();
                else SelectSettingsCategory(settingsLeftIndex - 1);
            }
            else if (moveDown)
            {
                if (settingsLeftIndex == settingsLeftButtons.Count - 1) SelectSettingsBack();
                else SelectSettingsCategory(settingsLeftIndex + 1);
            }
            else if (moveRight || confirm) EnterSettingsMiddle();
            return;
        }

        if (settingsStage == SettingsStage.Back)
        {
            if (moveUp)
            {
                var items = settingsMiddleTexts[settingsLeftIndex];
                if (items.Count > 0) SelectSettingsItem(settingsLeftIndex, items.Count - 1, true);
                else ReturnToSettingsLeft();
            }
            else if (moveLeft) ReturnToSettingsLeft();
            else if (moveDown) SelectSettingsCategory(0);
            else if (confirm)
            {
                if (closeTitleSettings != null) GoBack();
                else ReturnToMenu();
            }
            return;
        }

        List<RectTransform> middleTexts = settingsMiddleTexts[settingsLeftIndex];
        if (settingsStage == SettingsStage.Middle)
        {
            if (middleTexts.Count == 0) return;
            if (moveUp) SelectSettingsItem(settingsLeftIndex, (settingsMiddleIndex - 1 + middleTexts.Count) % middleTexts.Count, false);
            else if (moveDown) SelectSettingsItem(settingsLeftIndex, (settingsMiddleIndex + 1) % middleTexts.Count, false);
            else if (moveLeft) ReturnToSettingsLeft();
            else if (moveRight || confirm) EnterSettingsRight();
            return;
        }

        List<UButton> rightButtons = settingsRightButtons[settingsLeftIndex][settingsMiddleIndex];
        // 값 버튼에서도 위/아래로 다른 항목을 선택합니다. 키 지정 화면은 기존 슬롯 이동을 사용합니다.
        if (!IsControlKeyBindingSelected() && (moveUp || moveDown) && middleTexts.Count > 0)
        {
            if (moveDown && settingsMiddleIndex == middleTexts.Count - 1)
            {
                SelectSettingsBack();
                return;
            }
            int next = (settingsMiddleIndex + (moveDown ? 1 : -1) + middleTexts.Count) % middleTexts.Count;
            SelectSettingsItem(settingsLeftIndex, next, true);
            return;
        }
        if (!IsSettingsSliderSelected() && !IsControlKeyBindingSelected() && moveLeft && settingsRightIndex == 0)
        {
            ReturnToSettingsMiddle();
            return;
        }
        if (IsDialogueSpeedSelected())
        {
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
                SetDialogueSpeed(dialogueSpeedValue - 1);
            else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
                SetDialogueSpeed(dialogueSpeedValue + 1);
            else if (confirm)
                ReturnToSettingsMiddle();
            return;
        }
        if (settingsLeftIndex == 1 && soundSliders[settingsMiddleIndex] != null)
        {
            if (confirm)
            {
                ResetSoundSliderRepeat();
                ReturnToSettingsMiddle();
                return;
            }
            bool leftHeld = Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed;
            bool rightHeld = Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed;
            int direction = leftHeld == rightHeld ? 0 : leftHeld ? -1 : 1;
            bool pressed = direction < 0 ? moveLeft : direction > 0 && moveRight;
            AdjustSoundSlider(soundSliders[settingsMiddleIndex], direction, pressed, Time.unscaledTime);
            return;
        }

        if (IsDialogueAutoAccelerationSelected() && confirm)
        {
            ToggleDialogueAutoAcceleration();
            return;
        }


        if (IsControlKeyBindingSelected())
        {
            UpdateKeyBindingNavigation(moveUp, moveDown, confirm);
            return;
        }

        // 맨 오른쪽 값 버튼에서 오른쪽으로 이동하면 뒤로가기를 선택합니다.
        if (rightButtons.Count == 0) return;
        if ((settingsLeftIndex == GraphicsCategoryIndex || settingsLeftIndex == 0 && settingsMiddleIndex == 3) && confirm)
        {
            rightButtons[settingsRightIndex].onClick.Invoke();
            return;
        }
        if (moveRight && settingsRightIndex == rightButtons.Count - 1)
        {
            SelectSettingsBack();
            return;
        }
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            SelectSettingsControl(settingsLeftIndex, settingsMiddleIndex, (settingsRightIndex - 1 + rightButtons.Count) % rightButtons.Count);
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            SelectSettingsControl(settingsLeftIndex, settingsMiddleIndex, (settingsRightIndex + 1) % rightButtons.Count);
    }

    /// <summary>카테고리를 바꾸면 가운데·오른쪽 선택을 첫 항목으로 초기화하고 해당 패널을 표시합니다.</summary>
    private void SelectSettingsBack()
    {
        if (settingsBackButton == null) return;
        settingsStage = SettingsStage.Back;
        MoveSettingsPointerTo(settingsBackButton);
    }

    private void SelectSettingsCategory(int categoryIndex)
    {
        if (waitingForKeyBinding || Time.frameCount == keyBindingFinishedFrame) return;
        if (settingsLeftButtons.Count == 0) return;
        settingsLeftIndex = Mathf.Clamp(categoryIndex, 0, settingsLeftButtons.Count - 1);
        settingsMiddleIndex = 0;
        settingsRightIndex = 0;
        settingsStage = SettingsStage.Left;
        ShowSettingsPanels();
        MoveSettingsPointerTo(settingsLeftButtons[settingsLeftIndex]);
    }

    /// <summary>왼쪽 카테고리에서 확인 키를 눌렀을 때 가운데 설명 텍스트 선택으로 진입합니다.</summary>
    private void EnterSettingsMiddle()
    {
        if (settingsLeftButtons.Count == 0) return;
        if (settingsMiddleTexts[settingsLeftIndex].Count == 0) return;

        settingsMiddleIndex = Mathf.Clamp(settingsMiddleIndex, 0, settingsMiddleTexts[settingsLeftIndex].Count - 1);
        EnterSettingsRight();
    }

    private void SelectSettingsItem(int categoryIndex, int itemIndex, bool moveToRight)
    {
        if (categoryIndex < 0 || categoryIndex >= settingsMiddleTexts.Count) return;
        if (categoryIndex != settingsLeftIndex) SelectSettingsCategory(categoryIndex);
        if (settingsMiddleTexts[categoryIndex].Count == 0) return;

        settingsStage = SettingsStage.Middle;
        settingsMiddleIndex = Mathf.Clamp(itemIndex, 0, settingsMiddleTexts[categoryIndex].Count - 1);
        settingsRightIndex = 0;
        ShowSettingsPanels();
        // 설명 글씨는 선택하지 않고 해당 조작 버튼/슬라이더로 바로 이동합니다.
        EnterSettingsRight();
    }

    /// <summary>가운데 항목의 종류에 따라 슬라이더·키 슬롯·일반 버튼 중 알맞은 오른쪽 조작으로 진입합니다.</summary>
    private void EnterSettingsRight()
    {
        if (IsSettingsSliderSelected())
        {
            settingsStage = SettingsStage.Right;
            ShowSettingsPanels();
            MoveSettingsPointerToSlider();
            return;
        }

        if (settingsLeftIndex == 2)
        {
            SelectKeyBinding(settingsMiddleIndex * 3);
            return;
        }

        List<UButton> rightButtons = settingsRightButtons[settingsLeftIndex][settingsMiddleIndex];
        if (rightButtons.Count == 0) return;

        settingsStage = SettingsStage.Right;
        settingsRightIndex = Mathf.Clamp(settingsRightIndex, 0, rightButtons.Count - 1);
        ShowSettingsPanels();
        MoveSettingsPointerTo(rightButtons[settingsRightIndex]);
    }

    private void SelectSettingsControl(int categoryIndex, int itemIndex, int controlIndex)
    {
        if (categoryIndex == 2)
        {
            SelectKeyBinding(itemIndex * 3 + controlIndex);
            return;
        }

        if (categoryIndex != settingsLeftIndex || itemIndex != settingsMiddleIndex)
            SelectSettingsItem(categoryIndex, itemIndex, false);
        List<UButton> rightButtons = settingsRightButtons[categoryIndex][itemIndex];
        if (rightButtons.Count == 0) return;

        settingsStage = SettingsStage.Right;
        settingsRightIndex = Mathf.Clamp(controlIndex, 0, rightButtons.Count - 1);
        ShowSettingsPanels();
        MoveSettingsPointerTo(rightButtons[settingsRightIndex]);
    }

    /// <summary>설명 글씨를 건너뛰고 카테고리 버튼으로 돌아갑니다.</summary>
    private void ReturnToSettingsMiddle()
    {
        ReturnToSettingsLeft();
    }

    /// <summary>가운데 항목에서 Esc를 눌렀을 때 현재 카테고리를 유지한 채 왼쪽 열로 돌아갑니다.</summary>
    private void ReturnToSettingsLeft()
    {
        settingsStage = SettingsStage.Left;
        ShowSettingsPanels();
        MoveSettingsPointerTo(settingsLeftButtons[settingsLeftIndex]);
    }

    /// <summary>선택된 카테고리의 패널만 표시합니다. 패널이 없는 카테고리는 모두 숨깁니다.</summary>
    private void ShowSettingsPanels()
    {
        for (int i = 0; i < settingsPanels.Count; i++)
            SetActive(settingsPanels[i], i == settingsLeftIndex && settingsPanels[i] != null);
    }

    private void MoveSettingsPointerTo(UButton target)
    {
        if (target == null || settingsPointer == null) return;
        EventSystem.current?.SetSelectedGameObject(null);
        RectTransform targetRect = target.GetComponent<RectTransform>();
        MovePointerToTarget(settingsPointer, targetRect, GetPointerPadding(targetRect));
    }

    private bool IsDialogueSpeedSelected() => settingsLeftIndex == 0 && settingsMiddleIndex == 0;
    private void ResetSoundSliderRepeat()
    {
        repeatingSoundSlider = null;
        soundRepeatDirection = 0;
        nextSoundRepeatTime = 0f;
    }

    private void AdjustSoundSlider(Slider slider, int direction, bool pressed, float now)
    {
        if (slider == null || direction == 0)
        {
            ResetSoundSliderRepeat();
            return;
        }
        if (pressed || repeatingSoundSlider != slider || soundRepeatDirection != direction)
        {
            repeatingSoundSlider = slider;
            soundRepeatDirection = direction;
            nextSoundRepeatTime = now + SoundRepeatDelay;
            if (pressed) slider.value += direction; // 짧게 누르면 1%씩 조절합니다.
            return;
        }
        if (now < nextSoundRepeatTime) return;
        // 길게 누르면 초당 약 60%씩 조절하며 메뉴의 시간 정지와 무관하게 움직입니다.
        int repeats = Mathf.FloorToInt((now - nextSoundRepeatTime) / SoundRepeatInterval) + 1;
        nextSoundRepeatTime += repeats * SoundRepeatInterval;
        slider.value += direction * 2 * repeats;
    }

    private bool IsSettingsSliderSelected() => IsDialogueSpeedSelected() ||
        (settingsLeftIndex == 1 && settingsMiddleIndex >= 0 && settingsMiddleIndex < soundSliders.Length &&
         soundSliders[settingsMiddleIndex] != null);
    private bool IsDialogueAutoAccelerationSelected() => settingsLeftIndex == 0 && settingsMiddleIndex == 1;
    private bool IsControlKeyBindingSelected() => settingsLeftIndex == 2;

    private void SetDialogueSpeed(int value)
    {
        dialogueSpeedValue = Mathf.Clamp(value, 1, 5);
        if (dialogueSpeedSlider != null)
            dialogueSpeedSlider.SetValueWithoutNotify(dialogueSpeedValue);
        ApplyDialogueSpeed();
    }

    internal static void ApplyDialogueSettings(DialogueSystem dialogue)
    {
        dialogue.CharactersPerSecond = 5f * dialogueSpeedValue + 5f;
        dialogue.AutoFastForward = dialogueAutoAccelerationEnabled;
    }

    /// <summary>슬라이더 1~5를 DialogueCanvas의 초당 글자 수 10~30으로 변환합니다.</summary>
    private void ApplyDialogueSpeed()
    {
        // 마우스 드래그와 방향키 조절 모두 같은 현재 값을 표시합니다.
        var valueLabel = Find("SettingsMenu/GeneralSettingsWindow/EtcNumber")?.GetComponent<Text>();
        if (valueLabel != null) valueLabel.text = dialogueSpeedValue.ToString();
        dialogueSystem ??= FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
        if (dialogueSystem != null)
            dialogueSystem.CharactersPerSecond = 5f * dialogueSpeedValue + 5f;
    }

    private void MoveSettingsPointerToSlider()
    {
        var slider = settingsLeftIndex == 1 ? soundSliders[settingsMiddleIndex] : dialogueSpeedSlider;
        if (slider == null || settingsPointer == null) return;
        EventSystem.current?.SetSelectedGameObject(null);
        RectTransform sliderRect = slider.GetComponent<RectTransform>();
        MovePointerToTarget(settingsPointer, sliderRect, GetPointerPadding(sliderRect));
    }

    private void AddMenuButton(string name, UnityEngine.Events.UnityAction action)
    {
        UButton button = Find("Menu/" + name)?.GetComponent<UButton>();
        if (button == null) return;
        button.onClick.AddListener(action);
        menuButtons.Add(button);
    }

    private void AddSaveLoadButton(string name, int slot)
    {
        UButton button = Find("SaveLoadWindow/" + name)?.GetComponent<UButton>();
        if (button == null) return;
        button.onClick.AddListener(() => UseSlot(slot));
        saveLoadButtons.Add(button);
    }

    private void AddSaveLoadBackButton(string name)
    {
        UButton button = Find("SaveLoadWindow/" + name)?.GetComponent<UButton>();
        if (button == null) return;
        // 다른 메뉴와 동일하게 씬/프리팹에 지정된 뒤로가기 크기와 배치를 사용합니다.
        // 저장/불러오기 창의 뒤로가기는 항상 메인 메뉴로 이동합니다.
        button.onClick.AddListener(OpenMenu);
        saveLoadButtons.Add(button);
    }

    private void AddBackButton(string path)
    {
        UButton button = Find(path)?.GetComponent<UButton>();
        if (button != null) button.onClick.AddListener(GoBack);
    }

    // 저장/불러오기 창에서 슬롯 버튼을 눌렀을 때 호출됩니다.
private void UseSlot(int slot)
{
    // 로딩 중에는 저장이나 추가 불러오기를 실행하지 않습니다.
    if (GameSessionManager.Instance != null &&
        GameSessionManager.Instance.IsLoading)
    {
        return;
    }

    if (saveLoadMode == SaveLoadMode.Save)
    {
        SaveCurrentGame(slot);
    }
    else
    {
        if (GameSessionManager.Instance == null)
        {
            Debug.LogError("GameSessionManager가 없습니다.");
            return;
        }

        GameSessionManager.Instance.LoadSlot(slot);
    }
}
private void SaveCurrentGame(int slot)
{
    // 기존 메뉴 코드에서 찾아둔 플레이어 이동 컴포넌트를 사용합니다.
    if (playerMove == null)
    {
        Debug.LogError("저장 실패: 플레이어를 찾을 수 없습니다.");
        return;
    }

    PlayTimeManager timeManager = PlayTimeManager.Instance;

    if (timeManager == null)
    {
        Debug.LogError("저장 실패: PlayTimeManager가 없습니다.");
        return;
    }

    // 플레이어가 실제로 속한 씬을 저장합니다.
    Scene playerScene = playerMove.gameObject.scene;

    if (!playerScene.IsValid() ||
        string.IsNullOrWhiteSpace(playerScene.path))
    {
        Debug.LogError("저장 실패: 플레이어의 씬 경로가 없습니다.");
        return;
    }

    // 불러올 때 이동할 수 있는 씬인지 확인합니다.
    if (!Application.CanStreamedLevelBeLoaded(playerScene.path))
    {
        Debug.LogError(
            "저장 실패: 플레이어의 씬이 빌드 씬 목록에 없습니다.");
        return;
    }

    // 현재 상태를 저장 데이터에 담습니다.
    SaveData data = GameProgressSnapshot.Capture(playerMove, timeManager.PlayTimeSeconds);

    // 파일 저장에 성공했을 때만 성공 메시지를 출력합니다.
    bool success = SaveFileManager.Save(slot, data);

    if (success)
    {
         // 저장이 끝나면 메뉴 Canvas 아래의 슬롯 정보를 갱신합니다.
        foreach (SaveSlotDisplay display in
                GetComponentsInChildren<SaveSlotDisplay>(true))
        {
            display.Refresh();
        }
        Debug.Log(
            $"슬롯 {slot} 저장 완료\n" +
            $"씬: {data.scenePath}\n" +
            $"위치: {data.playerPosition}\n" +
            $"플레이 시간: {timeManager.GetFormattedTime()}");
    }
    else
    {
        Debug.LogError($"슬롯 {slot} 저장에 실패했습니다.");
    }
}
    

    // 창 닫기를 취소하면 진행 중이던 대화/메모장을 그대로 이어갈 수 있게 보존합니다.
    public void RequestExitConfirmation()
    {
        resumeViewAfterExitCancel = DialogueSystem.AnyDialogueOpen || NotebookController.IsBlocking || DialogueHistoryView.IsBlocking;
        ReturnToTitle();
    }

   private void ReturnToTitle()
{
    if (GameSessionManager.Instance == null)
    {
        Debug.LogError("GameSessionManager가 없습니다.");
        return;
    }

    if (GameProgressSnapshot.HasUnsavedChanges(playerMove))
    {
        ConfigureExitWarning();
        SetWindow(Window.ExitWarning);
        exitWarningOpenedFrame = Time.frameCount;
        exitWarningAwaitRelease = IsSubmitHeld();
        SelectExitWarning(0);
        return;
    }
    GameSessionManager.Instance.ReturnToTitle();
}

    // 확인창도 현재 씬의 메뉴 배경과 보라색 뒤로가기 버튼 디자인을 공유합니다.
    private void ConfigureExitWarning()
    {
        exitWarningBackdrop = Find("UnsavedExitBackdrop");
        if (exitWarningBackdrop == null)
        {
            var backdrop = CreateExitRect("UnsavedExitBackdrop", transform, Vector2.zero, Vector2.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            var veil = backdrop.gameObject.AddComponent<Image>();
            veil.color = new Color(0, 0, 0, .5f);
            var veilCanvas = backdrop.gameObject.AddComponent<Canvas>();
            veilCanvas.overrideSorting = true;
            veilCanvas.sortingOrder = 32759;
            backdrop.gameObject.AddComponent<GraphicRaycaster>();
            exitWarningBackdrop = backdrop.gameObject;
            exitWarningBackdrop.SetActive(false);
        }
        exitWarningWindow = Find("UnsavedExitWarning");
        var art = Find("SaveLoadWindow/Save1/ButtonArtwork")?.GetComponent<Image>();
        if (art == null) art = Find("SaveLoadWindow/Save1")?.GetComponent<Image>();
        var template = Find("SaveLoadWindow/Save1/SaveName1")?.GetComponent<Text>();
        if (template == null) template = GetComponentInChildren<Text>(true);
        if (exitWarningWindow == null)
        {
            var panel = CreateExitRect("UnsavedExitWarning", transform, new Vector2(420, 420), Vector2.zero);
            exitWarningWindow = panel.gameObject;
            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = art != null ? art.sprite : null;
            image.color = Color.white;
            image.type = image.sprite != null && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            CreateExitLabel("Title", panel, new Vector2(350, 45), new Vector2(0, 150), "저장 확인", 25, template);
            CreateExitLabel("Message", panel, new Vector2(330, 150), new Vector2(0, 45),
                "저장하지 않은 진행이 있습니다.\n\n지금 저장하시겠습니까?", 21, template);
            CreateExitLabel("Hint", panel, new Vector2(330, 65), new Vector2(0, -65),
                "아니오를 선택하면 저장하지 않고\n타이틀로 돌아갑니다.", 16, template);
            CreateExitButton("Yes", panel, new Vector2(-85, -145), "예", art, template);
            CreateExitButton("No", panel, new Vector2(85, -145), "아니오", art, template);
            exitWarningWindow.SetActive(false);
        }
        var menuBackground = Find("Menu")?.GetComponent<Image>();
        var buttonTemplate = Find("Menu/CloseMenu")?.GetComponent<UButton>();
        var buttonImage = buttonTemplate != null ? buttonTemplate.GetComponent<Image>() : art;
        var panelImage = exitWarningWindow.GetComponent<Image>();
        if (menuBackground != null)
        {
            panelImage.sprite = menuBackground.sprite;
            panelImage.type = menuBackground.type;
            panelImage.color = menuBackground.color;
        }
        if (template != null)
            foreach (var text in exitWarningWindow.GetComponentsInChildren<Text>(true)) text.font = template.font;
        foreach (var text in exitWarningWindow.GetComponentsInChildren<Text>(true))
        {
            text.color = Color.black;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }
        // 이미지 안쪽에 여백을 확보하고 긴 문장도 버튼 영역을 침범하지 않게 제한합니다.
        FitExitLabel("Title", new Vector2(.08f, .80f), new Vector2(.92f, .91f), 25);
        exitWarningWindow.transform.Find("Title").GetComponent<RectTransform>().anchoredPosition += Vector2.down * 30f;
        FitExitLabel("Message", new Vector2(.10f, .43f), new Vector2(.90f, .75f), 20);
        FitExitLabel("Hint", new Vector2(.10f, .27f), new Vector2(.90f, .40f), 16);
        // 보라색 버튼 원본의 투명 여백과 오른쪽 위 장식을 제외한 종이 안쪽에 글자를 배치합니다.
        FitExitLabel("Yes/Label", new Vector2(.20f, .25f), new Vector2(.80f, .70f), 20);
        FitExitLabel("No/Label", new Vector2(.20f, .25f), new Vector2(.80f, .70f), 20);
        var modalCanvas = exitWarningWindow.GetComponent<Canvas>();
        if (modalCanvas == null) modalCanvas = exitWarningWindow.AddComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 32760;
        if (exitWarningWindow.GetComponent<GraphicRaycaster>() == null) exitWarningWindow.AddComponent<GraphicRaycaster>();
        var message = exitWarningWindow.transform.Find("Message")?.GetComponent<Text>();
        if (message != null) message.text = "저장하지 않은 진행이 있습니다.\n\n지금 저장하시겠습니까?";
        exitWarningButtons.Clear();
        var yes = exitWarningWindow.transform.Find("Yes").GetComponent<UButton>();
        var no = exitWarningWindow.transform.Find("No").GetComponent<UButton>();
        yes.onClick.RemoveListener(CancelExitWarning);
        yes.onClick.RemoveListener(SaveFromExitWarning);
        yes.onClick.AddListener(SaveFromExitWarning);
        no.onClick.RemoveListener(LeaveWithoutSaving);
        no.onClick.AddListener(LeaveWithoutSaving);
        exitWarningButtons.Add(yes);
        exitWarningButtons.Add(no);
        for (int i = 0; i < exitWarningButtons.Count; i++)
        {
            var button = exitWarningButtons[i];
            var image = button.GetComponent<Image>();
            if (buttonImage != null)
            {
                image.sprite = buttonImage.sprite;
                image.type = buttonImage.type;
                image.color = buttonImage.color;
            }
            image.raycastTarget = true;
            button.targetGraphic = image;
            if (button.GetComponent<MenuSelectionScale>() == null) button.gameObject.AddComponent<MenuSelectionScale>();
            if (buttonTemplate != null) button.colors = buttonTemplate.colors;
            // 마우스로 가리킨 버튼을 키보드 확인키로도 선택할 수 있도록 선택 상태를 통일합니다.
            var trigger = button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.RemoveAll(entry => entry.eventID == EventTriggerType.PointerEnter);
            int index = i;
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { if (currentWindow == Window.ExitWarning) SelectExitWarning(index); });
            trigger.triggers.Add(enter);
        }
    }

    private void FitExitLabel(string path, Vector2 min, Vector2 max, int fontSize)
    {
        var text = exitWarningWindow.transform.Find(path)?.GetComponent<Text>();
        if (text == null) return;
        var rect = text.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        text.fontSize = fontSize;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(12, fontSize - 4);
        text.resizeTextMaxSize = fontSize;
    }

    private static RectTransform CreateExitRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static void CreateExitLabel(string name, Transform parent, Vector2 size, Vector2 position, string caption, int fontSize, Text template)
    {
        var text = CreateExitRect(name, parent, size, position).gameObject.AddComponent<Text>();
        text.font = template != null ? template.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.2f, .13f, .07f);
        text.raycastTarget = false;
        text.text = caption;
    }

    private static void CreateExitButton(string name, Transform parent, Vector2 position, string caption, Image art, Text template)
    {
        var rect = CreateExitRect(name, parent, new Vector2(140, 60), position);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = art != null ? art.sprite : null;
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<UButton>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, .85f, .05f);
        outline.effectDistance = new Vector2(2, 2);
        CreateExitLabel("Label", rect, new Vector2(120, 45), Vector2.zero, caption, 21, template);
    }

    private void SelectExitWarning(int index)
    {
        exitWarningSelected = (index + 2) % 2;
        for (int i = 0; i < exitWarningButtons.Count; i++)
            exitWarningButtons[i].GetComponent<Outline>().enabled = false;
        EventSystem.current?.SetSelectedGameObject(null);
        MenuSelectionScale.Select((RectTransform)exitWarningButtons[exitWarningSelected].transform);
    }

    private void UpdateExitWarningInput()
    {
        if (Time.frameCount <= exitWarningOpenedFrame) return;
        if (exitWarningAwaitRelease)
        {
            if (!IsSubmitHeld()) exitWarningAwaitRelease = false;
            return;
        }
        if (GameplayInput.MenuPressed) { CancelExitWarning(); return; }
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame ||
            keyboard.rightArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            SelectExitWarning(1 - exitWarningSelected);
        else if (GameplayInput.ConfirmPressed) exitWarningButtons[exitWarningSelected].onClick.Invoke();
    }

    private void SaveFromExitWarning()
    {
        if (currentWindow != Window.ExitWarning) return;
        // 대화나 메모장에서 종료를 요청했어도 저장창을 보고 조작할 수 있게 유지합니다.
        exitSaveFlowActive = true;
        resumeViewAfterExitCancel = false;
        if (exitSaveCanvas == null)
        {
            exitSaveCanvas = GetComponent<Canvas>();
            if (exitSaveCanvas != null)
            {
                exitSaveCanvasOrder = exitSaveCanvas.sortingOrder;
                exitSaveCanvas.sortingOrder = 32760;
            }
        }
        // '예'를 누른 키로 첫 슬롯까지 즉시 저장하지 않도록 입력을 소거합니다.
        ignoreMenuInputFrame = Time.frameCount;
        ignoreSubmitUntilReleased = true;
        OpenSave();
    }

    private void CancelExitWarning()
    {
        if (currentWindow != Window.ExitWarning) return;
        if (resumeViewAfterExitCancel)
        {
            resumeViewAfterExitCancel = false;
            CloseAllImmediate();
            ignoreMenuInputFrame = Time.frameCount;
            return;
        }
        ReturnToMenu();
    }

    private void LeaveWithoutSaving()
    {
        if (currentWindow != Window.ExitWarning) return;
        EventSystem.current?.SetSelectedGameObject(null);
        GameSessionManager.Instance?.ReturnToTitle();
    }

    private GameObject Find(string relativePath)
    {
        Transform result = transform.Find(relativePath);
        return result == null ? null : result.gameObject;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private void SetPlayerMovementLocked(bool locked)
    {
        if (playerMove == null) return;

        if (locked)
        {
            if (movementLocked) return;
            playerMove.SetMenuInputBlocked(true);
            movementLocked = true;
        }
        else
        {
            // CloseAll은 시작 시에도 실행됩니다. 이 컨트롤러가 실제로 잠갔던 경우에만
            // 메뉴 잠금만 해제하고 대화/돌 밀기의 잠금은 유지합니다.
            if (!movementLocked) return;
            playerMove.SetMenuInputBlocked(false);
            movementLocked = false;
        }
    }

    /// <summary>
    /// 서로 다른 부모/스케일 아래에 있는 버튼에도 포인터가 맞도록, 대상의 월드 사각형을
    /// 포인터 부모의 로컬 크기로 변환해 위치와 크기를 함께 갱신합니다.
    /// padding이 null이면(설정 가운데 텍스트) 위치만 갱신합니다.
    /// </summary>
    private static void MovePointerToTarget(RectTransform pointer, RectTransform target, Vector2? padding)
    {
        if (pointer == null || target == null) return;
        pointer.gameObject.SetActive(true);
        pointer.SetAsLastSibling();
        pointer.localScale = Vector3.one;
        pointer.pivot = new Vector2(.5f, .5f);
        MenuPointerVisual.Apply(pointer);
        MenuSelectionScale.Select(target);

        Vector3[] corners = GetWorldRectCorners(target);
        Vector3 targetCenter = (corners[0] + corners[2]) * 0.5f;

        // RectTransform.position은 앵커 구성이 다른 UI에서 레이아웃 갱신 시 되돌아갈 수 있습니다.
        // 포인터 부모의 로컬 좌표를 사용하면 메뉴를 옮긴 뒤에도 항상 같은 화면 위치를 가리킵니다.
        if (pointer.parent != null)
            pointer.localPosition = pointer.parent.InverseTransformPoint(targetCenter);
        else
            pointer.position = targetCenter;

        if (!padding.HasValue || pointer.parent == null) return;

        // 대상이 다른 패널 안에 있어도 캔버스 스케일을 고려한 실제 표시 크기를 계산합니다.
        Vector3 localMin = pointer.parent.InverseTransformPoint(corners[0]);
        Vector3 localMax = localMin;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector3 localCorner = pointer.parent.InverseTransformPoint(corners[i]);
            localMin = Vector3.Min(localMin, localCorner);
            localMax = Vector3.Max(localMax, localCorner);
        }

        Vector2 targetSize = new Vector2(localMax.x - localMin.x, localMax.y - localMin.y);
        pointer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetSize.x + padding.Value.x);
        pointer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetSize.y + padding.Value.y);
    }

    /// <summary>뒤로가기/닫기 아이콘은 여백 없이, 나머지 선택 항목은 사방 5px 여백으로 표시합니다.</summary>
    private static Vector2 GetPointerPadding(RectTransform target)
    {
        if (target == null) return Vector2.zero;
        bool isBackButton = target.name.StartsWith("GoBack") || target.name == "CloseMenu";
        return isBackButton ? Vector2.zero : new Vector2(10f, 10f);
    }

    /// <summary>포인터의 부모가 바뀌거나 누락돼도 참조와 외곽선을 복원합니다.</summary>
    private RectTransform FindMenuPointer(string path, GameObject window)
    {
        string pointerName = path.Substring(path.LastIndexOf('/') + 1);
        var found = Find(path) ?? Find(pointerName);
        if (found == null && window != null)
        {
            found = new GameObject(pointerName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            found.transform.SetParent(window.transform, false);
        }
        var rect = found == null ? null : found.GetComponent<RectTransform>();
        MenuPointerVisual.Apply(rect);
        return rect;
    }

    /// <summary>Canvas 직속 포인터도 현재 열린 창과 함께 표시하거나 숨깁니다.</summary>
    private void SetPointerVisibility(Window target)
    {
        SetActive(menuPointer == null ? null : menuPointer.gameObject, target == Window.Menu);
        SetActive(savePointer == null ? null : savePointer.gameObject, target == Window.SaveLoad);
        SetActive(settingsPointer == null ? null : settingsPointer.gameObject, target == Window.Settings);
        SetActive(questPointer == null ? null : questPointer.gameObject, target == Window.Quest);
    }

    /// <summary>비활성화된 패널에서도 최신 RectTransform 값을 읽도록 사각형 모서리를 직접 월드 좌표로 변환합니다.</summary>
    private static Vector3[] GetWorldRectCorners(RectTransform target)
    {
        Rect rect = target.rect;
        return new[]
        {
            target.TransformPoint(new Vector3(rect.xMin, rect.yMin, 0f)),
            target.TransformPoint(new Vector3(rect.xMin, rect.yMax, 0f)),
            target.TransformPoint(new Vector3(rect.xMax, rect.yMax, 0f)),
            target.TransformPoint(new Vector3(rect.xMax, rect.yMin, 0f))
        };
    }

    /// <summary>Enter, Space 또는 Z가 아직 눌린 상태인지 확인합니다.</summary>
    private static bool IsSubmitHeld()
    {
        return GameplayInput.ConfirmHeld;
    }
}
