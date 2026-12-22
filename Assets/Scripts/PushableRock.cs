using System.Collections.Generic;
using UnityEngine;

// PushableRock 태그와 함께 사용. Rigidbody2D는 Kinematic, Gravity Scale은 0 권장.
[RequireComponent(typeof(Rigidbody2D))]
public class PushableRock : MonoBehaviour
{
    [Header("한 번 상호작용할 때 미는 거리")]
    [Min(0f)] public float pushDistance = 1f;
    [Header("밀리는 속도 (초당 이동 거리)")]
    [Min(0.01f)] public float pushSpeed = 3f;
    [Tooltip("장애물과의 작은 여유 간격")]
    [Min(0f)] public float collisionSkin = 0.01f;
    public LayerMask obstacleLayers = ~0;
    [Header("왼쪽 이동 한계")]
    public bool limitMinimumX;
    public float minimumX = 0.5f;
    [Header("돌 밀기 효과음")]
    [Tooltip("1이면 돌이 밀리는 시간에 자동으로 맞춥니다. 값을 높이면 더 빠르게 재생합니다.")]
    [SerializeField, Min(0.1f)] float pushSoundSpeedMultiplier = 1f;

    public bool IsPushing { get; private set; }
    Rigidbody2D body;
    static AudioClip pushClip;
    AudioSource pushAudio;
    bool pushSoundStarted;
    Vector2 direction;
    float remaining;
    Vector2 pushGoal;
    Vector2 pushStart;
    RatController waitingRat;
    readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    public void ResetToPosition(Vector3 position, Quaternion rotation)
    {
        IsPushing = false;
        StopPushSound();
        waitingRat = null;
        remaining = 0f;
        if (body == null) body = GetComponent<Rigidbody2D>();
        transform.SetPositionAndRotation(position, rotation);
        if (body != null)
        {
            body.position = position;
            body.rotation = rotation.eulerAngles.z;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }

    void Awake() { body = GetComponent<Rigidbody2D>(); }

    public bool TryPush(Vector2 facingDirection)
    {
        if (IsPushing || facingDirection.sqrMagnitude < 0.0001f || pushDistance <= 0f) return false;
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (body.bodyType == RigidbodyType2D.Static) return false;
        // 외부에서 대각선 입력이 들어와도 밀기는 반드시 한 축으로만 진행한다.
        Vector2 pushDirection = Mathf.Abs(facingDirection.x) >= Mathf.Abs(facingDirection.y)
            ? new Vector2(Mathf.Sign(facingDirection.x), 0f)
            : new Vector2(0f, Mathf.Sign(facingDirection.y));
        Vector2 target = body.position + pushDirection * pushDistance;
        float movementDistance = pushDistance;
        if (limitMinimumX && pushDirection.x < 0f)
        {
            // X=한계값인 칸은 허용하고, 물리 이동의 작은 좌표 오차는 경계에 맞춥니다.
            float tolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
            if (target.x < minimumX - tolerance) return false;
            target.x = Mathf.Max(target.x, minimumX);
            movementDistance = Vector2.Distance(body.position, target);
            if (movementDistance <= 0.0001f) return false;
        }
        // 전체 이동 경로에 Block 벽이 있으면 밀기를 시작하지 않는다.
        // 돌의 콜라이더 크기까지 고려하므로 목적지에서 벽과 겹치는 경우도 차단한다.
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D();
        filter.SetLayerMask(~0);
        filter.useTriggers = true;
        hits.Clear();
        body.Cast(pushDirection, filter, hits, movementDistance + Mathf.Max(0f, collisionSkin));
        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
            if (!OverlapsMovementLane(hit.collider, pushDirection)) continue;
            if (!HasBlockTag(hit.collider)) continue;
            if (Vector2.Dot(hit.normal, pushDirection) >= -0.001f) continue;
            // 도착 칸의 벽 경계에 닿는 것은 허용. Cast의 접촉 오차를 보정한다.
            float contactTolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
            if (hit.distance < movementDistance - contactTolerance) return false;
        }
        StopPushSound();
        direction = pushDirection;
        remaining = movementDistance;
        pushStart = body.position;
        pushGoal = target;
        IsPushing = true;
        return true;
    }

