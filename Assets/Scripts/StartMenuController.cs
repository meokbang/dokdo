using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement; // 새 게임의 플레이 씬으로 이동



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

    // 선택 창을 열었을 때 선택할 NewGameButton을 연결합니다.
    [SerializeField] private UnityEngine.UI.Button newGameButton;

    // 실행 직후에는 선택 창을 숨기고 제목 화면부터 표시합니다.
    private void Start()
    {
        ShowTitle();
    }

    // 뒤로가기 버튼의 On Click에 연결하는 public 메서드입니다.
    public void ShowTitle()
    {
        // 여기에 추가
        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        // SetActive(true)는 표시, false는 숨김입니다. 자식 오브젝트에도 적용됩니다.
        titlePanel.SetActive(true);
        gameSelectPanel.SetActive(false);

        // 숨겨진 선택 창의 버튼 대신 현재 보이는 시작 버튼에 선택을 옮깁니다.
        SelectButton(startButton);
    }

    // 시작 버튼의 On Click에 연결합니다. 씬 로딩 없이 메뉴만 교체합니다.
    // 실제 새 게임 실행과 저장 데이터 불러오기는 여기서 처리하지 않습니다.
    public void ShowGameSelect()
    {
        // 여기에 추가
        if (GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        titlePanel.SetActive(false);
        gameSelectPanel.SetActive(true);

        // 선택 창을 연 뒤 '처음부터 하기' 버튼부터 키보드 조작을 시작합니다.
        SelectButton(newGameButton);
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
    // NewGameButton에서 호출할 씬 이동 메서드입니다.
    public void StartNewGame()
    {
        // 여기에 추가
        if(GameSessionManager.Instance != null &&
            GameSessionManager.Instance.IsLoading)
        {
            return;
        }
        SceneManager.LoadSceneAsync("Assets/Scenes/a.unity");
    } 

    // 시작 화면에서 선택한 슬롯의 저장 데이터를 불러옵니다.
    // slot에는 버튼에서 지정한 1, 2, 3이 전달됩니다.
    public void LoadSavedGame(int slot)
    {
        if (GameSessionManager.Instance == null)
        {
            Debug.LogError("GameSessionManager가 없습니다.");
            return;
        }

        // 로딩 중에 버튼을 여러 번 눌러도 중복 실행하지 않습니다.
        if (GameSessionManager.Instance.IsLoading)
            return;

        GameSessionManager.Instance.LoadSlot(slot);
    }
}
