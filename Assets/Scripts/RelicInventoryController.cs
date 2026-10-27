using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UButton = UnityEngine.UI.Button;

/// <summary>
/// 유물 인벤토리의 10칸 목록, 3개 페이지, 상세 창과 보유 여부를 관리합니다.
/// 보유 여부는 현재 실행 중에만 유지하며, 저장/불러오기 기능이 구현되기 전에는 자동으로 불러오지 않습니다.
/// </summary>
public sealed class RelicInventoryController : MonoBehaviour
{
    private const int SlotsPerPage = 10;
    private const int PageCount = 3;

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

    // 인벤토리에서 표시할 순서대로 작성한 30개 유물 목록입니다.
    private static readonly RelicData[] Relics =
    {
        new("화산암", "독도에서 흔히 볼 수 있는 돌 종류중 하나. 독도가 화산섬이기에 흔히 볼 수 있는 것 같다."),
        new("메탄하이드레이트", "'불타는 얼음' 이라고 불리는 차세대 청정에너지 자원이다. 독도 주변 심해에 약 6억 톤 정도 매장된 것으로 보인다."),
        new("전복", "독도 주변 바다에서도 흔히 볼 수 있는 동물 종류중 하나. 영양이 풍부하고 바위가 많은 해저환경이 전복이 살기 좋은 것으로 보인다."),
        new("꽃새우", "독도 근처 바다에서 잡히는 독도새우 3종류중 하나이다. 단맛이 강하고 살이 탱글해 인기가 많은 것 같다."),
        new("섬기린초", "울릉도와 독도에서만 자라는 식물이다. 6~7월에 노란 별 모양 꽃을 피운다."),
        new("괭이갈매기의 알", "괭이갈매기의 알. 독도가 괭이갈매기 국내 최대 번식지 중 하나라 둥지에서 굴러떨어진 것 같다."),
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
        new("단체 사진", "독도 여정을 마무리 지으며 찍은 사진이다. 여정을 하며 만난 친구들이 모두 나와 있다.")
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

    private readonly List<UButton> slotButtons = new();
    private readonly List<Image> slotImages = new();
    private GameObject inventoryWindow;
    private GameObject detailWindow;
    private RectTransform pointer;
    private Text pageNumber;
    private Text detailName;
    private Text detailDescription;
    private Text detailOwned;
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

    private void Awake()
    {
        inventoryWindow = Find("RelicInventoryWindow");
        detailWindow = Find("RelicInventoryWindowDetail");
        // 최근 UI 배치에서는 포인터가 창 안이 아니라 Canvas 직속일 수 있습니다.
        pointer = (Find("RelicInventoryWindow/InvPointer") ?? Find("InvPointer"))?.GetComponent<RectTransform>();
        ApplyPointerOutline(pointer);
        pageNumber = Find("RelicInventoryWindow/PageNumber")?.GetComponent<Text>();
        detailName = Find("RelicInventoryWindowDetail/ItemName")?.GetComponent<Text>();
        detailDescription = Find("RelicInventoryWindowDetail/ItemDesc")?.GetComponent<Text>();
        detailOwned = Find("RelicInventoryWindowDetail/IsOwned")?.GetComponent<Text>();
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
        RefreshPage();
    }

    private void Update()
    {
        if (detailWindow != null && detailWindow.activeSelf)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame) ShowAdjacentDetail(-1);
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame) ShowAdjacentDetail(1);
                // 상세 창은 확인 키 또는 메뉴/뒤로가기 키로 목록으로 돌아갑니다.
                else if (GameplayInput.MenuPressed || GameplayInput.ConfirmPressed) CloseDetail();
            }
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

    /// <summary>10칸(2행×5열) 유물 슬롯에서 상하좌우 이동과 화면 끝 페이지 순환을 처리합니다.</summary>
    private void MovePointer(int rowDirection, int columnDirection)
    {
        if (selection != Selection.Slot)
        {
            MoveControlPointer(rowDirection, columnDirection);
            return;
        }

        int row = selectedSlot / 5;
        int column = selectedSlot % 5;

        if (rowDirection != 0)
        {
            int nextRow = row + rowDirection;
            if (nextRow >= 0 && nextRow < 2) SelectSlot(nextRow * 5 + column);
            else if (rowDirection > 0) SelectBottomControl(column);
            return;
        }

        int nextColumn = column + columnDirection;
        if (nextColumn >= 0 && nextColumn < 5)
        {
            SelectSlot(row * 5 + nextColumn);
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
            if (rowDirection < 0) SelectSlot(5);
            else if (columnDirection > 0) SelectControl(Selection.PreviousPage);
            return;
        }

        if (selection == Selection.PreviousPage)
        {
            if (rowDirection < 0) SelectSlot(6);
            else if (columnDirection < 0) SelectControl(Selection.Back);
            else if (columnDirection > 0) SelectControl(Selection.NextPage);
            return;
        }

        if (selection == Selection.NextPage)
        {
            if (rowDirection < 0) SelectSlot(8);
            else if (columnDirection < 0) SelectControl(Selection.PreviousPage);
        }
    }

    private void SelectBottomControl(int column)
    {
        // 하단 컨트롤은 화면상의 가로 위치에 가까운 버튼으로 진입합니다.
        // 왼쪽은 뒤로가기, 가운데는 이전 페이지, 오른쪽은 다음 페이지입니다.
        if (column == 0) SelectControl(Selection.Back);
        else if (column <= 2) SelectControl(Selection.PreviousPage);
        else SelectControl(Selection.NextPage);
    }

    /// <summary>방향에 따라 3개 페이지를 순환하고, 현재 포인터 종류를 유지해 다시 배치합니다.</summary>
    private void ChangePage(int direction)
    {
        // 첫/마지막 페이지에서도 끊기지 않고 3개 페이지를 순환합니다.
        page = (page + direction + PageCount) % PageCount;
        RefreshPage();
        if (selection == Selection.Slot) SelectSlot(selectedSlot);
        else SelectControl(selection);
    }

    /// <summary>현재 페이지의 슬롯 번호를 전체 유물 번호로 변환해 상세 창을 엽니다.</summary>
    private void OpenDetail(int slot)
    {
        if (slot < 0 || slot >= slotButtons.Count) return;
        SelectSlot(slot);

        int relicIndex = page * SlotsPerPage + selectedSlot;
        ShowDetailForRelic(relicIndex);

        if (inventoryWindow != null) inventoryWindow.SetActive(false);
        if (detailWindow != null) detailWindow.SetActive(true);
    }

    private void ShowAdjacentDetail(int direction)
    {
        // 상세 창에서는 페이지 경계를 넘어도 전체 30개 유물을 연속해서 살펴볼 수 있습니다.
        int relicIndex = (detailRelicIndex + direction + Relics.Length) % Relics.Length;
        ShowDetailForRelic(relicIndex);
    }

    private void ShowDetailForRelic(int relicIndex)
    {
        detailRelicIndex = relicIndex;
        page = relicIndex / SlotsPerPage;
        selectedSlot = relicIndex % SlotsPerPage;
        selection = Selection.Slot;
        RefreshPage();

        RelicData relic = Relics[relicIndex];
        bool isOwned = IsOwned(relicIndex);
        // 미보유 유물은 목록에서는 이미지로 구분하되, 상세 정보는 숨겨 수집 동기를 유지합니다.
        if (detailName != null) detailName.text = isOwned ? relic.Name : "???";
        if (detailDescription != null)
            detailDescription.text = isOwned ? relic.Description : "아직 얻지 못한 유물입니다.";
        if (detailImage != null)
        {
            // 목록에서 선택한 유물의 이미지를 상세창에도 같은 순서로 표시합니다.
            Sprite relicSprite = relicIndex < relicSprites.Length ? relicSprites[relicIndex] : null;
            detailImage.sprite = relicSprite;
            detailImage.enabled = relicSprite != null;
            detailImage.preserveAspect = true;
            detailImage.color = new Color(1f, 1f, 1f, isOwned ? 1f : 0.35f);
        }
        if (detailOwned != null)
        {
            detailOwned.text = isOwned ? "보유함" : "보유하지 않음";
            // 보유 여부를 글자뿐 아니라 색으로도 즉시 구분할 수 있게 표시합니다.
            detailOwned.color = isOwned
                ? new Color(0.1f, 0.7f, 0.2f, 1f)
                : new Color(0.85f, 0.15f, 0.15f, 1f);
        }
    }

    /// <summary>상세 창을 닫고, 마지막으로 보던 유물 슬롯에 포인터를 복원합니다.</summary>
    private void CloseDetail()
    {
        if (detailWindow != null) detailWindow.SetActive(false);
        if (inventoryWindow != null) inventoryWindow.SetActive(true);
        wasInventoryVisible = true;
        SelectSlot(selectedSlot);
    }

    private void SelectSlot(int slot)
    {
        if (slotButtons.Count == 0) return;
        selectedSlot = Mathf.Clamp(slot, 0, slotButtons.Count - 1);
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

    /// <summary>유물 인벤토리 포인터도 메뉴 공통의 투명 노란색 외곽선으로 표시합니다.</summary>
    private static void ApplyPointerOutline(RectTransform target)
    {
        if (target == null || target.GetComponent<Image>() == null) return;
        MenuPointerVisual visual = target.GetComponent<MenuPointerVisual>();
        if (visual == null) visual = target.gameObject.AddComponent<MenuPointerVisual>();
        visual.Apply();
    }

    /// <summary>
    /// 슬롯/페이지 버튼이 서로 다른 레이아웃 그룹이나 부모에 있어도 대상의 실제 월드 사각형을
    /// 기준으로 포인터 중심과 크기를 맞춥니다.
    /// </summary>
    private void MovePointerToTarget(RectTransform target, Vector2 padding)
    {
        if (pointer == null || target == null) return;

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

    /// <summary>페이지 번호와 10개 슬롯 아이콘을 갱신하고, 미보유 아이템에는 반투명 표시를 적용합니다.</summary>
    private void RefreshPage()
    {
        if (pageNumber != null) pageNumber.text = (page + 1) + " / " + PageCount;

        for (int slot = 0; slot < slotImages.Count; slot++)
        {
            int relicIndex = page * SlotsPerPage + slot;
            Image icon = slotImages[slot];
            if (icon == null) continue;

            Sprite relicSprite = relicIndex < relicSprites.Length ? relicSprites[relicIndex] : null;
            icon.sprite = relicSprite;
            icon.enabled = relicSprite != null;

            // 아직 얻지 못한 유물은 같은 이미지에 낮은 알파를 적용해 흐리게 보이도록 합니다.
            float alpha = IsOwned(relicIndex) ? 1f : 0.35f;
            icon.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    /// <summary>다른 게임 시스템에서 유물을 얻었을 때 현재 실행의 보유 상태를 갱신합니다.</summary>
    public static void SetOwned(int relicIndex, bool owned)
    {
        if (relicIndex < 0 || relicIndex >= Relics.Length) return;
        RuntimeOwnedRelics[relicIndex] = owned;
    }

    /// <summary>유효한 번호인지 함께 검사해, 잘못된 인덱스는 항상 미보유로 처리합니다.</summary>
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
