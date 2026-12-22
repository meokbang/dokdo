using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 날씨 종류: 맑음, 흐림+안개, 강한 바람
public enum DokdoWeather { Clear = 0, Fog = 1, Wind = 2 }

// 하루 시간(새벽·낮·노을·밤)과 날씨를 화면에 보여 줍니다.
// - 하루는 실제 24분 (실제 1분 = 게임 1시간)
// - 보기만 바뀌고 퀘스트·NPC 같은 게임 진행에는 영향이 없습니다.
// - 확인용 창: 위 메뉴 Dokdo > 시간·날씨 보기
[ExecuteAlways]
[DefaultExecutionOrder(-50)]
public class DayNightWeather : MonoBehaviour
{
    public static DayNightWeather Instance { get; private set; }

    [Header("시간")]
    [Tooltip("하루 길이 (실제 분)")] public float dayLengthMinutes = 24f;
    [Tooltip("게임을 시작할 때 시각")] public float startHour = 8f;
    [Range(0f, 24f)] public float hour = 12f;
    public bool pauseTime = false;
    [Tooltip("개발 확인용 배속 (1 = 원래 속도)")] public float devTimeScale = 1f;

    [Header("날씨")]
    public DokdoWeather weather = DokdoWeather.Clear;
    [Tooltip("시간이 지나면 날씨가 저절로 바뀜")] public bool autoWeather = true;
    [Tooltip("날씨가 바뀌기까지 게임 시간 범위 (시간)")] public Vector2 weatherHoursRange = new Vector2(4f, 9f);
    [Tooltip("맑음 / 흐림+안개 / 강한 바람 이 나올 비율")] public Vector3 weatherChance = new Vector3(0.55f, 0.25f, 0.2f);
    [Tooltip("날씨가 바뀔 때 섞이는 시간 (실제 초)")] public float weatherBlendSeconds = 15f;
    [Tooltip("끄면 흐린 날에도 안개가 끼지 않음 (하늘만 흐려짐)")] public bool showFog = true;

    [Header("기본 색 (따뜻한 여름햇살)")]
    public float baseTemperature = 22f;
    public float baseSaturation = 22f;
    public float baseContrast = 8f;
    public float baseExposure = 0.15f;

    [Header("연결 (설정 도구가 채움)")]
    public Volume volume;
    public Light2D globalLight;
    public MeshRenderer fogRenderer;
    public SpriteRenderer[] windowGlows;
    public Light2D[] houseLights;
    public Transform[] swayRoots;
    public Sprite windStreakSprite;
    public Sprite leafSprite;
    public Material unlitSpriteMaterial;

    // 지금 섞이고 있는 날씨 비율 (맑음, 안개, 바람)
    [System.NonSerialized] public float fogAmount, windAmount;
    public float HoursUntilWeatherChange { get { return hoursUntilChange; } }

    float hoursUntilChange = 6f;
    float wavePhase, fogX, fogY;
    VolumeProfile profile;
    WhiteBalance wb; ColorAdjustments ca; Bloom bloom; Vignette vig;
    MaterialPropertyBlock fogBlock;
    readonly List<Transform> swayList = new List<Transform>();
    readonly List<Quaternion> swayBase = new List<Quaternion>();
    bool swayActive;
    Transform particleRoot;
    readonly List<Mote> motes = new List<Mote>();

    class Mote { public SpriteRenderer sr; public Vector2 vel; public float life, age, spin; public bool leaf, alive; }

    // ---- 시간대 색 (게임 시각별) ----
    static readonly Color NightL = new Color(0.50f, 0.58f, 0.88f);
    static readonly float[] KH = { 0f, 4.5f, 5.5f, 6.5f, 8f, 12f, 16f, 18f, 19.2f, 20.5f, 24f };
    static readonly Color[] KL = {
        NightL, NightL,
        new Color(0.72f, 0.68f, 0.88f),   // 새벽
        new Color(1.00f, 0.82f, 0.70f),   // 해 뜰 때
        new Color(1.00f, 0.97f, 0.92f),   // 아침
        new Color(1.05f, 1.05f, 1.02f),   // 한낮
        new Color(1.02f, 0.99f, 0.93f),   // 오후
        new Color(1.00f, 0.75f, 0.58f),   // 노을
        new Color(0.72f, 0.64f, 0.85f),   // 해 진 뒤
        NightL, NightL };
    static readonly float[] KT = { -10, -10, -5, 20, 5, 0, 5, 25, 0, -10, -10 };   // 색 온도 더하기
    static readonly float[] KS = { -10, -10, -5, 5, 0, 0, 0, 8, 0, -10, -10 };     // 채도 더하기
    static readonly float[] KN = { 1, 1, 0.8f, 0.2f, 0, 0, 0, 0.3f, 0.75f, 1, 1 }; // 밤 정도 (창문 불)