    static bool HasBlockTag(Collider2D collider)
    {
        // Block 벽과 경계선 잔디는 플레이어 통과 여부와 관계없이 돌을 막는다.
        if (collider.GetComponentInParent<BoundaryGrass>() != null ||
            collider.GetComponentInParent<RockPushBlocker>() != null ||
            collider.GetComponentInParent<TrashPickup>() != null) return true;
        // 벽의 자식에 콜라이더가 있어도 부모의 Block 태그를 확인한다.
        for (Transform owner = collider.transform; owner != null; owner = owner.parent)
            if (owner.CompareTag("Block")) return true;
        return false;
    }

    bool OverlapsMovementLane(Collider2D obstacle, Vector2 moveDirection)
    {
        // 이동 방향에 수직인 축에서 실제 너비가 겹쳐야 앞을 막는 장애물이다.
        // 접촉 여유값이나 모서리 접촉 때문에 옆 칸의 돌이 길을 막지 않게 한다.
        Vector2 sideways = new Vector2(-moveDirection.y, moveDirection.x);
        Bounds other = obstacle.bounds;
        float otherCenter = Vector2.Dot(other.center, sideways);
        float otherRadius = Mathf.Abs(sideways.x) * other.extents.x + Mathf.Abs(sideways.y) * other.extents.y;
        float tolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
        foreach (var own in GetComponentsInChildren<Collider2D>())
        {
            if (!own.enabled || own.isTrigger || own.attachedRigidbody != body) continue;
            Bounds bounds = own.bounds;
            float center = Vector2.Dot(bounds.center, sideways);
            float radius = Mathf.Abs(sideways.x) * bounds.extents.x + Mathf.Abs(sideways.y) * bounds.extents.y;
            float overlap = Mathf.Min(center + radius, otherCenter + otherRadius)
                - Mathf.Max(center - radius, otherCenter - otherRadius);
            if (overlap > tolerance) return true;
        }
        return false;
    }

