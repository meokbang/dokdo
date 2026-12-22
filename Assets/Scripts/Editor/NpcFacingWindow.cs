using UnityEditor;
using UnityEngine;

/// <summary>개발용: 주민 방향 그림을 바로 확인하는 창입니다.</summary>
public sealed class NpcFacingWindow : EditorWindow
{
    Vector2 scroll;

    [MenuItem("Dokdo/주민 방향 보기")]
    static void Open() => GetWindow<NpcFacingWindow>("주민 방향");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("게임을 실행하면 사용할 수 있습니다.", MessageType.Info);
            return;
        }
        EditorGUILayout.LabelField("토론에서 말하는 사람 바꿔 보기", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("주인공")) NpcFacing.PreviewSpeaker = PlayerIdentity.Name;
            if (GUILayout.Button("나쁜 어부")) NpcFacing.PreviewSpeaker = "나쁜 어부";
            if (GUILayout.Button("촌장")) NpcFacing.PreviewSpeaker = "김석돌";
            if (GUILayout.Button("끄기")) NpcFacing.PreviewSpeaker = null;
        }
        EditorGUILayout.LabelField("지금: " + (NpcFacing.PreviewSpeaker ?? "실제 대화를 따라감"));
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("지금 보이는 주민 (누르면 선택)", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var npc in FindObjectsByType<NpcFacing>(FindObjectsSortMode.InstanceID))
            if (GUILayout.Button(npc.name + "  →  " + npc.Current, EditorStyles.miniButton)) Selection.activeGameObject = npc.gameObject;
        EditorGUILayout.EndScrollView();
    }

    void OnDestroy() => NpcFacing.PreviewSpeaker = null;
}
