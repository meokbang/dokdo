using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>TMP가 빌드용 동적 아틀라스를 비운 뒤 에디터의 폴백 캐시도 함께 갱신합니다.</summary>
public sealed class TmpFontFallbackCacheEditor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => int.MaxValue;

    public void OnPreprocessBuild(BuildReport report) => TmpFontFallbackCache.Rebuild();
    public void OnPostprocessBuild(BuildReport report) => RefreshEditorText();

    [InitializeOnLoadMethod]
    static void Register()
    {
        EditorApplication.playModeStateChanged -= PlayModeChanged;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    static void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) RefreshEditorText();
    }

    static void RefreshEditorText()
    {
        TmpFontFallbackCache.Rebuild();
        foreach (var text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text == null || EditorUtility.IsPersistent(text) || !text.gameObject.scene.IsValid()) continue;
            text.havePropertiesChanged = true;
            text.SetAllDirty();
        }
        EditorApplication.QueuePlayerLoopUpdate();
    }
}
