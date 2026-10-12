using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform player;

    // 값이 클수록 빠르게 따라오고, 작을수록 느긋하게 따라옴
    [SerializeField, Min(0f)] float followSpeed = 5f;

    void LateUpdate()
    {
        // 플레이어가 연결되지 않았다면 실행하지 않음
        if (player == null) return;

        // 플레이어의 X, Y를 따라가되 카메라의 Z 위치는 유지
        Vector3 targetPosition = new Vector3(
            player.position.x,
            player.position.y,
            transform.position.z
        );

        // 프레임 속도가 달라도 비슷한 부드러움을 유지하도록 보간 비율 계산
        float lerpAmount = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);

        // 현재 위치에서 플레이어 위치를 향해 부드럽게 이동
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            lerpAmount
        );
    }
}