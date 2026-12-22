using System.Collections;
using UnityEngine;

/// <summary>강치 퀘스트의 접근 판정에서 호출하는 도주·추적·추락 연출입니다.</summary>
public sealed class SealEndingCutscene : MonoBehaviour
{
    const int SheetColumns = 3, SheetRows = 3;
    bool running;

    public bool CanPlay => Resources.Load<Texture2D>("Ending/SealEndingFrames") != null &&
        Resources.Load<Texture2D>("Ending/ProtagonistEndingFrames") != null;

    // 강치 표시 여부와 접근 조건, 퀘스트 완료 및 크레딧 이동은 SeaLionEncounter가 관리합니다.
    public IEnumerator Play(Move player, SpriteRenderer seal, Vector3 shore, Vector3 sea)
    {
        if (running || player == null || seal == null || !CanPlay) yield break;
        running = true;
        var renderer = player.GetComponent<SpriteRenderer>();
        var animation = player.GetComponent<PlayerSpriteAnimation>();
        var body = player.GetComponent<Rigidbody2D>();
        var playerSprite = renderer.sprite;
        var sealSprite = seal.sprite;
        var playerRotation = player.transform.rotation;
        bool simulated = body != null && body.simulated;
        bool sealEnabled = seal.enabled;
        bool sealFlip = seal.flipX;
        var sealFrames = LoadFrames("Ending/SealEndingFrames");
        var playerFrames = LoadFrames("Ending/ProtagonistEndingFrames");
        if (body != null) body.simulated = false;
        try
        {
            animation?.SetPoseOverride(playerSprite);
            yield return TransitionBlack();
            seal.flipX = shore.x > seal.transform.position.x;
            yield return MoveWithFrames(seal, sealFrames, 0, shore, .55f);
            yield return MoveWithFrames(seal, sealFrames, 3, sea, .6f);
            yield return Animate(seal, sealFrames, 6, .12f);
            seal.enabled = false;

            yield return MoveWithFrames(renderer, playerFrames, 0, shore, .8f, animation);
            yield return MoveWithFrames(renderer, playerFrames, 3, sea, .9f, animation, true);
            renderer.transform.rotation = playerRotation;
            yield return Animate(renderer, playerFrames, 6, .12f, animation);
        }
        finally
        {
            animation?.ClearPoseOverride();
            if (renderer != null) renderer.sprite = playerSprite;
            if (player != null) player.transform.rotation = playerRotation;
            if (body != null)
            {
                body.position = player.transform.position;
                body.simulated = simulated;
            }
            if (seal != null)
            {
                seal.sprite = sealSprite;
                seal.enabled = sealEnabled;
                seal.flipX = sealFlip;
            }
            foreach (var frame in sealFrames) if (frame != null) Destroy(frame);
            foreach (var frame in playerFrames) if (frame != null) Destroy(frame);
            running = false;
        }
    }

    static Sprite[] LoadFrames(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null) return new Sprite[0];
        // 추가된 96×96 이미지는 32×32 프레임이 3열·3행으로 들어 있습니다.
        var frames = new Sprite[SheetColumns * SheetRows];
        int width = texture.width / SheetColumns, height = texture.height / SheetRows;
        for (int row = 0; row < SheetRows; row++)
            for (int column = 0; column < SheetColumns; column++)
                frames[row * SheetColumns + column] = Sprite.Create(texture,
                    new Rect(column * width, (SheetRows - 1 - row) * height, width, height),
                    new Vector2(.5f, .5f), 32f);
        return frames;
    }

    static void SetFrame(SpriteRenderer renderer, Sprite frame, PlayerSpriteAnimation animation)
    {
        renderer.sprite = frame;
        animation?.SetPoseOverride(frame);
    }

    static IEnumerator MoveWithFrames(SpriteRenderer renderer, Sprite[] frames, int first,
        Vector3 destination, float duration, PlayerSpriteAnimation animation = null, bool falling = false)
    {
        var origin = renderer.transform.position;
        var rotation = renderer.transform.rotation;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            renderer.transform.position = Vector3.Lerp(origin, destination, t);
            if (falling) renderer.transform.rotation = Quaternion.Slerp(rotation,
                Quaternion.Euler(0, 0, -90), t);
            SetFrame(renderer, frames[first + Mathf.Min(2, Mathf.FloorToInt(t * 3))], animation);
            yield return null;
        }
        renderer.transform.position = destination;
    }

    static IEnumerator Animate(SpriteRenderer renderer, Sprite[] frames, int first,
        float interval, PlayerSpriteAnimation animation = null)
    {
        for (int i = first; i < first + 3; i++)
        {
            SetFrame(renderer, frames[i], animation);
            yield return new WaitForSecondsRealtime(interval);
        }
    }

    IEnumerator TransitionBlack()
    {
        var image = MapTransitionManager.CreateTransitionOverlay(transform);
        try
        {
            yield return MapTransitionManager.Instance.FadeBlack(image, 0f, 1f);
            yield return new WaitForSecondsRealtime(.25f);
            yield return MapTransitionManager.Instance.FadeBlack(image, 1f, 0f);
        }
        finally { MapTransitionManager.RemoveTransitionOverlay(image); }
    }
}
