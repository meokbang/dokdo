using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>편집 도구의 임시 어셈블리를 정리한 뒤 일반 Unity 빌드를 계속합니다.</summary>
[InitializeOnLoad]
public static class PipelineBuildGuard
{
    const string PendingKey = "Dokdo.PipelineBuildGuard.Pending";

    [Serializable]
    sealed class PendingBuild
    {
        public string[] scenes;
        public string locationPathName;
        public string assetBundleManifestPath;
        public string[] extraScriptingDefines;
        public BuildTarget target;
        public BuildTargetGroup targetGroup;
        public int subtarget;
        public BuildOptions options;

        public PendingBuild(BuildPlayerOptions value)
        {
            scenes = value.scenes;
            locationPathName = value.locationPathName;
            assetBundleManifestPath = value.assetBundleManifestPath;
            extraScriptingDefines = value.extraScriptingDefines;
            target = value.target;
            targetGroup = value.targetGroup;
            subtarget = value.subtarget;
            options = value.options;
        }

        public BuildPlayerOptions ToOptions() => new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = locationPathName,
            assetBundleManifestPath = assetBundleManifestPath,
            extraScriptingDefines = extraScriptingDefines,
            target = target,
            targetGroup = targetGroup,
            subtarget = subtarget,
            options = options
        };
    }

    static PipelineBuildGuard()
    {
        BuildPlayerWindow.RegisterBuildPlayerHandler(Build);
        if (!string.IsNullOrEmpty(SessionState.GetString(PendingKey, "")))
            EditorApplication.update += Resume;
    }

    public static void Build(BuildPlayerOptions options)
    {
        if (!HasEvaluationAssemblies())
        {
            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
            return;
        }

        if (!string.IsNullOrEmpty(SessionState.GetString(PendingKey, "")))
            throw new InvalidOperationException("이미 임시 코드를 정리한 뒤 빌드를 재개할 준비 중입니다.");

        // Mono의 바이트 배열 로드 어셈블리는 한글 경로에서 GetName()에 실패할 수 있습니다.
        // 패키지나 입력 설정을 바꾸지 않고 도메인을 다시 읽어 임시 어셈블리만 제거합니다.
        SessionState.SetString(PendingKey, JsonUtility.ToJson(new PendingBuild(options)));
        Debug.Log("편집 도구의 임시 코드를 정리한 뒤 빌드를 자동으로 이어갑니다.");
        EditorUtility.RequestScriptReload();
        EditorApplication.QueuePlayerLoopUpdate();
    }

    static bool HasEvaluationAssemblies() => AppDomain.CurrentDomain.GetAssemblies()
        .Any(assembly => assembly.FullName.StartsWith("PipelineEval_", StringComparison.Ordinal));

    static void Resume()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        EditorApplication.update -= Resume;

        var json = SessionState.GetString(PendingKey, "");
        SessionState.EraseString(PendingKey);
        if (string.IsNullOrEmpty(json)) return;
        if (HasEvaluationAssemblies())
        {
            Debug.LogError("임시 코드가 다시 실행되어 빌드를 중단했습니다. 편집 도구의 실행을 마친 뒤 다시 빌드해 주세요.");
            return;
        }
        BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(JsonUtility.FromJson<PendingBuild>(json).ToOptions());
    }
}
