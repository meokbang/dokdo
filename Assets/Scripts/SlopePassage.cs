using System.Collections.Generic;
using UnityEngine;

// 경사 그림의 양 끝을 연결하되, 플레이어의 현재 통로 안 위치는 유지합니다.
public sealed class SlopePassage : MonoBehaviour
{
    [SerializeField] Vector2 leftEnd = new Vector2(-2f, .5f);
    [SerializeField] Vector2 rightEnd = new Vector2(2f, -.5f);
    [Tooltip("플레이어 중심이 경사 이동을 적용받는 길의 반폭입니다.")]
    [SerializeField, Min(.05f)] float activationHalfWidth = .35f;
    [Tooltip("양 끝에서 평지와 연결되는 여유 거리입니다.")]
    [SerializeField, Min(0f)] float entrancePadding = .4f;
    static readonly List<SlopePassage> Active = new List<SlopePassage>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() => Active.Clear();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() => Active.Remove(this);

    float HeightAt(float x, Vector2 left, Vector2 right) =>
        Mathf.Lerp(left.y, right.y, Mathf.InverseLerp(left.x, right.x, x));

    bool TryVelocity(Vector2 position, Vector2 input, float speed, float step, out Vector2 velocity)
    {
        velocity = Vector2.zero;
        Vector2 left = transform.TransformPoint(leftEnd);
        Vector2 right = transform.TransformPoint(rightEnd);
        if (left.x > right.x) { var swap = left; left = right; right = swap; }
        if (right.x - left.x < .001f || position.x < left.x - entrancePadding ||
            position.x > right.x + entrancePadding ||
            Mathf.Abs(position.y - HeightAt(position.x, left, right)) > activationHalfWidth)
            return false;
        if (input.sqrMagnitude < .0001f) return true;

        float gradient = position.x >= left.x && position.x <= right.x
            ? (right.y - left.y) / (right.x - left.x) : 0f;
        Vector2 along = new Vector2(input.x, input.y + input.x * gradient).normalized * speed;
        float nextX = position.x + along.x * step;
        // 유한 차분을 사용해 입구/출구를 한 물리 프레임에 넘어가도 높이가 튀지 않게 합니다.
        float rise = HeightAt(nextX, left, right) - HeightAt(position.x, left, right);
        velocity = new Vector2(along.x, along.y - along.x * gradient + rise / Mathf.Max(.0001f, step));
        return true;
    }

    public static bool TryGetVelocity(Move player, Vector2 position, Vector2 input,
        float speed, float step, out Vector2 velocity)
    {
        foreach (var passage in Active)
            if (passage != null && passage.gameObject.scene == player.gameObject.scene &&
                passage.TryVelocity(position, input, speed, step, out velocity)) return true;
        velocity = Vector2.zero;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 left = transform.TransformPoint(leftEnd), right = transform.TransformPoint(rightEnd);
        Gizmos.DrawLine(left, right);
        Gizmos.DrawLine(left + Vector3.up * activationHalfWidth, right + Vector3.up * activationHalfWidth);
        Gizmos.DrawLine(left - Vector3.up * activationHalfWidth, right - Vector3.up * activationHalfWidth);
    }
}
