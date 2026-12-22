using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UButton = UnityEngine.UI.Button;

/// <summary>
/// 유물 인벤토리의 8열×2행 목록, 상세 창과 보유 여부를 관리합니다.
/// 보유 여부는 현재 실행 중에만 유지하며, 저장/불러오기 기능이 구현되기 전에는 자동으로 불러오지 않습니다.
/// </summary>
public sealed class RelicInventoryController : MonoBehaviour
{
    private const int Columns = 8;
    private const int Rows = 2;
    private const int SlotsPerPage = Columns * Rows;
    // 기존 저장의 증거품 ID는 유지하고, 새 열매는 목록의 열 번째 칸에 삽입합니다.
    public const int HoneysuckleFruitRelicIndex = 30;
    private static int RelicAtDisplayIndex(int index)
    {
        if (index == 9) return HoneysuckleFruitRelicIndex;
        int previous = index > 9 ? index - 1 : index;
        return previous == 2 ? 9 : previous >= 3 && previous <= 9 ? previous - 1 : previous;
    }
    private static int DisplayIndexOfRelic(int index)
    {
        if (index == HoneysuckleFruitRelicIndex) return 9;
        int previous = index == 9 ? 2 : index >= 2 && index <= 8 ? index + 1 : index;
        return previous >= 9 ? previous + 1 : previous;
    }

    private static int PageCount => (Relics.Length + SlotsPerPage - 1) / SlotsPerPage;
    private int AvailableSlots => Mathf.Min(slotButtons.Count, Relics.Length - page * SlotsPerPage);

    // 포인터가 슬롯인지, 하단 기능 버튼인지 구분합니다.
    private enum Selection { Slot, PreviousPage, NextPage, Back }

    private sealed class RelicData
    {
        public readonly string Name;
        public readonly string Description;

        public RelicData(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }

