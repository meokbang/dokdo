using UnityEngine;

// 측면 그림은 뒤집어 회전하지 않고 진행 방향에 따라 좌우를 바라봅니다.
public static class SeagullSideView
{
    public static void Face(SpriteRenderer renderer, Vector3 direction, float maximumTilt = 22f)
    {
        if (renderer == null || direction.sqrMagnitude < .0001f) return;
        if (Mathf.Abs(direction.x) > .001f) renderer.flipX = direction.x < 0f;
        float angle = Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
        if (renderer.flipX) angle = -angle;
        renderer.transform.rotation = Quaternion.Euler(0f, 0f,
            Mathf.Clamp(angle, -maximumTilt, maximumTilt));
    }
}
