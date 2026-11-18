using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UButton = UnityEngine.UI.Button;

// 같은 시작 씬 안에서 제목 화면과 게임 선택 창을 전환합니다.
// 화면이 바뀔 때 첫 번째 버튼을 선택해 키보드로 바로 조작할 수 있게 합니다.
public class StartMenuController : MonoBehaviour
{
    // SerializeField: private 필드를 Inspector에 표시해 오브젝트를 연결합니다.
    // TitlePanel(게임 제목과 시작 버튼이 들어 있는 오브젝트)을 연결합니다.
    [SerializeField] private GameObject titlePanel;

    // SelectPanel(새 게임, 저장 슬롯, 뒤로가기 버튼이 들어 있는 오브젝트)을 연결합니다.
    [SerializeField] private GameObject gameSelectPanel;

    // 제목 화면으로 돌아왔을 때 선택할 StartButton을 연결합니다.
    [SerializeField] private UnityEngine.UI.Button startButton;
    private UButton settingsButton;
    private MenuNavigationController titleSettings;
    private int settingsClosedFrame = -1;

    // 슬롯 선택 창을 열었을 때 가장 먼저 선택할 버튼입니다.
    [SerializeField] private UnityEngine.UI.Button firstSlotButton;

    [Header("삭제 확인창")]
    [SerializeField] private GameObject deleteConfirmPanel;
    [SerializeField] private TMPro.TMP_Text deleteConfirmMessage;
    [SerializeField] private UnityEngine.UI.Button cancelDeleteButton;

    // 확인창 뒤의 선택 메뉴 조작을 막습니다.
    [SerializeField] private CanvasGroup selectPanelGroup;

    // 닫은 뒤 원래 선택한 버튼으로 돌아오기 위한 참조입니다.
    private GameObject selectionBeforeDelete;

    // 0은 삭제 대기 중인 슬롯이 없다는 의미입니다.
    private int pendingDeleteSlot;

    [Header("파일 시작 확인창")]
    [SerializeField] private GameObject startConfirmPanel;
    [SerializeField] private TMPro.TMP_Text startConfirmMessage;
    [SerializeField] private UnityEngine.UI.Button cancelStartButton;
    private int pendingStartSlot;
    private int startConfirmationFrame;
    private float startConfirmationReadyAt;
    private bool fileSelectionLocked;
    private float fileSelectionReadyAt;

    [Header("저장 슬롯 버튼")]
    [SerializeField] private UnityEngine.UI.Button[] slotButtons;

    // 실행 직후에는 선택 창을 숨기고 제목 화면부터 표시합니다.
    public void StartNewGame() => OpeningSequence.BeginNewGame();

    private void Start()
    {
        CreateSettingsButton();
        pendingDeleteSlot = 0;
        pendingStartSlot = 0;
        if (startConfirmPanel != null) startConfirmPanel.SetActive(false);

        if (deleteConfirmPanel != null)
            deleteConfirmPanel.SetActive(false);

        if (selectPanelGroup != null)
        {
           selectPanelGroup.interactable = true;
          selectPanelGroup.blocksRaycasts = true;
        }

        ShowTitle();
    }

