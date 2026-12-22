using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 높이 원근법 연출: 플레이어가 높은 곳에 있을수록
///  1) 시점이 천천히 멀어지고(줌아웃)
///  2) 아래 바다 물결이 카메라를 조금 따라와 느리게 흘러 보이고
///  3) 바다 위에 뿌연 안개가 끼고
///  4) 발아래 먼 바다 위로 작은 구름이 흘러간다(먼 구름일수록 작고 느림).
/// 높이는 아래 '높이 구역' 목록으로 정한다. 0 = 해수면 근처, 1 = 가장 높은 꼭대기.
/// 개발용 창: 상단 메뉴 도구 > 독도 > 높이 원근법 미리보기
/// </summary>
[DefaultExecutionOrder(100)] // CameraFollow(위치) 다음에 크기를 정한다
public sealed class HeightPerspective : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string name;
        [Tooltip("월드 좌표 사각형 (x, y = 왼쪽 아래)")] public Rect area;
        [Range(0f, 1f)] public float heightBottom;
        [Range(0f, 1f), Tooltip("구역 위쪽 끝의 높이. 아래와 다르면 위로 갈수록 점점 높아짐")] public float heightTop;
        public bool Contains(Vector2 p) => area.Contains(p);
        public float HeightAt(Vector2 p) => Mathf.Lerp(heightBottom, heightTop, Mathf.InverseLerp(area.yMin, area.yMax, p.y));
    }

    public static HeightPerspective Instance { get; private set; }

    [Header("높이 구역 (목록 아래쪽에 있는 구역이 우선)")]
    public List<Zone> zones = new();
    [Range(0f, 1f)] public float defaultHeight = 0.12f;
    [Tooltip("높이가 바뀔 때 따라가는 시간(초). 클수록 천천히")] public float heightSmoothTime = 1.0f;

    [Header("1) 시점 멀어짐: 높이 → 카메라 크기")]
    public AnimationCurve zoomByHeight = new(new Keyframe(0f, 5f), new Keyframe(0.7f, 7f), new Keyframe(1f, 8.5f));

    [Header("2) 아래 바다 느리게: 높이 → 카메라를 따라오는 정도 (0 = 그대로, 1 = 화면에 붙음)")]
    public AnimationCurve seaParallaxByHeight = new(new Keyframe(0f, 0f), new Keyframe(0.25f, 0f), new Keyframe(1f, 0.35f));

    [Header("3) 뿌연 안개: 높이 → 진하기")]
    public AnimationCurve fogAlphaByHeight = new(new Keyframe(0f, 0f), new Keyframe(0.3f, 0f), new Keyframe(1f, 0.45f));
    public Color fogColor = new(0.91f, 0.94f, 0.96f, 1f);
    public Sprite fogSprite;
    [Tooltip("안개 무늬가 흘러가는 속도(칸/초)")] public Vector2 fogDrift = new(0.12f, 0.03f);

    [Header("4) 먼 구름")]
    public Sprite[] cloudSprites;
    public AnimationCurve cloudAlphaByHeight = new(new Keyframe(0.45f, 0f), new Keyframe(0.8f, 0.85f), new Keyframe(1f, 0.95f));
    [Min(0)] public int cloudCount = 12;
    [Tooltip("바람 (칸/초). 먼 구름은 이보다 느리게 움직임")] public Vector2 wind = new(0.35f, 0.06f);
    [Tooltip("가까운 구름 크기 / 먼 구름 크기")] public Vector2 cloudScaleNearFar = new(1.1f, 0.55f);
    [Tooltip("가까운 구름 / 먼 구름이 카메라를 따라오는 정도 (클수록 화면에서 느림 = 멀어 보임)")] public Vector2 cloudParallaxNearFar = new(0.35f, 0.75f);

    [Header("그리는 순서 (바다·거품 위, 땅 아래)")]
    public int effectSortingOrder = -23;

    [Header("개발용 미리보기")]
    public bool overrideHeight;
    [Range(0f, 1f)] public float previewHeight = 0.5f;

    public float TargetHeight { get; private set; }
    public float CurrentHeight { get; private set; }
    public string CurrentZoneName { get; private set; } = "";
    public float CurrentZoom => cam != null ? cam.orthographicSize : 0f;
    public float CurrentFogAlpha { get; private set; }
    public float CurrentCloudAlpha { get; private set; }

    static readonly int SeaParallaxId = Shader.PropertyToID("_DokdoSeaParallax");

    Camera cam;
    Transform player;
    Move playerMove;
    float heightVelocity;
    SpriteRenderer fog;
    Vector2 fogOffset;
    readonly List<Cloud> clouds = new();

    sealed class Cloud
    {
        public SpriteRenderer renderer;
        public Vector2 basePos;     // 구름 공간 위치
        public float depth;         // 0 = 가까움, 1 = 멂
    }

    void OnEnable() { Instance = this; }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
        Shader.SetGlobalVector(SeaParallaxId, Vector4.zero);
    }

    void Start()
    {
        cam = Camera.main;
        FindPlayer();
        CurrentHeight = TargetHeight = SampleHeight(player != null ? (Vector2)player.position : Vector2.zero);
        BuildFog();
        BuildClouds();
        Apply(0f, true);
    }

    void FindPlayer()
    {
        playerMove = FindAnyObjectByType<Move>();
        player = playerMove != null ? playerMove.transform : null;
    }

    /// <summary>월드 위치의 높이 (0~1). 마지막으로 겹치는 구역이 우선.</summary>
    public float SampleHeight(Vector2 p)
    {
        float h = defaultHeight; string name = "기본";
        foreach (var z in zones)
            if (z != null && z.Contains(p)) { h = z.HeightAt(p); name = z.name; }
        CurrentZoneName = name;
        return h;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (player == null) FindPlayer();
        if (cam == null) return;
        Apply(Time.deltaTime, false);
    }

    bool IsClimbing => playerMove != null && (RockClimbingBoard.ForPlayer(playerMove) != null || RockClimbingBoard.IsTransitioning);

    void Apply(float dt, bool snap)
    {
        if (overrideHeight) TargetHeight = previewHeight;
        else if (player != null) TargetHeight = SampleHeight(player.position);

        // 등반 중에는 등반판이 화면 크기를 기준으로 자리를 잡으므로 높이를 고정한다
        if (!IsClimbing)
            CurrentHeight = snap ? TargetHeight : Mathf.SmoothDamp(CurrentHeight, TargetHeight, ref heightVelocity, heightSmoothTime, Mathf.Infinity, dt);

        float h = CurrentHeight;
        if (!IsClimbing) cam.orthographicSize = Mathf.Max(1f, zoomByHeight.Evaluate(h));

        Vector2 camPos = cam.transform.position;
        // 2) 바다 물결 무늬가 카메라를 조금 따라온다 → 화면에서는 느리게 흘러 먼 곳처럼 보임 (바다 셰이더가 사용)
        Shader.SetGlobalVector(SeaParallaxId, camPos * seaParallaxByHeight.Evaluate(h));

        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;

        // 3) 안개
        CurrentFogAlpha = Mathf.Clamp01(fogAlphaByHeight.Evaluate(h));
        if (fog != null)
        {
            fog.enabled = CurrentFogAlpha > 0.003f;
            if (fog.enabled)
            {
                fogOffset += fogDrift * dt;
                float tile = fog.sprite != null ? fog.sprite.bounds.size.x : 4f;
                Vector2 wrap = new(Mathf.Repeat(fogOffset.x, tile), Mathf.Repeat(fogOffset.y, tile));
                // 카메라와 함께 가되, 무늬는 바람에 흘러감
                Vector2 anchor = new(Mathf.Floor(camPos.x / tile) * tile, Mathf.Floor(camPos.y / tile) * tile);
                fog.transform.position = new Vector3(anchor.x + wrap.x, anchor.y + wrap.y, cam.transform.position.z + 9f);
                fog.size = new Vector2((halfW + tile) * 2f + tile, (halfH + tile) * 2f + tile);
                var c = fogColor; c.a = CurrentFogAlpha; fog.color = c;
            }
        }

        // 4) 구름
        CurrentCloudAlpha = Mathf.Clamp01(cloudAlphaByHeight.Evaluate(h));
        float spanX = (halfW + 6f) * 2f, spanY = (halfH + 4f) * 2f;
        foreach (var cl in clouds)
        {
            cl.renderer.enabled = CurrentCloudAlpha > 0.003f;
            float follow = Mathf.Lerp(cloudParallaxNearFar.x, cloudParallaxNearFar.y, cl.depth);
            cl.basePos += wind * (1f - 0.6f * cl.depth) * dt;   // 먼 구름은 바람에도 느리게
            Vector2 world = cl.basePos + camPos * follow;
            // 화면 밖으로 나가면 반대쪽으로 돌려 놓는다
            Vector2 rel = world - camPos;
            if (rel.x > spanX * 0.5f) cl.basePos.x -= spanX; else if (rel.x < -spanX * 0.5f) cl.basePos.x += spanX;
            if (rel.y > spanY * 0.5f) cl.basePos.y -= spanY; else if (rel.y < -spanY * 0.5f) cl.basePos.y += spanY;
            world = cl.basePos + camPos * follow;
            cl.renderer.transform.position = new Vector3(world.x, world.y, cam.transform.position.z + 8f - cl.depth * 0.1f);
            var c = Color.white; c.a = CurrentCloudAlpha * Mathf.Lerp(1f, 0.7f, cl.depth); cl.renderer.color = c;
        }
    }

    void BuildFog()
    {
        if (fogSprite == null) return;
        var go = new GameObject("안개(자동 생성)") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(transform, false);
        fog = go.AddComponent<SpriteRenderer>();
        fog.sprite = fogSprite; fog.drawMode = SpriteDrawMode.Tiled; fog.sortingOrder = effectSortingOrder;
        fog.enabled = false;
    }

    void BuildClouds()
    {
        if (cloudSprites == null || cloudSprites.Length == 0 || cam == null) return;
        var rnd = new System.Random(20261220);
        float halfH = zoomByHeight.Evaluate(1f), halfW = halfH * cam.aspect;
        Vector2 camPos = cam.transform.position;
        for (int i = 0; i < cloudCount; i++)
        {
            var go = new GameObject("구름(자동 생성) " + i) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cloudSprites[rnd.Next(cloudSprites.Length)];
            sr.sortingOrder = effectSortingOrder; sr.enabled = false;
            float depth = (float)rnd.NextDouble();
            float scale = Mathf.Lerp(cloudScaleNearFar.x, cloudScaleNearFar.y, depth);
            go.transform.localScale = new Vector3(rnd.NextDouble() < 0.5 ? -scale : scale, scale, 1f);
            float follow = Mathf.Lerp(cloudParallaxNearFar.x, cloudParallaxNearFar.y, depth);
            Vector2 start = camPos + new Vector2((float)(rnd.NextDouble() * 2 - 1) * (halfW + 6f), (float)(rnd.NextDouble() * 2 - 1) * (halfH + 4f));
            clouds.Add(new Cloud { renderer = sr, depth = depth, basePos = start - camPos * follow });
        }
    }

    void OnDrawGizmosSelected()
    {
        foreach (var z in zones)
        {
            if (z == null) continue;
            float h = (z.heightBottom + z.heightTop) * 0.5f;
            Gizmos.color = Color.Lerp(new Color(0.2f, 0.6f, 1f, 0.9f), new Color(1f, 0.3f, 0.2f, 0.9f), h);
            Gizmos.DrawWireCube(z.area.center, z.area.size);
        }
    }
}