    public static string PeriodName(float h)
    {
        if (h >= 4.5f && h < 7f) return "새벽";
        if (h >= 7f && h < 17.5f) return "낮";
        if (h >= 17.5f && h < 19.5f) return "노을";
        return "밤";
    }
    public static string WeatherName(DokdoWeather w)
    {
        return w == DokdoWeather.Clear ? "맑음" : w == DokdoWeather.Fog ? "흐림+안개" : "강한 바람";
    }

    void OnEnable()
    {
        Instance = this;
        BuildProfile();
        fogBlock = new MaterialPropertyBlock();
        if (Application.isPlaying)
        {
            hour = startHour;
            hoursUntilChange = Random.Range(weatherHoursRange.x, weatherHoursRange.y);
            fogAmount = weather == DokdoWeather.Fog ? 1 : 0;
            windAmount = weather == DokdoWeather.Wind ? 1 : 0;
            CollectSway();
            BuildMotes();
        }
        else
        {
            fogAmount = weather == DokdoWeather.Fog ? 1 : 0;
            windAmount = weather == DokdoWeather.Wind ? 1 : 0;
        }
        Apply();
    }

    void OnDisable()
    {
        ResetSway();
        Shader.SetGlobalVector("_DokdoDarken", Vector4.zero);
        Shader.SetGlobalVector("_DokdoWave", Vector4.zero);
        if (volume != null && volume.sharedProfile == profile) volume.sharedProfile = null;
        if (profile != null) { if (Application.isPlaying) Destroy(profile); else DestroyImmediate(profile); }
        if (particleRoot != null) { if (Application.isPlaying) Destroy(particleRoot.gameObject); else DestroyImmediate(particleRoot.gameObject); }
        motes.Clear();
        if (Instance == this) Instance = null;
    }

