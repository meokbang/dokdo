using TMPro;
using UnityEngine;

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

    // 슬롯 버튼이나 부모 창이 활성화될 때 정보를 갱신합니다.
    private void OnEnable()
    {
        Refresh();
    }

    // 나중에 저장·삭제 직후에도 호출할 수 있는 갱신 함수입니다.
    public void Refresh()
    {
        SetSlotName($"슬롯 {slot}");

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

        SetSlotInfo(message);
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

    private void SetSlotName(string text)
    {
        if (slotNameTMP != null)
            slotNameTMP.text = text;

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