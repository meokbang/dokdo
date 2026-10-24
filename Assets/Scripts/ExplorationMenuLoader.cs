using UnityEngine;
using UnityEngine.SceneManagement;

// Reuse the authored menu in exploration without overwriting the exploration scene.
public static class ExplorationMenuLoader
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Install(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Install(scene); }

    static void Install(Scene scene)
    {
        if (scene.path != "Assets/Scenes/a.unity") return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<MenuNavigationController>(true) != null) return;

        var prefab = Resources.Load<GameObject>("ExplorationMenu");
        if (prefab == null)
        {
            Debug.LogError("a씬 메뉴 프리팹 ExplorationMenu를 찾을 수 없습니다.");
            return;
        }
        var menu = Object.Instantiate(prefab);
        menu.name = "MenuCanvas";
        SceneManager.MoveGameObjectToScene(menu, scene);
        var canvas = menu.GetComponent<Canvas>();
        if (canvas != null) canvas.sortingOrder = 10;
    }
}
