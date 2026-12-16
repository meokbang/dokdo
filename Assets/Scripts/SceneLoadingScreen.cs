using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬이 교체되는 동안에도 남아 있는 공통 로딩 화면입니다.
public sealed class SceneLoadingScreen : MonoBehaviour
{
    static SceneLoadingScreen current;
    public static bool Busy => current != null;
    TMPro.TextMeshProUGUI label;
    bool awaitingSetup;
    bool failed;
    string caption;
    int dots = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CoverFirstScene()
    {
        if (Busy || SceneManager.GetActiveScene().buildIndex < 0) return;
        Create();
        current.StartCoroutine(current.Monitor(null));
    }

    static void Create()
    {
        var root = new GameObject("SceneLoadingScreen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SceneLoadingScreen));
        DontDestroyOnLoad(root);
        current = root.GetComponent<SceneLoadingScreen>();
        current.Build();
    }

    public static AsyncOperation Load(string path, bool waitForSetup = false)
    {
        if (Busy || !Application.CanStreamedLevelBeLoaded(path)) return null;
        try
        {
            Create();
            current.awaitingSetup = waitForSetup;
            var operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
            if (operation == null) { current.Close(); return null; }
            operation.allowSceneActivation = false;
            current.StartCoroutine(current.Monitor(operation, path));
            return operation;
        }
        catch
        {
            current?.Close();
            throw;
        }
    }

    public static void SetupComplete()
    {
        if (Busy) current.awaitingSetup = false;
    }

    void Build()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366, 768);
        scaler.matchWidthOrHeight = .5f;
        var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image))
            .GetComponent<UnityEngine.UI.Image>();
        black.transform.SetParent(transform, false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.sizeDelta = Vector2.zero;
        black.color = Color.black;
        label = new GameObject("LoadingText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
            .GetComponent<TMPro.TextMeshProUGUI>();
        label.transform.SetParent(transform, false);
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(.1f, .07f);
        rect.anchorMax = new Vector2(.9f, .22f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        foreach (var font in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>())
            if (font.name == "DialogueText") { label.font = font; break; }
        caption = label.font != null && label.font.HasCharacter('로', true, true) ? "로딩 중" : "Loading";
        label.alignment = TMPro.TextAlignmentOptions.MidlineRight;
        label.fontSize = 26;
        label.color = Color.white;
        label.text = caption + "...";
        PlayTimeManager.Instance?.SetPaused("SceneLoading", true);
    }

    void Update()
    {
        if (failed) return;
        int count = (int)(Time.unscaledTime * 3) % 4;
        if (count == dots) return;
        dots = count;
        label.text = caption + new string('.', dots);
    }

    IEnumerator Monitor(AsyncOperation operation, string destination = null)
    {
        // 검은 화면을 먼저 그린 뒤 새 씬의 활성화를 허용합니다.
        yield return null;
        if (operation != null)
        {
            operation.allowSceneActivation = true;
            // 호출한 코루틴이 이미 이 작업을 yield하므로 여기서는 완료 상태만 확인합니다.
            while (!operation.isDone) yield return null;
        }
        yield return null;
        float deadline = Time.realtimeSinceStartup + 10f;
        while (true)
        {
            var scene = SceneManager.GetActiveScene();
            string pending = destination != null && scene.path != destination &&
                scene.name != System.IO.Path.GetFileNameWithoutExtension(destination)
                ? "Scene" : Pending(scene);
            if (pending == null && !awaitingSetup) break;
            if (Time.realtimeSinceStartup >= deadline)
            {
                failed = true;
                string reason = pending ?? "Scene setup";
                Debug.LogError($"Loading {scene.name}: {reason}");
                label.text = $"Loading failed ({reason})    ESC - Title";
                while (!GameplayInput.MenuPressed) yield return null;
                var title = SceneManager.LoadSceneAsync("Assets/Scenes/StartScene.unity");
                yield return title;
                yield return null;
                Close();
                yield break;
            }
            yield return null;
        }
        Canvas.ForceUpdateCanvases();
        yield return null;
        Close();
    }

    static string Pending(Scene scene)
    {
        if (!scene.isLoaded) return "Scene";
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Behaviour
        {
            foreach (var root in roots)
            {
                var item = root.GetComponentInChildren<T>();
                if (item != null && item.isActiveAndEnabled) return item;
            }
            return null;
        }
        if (Find<Camera>() == null) return "Camera";
        switch (scene.name)
        {
            case "StartScene": return Find<StartMenuController>() == null ? "Start menu" : null;
            case "EndingCreditsScene": return Find<EndingCredits>() == null ? "Credits" : null;
            case "StartingSchoolScene": return Find<SchoolSleepSequence>() == null ? "School" : null;
            case "DiscussionScene":
                if (Find<DiscussionController>() == null) return "Discussion";
                return Find<DialogueSystem>() == null ? "Dialogue" : null;
        }
        var player = Find<Move>();
        if (player == null) return "Player";
        if (scene.name == "function" || scene.name == "HouseInterior-1") return null;
        if (Find<DialogueSystem>() == null) return "Dialogue";
        if (scene.name == "MainGameScene" || scene.name == "a")
        {
            var puzzle = Find<RatPuzzleManager>();
            if (puzzle == null || !puzzle.IsInitialized || puzzle.player != player) return "Rat puzzle";
        }
        if (scene.name == "MainGameScene")
        {
            var actions = Find<ActionQuickSlotController>();
            if (actions == null || actions.player != player || actions.guide == null ||
                actions.puzzle == null || actions.panel == null) return "Actions";
        }
        return null;
    }

    void Close()
    {
        current = null;
        PlayTimeManager.Instance?.SetPaused("SceneLoading", false);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
