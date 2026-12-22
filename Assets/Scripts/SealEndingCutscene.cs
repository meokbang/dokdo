using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>강치 접근 후 도주, 추적, 추락, 엔딩 크레딧을 재생합니다.</summary>
public sealed class SealEndingCutscene : MonoBehaviour
{
    [SerializeField] float triggerDistance = 2.2f;
    [SerializeField] string sealNameHint = "강치";
    [SerializeField] string creditsNameHint = "크레딧";

    static bool played;
    Move player;
    Transform seal;
    bool running;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/MainGameScene.unity") return;
        if (FindFirstObjectByType<SealEndingCutscene>() != null) return;
        var host = new GameObject("Seal Ending Cutscene");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
            host, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        host.AddComponent<SealEndingCutscene>();
    }

    void Start()
    {
        player = FindFirstObjectByType<Move>();
        seal = FindSeal();
    }

    void Update()
    {
        if (seal == null) seal = FindSeal();
        if (played || running || player == null || seal == null) return;
        if (Vector2.Distance(player.transform.position, seal.position) <= triggerDistance)
            StartCoroutine(BeginEndingSequence());
    }

    IEnumerator BeginEndingSequence()
    {
        running = true;
        player.SetInputBlocked(true);
        yield return TransitionBlack(.45f, .45f);
        yield return PlayEnding();
    }

    Transform CreateTestSeal()
    {
        var test = new GameObject("강치 (엔딩 테스트)");
        test.transform.position = player.transform.position + Vector3.right * 1.8f;
        var renderer = test.AddComponent<SpriteRenderer>();
        var frames = LoadFrames("Ending/SealEndingFrames");
        if (frames.Length > 0) renderer.sprite = frames[0];
        renderer.sortingOrder = 100;
        return test.transform;
    }

    Transform FindSeal()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.Contains(sealNameHint) || t.name.ToLowerInvariant().Contains("seal"))
                return t;
        return null;
    }

    IEnumerator PlayEnding()
    {
        running = true;
        played = true;
        player.SetInputBlocked(true);
        var sealFrames = LoadFrames("Ending/SealEndingFrames");
        var playerFrames = LoadFrames("Ending/ProtagonistEndingFrames");
        var sealSprite = EnsureRenderer(seal.gameObject);
        var playerSprite = EnsureRenderer(player.gameObject);

        // 강치가 먼저 도망가고, 주인공이 뒤쫓는다.
        yield return Animate(sealSprite, sealFrames, .12f, false);
        Vector3 seaStart = seal.position;
        yield return MoveTowards(seal, seaStart + new Vector3(1.6f, .15f, 0f), .55f);
        yield return Animate(sealSprite, sealFrames, .12f, false);
        yield return MoveTowards(seal, seaStart + new Vector3(2.4f, -1.1f, 0f), .6f);
        yield return Animate(playerSprite, playerFrames, .12f, false);
        yield return MoveTowards(player.transform, seaStart + new Vector3(1.8f, .05f, 0f), .8f);

        // 절벽 끝에서 발을 헛디뎌 넘어져 바다 쪽으로 떨어진다.
        yield return Animate(playerSprite, playerFrames, .12f, true);
        yield return FallIntoSea(player.transform, seaStart + new Vector3(2.4f, -1.1f, 0f), .9f);
        yield return FadeToBlack(.8f);
        yield return ShowCredits();
        player.SetInputBlocked(false);
        running = false;
    }

    static SpriteRenderer EnsureRenderer(GameObject target)
    {
        var renderer = target.GetComponentInChildren<SpriteRenderer>();
        return renderer != null ? renderer : target.AddComponent<SpriteRenderer>();
    }

    static Sprite[] LoadFrames(string resourcePath)
    {
        var texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null) return new Sprite[0];
        var frames = new Sprite[16];
        int index = 0;
        for (int row = 0; row < 4; row++)
            for (int column = 0; column < 4; column++)
            {
                var rect = new Rect(column * texture.width / 4, (3 - row) * texture.height / 4,
                    texture.width / 4, texture.height / 4);
                frames[index++] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 32);
            }
        return frames;
    }

    static IEnumerator Animate(SpriteRenderer renderer, Sprite[] frames, float interval, bool reverse)
    {
        if (frames.Length == 0) yield break;
        for (int i = 0; i < frames.Length; i++)
        {
            renderer.sprite = reverse ? frames[frames.Length - 1 - i] : frames[i];
            yield return new WaitForSecondsRealtime(interval);
        }
    }

    static IEnumerator MoveTowards(Transform target, Vector3 destination, float duration)
    {
        Vector3 start = target.position;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            target.position = Vector3.Lerp(start, destination, elapsed / duration);
            yield return null;
        }
        target.position = destination;
    }

    static IEnumerator FallIntoSea(Transform target, Vector3 destination, float duration)
    {
        Vector3 start = target.position;
        Quaternion startRotation = target.rotation;
        Quaternion endRotation = Quaternion.Euler(0f, 0f, -90f);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            target.position = Vector3.Lerp(start, destination, t);
            target.rotation = Quaternion.Slerp(startRotation, endRotation, t);
            yield return null;
        }
        target.position = destination;
        target.rotation = endRotation;
    }

    IEnumerator ShowCredits()
    {
        foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.name.Contains(creditsNameHint) || candidate.name.ToLowerInvariant().Contains("credit"))
            {
                candidate.gameObject.SetActive(true);
                yield break;
            }
        yield break;
    }

    IEnumerator FadeToBlack(float duration)
    {
        var canvasObject = new GameObject("EndingFadeCanvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29999;
        var imageObject = new GameObject("EndingFade");
        imageObject.transform.SetParent(canvasObject.transform, false);
        var image = imageObject.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        image.color = Color.black;
    }

    IEnumerator TransitionBlack(float fadeOutDuration, float fadeInDuration)
    {
        var canvasObject = new GameObject("EndingTransitionCanvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var imageObject = new GameObject("EndingTransition");
        imageObject.transform.SetParent(canvasObject.transform, false);
        var image = imageObject.AddComponent<Image>();
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        for (float elapsed = 0f; elapsed < fadeOutDuration; elapsed += Time.unscaledDeltaTime)
        {
            image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / fadeOutDuration));
            yield return null;
        }
        image.color = Color.black;
        yield return new WaitForSecondsRealtime(.25f);

        for (float elapsed = 0f; elapsed < fadeInDuration; elapsed += Time.unscaledDeltaTime)
        {
            image.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(elapsed / fadeInDuration));
            yield return null;
        }
        Destroy(canvasObject);
    }
}
