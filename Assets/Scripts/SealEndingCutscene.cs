using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>강치의 도주와 주인공의 추격을 하나의 시간축으로 재생합니다.</summary>
public sealed class SealEndingCutscene : MonoBehaviour
{
    const int SheetColumns = 3, SheetRows = 3;
    const float RunSpeed = 5.5f, ChaseDelay = .24f, SplashDuration = .56f;
    // 강치의 1번 칸은 투명한 빈 이미지입니다. 점프 이미지는 달리기에 섞지 않습니다.
    static readonly int[] SealRunFrames = { 0, 2, 3 };
    static readonly int[] PlayerRunFrames = { 0, 1 };
    bool running;
    Image transitionBlack;

    public bool CanPlay => Resources.Load<Texture2D>("Ending/SealEndingFrames") != null &&
        Resources.Load<Texture2D>("Ending/ProtagonistEndingFrames") != null;

    // 강치 표시 여부, 접근 조건, 퀘스트 완료와 크레딧 이동은 SeaLionEncounter가 관리합니다.
    public IEnumerator Play(Move player, SpriteRenderer seal, Vector3 shore, Vector3 sea)
    {
        if (running || player == null || seal == null || !CanPlay) yield break;
        var renderer = player.GetComponent<SpriteRenderer>();
        if (renderer == null) yield break;
        running = true;
        var animation = player.GetComponent<PlayerSpriteAnimation>();
        var body = player.GetComponent<Rigidbody2D>();
        var playerSprite = renderer.sprite;
        var sealSprite = seal.sprite;
        var playerOrigin = player.transform.position;
        var sealOrigin = seal.transform.position;
        var playerColor = renderer.color;
        var sealColor = seal.color;
        bool playerFlip = renderer.flipX, sealFlip = seal.flipX;
        bool playerEnabled = renderer.enabled, sealEnabled = seal.enabled;
        bool simulated = body != null && body.simulated;
        var interpolation = body != null ? body.interpolation : RigidbodyInterpolation2D.None;
        var sealFrames = LoadFrames("Ending/SealEndingFrames");
        var playerFrames = LoadFrames("Ending/ProtagonistEndingFrames");
        bool completed = false;
        if (body != null)
        {
            body.interpolation = RigidbodyInterpolation2D.None;
            body.simulated = false;
        }
        try
        {
            animation?.SetPoseOverride(playerSprite);
            ClearTransitionOverlay();
            transitionBlack = MapTransitionManager.CreateTransitionOverlay(transform);
            yield return MapTransitionManager.Instance.FadeBlack(transitionBlack, 0f, 1f);
            yield return new WaitForSecondsRealtime(.12f);
            yield return MapTransitionManager.Instance.FadeBlack(transitionBlack, 1f, 0f);

            float sealRun = Mathf.Clamp(Vector3.Distance(sealOrigin, shore) / RunSpeed, .45f, 1.15f);
            float playerRun = Mathf.Clamp(Vector3.Distance(playerOrigin, shore) / RunSpeed, .55f, 1.35f);
            const float sealJump = .5f, playerJump = .68f;
            float duration = Mathf.Max(sealRun + sealJump + SplashDuration,
                ChaseDelay + playerRun + playerJump + SplashDuration);

            // 두 인물을 매 프레임 함께 갱신해 강치의 동작이 끝날 때까지 기다리지 않습니다.
            for (float elapsed = 0f; ; elapsed += Time.unscaledDeltaTime)
            {
                UpdateActor(seal, sealFrames, sealOrigin, shore, sea, elapsed,
                    sealRun, sealJump, false, sealColor, null);
                if (elapsed >= ChaseDelay)
                    UpdateActor(renderer, playerFrames, playerOrigin, shore, sea, elapsed - ChaseDelay,
                        playerRun, playerJump, true, playerColor, animation);
                if (elapsed >= duration) break;
                yield return null;
            }

            // 정리 중 서 있는 모습으로 돌아가는 순간을 가리고 다음 씬의 암전으로 이어갑니다.
            yield return MapTransitionManager.Instance.FadeBlack(transitionBlack, 0f, 1f);
            completed = true;
        }
        finally
        {
            animation?.ClearPoseOverride();
            if (renderer != null)
            {
                renderer.sprite = playerSprite;
                renderer.flipX = playerFlip;
                renderer.color = playerColor;
                renderer.enabled = playerEnabled;
            }
            if (body != null)
            {
                body.position = player.transform.position;
                body.interpolation = interpolation;
                body.simulated = simulated;
            }
            if (seal != null)
            {
                seal.sprite = sealSprite;
                seal.flipX = sealFlip;
                seal.color = sealColor;
                seal.enabled = sealEnabled;
            }
            foreach (var frame in sealFrames) if (frame != null) Destroy(frame);
            foreach (var frame in playerFrames) if (frame != null) Destroy(frame);
            if (!completed) ClearTransitionOverlay();
            running = false;
        }
    }