    // 인벤토리에서 표시할 순서대로 작성한 31개 증거품 목록입니다.
    private static readonly RelicData[] Relics =
    {
        new("화산암", "독도에서 흔히 볼 수 있는 돌 종류중 하나. 독도가 화산섬이기에 흔히 볼 수 있는 것 같다."),
        new("메탄하이드레이트", "독도의 귀중한 자원이다"),
        new("전복", "독도 주변 바다에서도 흔히 볼 수 있는 동물 종류중 하나. 영양이 풍부하고 바위가 많은 해저환경이 전복이 살기 좋은 것으로 보인다."),
        new("꽃새우", "독도 근처 바다에서 잡히는 독도새우 3종류중 하나이다. 단맛이 강하고 살이 탱글해 인기가 많은 것 같다."),
        new("섬기린초", "울릉도와 독도에서만 자라는 식물이다. 6~7월에 노란 별 모양 꽃을 피운다."),
        new("괭이갈매기의 알", "괭이갈매기의 알. 참고로 괭이갈매기의 '괭이'는 울음소리가 고양이 같다고 해서 붙혀졌다고 한다."),
        new("물", "물골에서 직접 퍼온 물이다."),
        new("버려진 현수막", "독도사랑 카페 개소식 때 사용되었던 현수막이다."),
        new("내용을 알 수 없는 편지", "우편함에 담겨 있던 편지이다. 내용이 많이 손상되어 알아보지는 못하지만 전에 머물렀던 독도 거주민한테 보냈었던 편지인 것 같다."),
        new("태극기", "대한민국 국기이다. 대한민국이 현재 실효지배하고 있다는걸 보여주는 것 같다."),
        new("뼈다귀", "뼈다귀이다. 삽살개가 좋아할 것 같은 직감이 든다."),
        new("독도는 우리땅 악보 조각 1", "독도는 우리땅의 가사랑 음이 적혀 있는 종이이다. 완전한 악보가 아닌 잘라져 있는 조각인 것 같다."),
        new("독도는 우리땅 악보 조각 2", "독도는 우리땅의 가사랑 음이 적혀 있는 종이이다. 완전한 악보가 아닌 잘라져 있는 조각인 것 같다."),
        new("독도는 우리땅 악보 조각 3", "독도는 우리땅의 가사랑 음이 적혀 있는 종이이다. 완전한 악보가 아닌 잘라져 있는 조각인 것 같다."),
        new("독도는 우리땅 악보 조각 4", "독도는 우리땅의 가사랑 음이 적혀 있는 종이이다. 완전한 악보가 아닌 잘라져 있는 조각인 것 같다."),
        new("가짜 사자 모형", "나무로 만들었다. 삼국사기에서 표기된 것으로는 우산국을 처음 정벌할 때 사용했던 모형이다."),
        new("삼국사기", "1145년 김부식이 편찬한 우리나라 최초의 정사로, 삼국시대 역사를 기록한 책이다. 신라 지증왕 13년(512년) 이사부가 우산국을 정복해 신라에 복속시켰다는 기록이 실려 있다."),
        new("고려사 지리지", "1451년 편찬된 고려사의 지리지 부분이다. 울진현 조에 울릉도와 우산도가 두 섬이며 맑은 날 서로 바라볼 수 있다고 기록했다."),
        new("세종실록지리지", "조선 초기의 지리서이자 한국 역사상 세 번째 전국지리지이다. 우산(독도)와 무릉(울릉도)이 별개의 섬임을 기록했다. (1454년)"),
        new("신증동국여지승람", "조선 시대 군현의 역사와 땅의 모양, 풍속, 교통 등을 설명해주는 자료이다. 독도를 우산도라는 이름으로 기록했으며 팔도총도가 첨부되어 있다."),
        new("은주시청합기", "일본 최초의 독도에 관한 기록이 담긴 책이다. 일본의 서북쪽 경계를 오키 섬으로 정한다는 기록이 있다."),
        new("동국대지도", "18세기 중엽 제작된 지도이다. 우산도(독도)가 울릉도의 동쪽에 위치하고 있다는 사실을 정확히 인식하고 있었음을 보여준다."),
        new("강계고", "조선 후기의 역사지리서이며 일본이 독도를 송도(마쓰시마)로 불렀다는 내용이 기록되어 있다."),
        new("동국문헌비고", "영조의 명에 따라 100권으로 편찬한 백과사전과 같은 책이다. 여지지를 인용하여 독도가 우산국 땅임을 밝힌 자료이다."),
        new("조선동해안도", "러시아 해군부에서 제작한 지도이며 독도의 동도와 서도를 정확하게 그려 넣고 조선 영토로 표기했다."),
        new("태정관 지령", "1877년 일본 최고 국가기관인 태정관에서 울릉도와 독도가 일본 땅이 아님을 인정한 공식 문서이다."),
        new("칙령 제41호", "1900년 대한제국을 선포하면서 함께 선포된 칙령이다. 울릉도와 독도에 대한 주권을 법적으로 천명했다."),
        new("연합국 최고사령관 각서 제677호", "패전국 일본의 영토에 포함되지 않는 지역으로 울릉도, 독도, 제주도 등을 명시한 자료이다."),
        new("독도 폭격 사건 보고서", "미군의 오폭 사고 조사 과정에서 작성된 보고서이며 독도가 한국의 일부임을 명시하였다."),
        new("단체 사진", "독도 여정을 마무리 지으며 찍은 사진이다. 여정을 하며 만난 친구들이 모두 나와 있다."),
        new("섬괴불나무의 열매", "울릉도와 독도에 분포하는 우리나라 고유 식물인 섬괴불나무의 열매다. 섬괴불나무는 인동과의 낙엽 관목으로, 타원형 잎이 마주나고 초여름에는 흰 꽃이 핀다. 여름이 되면 작고 둥근 열매가 붉게 익는다.")
    };

    // 저장/불러오기 기능이 완성되기 전까지는 실행 중에만 보유 상태를 보관합니다.
    // 따라서 이전 실행의 PlayerPrefs 값이 새 게임 시작 상태에 영향을 주지 않습니다.
    private static readonly bool[] RuntimeOwnedRelics = new bool[Relics.Length];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeOwnership()
    {
        // 도메인 새로고침을 끈 에디터에서도 Play를 시작할 때 항상 미보유 상태로 초기화합니다.
        System.Array.Clear(RuntimeOwnedRelics, 0, RuntimeOwnedRelics.Length);
    }

    [SerializeField, Tooltip("유물 번호(item0~item29)와 같은 순서로 연결할 아이콘 스프라이트입니다.")]
    private Sprite[] relicSprites = new Sprite[0];
    private static Sprite unknownRelicSprite;

