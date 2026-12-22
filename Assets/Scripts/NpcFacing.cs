using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 주민의 앞·뒤·왼쪽·오른쪽 그림을 상황에 맞게 바꿉니다.
/// 우선순위: 말을 걸어온 주인공 바라보기 → 토론 중 말하는 사람 바라보기 → 걷는 방향 → 평소 방향.
/// 움직임과 대사는 건드리지 않고 그림만 바꿉니다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class NpcFacing : MonoBehaviour
{
    public enum Direction { 앞, 뒤, 왼쪽, 오른쪽 }

    [Header("방향별 그림")]
    [SerializeField] Sprite front;
    [SerializeField] Sprite back;
    [SerializeField] Sprite left;
    [SerializeField] Sprite right;

    [Header("평소 방향")]
    [Tooltip("켜면 아무 일도 없을 때 '평소 방향'으로 돌아갑니다. 돌아다니는 주민은 꺼 둡니다.")]
    [SerializeField] bool returnToIdle;
    [SerializeField] Direction idleDirection = Direction.앞;

    [Header("토론 장면")]
    [Tooltip("켜면 대화 중에 말하는 사람 쪽을 바라봅니다.")]
    [SerializeField] bool watchesSpeaker;
    [Tooltip("이 캐릭터가 말할 때 이름판에 나오는 이름들입니다. 구경꾼은 비워 둡니다.")]
    [SerializeField] string[] speakerNames;
    [Tooltip("움직이는 주인공이 없는 토론 씬에서 주인공 자리로 쓸 오브젝트입니다.")]
    [SerializeField] Transform playerStandIn;
    [Tooltip("고개를 돌리기까지 걸리는 시간(초) 범위. 여럿이 동시에 휙 돌지 않게 합니다.")]
    [SerializeField] Vector2 reactionSeconds = new Vector2(.05f, .35f);
    [Tooltip("말이 끝난 뒤 그대로 바라보는 시간(초)입니다.")]
    [SerializeField, Min(0f)] float lingerSeconds = 1.2f;

    // 이 속도보다 느리면 서 있는 것으로 봅니다.
    const float WalkSpeed = .1f;
    // 대각선에서 그림이 좌우/위아래로 떨리지 않게, 다른 축이 이만큼 더 커야 바꿉니다.
    const float AxisBias = 1.2f;

    static readonly List<NpcFacing> all = new();
    /// <summary>개발용 창에서 말하는 사람을 바꿔 볼 때만 씁니다. 평소에는 null입니다.</summary>
    public static string PreviewSpeaker { get; set; }

    SpriteRenderer view;
    DialogueSystem dialogue;
    Transform player;
    Vector3 lastPosition;
    Direction pending;
    float turnAt;
    float lingerUntil;
    bool waiting;

    public Direction Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime() { all.Clear(); PreviewSpeaker = null; }

    void Awake()
    {
        view = GetComponent<SpriteRenderer>();
        Current = idleDirection;
        Show(Current);
    }

    void OnEnable()
    {
        all.Add(this);
        lastPosition = transform.position;
        waiting = false;
        lingerUntil = 0f;
        if (returnToIdle) Show(idleDirection);
    }

    void OnDisable() => all.Remove(this);

    void Start()
    {
        dialogue = DialogueSystem.FindFor(gameObject);
        player = playerStandIn;
        if (player != null) return;
        foreach (var candidate in FindObjectsByType<Move>(FindObjectsSortMode.None))
            if (candidate.gameObject.scene == gameObject.scene) { player = candidate.transform; break; }
    }

    void LateUpdate()
    {
        Vector2 moved = transform.position - lastPosition;
        lastPosition = transform.position;

        if (dialogue != null && dialogue.InteractionTarget == gameObject && player != null)
        {
            // 말을 걸면 기다리지 않고 바로 주인공을 봅니다.
            waiting = false;
            lingerUntil = Time.time + lingerSeconds;
            Show(Toward(player.position - transform.position));
            return;
        }
        if (watchesSpeaker && TryFindSpeaker(out Vector2 speaker))
        {
            lingerUntil = Time.time + lingerSeconds;
            TurnAfterReaction(Toward(speaker - (Vector2)transform.position));
            return;
        }
        float step = moved.magnitude;
        // 한 프레임에 1칸 넘게 움직인 것은 걷기가 아니라 순간 이동입니다.
        if (Time.deltaTime > 0f && step < 1f && step / Time.deltaTime > WalkSpeed)
        {
            waiting = false;
            Show(Toward(moved));
            return;
        }
        if (returnToIdle && Time.time >= lingerUntil) TurnAfterReaction(idleDirection);
    }

    bool TryFindSpeaker(out Vector2 position)
    {
        position = default;
        string speaker = PreviewSpeaker ?? (dialogue != null ? dialogue.CurrentSpeaker : "");
        if (string.IsNullOrWhiteSpace(speaker)) return false;

        bool isPlayer = speaker == PlayerIdentity.Name;
        if (!isPlayer && !Speaks(speaker))
        {
            foreach (var other in all)
                if (other != this && other.gameObject.scene == gameObject.scene && other.Speaks(speaker))
                { position = other.transform.position; return true; }
            return false;
        }
        // 주인공이 말하면 모두 주인공을, 내가 말하면 나는 듣는 주인공을 봅니다.
        if (player == null) return false;
        position = player.position;
        return true;
    }

    bool Speaks(string speaker)
    {
        if (speakerNames == null) return false;
        foreach (string name in speakerNames)
            // 장면마다 "김석돌", "김석돌(촌장)"처럼 다르게 적혀 있어 포함 여부로 봅니다.
            if (!string.IsNullOrWhiteSpace(name) && speaker.IndexOf(name, StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    Direction Toward(Vector2 delta)
    {
        if (delta.sqrMagnitude < .000001f) return Current;
        float x = Mathf.Abs(delta.x), y = Mathf.Abs(delta.y);
        bool sideways = Current == Direction.왼쪽 || Current == Direction.오른쪽;
        bool horizontal = sideways ? y <= x * AxisBias : x > y * AxisBias;
        if (horizontal) return delta.x < 0f ? Direction.왼쪽 : Direction.오른쪽;
        return delta.y < 0f ? Direction.앞 : Direction.뒤;
    }

    void TurnAfterReaction(Direction next)
    {
        if (next == Current) { waiting = false; return; }
        if (!waiting || pending != next)
        {
            pending = next;
            waiting = true;
            turnAt = Time.time + UnityEngine.Random.Range(reactionSeconds.x, Mathf.Max(reactionSeconds.x, reactionSeconds.y));
        }
        if (Time.time < turnAt) return;
        waiting = false;
        Show(next);
    }

    /// <summary>지금 바로 해당 방향 그림으로 바꿉니다.</summary>
    public void Show(Direction direction)
    {
        Current = direction;
        if (view == null) view = GetComponent<SpriteRenderer>();
        Sprite next = direction == Direction.앞 ? front : direction == Direction.뒤 ? back :
            direction == Direction.왼쪽 ? left : right;
        if (next != null && view.sprite != next) view.sprite = next;
    }
}