    static void UpdateActor(SpriteRenderer renderer, Sprite[] frames, Vector3 origin,
        Vector3 shore, Vector3 sea, float elapsed, float runDuration, float jumpDuration,
        bool human, Color color, PlayerSpriteAnimation animation)
    {
        var direction = (sea - shore).normalized;
        // 출발 직전과 이륙 직후의 속도를 일치시켜 경계에서 멈추거나 튀지 않습니다.
        var takeoffVelocity = direction * Mathf.Min(RunSpeed,
            Vector3.Distance(shore, sea) * 1.6f / jumpDuration);
        int frame;
        if (elapsed < runDuration)
        {
            float t = Mathf.Clamp01(elapsed / runDuration);
            renderer.transform.position = Hermite(origin, Vector3.zero, shore,
                takeoffVelocity * runDuration, t);
            renderer.flipX = human ? shore.x < origin.x : shore.x > origin.x;
            var sequence = human ? PlayerRunFrames : SealRunFrames;
            frame = sequence[Mathf.FloorToInt(elapsed * 9f) % sequence.Length];
        }
        else if (elapsed < runDuration + jumpDuration)
        {
            float t = Mathf.Clamp01((elapsed - runDuration) / jumpDuration);
            renderer.transform.position = Hermite(shore, takeoffVelocity * jumpDuration,
                sea, direction * .22f, t) + Vector3.up * (4f * (human ? .38f : .24f) * t * (1f - t));
            renderer.flipX = human ? sea.x < shore.x : sea.x > shore.x;
            // 원본에 넘어지는 자세가 있으므로 스프라이트를 다시 90도 돌리지 않습니다.
            frame = human ? 2 + Mathf.Min(2, Mathf.FloorToInt(t * 3f)) : 4;
        }
        else
        {
            float t = Mathf.Clamp01((elapsed - runDuration - jumpDuration) / SplashDuration);
            renderer.transform.position = sea + direction * (.18f * (1f - (1f - t) * (1f - t)));
            frame = 5 + Mathf.Min(3, Mathf.FloorToInt(t * 4f));
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, t));
            renderer.enabled = t < 1f;
        }
        renderer.color = color;
        if (renderer.sprite != frames[frame])
        {
            renderer.sprite = frames[frame];
            animation?.SetPoseOverride(frames[frame]);
        }
    }

    static Vector3 Hermite(Vector3 start, Vector3 startTangent, Vector3 end, Vector3 endTangent, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * start + (t3 - 2f * t2 + t) * startTangent +
            (-2f * t3 + 3f * t2) * end + (t3 - t2) * endTangent;
    }

    static Sprite[] LoadFrames(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null) return new Sprite[0];
        var frames = new Sprite[SheetColumns * SheetRows];
        int width = texture.width / SheetColumns, height = texture.height / SheetRows;
        for (int row = 0; row < SheetRows; row++)
            for (int column = 0; column < SheetColumns; column++)
                frames[row * SheetColumns + column] = Sprite.Create(texture,
                    new Rect(column * width, (SheetRows - 1 - row) * height, width, height),
                    new Vector2(.5f, .5f), 32f);
        return frames;
    }

    public void ClearTransitionOverlay()
    {
        MapTransitionManager.RemoveTransitionOverlay(transitionBlack);
        transitionBlack = null;
    }

    void OnDisable() => ClearTransitionOverlay();
}
