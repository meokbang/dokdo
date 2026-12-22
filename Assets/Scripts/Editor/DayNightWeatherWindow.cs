using UnityEditor;
using UnityEngine;

// 개발용: 시간대와 날씨를 바로 바꿔 보는 창. 메뉴 Dokdo > 시간·날씨 보기
// 게임 실행 중에도, 멈춘 편집 화면에서도 쓸 수 있습니다. (편집 화면에서는 색과 안개만 보임, 바람 효과는 실행 중에만)
public class DayNightWeatherWindow : EditorWindow
{
    [MenuItem("Dokdo/시간·날씨 보기")]
    static void Open() { GetWindow<DayNightWeatherWindow>("시간·날씨"); }

    void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

    void OnGUI()
    {
        var d = DayNightWeather.Instance;
        if (d == null) d = Object.FindFirstObjectByType<DayNightWeather>();
        if (d == null) { EditorGUILayout.HelpBox("이 씬에는 '시간_날씨' 오브젝트가 없어요.", MessageType.Info); return; }

        int hh = Mathf.FloorToInt(d.hour), mm = Mathf.FloorToInt((d.hour - hh) * 60f);
        EditorGUILayout.LabelField(string.Format("지금  {0:00}:{1:00}  ({2})   날씨: {3}", hh, mm, DayNightWeather.PeriodName(d.hour), d.weather == DokdoWeather.Fog && !d.showFog ? "흐림 (안개 꺼짐)" : DayNightWeather.WeatherName(d.weather)), EditorStyles.boldLabel);
        if (Application.isPlaying && d.autoWeather)
            EditorGUILayout.LabelField(string.Format("다음 날씨 변화까지 게임 시간 {0:0.0}시간", d.HoursUntilWeatherChange));

        EditorGUILayout.Space();
        EditorGUI.BeginChangeCheck();
        float h = EditorGUILayout.Slider("시각", d.hour, 0f, 24f);
        if (EditorGUI.EndChangeCheck()) Set(d, () => d.hour = h);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("새벽 5:30")) Set(d, () => d.hour = 5.5f);
            if (GUILayout.Button("아침 8:00")) Set(d, () => d.hour = 8f);
            if (GUILayout.Button("한낮 12:00")) Set(d, () => d.hour = 12f);
            if (GUILayout.Button("노을 18:00")) Set(d, () => d.hour = 18f);
            if (GUILayout.Button("밤 23:00")) Set(d, () => d.hour = 23f);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("날씨");
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("맑음")) Set(d, () => d.SetWeather(DokdoWeather.Clear));
            if (GUILayout.Button(d.showFog ? "흐림+안개" : "흐림")) Set(d, () => d.SetWeather(DokdoWeather.Fog));
            if (GUILayout.Button("강한 바람")) Set(d, () => d.SetWeather(DokdoWeather.Wind));
        }
        bool fog = EditorGUILayout.Toggle(new GUIContent("안개 켜기", "끄면 흐린 날에도 안개가 끼지 않고 하늘만 흐려져요"), d.showFog);
        if (fog != d.showFog) Set(d, () => d.showFog = fog);
        bool auto = EditorGUILayout.Toggle("날씨 저절로 바뀜", d.autoWeather);
        if (auto != d.autoWeather) Set(d, () => d.autoWeather = auto);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("시간 흐름 (실행 중)");
        bool pause = EditorGUILayout.Toggle("시간 멈춤", d.pauseTime);
        if (pause != d.pauseTime) Set(d, () => d.pauseTime = pause);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("배속 " + d.devTimeScale + "x", GUILayout.Width(70));
            if (GUILayout.Button("1x (하루 24분)")) Set(d, () => d.devTimeScale = 1f);
            if (GUILayout.Button("10x")) Set(d, () => d.devTimeScale = 10f);
            if (GUILayout.Button("60x (하루 24초)")) Set(d, () => d.devTimeScale = 60f);
        }
        if (!Application.isPlaying)
            EditorGUILayout.HelpBox("편집 화면에서 바꾼 시각은 미리보기예요. 게임을 시작하면 시작 시각(" + d.startHour + "시)부터 흘러요. 바람 흔들림은 실행 중에만 보여요.", MessageType.None);
    }

    static void Set(DayNightWeather d, System.Action a)
    {
        if (!Application.isPlaying) Undo.RecordObject(d, "시간·날씨 바꾸기");
        a();
        if (!Application.isPlaying)
        {
            // 편집 화면에서는 바로 섞어서 보여 줌
            d.fogAmount = d.weather == DokdoWeather.Fog ? 1 : 0;
            d.windAmount = d.weather == DokdoWeather.Wind ? 1 : 0;
            EditorUtility.SetDirty(d);
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