    private void CreateSettingsButton()
    {
        if (settingsButton != null || startButton == null || titlePanel == null) return;
        var scaler = titlePanel.GetComponentInParent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        settingsButton = titlePanel.transform.Find("SettingsButton")?.GetComponent<UButton>();
        if (settingsButton == null)
        {
            settingsButton = Instantiate(startButton, titlePanel.transform);
            settingsButton.name = "SettingsButton";
            settingsButton.navigation = new Navigation { mode = Navigation.Mode.None };
            var rect = (RectTransform)settingsButton.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-32f, 28f);
            rect.localScale = Vector3.one * 0.65f;
        }
        settingsButton.onClick = new UButton.ButtonClickedEvent();
        settingsButton.onClick.AddListener(OpenSettings);
        var label = settingsButton.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label == null) return;
        var koreanLabel = deleteConfirmMessage != null ? deleteConfirmMessage : startConfirmMessage;
        if (koreanLabel != null && koreanLabel.font != null)
        {
            label.font = koreanLabel.font;
            label.fontSharedMaterial = koreanLabel.font.material;
        }
        label.text = "설정";
    }

    private void OpenSettings()
    {
        if (!titlePanel.activeInHierarchy || OpeningSequence.IsRunning) return;
        if (titleSettings == null)
        {
            var prefab = Resources.Load<GameObject>("ExplorationMenu");
            var settingsPanel = Resources.Load<GameObject>("MainGameSettings");
            if (prefab == null || settingsPanel == null)
            {
                Debug.LogError("메인게임 설정 창을 찾을 수 없습니다.", this);
                return;
            }

            var root = new GameObject("TitleSettingsCanvas", typeof(RectTransform));
            root.SetActive(false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = prefab.GetComponent<CanvasScaler>().referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();
            var dimmer = prefab.transform.Find("imagethatappearswhenthemenuisopen");
            if (dimmer != null) Instantiate(dimmer, root.transform).name = dimmer.name;
            Instantiate(settingsPanel, root.transform).name = "SettingsMenu";
            titleSettings = root.AddComponent<MenuNavigationController>();
        }
        EventSystem.current?.SetSelectedGameObject(null);
        titlePanel.SetActive(false);
        titleSettings.OpenTitleSettings(CloseSettings);
    }

    private void CloseSettings()
    {
        titlePanel.SetActive(true);
        settingsClosedFrame = Time.frameCount;
    }

    // 타이틀 버튼은 키를 새로 누를 때 한 번씩 직접 전환합니다.
    private void Update()
    {
        if (settingsButton == null) CreateSettingsButton();
        if (Time.frameCount == settingsClosedFrame) return;
        if (settingsClosedFrame >= 0)
        {
            settingsClosedFrame = -1;
            SelectButton(settingsButton);
        }
        UpdateFileSelectionLock();
        MaintainKeyboardSelection();
        if (settingsButton == null || titlePanel == null || !titlePanel.activeInHierarchy ||
            pendingDeleteSlot != 0 || OpeningSequence.IsRunning) return;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null || EventSystem.current == null) return;
        bool up = keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame;
        bool down = keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame;
        bool left = keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame;
        bool right = keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame;
        var current = EventSystem.current.currentSelectedGameObject;
        if (right) { SelectButton(settingsButton); return; }
        if (current == settingsButton.gameObject)
        {
            if (left || up) SelectButton(startButton);
            return;
        }
        if (!up && !down) return;
        var next = current != null && current.transform.IsChildOf(titlePanel.transform)
            ? current.GetComponent<UnityEngine.UI.Button>() : null;
        if (next == null) next = startButton;
        else next = (up ? next.FindSelectableOnUp() : next.FindSelectableOnDown()) as UnityEngine.UI.Button;
        SelectButton(next != null ? next : down ? settingsButton : startButton);
    }

    private GameObject lastSelectionPanel;
    private UnityEngine.UI.Button lastSelectedButton;

    // 마우스를 사용한 뒤에도 현재 창의 키보드 선택을 유지합니다.
    private void MaintainKeyboardSelection()
    {
        if (fileSelectionLocked || OpeningSequence.IsRunning || EventSystem.current == null ||
            (GameSessionManager.Instance != null && GameSessionManager.Instance.IsLoading)) return;

        GameObject panel;
        UnityEngine.UI.Button fallback;
        if (deleteConfirmPanel != null && deleteConfirmPanel.activeInHierarchy)
        { panel = deleteConfirmPanel; fallback = cancelDeleteButton; }
        else if (startConfirmPanel != null && startConfirmPanel.activeInHierarchy)
        { panel = startConfirmPanel; fallback = cancelStartButton; }
        else if (titlePanel != null && titlePanel.activeInHierarchy)
        { panel = titlePanel; fallback = startButton; }
        else if (gameSelectPanel != null && gameSelectPanel.activeInHierarchy)
        { panel = gameSelectPanel; fallback = firstSlotButton; }
        else return;

        var module = InputModule;
        if (module != null) module.deselectOnBackgroundClick = false;
        SetTitleKeyboardNavigation(panel == titlePanel);

        var selected = EventSystem.current.currentSelectedGameObject;
        var button = selected != null ? selected.GetComponent<UnityEngine.UI.Button>() : null;
        if (button != null && button.gameObject.activeInHierarchy && button.IsInteractable() &&
            button.transform.IsChildOf(panel.transform))
        {
            lastSelectionPanel = panel;
            lastSelectedButton = button;
            return;
        }

        var restore = lastSelectionPanel == panel && lastSelectedButton != null &&
            lastSelectedButton.gameObject.activeInHierarchy && lastSelectedButton.IsInteractable()
            ? lastSelectedButton : fallback;
        if (restore == null || !restore.gameObject.activeInHierarchy || !restore.IsInteractable()) return;
        SelectButton(restore);
        lastSelectionPanel = panel;
        lastSelectedButton = restore;
    }

    private void SetTitleKeyboardNavigation(bool titleVisible)
    {
        var module = EventSystem.current != null
            ? EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() : null;
        if (module == null || module.move == null || module.move.action == null) return;
        // 자동 이동과 직접 이동이 같은 프레임에 두 번 적용되지 않게 합니다.
        if (titleVisible) module.move.action.Disable();
        else module.move.action.Enable();
    }

    // 뒤로가기 버튼의 On Click에 연결하는 public 메서드입니다.
    public void ShowTitle()
    {
        // 삭제 확인창이 열려 있으면 실행하지 않습니다.
        if (pendingDeleteSlot != 0 || pendingStartSlot != 0)
            return;

        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        // SetActive(true)는 표시, false는 숨김입니다. 자식 오브젝트에도 적용됩니다.
        titlePanel.SetActive(true);
        gameSelectPanel.SetActive(false);

        // 숨겨진 선택 창의 버튼 대신 현재 보이는 시작 버튼에 선택을 옮깁니다.
        SetTitleKeyboardNavigation(true);
        SelectButton(startButton);
    }

    // 시작 버튼의 On Click에 연결합니다. 씬 로딩 없이 메뉴만 교체합니다.
    // 실제 새 게임 실행과 저장 데이터 불러오기는 여기서 처리하지 않습니다.
    public void ShowGameSelect()
    {
        // 삭제 확인창이 열려 있으면 실행하지 않습니다.
        if (pendingDeleteSlot != 0 || pendingStartSlot != 0)
            return;
        
        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        titlePanel.SetActive(false);
        gameSelectPanel.SetActive(true);

        // 선택 창을 연 뒤 '처음부터 하기' 버튼부터 키보드 조작을 시작합니다.
        LockFileSelection();
    }

    // EventSystem이 관리하는 현재 선택 버튼을 바꿉니다.
    // 방향키 이동은 각 Button의 Navigation, 확인 입력은 UI Input Module이 처리합니다.
    private void SelectButton(UnityEngine.UI.Button button)
    {
        // EventSystem이 없거나 Inspector에서 버튼을 연결하지 않았다면 선택을 건너뜁니다.
        // 이 검사는 버튼 선택만 보호하며, 위의 두 Panel은 반드시 연결해야 합니다.
        if (EventSystem.current == null || button == null)
            return;

        // 기존 선택을 먼저 해제해 같은 버튼을 다시 선택할 때도 선택 이벤트가 발생하게 합니다.
        EventSystem.current.SetSelectedGameObject(null);
        // 현재 화면에서 키보드 입력을 받을 버튼을 지정합니다.
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    // 저장 상태에 따라 이어하기 또는 새 게임을 선택합니다.
public void LoadSavedGame(int slot)
{
    if (fileSelectionLocked || pendingDeleteSlot != 0 || pendingStartSlot != 0 ||
        slot < 1 || slot > SaveFileManager.SlotCount || OpeningSequence.IsRunning) return;
    var manager = GameSessionManager.Instance;
    if (manager == null || manager.IsLoading) return;
    var result = SaveFileManager.Load(slot, out SaveData data);
    if (result != SaveFileManager.LoadResult.Success && result != SaveFileManager.LoadResult.Empty)
    {
        Debug.LogWarning($"슬롯 {slot}을 열 수 없습니다: {result}");
        return;
    }
    if (startConfirmPanel == null || startConfirmMessage == null || cancelStartButton == null)
    {
        Debug.LogError("파일 시작 확인창의 Inspector 연결을 확인하세요.");
        return;
    }
    string name = data != null && !string.IsNullOrWhiteSpace(data.playerName) ? data.playerName.Trim() : "미정";
    startConfirmMessage.text = $"{slot}파일 {name}으로 시작할까요?";
    pendingStartSlot = slot;
    startConfirmationFrame = Time.frameCount;
    startConfirmationReadyAt = Time.unscaledTime + .1f;
    SetSelectionPanelInteractable(false);
    startConfirmPanel.SetActive(true);
    SelectButton(cancelStartButton);
}

public void ConfirmStartSlot()
{
    if (pendingStartSlot == 0 || Time.frameCount <= startConfirmationFrame ||
        Time.unscaledTime < startConfirmationReadyAt) return;
    int slot = pendingStartSlot;
    pendingStartSlot = 0;
    startConfirmPanel.SetActive(false);
    SetSelectionPanelInteractable(true);
    var manager = GameSessionManager.Instance;
    if (manager == null || manager.IsLoading) return;
    // 확인 후에도 다시 읽어서 삭제되거나 손상된 파일을 덮어쓰지 않습니다.
    var result = SaveFileManager.Load(slot, out _);
    if (result == SaveFileManager.LoadResult.Success) manager.LoadSlot(slot);
    else if (result == SaveFileManager.LoadResult.Empty) manager.StartNewGameInSlot(slot);
    else
    {
        Debug.LogWarning($"슬롯 {slot}을 열 수 없습니다: {result}");
        LockFileSelection(GetSlotButton(slot));
    }
}

public void CancelStartSlot()
{
    if (pendingStartSlot == 0 || Time.frameCount <= startConfirmationFrame ||
        Time.unscaledTime < startConfirmationReadyAt) return;
    int slot = pendingStartSlot;
    pendingStartSlot = 0;
    startConfirmPanel.SetActive(false);
    LockFileSelection(GetSlotButton(slot));
}

private UnityEngine.UI.Button GetSlotButton(int slot)
{
    return slotButtons != null && slot >= 1 && slot <= slotButtons.Length
        ? slotButtons[slot - 1] : firstSlotButton;
}

private void SetSelectionPanelInteractable(bool value)
{
    if (selectPanelGroup == null) return;
    selectPanelGroup.interactable = value;
    selectPanelGroup.blocksRaycasts = value;
}

private UnityEngine.InputSystem.UI.InputSystemUIInputModule InputModule => EventSystem.current != null
    ? EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() : null;
private UnityEngine.UI.Button lockedSelection;

private void LockFileSelection(UnityEngine.UI.Button selection = null)
{
    lockedSelection = selection != null ? selection : firstSlotButton;
    fileSelectionLocked = true;
    fileSelectionReadyAt = Time.unscaledTime + .1f;
    SetSelectionPanelInteractable(false);
    var module = InputModule;
    if (module != null)
    {
        module.move?.action?.Disable();
        module.submit?.action?.Disable();
    }
    SelectButton(lockedSelection);
}

private void UpdateFileSelectionLock()
{
    if (!fileSelectionLocked) return;
    // 시작 버튼을 누른 키가 파일 선택 화면에서도 다시 실행되지 않게 합니다.
    if (Time.unscaledTime < fileSelectionReadyAt || GameplayInput.ConfirmHeld) return;
    fileSelectionLocked = false;
    SetSelectionPanelInteractable(true);
    SelectButton(lockedSelection);
    var module = InputModule;
    if (module != null)
    {
        module.move?.action?.Enable();
        module.submit?.action?.Enable();
    }
}

// 슬롯별 삭제 버튼에서 호출합니다.
// 현재 단계에서는 파일을 삭제하지 않고 요청만 확인합니다.
public void RequestDeleteSlot(int slot)
{
    if (fileSelectionLocked) return;
    // 이미 확인창이 열렸다면 다른 삭제 요청을 받지 않습니다.
    if (pendingDeleteSlot != 0 || pendingStartSlot != 0)
        return;

    if (GameSessionManager.Instance != null &&
        GameSessionManager.Instance.IsLoading)
    {
        return;
    }

    if (slot < 1 || slot > SaveFileManager.SlotCount)
        return;

    if (!SaveFileManager.HasSave(slot))
    {
        Debug.Log("삭제할 저장 데이터가 없습니다.");
        return;
    }

    if (deleteConfirmPanel == null ||
        deleteConfirmMessage == null ||
        cancelDeleteButton == null ||
        selectPanelGroup == null)
    {
        Debug.LogError("삭제 확인창의 Inspector 연결을 확인하세요.");
        return;
    }

    selectionBeforeDelete = EventSystem.current != null
        ? EventSystem.current.currentSelectedGameObject
        : null;

    pendingDeleteSlot = slot;

    deleteConfirmMessage.text =
        $"슬롯 {slot}의 저장 데이터를 삭제할까요?\n" +
        "삭제한 데이터는 되돌릴 수 없습니다.";

    // 뒤에 있는 메뉴를 마우스와 키보드로 조작하지 못하게 합니다.
    selectPanelGroup.interactable = false;
    selectPanelGroup.blocksRaycasts = false;

    deleteConfirmPanel.SetActive(true);

    // 실수로 삭제하지 않도록 취소 버튼을 먼저 선택합니다.
    SelectButton(cancelDeleteButton);
}

public void ConfirmDeleteSlot()
{
    if (pendingDeleteSlot == 0)
        return;

    if (!SaveFileManager.Delete(pendingDeleteSlot))
    {
        deleteConfirmMessage.text =
            "삭제하지 못했습니다.\n다시 시도하거나 취소해 주세요.";

        SelectButton(cancelDeleteButton);
        return;
    }

    Debug.Log($"슬롯 {pendingDeleteSlot} 삭제 완료");

    // 삭제 후 슬롯 정보를 갱신합니다.
    foreach (SaveSlotDisplay display in
             gameSelectPanel.GetComponentsInChildren<SaveSlotDisplay>(true))
    {
        display.Refresh();
    }

    // 삭제 성공: 비워진 슬롯으로 선택을 옮깁니다.
    CloseDeleteConfirmation(true);
}

public void CancelDeleteSlot()
{
    if (pendingDeleteSlot == 0)
        return;

    // 취소: 파일을 유지하고 이전 버튼으로 돌아갑니다.
    CloseDeleteConfirmation(false);
}

// 삭제 성공이면 해당 슬롯으로,
// 취소이면 확인창을 열기 전 버튼으로 선택을 돌려줍니다.
private void CloseDeleteConfirmation(bool deleted)
{
    // pendingDeleteSlot을 초기화하기 전에 번호를 기억합니다.
    int slot = pendingDeleteSlot;

    deleteConfirmPanel.SetActive(false);

    // 먼저 뒤쪽 메뉴를 다시 조작 가능하게 만듭니다.
    selectPanelGroup.interactable = true;
    selectPanelGroup.blocksRaycasts = true;

    pendingDeleteSlot = 0;

    UnityEngine.UI.Button targetButton = null;

    if (deleted)
    {
        // 슬롯 1은 배열 0번, 슬롯 2는 배열 1번입니다.
        int index = slot - 1;

        if (slotButtons != null &&
            index >= 0 &&
            index < slotButtons.Length)
        {
            targetButton = slotButtons[index];
        }
    }
    else if (selectionBeforeDelete != null)
    {
        targetButton =
            selectionBeforeDelete.GetComponent<UnityEngine.UI.Button>();
    }

    // 이전 버튼이 사라졌거나 선택 불가능하면 첫 슬롯으로 복귀합니다.
    if (targetButton == null ||
        !targetButton.gameObject.activeInHierarchy ||
        !targetButton.IsInteractable())
    {
        targetButton = firstSlotButton;
    }

    SelectButton(targetButton);

    selectionBeforeDelete = null;
}

// 나가기 버튼에서 호출합니다.
public void QuitGame()
{
    // 삭제 확인창이 열려 있으면 종료하지 않습니다.
    if (pendingDeleteSlot != 0 || pendingStartSlot != 0)
        return;

    // 씬 로딩 중에는 종료 요청을 받지 않습니다.
    if (GameSessionManager.Instance != null &&
        GameSessionManager.Instance.IsLoading)
    {
        return;
    }

#if UNITY_EDITOR
    // Unity 편집기에서는 앱 종료 대신 Play 모드를 종료합니다.
    UnityEditor.EditorApplication.isPlaying = false;
#else
    // 빌드한 게임에서는 프로그램을 종료합니다.
    Application.Quit();
#endif
}
}
