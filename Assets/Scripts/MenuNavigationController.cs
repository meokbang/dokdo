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
    private enum Window { None, Menu, SaveLoad, Relic, Quest, Settings }
    // SaveLoadWindow는 공유하지만, 저장과 불러오기 중 어떤 경로인지 기록합니다.
    private enum SaveLoadMode { Save, Load }

    // 키보드로 선택할 수 있는 각 창의 버튼 목록입니다.
    private readonly List<UButton> menuButtons = new();
    private readonly List<UButton> saveLoadButtons = new();

    private GameObject dimmer;
    private GameObject menu;
    private GameObject saveLoadWindow;
    private GameObject relicWindow;
    private GameObject relicDetailWindow;
    private GameObject questWindow;
    private GameObject settingsWindow;
    private RectTransform menuPointer;
    private RectTransform savePointer;
    private Move playerMove;

    private Window currentWindow;
    private SaveLoadMode saveLoadMode;
    private int selectedIndex;
    // 메뉴를 열지 않은 초기 상태에서 Awake/CloseAll이 이동 상태를 바꾸지 않게 합니다.
    private bool movementLocked;
    // 하위 창에서 Menu로 돌아오게 한 Enter/Space가 같은 프레임의 Menu 입력으로
    // 다시 처리되는 것을 막기 위한 입력 소거 플래그입니다.
    private bool ignoreSubmitUntilReleased;

    private void Awake()
    {
        // 씬에 이미 배치된 오브젝트를 이름으로 한 번만 찾습니다.
        dimmer = Find("imagethatappearswhenthemenuisopen");
        menu = Find("Menu");
        saveLoadWindow = Find("SaveLoadWindow");
        relicWindow = Find("RelicInventoryWindow");
        relicDetailWindow = Find("RelicInventoryWindowDetail");
        questWindow = Find("QuestWindow");
        settingsWindow = Find("SettingsMenu");
        menuPointer = Find("Menu/MenuPointer")?.GetComponent<RectTransform>();
        savePointer = Find("SaveLoadWindow/SavePointer")?.GetComponent<RectTransform>();

        // 이동 컴포넌트를 끄지 않고 이동과 상호작용을 함께 잠급니다.
        GameObject player = GameObject.Find("Player");
        playerMove = player == null ? null : player.GetComponent<Move>();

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

        CloseAll();
    }

    private void Update()
    {
        // 불러오는 동안 Esc나 방향키로 메뉴를 조작하지 못하게 합니다.
        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        // 플레이 모드 중 스크립트를 다시 컴파일한 직후에는 Awake가 다시 호출되지 않을 수 있습니다.
        // 이 경우 비어 있는 버튼 목록을 즉시 다시 구성해 메뉴 입력이 끊기지 않게 합니다.
        EnsureButtonLists();

        if (Keyboard.current == null) return;

        // 유물창의 뒤로가기 입력으로 Menu를 연 직후에는, 키를 뗄 때까지 Submit을
        // 받지 않습니다. 스크립트 Update 실행 순서는 보장되지 않으므로 이 처리가
        // 없으면 같은 Enter/Space가 Menu의 첫 번째 저장 버튼까지 눌러 버릴 수 있습니다.
        if (ignoreSubmitUntilReleased)
        {
            if (IsSubmitHeld(Keyboard.current)) return;
            ignoreSubmitUntilReleased = false;
        }

        // 유물 상세 창의 Esc는 인벤토리로 돌아가는 동작을 우선합니다.
        if (relicDetailWindow != null && relicDetailWindow.activeSelf) return;

        // Esc는 모든 창에서 보이는 뒤로가기/닫기 버튼과 같은 역할을 합니다.
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            GoBack();
            return;
        }

        if (currentWindow == Window.None || currentWindow == Window.Relic ||
            currentWindow == Window.Quest || currentWindow == Window.Settings) return;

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
        else if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                 Keyboard.current.spaceKey.wasPressedThisFrame)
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
    private void OpenQuest() => SetWindow(Window.Quest);
    private void OpenSettings() => SetWindow(Window.Settings);

    private void GoBack()
    {
        // 하위 창에서는 Menu로 돌아가고, Menu에서는 전체 메뉴를 닫습니다.
        if (currentWindow == Window.None) OpenMenu();
        else if (currentWindow == Window.Menu) CloseAll();
        else OpenMenu();
    }

    private void CloseAll()
    {
        // 모든 창과 반투명 배경을 함께 숨깁니다.
        SetActive(menu, false);
        SetActive(saveLoadWindow, false);
        SetActive(relicWindow, false);
        SetActive(relicDetailWindow, false);
        SetActive(questWindow, false);
        SetActive(settingsWindow, false);
        SetActive(dimmer, false);
        SetPlayerMovementLocked(false);
        currentWindow = Window.None;

        // 모든 메뉴를 닫았으므로 메뉴에 의한 시간 중단을 해제합니다.
        PlayTimeManager.Instance?.SetPaused("Menu", false);
    }

    private void SetWindow(Window target)
    {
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
        SetActive(dimmer, target != Window.None);
        currentWindow = target;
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
        //   6 닫기(퀘스트 아래)
        int next = selectedIndex;
        if (verticalDirection < 0)
        {
            // 위쪽 끝에서는 같은 열의 아래쪽 버튼으로 순환합니다.
            if (selectedIndex >= 0 && selectedIndex <= 2) next = selectedIndex + 3;
            else if (selectedIndex >= 3 && selectedIndex <= 5) next = selectedIndex - 3;
            else if (selectedIndex == 6) next = 3;
        }
        else if (verticalDirection > 0)
        {
            // 뒤로가기는 퀘스트 아래에 있으므로 퀘스트에서 ↓로 먼저 선택합니다.
            if (selectedIndex == 3)
            {
                next = 6;
            }
            // 설정과 타이틀은 아래쪽 끝에서 같은 열의 위쪽 버튼으로 순환합니다.
            else if (selectedIndex == 4 || selectedIndex == 5)
            {
                next = selectedIndex - 3;
            }
            // 상단 행에서는 같은 열의 하단 버튼으로 이동합니다.
            else if (selectedIndex >= 0 && selectedIndex <= 2) next = selectedIndex + 3;
            else if (selectedIndex == 6) next = 3;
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
        {
            pointer.position = selected.transform.position;
            ResizePointerToSelectedButton(pointer, selected.GetComponent<RectTransform>());
        }
    }

    private List<UButton> GetCurrentButtons() => currentWindow == Window.Menu ? menuButtons : saveLoadButtons;

    private void EnsureButtonLists()
    {
        if (menuButtons.Count > 0 && saveLoadButtons.Count > 0) return;

        // Awake의 초기화는 이름으로 참조를 찾고 버튼을 다시 연결하는 작업만 수행하므로,
        // 런타임 재컴파일 뒤에 호출해도 안전합니다.
        Awake();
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
    SaveData data = new SaveData
    {
        scenePath = playerScene.path,
        playerPosition = playerMove.transform.position,
        playTimeSeconds = timeManager.PlayTimeSeconds
    };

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
    

   private void ReturnToTitle()
{
    if (GameSessionManager.Instance == null)
    {
        Debug.LogError("GameSessionManager가 없습니다.");
        return;
    }

    GameSessionManager.Instance.ReturnToTitle();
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

    private static void ResizePointerToSelectedButton(RectTransform pointer, RectTransform selected)
    {
        if (selected == null) return;

        // 5px 테두리를 두어 일반 항목에는 맞추고, 작은 뒤로가기/닫기 버튼에서는
        // 포인터도 함께 작아지도록 합니다.
        pointer.sizeDelta = selected.sizeDelta + new Vector2(10f, 10f);
    }

    /// <summary>Enter 또는 Space가 아직 눌린 상태인지 확인합니다.</summary>
    private static bool IsSubmitHeld(Keyboard keyboard)
    {
        return keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed || keyboard.spaceKey.isPressed;
    }
}
