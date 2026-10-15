using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // 카메라가 따라갈 플레이어입니다.
    [SerializeField] Transform player;

    // 값이 클수록 플레이어를 빠르게 따라갑니다.
    [SerializeField, Min(0f)] float followSpeed = 5f;

    // 맵 전환 관리자가 새 플레이어를 연결할 때 호출합니다.
    // snap이 true이면 카메라 위치도 즉시 맞춥니다.
    public void SetTarget(Transform target, bool snap = true)
    {
        player = target;

        if (snap && player != null)
        {
            // 플레이어의 X, Y로 이동하고 카메라의 Z는 유지합니다.
            transform.position = new Vector3(
                player.position.x,
                player.position.y,
                transform.position.z
            );
        }
    }

    // 플레이어 이동이 처리된 뒤 카메라를 움직입니다.
    void LateUpdate()
    {
        if (player == null)
            return;

        // 플레이어 위치를 따라가되 카메라의 깊이는 유지합니다.
        Vector3 targetPosition = new Vector3(
            player.position.x,
            player.position.y,
            transform.position.z
        );

        // 프레임 속도가 달라도 비슷하게 따라가도록 보간 비율을 계산합니다.
        float lerpAmount =
            1f - Mathf.Exp(-followSpeed * Time.deltaTime);

        // 현재 위치에서 목표 위치로 부드럽게 이동합니다.
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            lerpAmount
        );
    }
}