    private readonly List<UButton> slotButtons = new();
    private readonly List<Image> slotImages = new();
    private readonly List<UButton> detailButtons = new();
    private GameObject inventoryWindow;
    private GameObject detailWindow;
    private RectTransform pointer;
    private Text pageNumber;
    private Text detailName;
    private Text detailDescription;
    private Text detailOwned;
    private Text detailCounter;
    private Image detailImage;
    private MenuNavigationController menuController;
    private UButton previousPageButton;
    private UButton nextPageButton;
    private UButton backButton;
    private int page;
    private int selectedSlot;
    private int detailRelicIndex;
    private Selection selection;
    private bool wasInventoryVisible;
    private int detailClosedFrame = -1;
    private int detailSelectedButton;
    private int detailOpenedFrame = -1;

    private void Awake()
    {
        inventoryWindow = Find("RelicInventoryWindow");
        detailWindow = Find("RelicInventoryWindowDetail");
        pointer = (Find("RelicInventoryWindow/InvPointer") ?? Find("InvPointer"))?.GetComponent<RectTransform>();
        MenuPointerVisual.Apply(pointer);
        pageNumber = Find("RelicInventoryWindow/PageNumber")?.GetComponent<Text>();
        detailName = Find("RelicInventoryWindowDetail/ItemName")?.GetComponent<Text>();
        detailDescription = Find("RelicInventoryWindowDetail/ItemDesc")?.GetComponent<Text>();
        detailOwned = Find("RelicInventoryWindowDetail/IsOwned")?.GetComponent<Text>();
        detailCounter = Find("RelicInventoryWindowDetail/ItemCounter")?.GetComponent<Text>();
        detailImage = Find("RelicInventoryWindowDetail/ItemImage")?.GetComponent<Image>();
        menuController = GetComponent<MenuNavigationController>();

        for (int i = 1; i <= SlotsPerPage; i++)
        {
            UButton button = Find("RelicInventoryWindow/Index" + i)?.GetComponent<UButton>();
            if (button == null) continue;

            int slot = i - 1;
            button.onClick.AddListener(() => OpenDetail(slot));
            slotButtons.Add(button);
            slotImages.Add(EnsureSlotImage(button));
        }

        previousPageButton = Find("RelicInventoryWindow/PageLeft(LeftArrow)")?.GetComponent<UButton>();
        nextPageButton = Find("RelicInventoryWindow/PageRight(RightArrow)")?.GetComponent<UButton>();
        backButton = Find("RelicInventoryWindow/GoBackfromInv(Esc)")?.GetComponent<UButton>();
        if (previousPageButton != null) previousPageButton.onClick.AddListener(() => ChangePage(-1));
        if (nextPageButton != null) nextPageButton.onClick.AddListener(() => ChangePage(1));
        // 마우스 클릭도 키보드 Enter/Space와 완전히 같은 전용 경로를 사용합니다.
        // 이 버튼은 범용 뒤로가기 상태를 거치지 않고 항상 Menu로 돌아갑니다.
        if (backButton != null) backButton.onClick.AddListener(ReturnToMainMenu);
        AddButton("RelicInventoryWindowDetail/GoBacktoInv(Esc)", CloseDetail);
        AddButton("RelicInventoryWindowDetail/PreviousItem", () => ShowAdjacentDetail(-1));
        AddButton("RelicInventoryWindowDetail/NextItem", () => ShowAdjacentDetail(1));
        foreach (string name in new[] { "PreviousItem", "NextItem", "GoBacktoInv(Esc)" })
        {
            var button = Find("RelicInventoryWindowDetail/" + name)?.GetComponent<UButton>();
            if (button != null) detailButtons.Add(button);
        }
        RefreshPage();
    }