    void BuildProfile()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.hideFlags = HideFlags.DontSave;
        wb = profile.Add<WhiteBalance>(true);
        ca = profile.Add<ColorAdjustments>(true);
        bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 0.85f; bloom.scatter.value = 0.6f;
        vig = profile.Add<Vignette>(true);
        vig.smoothness.value = 0.5f;
        if (volume != null) { volume.isGlobal = true; volume.sharedProfile = profile; }
    }

    void Update()
    {
        float dt = Application.isPlaying ? Time.deltaTime : 0f;
        if (Application.isPlaying && !pauseTime)
        {
            float dh = dt * 24f / Mathf.Max(0.01f, dayLengthMinutes * 60f) * devTimeScale;
            hour += dh;
            if (hour >= 24f) hour -= 24f;
            if (autoWeather)
            {
                hoursUntilChange -= dh;
                if (hoursUntilChange <= 0f) { SetWeather(PickWeather()); }
            }
        }
        // 날씨 섞기
        float k = Application.isPlaying ? dt / Mathf.Max(0.01f, weatherBlendSeconds) * Mathf.Max(1f, devTimeScale > 1f ? 4f : 1f) : 1f;
        fogAmount = Mathf.MoveTowards(fogAmount, weather == DokdoWeather.Fog ? 1f : 0f, k);
        windAmount = Mathf.MoveTowards(windAmount, weather == DokdoWeather.Wind ? 1f : 0f, k);

        wavePhase += dt * 1.5f * 1.3f * windAmount;
        fogX += dt * (0.010f + 0.03f * windAmount); fogY += dt * 0.002f;
        Apply();
        if (Application.isPlaying) { UpdateSway(); UpdateMotes(dt); }
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (fogRenderer != null && cam != null)
        {
            var p = cam.transform.position;
            fogRenderer.transform.position = new Vector3(p.x, p.y, 0f);
            float hgt = cam.orthographicSize * 2f + 4f;
            fogRenderer.transform.localScale = new Vector3(hgt * Mathf.Max(cam.aspect, 2.4f) + 4f, hgt, 1f);
        }
        if (particleRoot != null && cam != null) particleRoot.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
    }

    /// 날씨를 바로 바꿉니다 (천천히 섞임).
    public void SetWeather(DokdoWeather w)
    {
        weather = w;
        hoursUntilChange = Random.Range(weatherHoursRange.x, weatherHoursRange.y);
    }

    DokdoWeather PickWeather()
    {
        float[] c = { weatherChance.x, weatherChance.y, weatherChance.z };
        c[(int)weather] *= 0.3f;   // 같은 날씨가 연달아 나오기 어렵게
        float sum = c[0] + c[1] + c[2], r = Random.value * sum;
        for (int i = 0; i < 3; i++) { if (r < c[i]) return (DokdoWeather)i; r -= c[i]; }
        return DokdoWeather.Clear;
    }

    static int KeyIndex(float h, out float t)
    {
        h = Mathf.Repeat(h, 24f);
        for (int i = 0; i < KH.Length - 1; i++)
            if (h < KH[i + 1]) { t = Mathf.SmoothStep(0f, 1f, (h - KH[i]) / (KH[i + 1] - KH[i])); return i; }
        t = 0f; return KH.Length - 2;
    }

    /// 지금 밤인 정도 (0 = 낮, 1 = 밤)
    public float NightAmount { get { float t; int i = KeyIndex(hour, out t); return Mathf.Lerp(KN[i], KN[i + 1], t); } }

    void Apply()
    {
        float t; int i = KeyIndex(hour, out t);
        Color light = Color.Lerp(KL[i], KL[i + 1], t);
        float temp = Mathf.Lerp(KT[i], KT[i + 1], t);
        float sat = Mathf.Lerp(KS[i], KS[i + 1], t);
        float night = Mathf.Lerp(KN[i], KN[i + 1], t);

        // 흐림: 빛이 약하고 차갑게
        light = Color.Lerp(light, light * new Color(0.84f, 0.87f, 0.92f), fogAmount);
        light = Color.Lerp(light, light * new Color(0.97f, 0.98f, 1.0f), windAmount);

        if (globalLight != null)
        {
            float m = Mathf.Max(light.r, Mathf.Max(light.g, light.b));
            globalLight.color = new Color(light.r / m, light.g / m, light.b / m, 1f);
            globalLight.intensity = m;
        }
        Shader.SetGlobalVector("_DokdoDarken", new Vector4(1f - Mathf.Min(1f, light.r), 1f - Mathf.Min(1f, light.g), 1f - Mathf.Min(1f, light.b), 0f));
        Shader.SetGlobalVector("_DokdoWave", new Vector4(wavePhase, windAmount, 0f, 0f));

        if (wb != null)
        {
            wb.temperature.Override(baseTemperature + temp - 15f * fogAmount - 3f * windAmount);
            ca.saturation.Override(baseSaturation + sat - 30f * fogAmount - 3f * windAmount);
            ca.contrast.Override(baseContrast - 15f * fogAmount);
            ca.postExposure.Override(baseExposure - 0.05f * fogAmount);
            bloom.intensity.Override(0.2f + 0.6f * night);
            vig.intensity.Override(0.12f + 0.12f * fogAmount + 0.06f * night);
        }

        float glow = Mathf.SmoothStep(0f, 1f, night);
        if (windowGlows != null) foreach (var g in windowGlows) if (g != null) g.color = new Color(1f, 1f, 1f, glow);
        if (houseLights != null) foreach (var l in houseLights) if (l != null) l.intensity = 0.55f * glow;

        if (fogRenderer != null)
        {
            fogRenderer.enabled = showFog && fogAmount > 0.001f;
            fogRenderer.GetPropertyBlock(fogBlock);
            fogBlock.SetFloat("_Density", fogAmount * 0.6f);
            fogBlock.SetVector("_Offset", new Vector4(fogX, fogY, fogX * 1.6f + 0.37f, -fogY + 0.61f));
            fogRenderer.SetPropertyBlock(fogBlock);
        }
    }

    // ---- 바람: 풀·꽃 흔들기 ----
    void CollectSway()
    {
        swayList.Clear(); swayBase.Clear();
        if (swayRoots == null) return;
        foreach (var r in swayRoots)
        {
            if (r == null) continue;
            foreach (Transform c in r) { swayList.Add(c); swayBase.Add(c.localRotation); }
        }
    }

    void UpdateSway()
    {
        if (windAmount < 0.001f) { if (swayActive) ResetSway(); return; }
        swayActive = true;
        float tm = Time.time;
        float amp = 9f * windAmount;
        for (int i = 0; i < swayList.Count; i++)
        {
            var tr = swayList[i];
            if (tr == null) continue;
            Vector3 p = tr.position;
            float gust = Mathf.Sin(tm * 0.8f - p.x * 0.09f) * 0.5f + 0.5f;            // 큰 바람 덩어리가 왼쪽→오른쪽으로 지나감
            float flutter = Mathf.Sin(tm * 6.5f + p.x * 1.7f + p.y * 2.3f);           // 잔떨림
            float a = -(amp * (0.35f + 0.65f * gust) + amp * 0.25f * flutter);
            a = Mathf.Round(a / 3f) * 3f;                                             // 3도씩 끊어서 도트가 덜 번쩍임
            tr.localRotation = swayBase[i] * Quaternion.Euler(0f, 0f, a);
        }
    }

    void ResetSway()
    {
        for (int i = 0; i < swayList.Count; i++) if (swayList[i] != null) swayList[i].localRotation = swayBase[i];
        swayActive = false;
    }

    // ---- 바람: 바람 줄기·날리는 잎 ----
    void BuildMotes()
    {
        if (windStreakSprite == null) return;
        var go = new GameObject("바람_효과 (실행 중에만)");
        go.hideFlags = HideFlags.DontSave;
        particleRoot = go.transform;
        for (int i = 0; i < 22; i++)
        {
            bool leaf = i >= 14 && leafSprite != null;
            var m = new GameObject(leaf ? "잎" : "바람줄");
            m.hideFlags = HideFlags.DontSave;
            m.transform.SetParent(particleRoot, false);
            m.transform.localScale = leaf ? new Vector3(1.5f, 1.5f, 1f) : new Vector3(2.5f, 1f, 1f);
            var sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = leaf ? leafSprite : windStreakSprite;
            if (unlitSpriteMaterial != null && !leaf) sr.sharedMaterial = unlitSpriteMaterial;
            sr.sortingOrder = 45;
            sr.enabled = false;
            motes.Add(new Mote { sr = sr, leaf = leaf });
        }
    }

    void UpdateMotes(float dt)
    {
        var cam = Camera.main;
        if (cam == null || motes.Count == 0) return;
        float hh = cam.orthographicSize, hw = hh * cam.aspect;
        int wantStreak = Mathf.RoundToInt(14 * windAmount), wantLeaf = Mathf.RoundToInt(8 * windAmount);
        int aliveStreak = 0, aliveLeaf = 0;
        foreach (var m in motes) if (m.alive) { if (m.leaf) aliveLeaf++; else aliveStreak++; }
        foreach (var m in motes)
        {
            if (!m.alive)
            {
                bool want = m.leaf ? aliveLeaf < wantLeaf : aliveStreak < wantStreak;
                if (!want || Random.value > 0.04f) continue;
                m.alive = true; m.age = 0f;
                m.life = m.leaf ? Random.Range(1.8f, 3f) : Random.Range(0.5f, 1.0f);
                m.vel = m.leaf ? new Vector2(Random.Range(5f, 8f), Random.Range(-0.6f, 0.6f)) : new Vector2(Random.Range(14f, 20f), Random.Range(-0.8f, -0.2f));
                m.spin = Random.Range(-360f, 360f);
                m.sr.transform.localPosition = new Vector3(Random.Range(-hw - 2f, hw * 0.6f), Random.Range(-hh, hh), 0f);
                                m.sr.enabled = true;
                if (m.leaf) aliveLeaf++; else aliveStreak++;
            }
            m.age += dt;
            if (m.age >= m.life) { m.alive = false; m.sr.enabled = false; continue; }
            var lp = m.sr.transform.localPosition;
            Vector2 v = m.vel;
            if (m.leaf) v.y += Mathf.Sin(m.age * 5f + m.life * 10f) * 1.5f;
            lp += (Vector3)(v * dt);
            m.sr.transform.localPosition = lp;
            if (m.leaf) m.sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Round(m.age * m.spin / 90f) * 90f);
            float f = m.age / m.life;
            float alpha = Mathf.Clamp01(Mathf.Min(f * 4f, (1f - f) * 3f));
            m.sr.color = new Color(1f, 1f, 1f, alpha * (m.leaf ? 1f : 0.45f));
        }
    }
}
