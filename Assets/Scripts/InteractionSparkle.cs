using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// 기존 반짝임의 표시만 관리합니다. 조사 대상의 충돌/대화/획득은 유지합니다.
[DisallowMultipleComponent]
public sealed class InteractionSparkle : MonoBehaviour
{
    static readonly HashSet<string> inspected = new HashSet<string>(StringComparer.Ordinal);
    SpriteRenderer visual;
    bool originallyVisible;
    GameObject Target => transform.parent != null ? transform.parent.gameObject : gameObject;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntime()
    {
        inspected.Clear();
        SceneManager.sceneLoaded -= Install;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
        for (int i = 0; i < SceneManager.sceneCount; i++) Install(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
    }

    static bool IsSparkle(Animator animator) => animator.runtimeAnimatorController != null &&
        animator.runtimeAnimatorController.name == "PaperSparkle" && animator.GetComponent<SpriteRenderer>() != null;

    static void Install(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                if (IsSparkle(animator) && animator.GetComponent<InteractionSparkle>() == null)
                    animator.gameObject.AddComponent<InteractionSparkle>();
    }

    void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        originallyVisible = visual != null && visual.enabled;
    }
    void OnEnable() => Refresh();

    static string Key(GameObject target)
    {
        var parts = new Stack<string>();
        for (var t = target.transform; t != null; t = t.parent) parts.Push(t.name);
        return target.scene.path + "|" + string.Join("/", parts);
    }

    void Refresh()
    {
        if (visual == null) return;
        bool alreadyCollected = Target.GetComponent<HoneysuckleInteraction>() != null &&
            RelicInventoryController.IsOwned(RelicInventoryController.HoneysuckleFruitRelicIndex) ||
            Target.GetComponent<SeagullNest>() != null && RelicInventoryController.IsOwned(5);
        visual.enabled = originallyVisible && !alreadyCollected && !inspected.Contains(Key(Target));
    }

    public static void RefreshTarget(GameObject target)
    {
        if (target == null) return;
        foreach (var sparkle in target.GetComponentsInChildren<InteractionSparkle>(true)) sparkle.Refresh();
    }

    public static void MarkInteracted(GameObject target)
    {
        if (target == null) return;
        bool found = false;
        foreach (var animator in target.GetComponentsInChildren<Animator>(true))
        {
            if (!IsSparkle(animator)) continue;
            if (animator.GetComponent<InteractionSparkle>() == null) animator.gameObject.AddComponent<InteractionSparkle>();
            found = true;
        }
        if (found) inspected.Add(Key(target));
        RefreshTarget(target);
    }

    static void RefreshAll()
    {
        foreach (var sparkle in FindObjectsByType<InteractionSparkle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sparkle.Refresh();
    }
    public static void ResetProgress() { inspected.Clear(); RefreshAll(); }
    public static void Capture(SaveData data) => data.inspectedInteractionIds = inspected.OrderBy(id => id, StringComparer.Ordinal).ToArray();
    public static void Restore(SaveData data)
    {
        inspected.Clear();
        if (data.inspectedInteractionIds != null)
            foreach (var id in data.inspectedInteractionIds) if (!string.IsNullOrEmpty(id)) inspected.Add(id);
        RefreshAll();
    }
}
