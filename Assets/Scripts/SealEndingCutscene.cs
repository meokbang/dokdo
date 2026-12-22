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
        if (Input.GetKeyDown(KeyCode.F8))
        {
            if (seal == null) seal = CreateTestSeal();
            if (!running) StartCoroutine(PlayEnding());
            return;
        }
        if (played || running || player == null || seal == null) return;
        if (Vector2.Distance(player.transform.position, seal.position) <= triggerDistance)
            StartCoroutine(PlayEnding());
    }

    Transform CreateTestSeal()
    {
        var test = new GameObject("강치 (엔딩 테스트)");
        test.transform.position = player.transform.position + Vector3.right * 1.8f;
        var renderer = test.AddComponent<SpriteRenderer>();
        var frames = LoadFrames("Ending/SealEndingFrames");
        if (frames.Length > 0) renderer.sprite = frames[0];
        renderer.sortingOrder = 10;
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

        yield return Animate(sealSprite, sealFrames, .08f, true);
        yield return MoveTowards(seal, seal.position + Vector3.right * 2.5f, .65f);
        yield return Animate(playerSprite, playerFrames, .08f, false);
        yield return MoveTowards(player.transform, player.transform.position + Vector3.right * 1.8f, .55f);
        yield return Animate(playerSprite, playerFrames, .1f, true);
        yield return new WaitForSecondsRealtime(.35f);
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
                frames[index++] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 16);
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

    IEnumerator ShowCredits()
    {
        foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.name.Contains(creditsNameHint) || candidate.name.ToLowerInvariant().Contains("credit"))
            {
                candidate.gameObject.SetActive(true);
                yield break;
            }

        var canvasObject = new GameObject("EndingCreditsCanvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var textObject = new GameObject("EndingCredits");
        textObject.transform.SetParent(canvasObject.transform, false);
        var text = textObject.AddComponent<Text>();
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 32;
        text.text = "Dokdo\n\n제작진\n\n플레이해 주셔서 감사합니다";
        var rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        yield return new WaitForSecondsRealtime(8f);
    }
}
