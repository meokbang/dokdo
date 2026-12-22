using UnityEditor;
using UnityEngine;

/// <summary>
/// 높이 원근법 바로 보기 창 (개발용).
/// 메뉴: 도구 > 독도 > 높이 원근법 미리보기
/// - 지금 플레이어 높이 / 구역 / 카메라 크기 / 안개·구름 진하기 확인
/// - 슬라이더로 높이를 직접 바꿔 보기 (실행 중)
/// - 플레이어를 각 장소로 순간 이동 (실행 중)
/// </summary>
public sealed class HeightPerspectiveWindow : EditorWindow
{
    [MenuItem("도구/독도/높이 원근법 미리보기")]
    static void Open() => GetWindow<HeightPerspectiveWindow>("높이 원근법");

    static readonly (string label, Vector2 pos)[] Jumps =
    {
        ("해변", new Vector2(-25.5f, -15.5f)),
        ("퍼즐 줄", new Vector2(5.5f, 0.5f)),
        ("마을 윗단", new Vector2(-35.5f, 54.5f)),
        ("8번 아래 돌길 끝", new Vector2(-38.5f, 71.5f)),
        ("8번 위 돌길 시작", new Vector2(-38.5f, 79.5f)),
        ("갈림길", new Vector2(-37.5f, 106.5f)),
        ("서쪽 능선", new Vector2(-55.5f, 111.5f)),
        ("5번 등반 아래", new Vector2(-25.5f, 116.5f)),
        ("꼭대기", new Vector2(-35.5f, 152.5f)),
    };

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var hp = HeightPerspective.Instance != null ? HeightPerspective.Instance : FindAnyObjectByType<HeightPerspective>();
        if (hp == null)
        {
            EditorGUILayout.HelpBox("열린 씬에 HeightPerspective(높이_원근법)가 없어요. MainGameScene을 여세요.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("지금 상태", EditorStyles.boldLabel);
        if (!Application.isPlaying) EditorGUILayout.HelpBox("실행(Play) 중일 때 값이 움직여요.", MessageType.None);
        EditorGUILayout.LabelField("구역", hp.CurrentZoneName);
        EditorGUILayout.LabelField("목표 높이 / 지금 높이", hp.TargetHeight.ToString("0.00") + " / " + hp.CurrentHeight.ToString("0.00"));
        EditorGUILayout.LabelField("카메라 크기", hp.CurrentZoom.ToString("0.00"));
        EditorGUILayout.LabelField("안개 / 구름 진하기", hp.CurrentFogAlpha.ToString("0.00") + " / " + hp.CurrentCloudAlpha.ToString("0.00"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("높이 직접 바꿔 보기", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        bool ov = EditorGUILayout.Toggle("슬라이더 높이 사용", hp.overrideHeight);
        float ph = EditorGUILayout.Slider("높이", hp.previewHeight, 0f, 1f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(hp, "높이 미리보기");
            hp.overrideHeight = ov; hp.previewHeight = ph;
            if (!Application.isPlaying) EditorUtility.SetDirty(hp);
        }
        if (hp.overrideHeight) EditorGUILayout.HelpBox("다 보고 나면 '슬라이더 높이 사용'을 꺼 주세요. 켜 두면 게임에서도 이 높이로 고정돼요.", MessageType.Warning);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("플레이어 순간 이동 (실행 중)", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            foreach (var (label, pos) in Jumps)
                if (GUILayout.Button(label)) Teleport(pos);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("높이 구역 편집 (인스펙터 열기)")) Selection.activeObject = hp.gameObject;
    }

    static void Teleport(Vector2 pos)
    {
        var move = FindAnyObjectByType<Move>();
        if (move == null) return;
        var body = move.GetComponent<Rigidbody2D>();
        move.transform.position = pos;
        if (body != null) body.position = pos;
        var cam = Camera.main;
        if (cam != null) cam.transform.position = new Vector3(pos.x, pos.y, cam.transform.position.z);
    }
}
