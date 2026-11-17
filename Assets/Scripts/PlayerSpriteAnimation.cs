using System;
using UnityEngine;

// 각 방향의 Frames에 스프라이트를 순서대로 넣으면 자동으로 반복 재생한다.
[RequireComponent(typeof(Move))]
public class PlayerSpriteAnimation : MonoBehaviour
{
    [Serializable]
    public class DirectionalFrames
    {
        public Sprite[] down = new Sprite[0];
        public Sprite[] up = new Sprite[0];
        public Sprite[] left = new Sprite[0];
        public Sprite[] right = new Sprite[0];

        public Sprite[] ForDirection(Vector2 direction)
        {
            if (direction.x < 0f) return left;
            if (direction.x > 0f) return right;
            return direction.y > 0f ? up : down;
        }
    }

    [SerializeField] SpriteRenderer targetRenderer;
    [Header("정지 / 걷기 / 달리기 스프라이트 (비워두면 현재 모습 유지)")]
    [SerializeField] DirectionalFrames idleFrames = new DirectionalFrames();
    [SerializeField] DirectionalFrames walkFrames = new DirectionalFrames();
    [SerializeField] DirectionalFrames runFrames = new DirectionalFrames();
    [Header("돌 밀기 스프라이트 (앞 / 뒤 / 왼쪽 / 오른쪽)")]
    [SerializeField] DirectionalFrames pushFrames = new DirectionalFrames();
    [Header("초당 프레임 수")]
    [Min(0.1f)] [SerializeField] float idleFramesPerSecond = 6f;
    [Min(0.1f)] [SerializeField] float walkFramesPerSecond = 8f;
    [Min(0.1f)] [SerializeField] float runFramesPerSecond = 12f;
    [Min(0.1f)] [SerializeField] float pushFramesPerSecond = 12f;

    Move movement;
    PlayerInteraction interaction;
    Sprite originalSprite;
    bool hasOriginalSprite;
    Sprite[] currentFrames;
    int frame;
    float elapsed;
    int lastPushSequence;
    float pushElapsed;
    bool pushPlaybackActive;
    // 도입 연출처럼 걷기/밀기보다 우선해야 하는 일시적인 자세입니다.
    Sprite poseOverride;

    public void SetPoseOverride(Sprite sprite)
    {
        poseOverride = sprite;
        if (targetRenderer != null && sprite != null) targetRenderer.sprite = sprite;
    }

    public void ClearPoseOverride()
    {
        poseOverride = null;
        currentFrames = null;
        frame = 0;
        elapsed = 0f;
        if (targetRenderer != null && hasOriginalSprite) targetRenderer.sprite = originalSprite;
    }

    void Awake()
    {
        movement = GetComponent<Move>();
        interaction = GetComponent<PlayerInteraction>();
        if (targetRenderer == null) targetRenderer = GetComponentInChildren<SpriteRenderer>();
        if (targetRenderer != null) { originalSprite = targetRenderer.sprite; hasOriginalSprite = true; }
    }

    static bool HasFrames(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return false;
        foreach (var sprite in frames) if (sprite != null) return true;
        return false;
    }

    void LateUpdate()
    {
        if (movement == null || targetRenderer == null) return;
        // 도입부 대화 중에는 일반 정지 애니메이션이 누운/앉은 이미지를 덮어쓰지 않습니다.
        if (poseOverride != null)
        {
            targetRenderer.sprite = poseOverride;
            return;
        }
        Vector2 direction = interaction != null && interaction.IsPushing
            ? interaction.PushDirection : movement.FacingDirection;
        Sprite[] frames = null;
        float fps = idleFramesPerSecond;
        // 밀기마다 한 차례만 재생한 뒤 해당 방향의 정지/이동 모습으로 돌아갑니다.
        if (TryPlayPushAnimation(Time.deltaTime)) return;
        if (movement.IsRunning)
        {
            frames = runFrames?.ForDirection(direction);
            fps = runFramesPerSecond;
        }
        // 달리기 에셋이 없으면 걷기, 걷기도 없으면 정지/기존 스프라이트를 사용한다.
        if (movement.IsMoving && !HasFrames(frames))
        {
            frames = walkFrames?.ForDirection(direction);
            fps = walkFramesPerSecond;
        }
        if (!HasFrames(frames))
        {
            frames = idleFrames?.ForDirection(direction);
            fps = idleFramesPerSecond;
        }
        if (!HasFrames(frames))
        {
            currentFrames = null;
            frame = 0;
            elapsed = 0f;
            targetRenderer.sprite = originalSprite;
            return;
        }
        if (!ReferenceEquals(currentFrames, frames))
        {
            currentFrames = frames;
            frame = 0;
            elapsed = 0f;
        }
        elapsed += Time.deltaTime * Mathf.Max(0.1f, fps);
        int steps = Mathf.FloorToInt(elapsed);
        elapsed -= steps;
        frame = (int)(((long)frame + steps) % frames.Length);
        // 중간에 비어 있는 칸은 건너뛴다.
        for (int n = 0; n < frames.Length && frames[frame] == null; n++)
            frame = (frame + 1) % frames.Length;
        targetRenderer.sprite = frames[frame];
    }

    bool TryPlayPushAnimation(float deltaTime)
    {
        if (interaction == null) return false;
        if (lastPushSequence != interaction.PushSequenceId)
        {
            lastPushSequence = interaction.PushSequenceId;
            pushElapsed = 0f;
            pushPlaybackActive = true;
        }
        if (!pushPlaybackActive) return false;
        var frames = pushFrames?.ForDirection(interaction.PushDirection);
        if (!HasFrames(frames)) { pushPlaybackActive = false; return false; }
        float fps = Mathf.Max(.1f, pushFramesPerSecond);
        int index = Mathf.Min(Mathf.FloorToInt(pushElapsed * fps), frames.Length - 1);
        // 빈 프레임 때문에 첫 프레임으로 되돌아가지 않도록 가까운 유효 프레임을 사용합니다.
        int visible = index;
        while (visible >= 0 && frames[visible] == null) visible--;
        if (visible < 0)
        {
            visible = index;
            while (visible < frames.Length && frames[visible] == null) visible++;
        }
        if (visible < frames.Length) targetRenderer.sprite = frames[visible];
        pushElapsed += Mathf.Max(0f, deltaTime);
        pushPlaybackActive = pushElapsed < frames.Length / fps;
        currentFrames = null;
        frame = 0;
        elapsed = 0f;
        return true;
    }

    void OnDisable()
    {
        pushPlaybackActive = false;
        pushElapsed = 0f;
        lastPushSequence = interaction != null ? interaction.PushSequenceId : 0;
        if (targetRenderer != null && hasOriginalSprite) targetRenderer.sprite = originalSprite;
        currentFrames = null;
        frame = 0;
        elapsed = 0f;
    }
}