    private void Update()
    {
        if (Time.frameCount == detailClosedFrame) return;
        if (detailWindow != null && detailWindow.activeSelf)
        {
            UpdateDetailNavigation();
            return;
        }

        if (inventoryWindow == null || !inventoryWindow.activeSelf)
        {
            wasInventoryVisible = false;
            return;
        }

        if (!wasInventoryVisible)
        {
            // 유물창으로 진입할 때 이전 Menu 버튼의 Submit 선택을 제거합니다.
            // 그렇지 않으면 같은 Enter/Space가 이전 버튼을 다시 실행할 수 있습니다.
            EventSystem.current?.SetSelectedGameObject(null);
            selectedSlot = 0;
            selection = Selection.Slot;
            RefreshPage();
            SelectSlot(selectedSlot);

            // Menu에서 유물창을 연 Enter/Space는 이미 메뉴 선택에 사용된 입력입니다.
            // 같은 프레임에 첫 유물 슬롯까지 실행되지 않도록, 초기 포인터 배치만 한 뒤
            // 이번 프레임의 인벤토리 입력 처리는 여기서 끝냅니다.
            wasInventoryVisible = true;
            return;
        }
        wasInventoryVisible = true;

        if (Keyboard.current == null) return;
        if (GameplayInput.MenuPressed) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) MovePointer(-1, 0);
        else if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) MovePointer(1, 0);
        else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame) MovePointer(0, -1);
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame) MovePointer(0, 1);
        else if (GameplayInput.ConfirmPressed) ActivateSelection();
    }

    /// <summary>16칸(2행×8열) 유물 슬롯에서 상하좌우 이동과 화면 끝 페이지 순환을 처리합니다.</summary>
    private void MovePointer(int rowDirection, int columnDirection)
    {
        if (selection != Selection.Slot)
        {
            MoveControlPointer(rowDirection, columnDirection);
            return;
        }

        int row = selectedSlot / Columns;
        int column = selectedSlot % Columns;

        if (rowDirection != 0)
        {
            int nextRow = row + rowDirection;
            if (nextRow >= 0 && nextRow < Rows) SelectSlot(nextRow * Columns + column);
            else if (rowDirection > 0) SelectBottomControl(column);
            return;
        }

        int nextColumn = column + columnDirection;
        if (nextColumn >= 0 && nextColumn < Columns)
        {
            int nextSlot = row * Columns + nextColumn;
            if (nextSlot < AvailableSlots) SelectSlot(nextSlot);
            return;
        }

        // 슬롯 행의 왼쪽/오른쪽 끝에서 한 번 더 이동하면 이전/다음 페이지로 넘깁니다.
        // 하단 페이지 화살표를 포인터로 선택해 넘기는 기능도 함께 유지합니다.
        ChangePage(columnDirection < 0 ? -1 : 1);
    }

    /// <summary>슬롯 아래의 뒤로가기·이전 페이지·다음 페이지 컨트롤 사이를 이동합니다.</summary>
    private void MoveControlPointer(int rowDirection, int columnDirection)
    {
        if (selection == Selection.Back)
        {
            if (rowDirection < 0) SelectSlot(SlotsPerPage - 1);
            else if (columnDirection < 0) SelectControl(Selection.NextPage);
            return;
        }

        if (selection == Selection.PreviousPage)
        {
            if (rowDirection < 0) SelectSlot(Columns + 2);
            else if (columnDirection > 0) SelectControl(Selection.NextPage);
            return;
        }

        if (selection == Selection.NextPage)
        {
            if (rowDirection < 0) SelectSlot(Columns + 4);
            else if (columnDirection < 0) SelectControl(Selection.PreviousPage);
            else if (columnDirection > 0) SelectControl(Selection.Back);
        }
    }

    private void SelectBottomControl(int column)
    {
        // 하단 컨트롤은 화면상의 가로 위치에 가까운 버튼으로 진입합니다.
        // 왼쪽부터 이전 페이지, 다음 페이지, 우측 메모의 뒤로가기입니다.
        if (column <= 3) SelectControl(Selection.PreviousPage);
        else if (column <= 5) SelectControl(Selection.NextPage);
        else SelectControl(Selection.Back);
    }

    /// <summary>방향에 따라 페이지를 순환하고, 현재 포인터 종류를 유지해 다시 배치합니다.</summary>
    private void ChangePage(int direction)
    {
        // 첫/마지막 페이지에서도 끊기지 않고 순환합니다.
        page = (page + direction + PageCount) % PageCount;
        RefreshPage();
        if (selection == Selection.Slot) SelectSlot(selectedSlot);
        else SelectControl(selection);
    }

    /// <summary>현재 페이지의 슬롯 번호를 전체 유물 번호로 변환해 상세 창을 엽니다.</summary>
    private void OpenDetail(int slot)
    {
        if (slot < 0 || slot >= AvailableSlots) return;
        SelectSlot(slot);

        int relicIndex = RelicAtDisplayIndex(page * SlotsPerPage + selectedSlot);
        ShowDetailForRelic(relicIndex);

        if (inventoryWindow != null) inventoryWindow.SetActive(false);
        if (detailWindow != null) detailWindow.SetActive(true);
        detailOpenedFrame = Time.frameCount;
        SelectDetailButton(detailButtons.Count - 1);
    }

    private void SelectDetailButton(int index)
    {
        if (detailButtons.Count == 0) return;
        detailSelectedButton = (index + detailButtons.Count) % detailButtons.Count;
        EventSystem.current?.SetSelectedGameObject(null);
        MenuSelectionScale.Select((RectTransform)detailButtons[detailSelectedButton].transform);
    }

    private void UpdateDetailNavigation()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == detailOpenedFrame) return;
        if (GameplayInput.MenuPressed) { CloseDetail(); return; }
        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame ||
            keyboard.aKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            SelectDetailButton(detailSelectedButton - 1);
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                 keyboard.dKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            SelectDetailButton(detailSelectedButton + 1);
        else if (GameplayInput.ConfirmPressed && detailButtons.Count > 0)
            detailButtons[detailSelectedButton].onClick.Invoke();
    }

    private void ShowAdjacentDetail(int direction)
    {
        // 상세 창에서는 페이지 경계를 넘어도 전체 30개 유물을 연속해서 살펴볼 수 있습니다.
        int displayIndex = (DisplayIndexOfRelic(detailRelicIndex) + direction + Relics.Length) % Relics.Length;
        int relicIndex = RelicAtDisplayIndex(displayIndex);
        ShowDetailForRelic(relicIndex);
    }

    private void ShowDetailForRelic(int relicIndex)
    {
        detailRelicIndex = relicIndex;
        int displayIndex = DisplayIndexOfRelic(relicIndex);
        page = displayIndex / SlotsPerPage;
        selectedSlot = displayIndex % SlotsPerPage;
        selection = Selection.Slot;
        RefreshPage();

        RelicData relic = Relics[relicIndex];
        bool isOwned = IsOwned(relicIndex);
        if (detailCounter != null) detailCounter.text = $"도감 {displayIndex + 1:00} / {Relics.Length:00}";
        // 미보유 유물은 이름·설명뿐 아니라 이미지도 숨깁니다.
        if (detailName != null) detailName.text = isOwned ? relic.Name : "???";
        if (detailDescription != null)
            detailDescription.text = isOwned ? relic.Description : "아직 발견하지 못한 유물입니다.\n독도를 탐험하며 수집해 보세요.";
        if (detailImage != null)
        {
            // 미획득 상태에서는 상세창에서도 원래 이미지 대신 물음표를 사용합니다.
            Sprite relicSprite = isOwned
                ? GetRelicSprite(relicIndex)
                : GetUnknownRelicSprite();
            detailImage.sprite = relicSprite;
            detailImage.enabled = relicSprite != null;
            detailImage.preserveAspect = true;
            detailImage.color = Color.white;
        }
        if (detailOwned != null)
        {
            detailOwned.text = isOwned ? "수집 완료" : "미수집";
            // 보유 여부를 글자뿐 아니라 색으로도 즉시 구분할 수 있게 표시합니다.
            detailOwned.color = isOwned
                ? new Color(0.24f, 0.42f, 0.25f, 1f)
                : new Color(0.51f, 0.35f, 0.24f, 1f);
        }
    }

    /// <summary>상세 창을 닫고, 마지막으로 보던 유물 슬롯에 포인터를 복원합니다.</summary>
    private void CloseDetail()
    {
        detailClosedFrame = Time.frameCount;
        if (menuController != null) menuController.ReturnToRelicInventory();
        else
        {
            if (detailWindow != null) detailWindow.SetActive(false);
            if (inventoryWindow != null) inventoryWindow.SetActive(true);
        }
        wasInventoryVisible = true;
        SelectSlot(selectedSlot);
    }

    private void SelectSlot(int slot)
    {
        if (AvailableSlots <= 0) return;
        selectedSlot = Mathf.Clamp(slot, 0, AvailableSlots - 1);
        selection = Selection.Slot;
        // 포인터는 이 컨트롤러가 직접 관리하므로 EventSystem에는 선택을 남기지 않습니다.
        EventSystem.current?.SetSelectedGameObject(null);
        UButton selected = slotButtons[selectedSlot];
        MovePointerTo(selected);
    }

    private void SelectControl(Selection control)
    {
        selection = control;
        // Enter/Space가 Inspector에 남아 있는 버튼 이벤트를 중복 실행하지 않게 합니다.
        EventSystem.current?.SetSelectedGameObject(null);
        if (control == Selection.Back) MovePointerTo(backButton);
        else if (control == Selection.PreviousPage) MovePointerTo(previousPageButton);
        else if (control == Selection.NextPage) MovePointerTo(nextPageButton);
    }

    private void ActivateSelection()
    {
        // 포인터가 어떤 종류의 버튼에 있는지에 따라 Enter/Space의 기능을 분기합니다.
        if (selection == Selection.Slot) OpenDetail(selectedSlot);
        else if (selection == Selection.PreviousPage) ChangePage(-1);
        else if (selection == Selection.NextPage) ChangePage(1);
        else if (selection == Selection.Back) ReturnToMainMenu();
    }

    private void ReturnToMainMenu()
    {
        // 유물창 전용 뒤로가기입니다. 먼저 유물 관련 창을 명시적으로 숨긴 다음
        // Menu만 열어, 이전에 어떤 창이 열려 있었는지와 무관하게 목적지를 고정합니다.
        EventSystem.current?.SetSelectedGameObject(null);
        if (detailWindow != null) detailWindow.SetActive(false);
        if (inventoryWindow != null) inventoryWindow.SetActive(false);
        wasInventoryVisible = false;

        if (menuController == null) menuController = GetComponent<MenuNavigationController>();
        if (menuController != null) menuController.ReturnToMenu();
    }

    private void MovePointerTo(UButton target)
    {
        if (target == null || pointer == null) return;
        RectTransform targetRect = target.GetComponent<RectTransform>();
        if (targetRect == null) return;

        // 뒤로가기와 페이지 화살표 아이콘은 포인터가 버튼과 정확히 같은 크기로 표시됩니다.
        bool isIconButton = target.name.StartsWith("GoBack") ||
                            target == previousPageButton || target == nextPageButton;
        MovePointerToTarget(targetRect, isIconButton ? Vector2.zero : new Vector2(10f, 10f));
    }

    /// <summary>
    /// 슬롯/페이지 버튼이 서로 다른 레이아웃 그룹이나 부모에 있어도 대상의 실제 월드 사각형을
    /// 기준으로 포인터 중심과 크기를 맞춥니다.
    /// </summary>
    private void MovePointerToTarget(RectTransform target, Vector2 padding)
    {
        if (pointer == null || target == null) return;
        pointer.gameObject.SetActive(true);
        pointer.SetAsLastSibling();
        MenuPointerVisual.Apply(pointer);
        MenuSelectionScale.Select(target);

        Vector3[] corners = GetWorldRectCorners(target);
        Vector3 targetCenter = (corners[0] + corners[2]) * 0.5f;
        if (pointer.parent == null)
        {
            pointer.position = targetCenter;
            return;
        }

        // 앵커가 있는 InvPointer는 월드 좌표를 직접 대입하면 위치가 유지될 수 있으므로,
        // 부모 로컬 좌표로 변환해 실제 선택 칸의 중앙으로 이동시킵니다.
        pointer.localPosition = pointer.parent.InverseTransformPoint(targetCenter);

        Vector3 localMin = pointer.parent.InverseTransformPoint(corners[0]);
        Vector3 localMax = localMin;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector3 localCorner = pointer.parent.InverseTransformPoint(corners[i]);
            localMin = Vector3.Min(localMin, localCorner);
            localMax = Vector3.Max(localMax, localCorner);
        }

        Vector2 targetSize = new Vector2(localMax.x - localMin.x, localMax.y - localMin.y);
        pointer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetSize.x + padding.x);
        pointer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetSize.y + padding.y);
    }

    /// <summary>창이 숨겨진 상태에서도 최신 RectTransform 배치를 반영하도록 모서리를 직접 변환합니다.</summary>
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

    /// <summary>페이지 번호와 슬롯 아이콘을 갱신하고, 마지막 페이지의 빈 칸은 선택하지 못하게 합니다.</summary>
    private void RefreshPage()
    {
        if (pageNumber != null) pageNumber.text = (page + 1) + " / " + PageCount;

        for (int slot = 0; slot < slotImages.Count; slot++)
        {
            int relicIndex = RelicAtDisplayIndex(page * SlotsPerPage + slot);
            bool hasRelic = relicIndex < Relics.Length;
            slotButtons[slot].interactable = hasRelic;
            var background = slotButtons[slot].GetComponent<Image>();
            // 창에 그려진 칸과 유물 아이콘만 표시하고, 투명 Image는 클릭 영역으로 유지합니다.
            if (background != null) background.color = Color.clear;
            Image icon = slotImages[slot];
            if (icon == null) continue;

            Sprite relicSprite = !hasRelic ? null : IsOwned(relicIndex)
                ? GetRelicSprite(relicIndex)
                : GetUnknownRelicSprite();
            icon.sprite = relicSprite;
            icon.enabled = relicSprite != null;
            icon.preserveAspect = true;
            icon.color = Color.white;
        }
    }

    /// <summary>미획득 아이콘으로 사용할 픽셀 물음표를 한 번 생성해 목록과 상세창에서 공유합니다.</summary>
    private Sprite GetRelicSprite(int relicIndex)
    {
        if (relicIndex == HoneysuckleFruitRelicIndex)
            return Resources.Load<Sprite>("Evidence/HoneysuckleFruit");
        return relicIndex < relicSprites.Length ? relicSprites[relicIndex] : null;
    }

    private static Sprite GetUnknownRelicSprite()
    {
        if (unknownRelicSprite != null) return unknownRelicSprite;
        string[] pixels = {
            "0000000",
            "0011100",
            "0110110",
            "0000110",
            "0001100",
            "0011000",
            "0000000",
            "0011000",
            "0000000"
        };
        var texture = new Texture2D(7, 9, TextureFormat.RGBA32, false)
        {
            name = "UnknownRelicQuestionMark",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < pixels.Length; y++)
            for (int x = 0; x < pixels[y].Length; x++)
                texture.SetPixel(x, pixels.Length - 1 - y, pixels[y][x] == '1' ? Color.white : Color.clear);
        texture.Apply();
        unknownRelicSprite = Sprite.Create(texture, new Rect(0, 0, 7, 9), new Vector2(.5f, .5f), 9);
        unknownRelicSprite.name = "UnknownRelicQuestionMark";
        return unknownRelicSprite;
    }

    /// <summary>다른 게임 시스템에서 유물을 얻었을 때 현재 실행의 보유 상태를 갱신합니다.</summary>
    public static void SetOwned(int relicIndex, bool owned)
    {
        if (relicIndex < 0 || relicIndex >= Relics.Length) return;
        RuntimeOwnedRelics[relicIndex] = owned;
        if (owned) NotebookProgress.AcquiredEvidence(relicIndex);
    }

    /// <summary>유효한 번호인지 함께 검사해, 잘못된 인덱스는 항상 미보유로 처리합니다.</summary>
    public static int TotalCount => Relics.Length;

    public static int[] GetOwnedIndices()
    {
        var indices = new List<int>();
        for (int i = 0; i < RuntimeOwnedRelics.Length; i++)
            if (RuntimeOwnedRelics[i]) indices.Add(i);
        return indices.ToArray();
    }

    public static void RestoreOwnedIndices(int[] indices)
    {
        System.Array.Clear(RuntimeOwnedRelics, 0, RuntimeOwnedRelics.Length);
        if (indices == null) return;
        foreach (int index in indices) SetOwned(index, true);
    }

    public static bool IsOwned(int relicIndex) =>
        relicIndex >= 0 && relicIndex < RuntimeOwnedRelics.Length && RuntimeOwnedRelics[relicIndex];

    /// <summary>상세 창 버튼처럼 키보드 포인터 목록에 포함되지 않는 UI 버튼에 클릭 동작만 연결합니다.</summary>
    private void AddButton(string path, UnityEngine.Events.UnityAction action)
    {
        UButton button = Find(path)?.GetComponent<UButton>();
        if (button != null) button.onClick.AddListener(action);
    }

    private Image EnsureSlotImage(UButton button)
    {
        // 기존 이름 텍스트는 보이지 않게 하고, 버튼 안에 아이콘 전용 Image를 사용합니다.
        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null) label.gameObject.SetActive(false);

        Image icon = button.transform.Find("RelicIcon")?.GetComponent<Image>();
        if (icon != null) return icon;

        GameObject iconObject = new GameObject("RelicIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.transform.SetParent(button.transform, false);
        icon = iconObject.GetComponent<Image>();
        icon.preserveAspect = true;
        // 아이콘이 버튼 클릭이나 포인터 입력을 가로채지 않게 합니다.
        icon.raycastTarget = false;

        RectTransform rect = icon.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(4f, 4f);
        rect.offsetMax = new Vector2(-4f, -4f);
        return icon;
    }

    private GameObject Find(string path)
    {
        Transform found = transform.Find(path);
        return found == null ? null : found.gameObject;
    }
}
