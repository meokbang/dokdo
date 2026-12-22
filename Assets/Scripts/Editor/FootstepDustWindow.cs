using UnityEditor;
using UnityEngine;

// 개발용: 발걸음 효과 확인 + 발걸음 땅 지도 다시 만들기. 메뉴 Dokdo > 발걸음 효과 보기
public class FootstepDustWindow : EditorWindow
{
    const string MapPath = "Assets/Art/Effects/발걸음_땅지도.png";

    [MenuItem("Dokdo/발걸음 효과 보기")]
    static void Open() { GetWindow<FootstepDustWindow>("발걸음 효과"); }

    void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

    void OnGUI()
    {
        var fx = Object.FindFirstObjectByType<FootstepDust>();
        if (fx == null) { EditorGUILayout.HelpBox("플레이어에 FootstepDust가 없어요.", MessageType.Info); return; }
        string[] names = { "없음 (바위·물)", "잔디", "흙길", "자갈·해변" };
        var g = Application.isPlaying ? fx.CurrentGround : fx.GroundAt((Vector2)fx.transform.position + fx.feetOffset);
        EditorGUILayout.LabelField("지금 밟고 있는 땅: " + names[(int)g], EditorStyles.boldLabel);
        if (Application.isPlaying) EditorGUILayout.LabelField("걸음 수: " + fx.StepCount);

        EditorGUILayout.Space();
        EditorGUI.BeginChangeCheck();
        float scale = EditorGUILayout.Slider("알갱이 수 배율", fx.devCountScale, 0f, 4f);
        bool always = EditorGUILayout.Toggle("멈춰 있어도 계속 내기 (확인용)", fx.devAlwaysStep);
        float fps = EditorGUILayout.Slider("몇 프레임마다 한 걸음", fx.framesPerStep, 1f, 4f);
        if (EditorGUI.EndChangeCheck())
        {
            if (!Application.isPlaying) Undo.RecordObject(fx, "발걸음 효과 설정");
            fx.devCountScale = scale; fx.devAlwaysStep = always; fx.framesPerStep = fps;
            if (!Application.isPlaying) EditorUtility.SetDirty(fx);
        }
        EditorGUILayout.HelpBox("땅별 색·크기·튀는 힘은 플레이어의 FootstepDust 인스펙터에서 바꿀 수 있어요. 게임 실행 중에 바꾸면 바로 보여요(실행을 끝내면 원래대로).", MessageType.None);

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("땅 지도 다시 만들기 (맵을 고친 뒤 누르기)")) BakeGroundMap(fx);
        }
    }

    // 땅만 보이게 맵을 위에서 찍고, 색으로 잔디/흙/자갈/바위를 나눠 작은 그림으로 저장
    public static void BakeGroundMap(FootstepDust fx)
    {
        Rect area = fx.groundMapRect;
        const int ppu = 8;            // 찍을 때 1칸 = 8픽셀
        const int outPpu = 4;         // 저장은 1칸 = 4픽셀
        var hidden = new System.Collections.Generic.List<Renderer>();
        var dnw = Object.FindFirstObjectByType<DayNightWeather>();
        Color lc = Color.white; float li = 1f;
        if (dnw != null && dnw.globalLight != null) { lc = dnw.globalLight.color; li = dnw.globalLight.intensity; dnw.globalLight.color = Color.white; dnw.globalLight.intensity = 1f; }
        Shader.SetGlobalVector("_DokdoDarken", Vector4.zero);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled) continue;
            var m = r.sharedMaterial;
            bool sea = m != null && (m.shader.name.Contains("Water") || m.name == "CoastDetails");
            bool fog = dnw != null && r == dnw.fogRenderer;
            if (r.sortingOrder > -6 || sea || fog || r is ParticleSystemRenderer) { r.enabled = false; hidden.Add(r); }
        }
        int w = Mathf.RoundToInt(area.width * ppu), h = Mathf.RoundToInt(area.height * ppu);
        var go = new GameObject("tmpcam") { hideFlags = HideFlags.DontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = area.height / 2f; cam.aspect = area.width / area.height;
        cam.transform.position = new Vector3(area.center.x, area.center.y, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        Object.DestroyImmediate(go); rt.Release();
        foreach (var r in hidden) if (r != null) r.enabled = true;
        if (dnw != null && dnw.globalLight != null) { dnw.globalLight.color = lc; dnw.globalLight.intensity = li; }

        var px = tex.GetPixels32();
        int ow = Mathf.RoundToInt(area.width * outPpu), oh = Mathf.RoundToInt(area.height * outPpu);
        int f = ppu / outPpu;
        var outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
        var outPx = new Color32[ow * oh];
        var cnt = new int[4];
        for (int y = 0; y < oh; y++)
            for (int x = 0; x < ow; x++)
            {
                System.Array.Clear(cnt, 0, 4);
                for (int dy = 0; dy < f; dy++) for (int dx = 0; dx < f; dx++) cnt[Classify(px[(y * f + dy) * w + x * f + dx])]++;
                int best = 0; for (int k = 1; k < 4; k++) if (cnt[k] > cnt[best]) best = k;
                byte v = (byte)(best * 60);
                outPx[y * ow + x] = new Color32(v, v, v, 255);
            }
        // 자갈 해변의 어두운 돌 때문에 빠진 칸 메우기: 주변 8칸 중 5칸 이상이 같은 땅이면 그 땅으로
        for (int pass = 0; pass < 2; pass++)
        {
            var copy = (Color32[])outPx.Clone();
            for (int y = 1; y < oh - 1; y++)
                for (int x = 1; x < ow - 1; x++)
                {
                    if (copy[y * ow + x].r != 0) continue;
                    System.Array.Clear(cnt, 0, 4);
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) cnt[copy[(y + dy) * ow + x + dx].r / 60]++;
                    for (int k = 1; k < 4; k++) if (cnt[k] >= 5) { byte v = (byte)(k * 60); outPx[y * ow + x] = new Color32(v, v, v, 255); break; }
                }
        }
        outTex.SetPixels32(outPx); outTex.Apply();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Application.dataPath) + "/" + System.IO.Path.GetDirectoryName(MapPath));
        System.IO.File.WriteAllBytes(System.IO.Path.GetDirectoryName(Application.dataPath) + "/" + MapPath, outTex.EncodeToPNG());
        AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(MapPath);
        ti.textureType = TextureImporterType.Default; ti.isReadable = true; ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.sRGBTexture = false; ti.npotScale = TextureImporterNPOTScale.None;
        ti.SaveAndReimport();
        Undo.RecordObject(fx, "발걸음 땅 지도");
        fx.groundMap = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
        EditorUtility.SetDirty(fx);
        Debug.Log("[발걸음] 땅 지도를 다시 만들었어요: " + MapPath);
    }

    // 0 없음(바위·물) 1 잔디 2 흙 3 자갈
    static int Classify(Color32 c)
    {
        if (c.a < 128) return 0;
        int r = c.r, g = c.g, b = c.b;
        if (g - b > 40 && g > 80 && g >= r - 4) return 1;
        if (r - b > 35 && r > g + 4 && r > 110) return 2;
        int mx = Mathf.Max(r, Mathf.Max(g, b)), mn = Mathf.Min(r, Mathf.Min(g, b));
        int lum = (r * 3 + g * 6 + b) / 10;
        if (lum > 95 && lum < 210 && mx - mn < 34) return 3;
        return 0;
    }
}
