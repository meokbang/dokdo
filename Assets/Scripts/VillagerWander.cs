using System.Collections.Generic;
using UnityEngine;

/// <summary>집 앞 주민이 시작 위치 주변을 천천히 배회하고 대화·메뉴 중에는 멈춥니다.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class VillagerWander : MonoBehaviour
{
    [SerializeField, Min(0.01f)] float moveSpeed = .45f;
    [SerializeField, Min(.1f)] float wanderRadius = 1.5f;
    [SerializeField] Vector2 pauseSeconds = new Vector2(1f, 3f);
    [SerializeField, Min(0f)] float collisionSkin = .03f;
    [SerializeField] LayerMask obstacleLayers = ~0;

    readonly List<RaycastHit2D> hits = new();
    Rigidbody2D body;
    DialogueSystem dialogue;
    Move player;
    Vector2 home;
    Vector2 destination;
    float remainingPause;
    bool walking;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        home = body.position;
        dialogue = DialogueSystem.FindFor(gameObject);
        foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
            if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        BeginPause();
    }

    void FixedUpdate()
    {
        // 대화가 시작된 다음 물리 갱신부터 즉시 멈추고, 입력 잠금이 풀리면 다시 배회합니다.
        body.linearVelocity = Vector2.zero;
        if ((dialogue != null && dialogue.IsOpen) || (player != null && player.InputBlocked) ||
            OpeningSequence.IsRunning || ChiefDialogue.IsTransitioning ||
            VillageDiscussionEncounter.IsAftermathRunning || MapTransitionManager.IsTravelInProgress ||
            GameSessionManager.Instance?.IsLoading == true) return;

        if (!walking)
        {
            remainingPause -= Time.fixedDeltaTime;
            if (remainingPause > 0f) return;
            // 매번 시작 위치를 기준으로 골라 집에서 계속 멀어지지 않게 합니다.
            destination = home + Random.insideUnitCircle * wanderRadius;
            walking = true;
        }

        Vector2 delta = destination - body.position;
        if (delta.sqrMagnitude < .0025f) { BeginPause(); return; }
        Vector2 direction = delta.normalized;
        float distance = Mathf.Min(moveSpeed * Time.fixedDeltaTime, delta.magnitude);
        var filter = new ContactFilter2D();
        filter.SetLayerMask(obstacleLayers);
        filter.useTriggers = false;
        hits.Clear();
        body.Cast(direction, filter, hits, distance + collisionSkin);
        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
            // 이미 닿아 있는 벽에서 멀어지는 방향이나 옆면 접촉은 이동을 막지 않습니다.
            if (Vector2.Dot(hit.normal, direction) >= -.001f) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - collisionSkin));
        }
        if (distance > .0001f) body.MovePosition(body.position + direction * distance);
        // 벽·집·캐릭터에 막히면 잠시 쉬고 다른 목적지를 골라 관통을 방지합니다.
        if (distance < moveSpeed * Time.fixedDeltaTime * .5f) BeginPause();
    }

    void BeginPause()
    {
        walking = false;
        float min = Mathf.Max(0f, pauseSeconds.x);
        remainingPause = Random.Range(min, Mathf.Max(min, pauseSeconds.y));
    }

    void OnDisable()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
    }
}