    void FixedUpdate()
    {
        if (!IsPushing)
        {
            StopPushSound();
            return;
        }
        if (waitingRat != null && waitingRat.IsAlive && waitingRat.IsBusy)
        {
            PausePushSound();
            return;
        }
        waitingRat = null;
        float distancePerStep = Mathf.Max(0.01f, pushSpeed) * Time.fixedDeltaTime;
        float step = Mathf.Min(remaining, distancePerStep);
        var filter = new ContactFilter2D();
        // Block 벽은 레이어 설정 및 Trigger 여부와 관계없이 밀기를 막는다.
        filter.SetLayerMask(~0);
        filter.useTriggers = true;
        hits.Clear();
        body.Cast(direction, filter, hits, step + collisionSkin);
        // 돌이 실제로 쥐의 칸에 들어오기 직전에 도망을 처리한다.
        // 옆 칸의 쥐는 이동 경로에 겹치지 않으므로 건드리지 않는다.
        var fleeing = new HashSet<RatController>();
        foreach (var hit in hits)
        {
            if (hit.collider == null || !OverlapsMovementLane(hit.collider, direction)) continue;
            var rat = hit.collider.GetComponentInParent<RatController>();
            if (rat == null || !rat.IsAlive || !fleeing.Add(rat)) continue;
            if (Vector2.Dot(hit.normal, direction) >= -0.001f) continue;
            rat.FleeFromPush(direction);
            if (rat.IsBusy)
            {
                waitingRat = rat;
                PausePushSound();
                return;
            }
        }
        if (fleeing.Count > 0)
        {
            Physics2D.SyncTransforms();
            hits.Clear();
            body.Cast(direction, filter, hits, step + collisionSkin);
        }
        float allowed = step;
        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
            if (!OverlapsMovementLane(hit.collider, direction)) continue;
            bool isBlock = HasBlockTag(hit.collider);
            if (!isBlock && (hit.collider.isTrigger ||
                (obstacleLayers.value & (1 << hit.collider.gameObject.layer)) == 0)) continue;
            // 이동 반대쪽의 접촉면은 무시. 앞의 벽이나 다른 돌은 통과하지 않는다.
            if (Vector2.Dot(hit.normal, direction) >= -0.001f) continue;
            // 마지막 이동이 목표 칸 끝의 벽에 닿기만 하면 목표 거리까지 이동한다.
            float contactTolerance = Mathf.Max(Physics2D.defaultContactOffset, 0.005f);
            if (remaining <= step + 0.0001f && hit.distance >= step - contactTolerance) continue;
            allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - collisionSkin));
        }
        bool reachedGoal = allowed >= step && remaining <= step + 0.0001f;
        // 누적 위치 대신 시작점과 이동 거리로 계산해 수직 축의 좌표를 고정한다.
        float travelled = Vector2.Distance(pushStart, pushGoal) - remaining + allowed;
        body.MovePosition(reachedGoal ? pushGoal : pushStart + direction * travelled);
        if (allowed > 0f)
            PlayPushSound(allowed < step ? allowed : remaining, distancePerStep);
        else
            StopPushSound();
        remaining -= allowed;
        if (allowed < step || remaining <= 0.0001f)
        {
            IsPushing = false;
            remaining = 0f;
        }
    }

    void PlayPushSound(float distance, float distancePerStep)
    {
        if (!GameAudioSettings.PlaybackEnabled)
        {
            StopPushSound();
            return;
        }
        if (pushSoundStarted)
        {
            if (!pushAudio.isPlaying) pushAudio.UnPause();
            return;
        }

        if (pushAudio == null)
        {
            if (pushClip == null) pushClip = LoadPushClip();
            if (pushClip == null) return;

            pushAudio = gameObject.AddComponent<AudioSource>();
            pushAudio.playOnAwake = false;

            pushAudio.spatialBlend = 0f;
            // 실행 중 생성하는 소스도 효과음 그룹에 연결하면 슬라이더가 함께 적용됩니다.
            pushAudio.outputAudioMixerGroup = GameAudioSettings.EffectsGroup;
            pushAudio.volume = 1f;
            pushAudio.clip = pushClip;
        }

        // The sound spans the same fixed updates as the movement.
        int stepCount = Mathf.Max(1, Mathf.CeilToInt((distance - 0.0001f) / distancePerStep));
        float duration = stepCount * Time.fixedUnscaledDeltaTime;
        float speedMultiplier = Mathf.Max(0.1f, pushSoundSpeedMultiplier);
        pushAudio.pitch = pushClip.length / duration * speedMultiplier;
        pushAudio.loop = speedMultiplier > 1f;
        pushSoundStarted = true;
        pushAudio.Play();
    }

    void PausePushSound()
    {
        if (pushSoundStarted && pushAudio.isPlaying) pushAudio.Pause();
    }

    void StopPushSound()
    {
        if (!pushSoundStarted) return;
        pushAudio.Stop();
        pushSoundStarted = false;
    }

    static AudioClip LoadPushClip()
    {
        AudioClip original = Resources.Load<AudioClip>("돌 미는 소리");
        if (original == null || !original.LoadAudioData()) return original;

        var samples = new float[original.samples * original.channels];
        if (!original.GetData(samples, 0)) return original;

        // AudioSource.volume caps at 1. The remaining gain goes into the cached clip.
        const float gain = 0.45f * 2.5f;
        for (int i = 0; i < samples.Length; i++) samples[i] *= gain;

        AudioClip amplified = AudioClip.Create(original.name, original.samples, original.channels, original.frequency, false);
        amplified.SetData(samples, 0);
        return amplified;
    }

    void OnDisable()
    {
        StopPushSound();
        IsPushing = false;
        remaining = 0f;
    }
}
