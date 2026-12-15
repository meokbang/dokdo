using TMPro;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

// 저장 슬롯 하나의 이름과 상태를 표시합니다.
// 파일 저장·삭제나 버튼 클릭 동작은 처리하지 않습니다.
public class SaveSlotDisplay : MonoBehaviour
{
    [Header("슬롯 번호")]
    [SerializeField, Range(1, 3)] private int slot = 1;

    [Header("TextMeshPro 사용 시 연결")]
    [SerializeField] private TMP_Text slotNameTMP;
    [SerializeField] private TMP_Text slotInfoTMP;

    [Header("기존 UI Text 사용 시 연결")]
    [SerializeField] private UnityEngine.UI.Text slotNameText;
    [SerializeField] private UnityEngine.UI.Text slotInfoText;

    [Header("저장된 도구 아이콘 배치")]
    [Tooltip("슬롯 너비에 대한 아이콘 사이의 이동 간격입니다.")]
    [SerializeField, Range(0.06f, 0.12f)] private float toolIconSpacing = 0.08f;
    private static Sprite glovesSprite;
    private static Sprite axeSprite;
    private UIImage toolIcon;
    private UIImage axeIcon;

    // 슬롯 버튼이나 부모 창이 활성화될 때 정보를 갱신합니다.
    private void OnEnable()
    {
        Refresh();
    }

    // 나중에 저장·삭제 직후에도 호출할 수 있는 갱신 함수입니다.
    public void Refresh()
    {
        SaveFileManager.LoadResult result =
            SaveFileManager.Load(slot, out SaveData data);

        string message;

        switch (result)
        {
            case SaveFileManager.LoadResult.Success:
                message =
                    $"플레이 시간 {FormatTime(data.playTimeSeconds)}";
                break;

            case SaveFileManager.LoadResult.Empty:
                message = "저장 데이터 없음";
                break;

            case SaveFileManager.LoadResult.InvalidData:
                message = "저장 데이터가 손상되었습니다";
                break;

            case SaveFileManager.LoadResult.ReadError:
                message = "저장 파일을 읽을 수 없습니다";
                break;

            default:
                message = "슬롯 번호를 확인하세요";
                break;
        }

        string chapter = result == SaveFileManager.LoadResult.Success ? $"챕터 {data.SavedChapter}" : "";
        SetSlotName($"슬롯 {slot}", chapter);
        SetSlotInfo(message);
        SetSlotChapter(chapter);
        ShowSavedTools(result == SaveFileManager.LoadResult.Success ? data : null);
    }

    private void SetSlotChapter(string text)
    {
        if (slotInfoText == null) return;
        var chapterLabel = transform.Find($"ProgressionText{slot}")?.GetComponent<UnityEngine.UI.Text>();
        if (chapterLabel == null) return;

        chapterLabel.text = text;
        chapterLabel.gameObject.SetActive(text.Length > 0);
    }

    private void ShowSavedTools(SaveData data)
    {
        if (glovesSprite == null || axeSprite == null)
        {
            var menu = Resources.Load<GameObject>("ExplorationMenu");
            glovesSprite = menu?.GetComponentInChildren<CarpentryGlovesIcon>(true)?.GetComponent<UIImage>()?.sprite;
            axeSprite = menu?.GetComponentInChildren<ClimbingAxeIcon>(true)?.GetComponent<UIImage>()?.sprite;
        }
        bool showGloves = data != null && data.hasCarpentryGloves && glovesSprite != null;
        bool showAxe = data != null && data.hasClimbingAxe && axeSprite != null;
        int count = (showGloves ? 1 : 0) + (showAxe ? 1 : 0);
        // 오른쪽 끝을 고정하고 보유한 개수만큼 시작점을 왼쪽으로 옮겨 빈칸 없이 나열합니다.
        float left = 0.86f - Mathf.Max(0, count - 1) * toolIconSpacing;
        ShowSavedTool(ref toolIcon, "SavedToolIcon", glovesSprite, showGloves, left);
        if (showGloves) left += toolIconSpacing;
        ShowSavedTool(ref axeIcon, "SavedClimbingAxeIcon", axeSprite, showAxe, left);
    }

    private void ShowSavedTool(ref UIImage icon, string objectName, Sprite sprite, bool owned, float left)
    {
        if (!owned || sprite == null)
        {
            if (icon != null) icon.gameObject.SetActive(false);
            return;
        }
        if (icon == null)
        {
            icon = new GameObject(objectName, typeof(RectTransform), typeof(UIImage)).GetComponent<UIImage>();
            var rect = icon.rectTransform;
            rect.SetParent(transform, false);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }
        // 보유 개수가 바뀌면 기존 아이콘의 위치도 매번 갱신합니다.
        var iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(left, slotInfoTMP != null ? 0.69f : 0.59f);
        iconRect.anchorMax = new Vector2(left + 0.06f, 0.90f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
        icon.sprite = sprite;
        icon.gameObject.SetActive(true);
    }

    // 초 단위 시간을 시:분:초로 바꿉니다.
    // 예: 125초 → 00:02:05
    private string FormatTime(double seconds)
    {
        long totalSeconds = (long)seconds;

        long hours = totalSeconds / 3600;
        long minutes = (totalSeconds % 3600) / 60;
        long remainingSeconds = totalSeconds % 60;

        return $"{hours:00}:{minutes:00}:{remainingSeconds:00}";
    }

    private void SetSlotName(string text, string chapter)
    {
        if (slotNameTMP != null)
            slotNameTMP.text = chapter.Length > 0 ? $"{text}\n<size=65%>{chapter}</size>" : text;

        if (slotNameText != null)
            slotNameText.text = text;
    }

    private void SetSlotInfo(string text)
    {
        if (slotInfoTMP != null)
            slotInfoTMP.text = text;

        if (slotInfoText != null)
            slotInfoText.text = text;
    }
}
