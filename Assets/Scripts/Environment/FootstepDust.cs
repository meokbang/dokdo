using System.Collections.Generic;
using UnityEngine;

// 플레이어 발걸음 효과: 발 디딜 때마다 작은 알갱이가 뒤로 튀었다가 사라집니다.
// - 흙길: 갈색 흙먼지 / 잔디: 작은 풀잎 / 자갈·해변: 회색 돌가루 / 바위·물: 없음
// - 땅 종류는 '발걸음 땅 지도'(맵을 위에서 찍어 색으로 나눈 작은 그림)에서 읽습니다.
// - 확인용 창: 메뉴 Dokdo > 발걸음 효과 보기 (땅 지도 다시 만들기도 여기서)
[RequireComponent(typeof(Move))]
public class FootstepDust : MonoBehaviour
{
    public enum Ground { None = 0, Grass = 1, Dirt = 2, Gravel = 3 }

    [System.Serializable]
    public class Style
    {
        public Color32[] colors;
        [Tooltip("한 걸음에 튀는 알갱이 수 (최소~최대)")] public Vector2Int count = new Vector2Int(2, 4);
        [Tooltip("알갱이 최대 크기 (도트 칸 수: 가로, 세로) — 1칸부터 이 크기까지 섞임")] public Vector2Int size = new Vector2Int(1, 1);
        [Tooltip("튀는 속도")] public float speed = 0.9f;
        [Tooltip("위로 튀는 힘")] public float hop = 1.2f;
        [Tooltip("살아 있는 시간 (초)")] public Vector2 life = new Vector2(0.25f, 0.4f);
        [Tooltip("발밑에 작은 먼지 구름도 피어오름")] public bool puff;
        public Color32 puffColor = new Color32(220, 200, 160, 200);
    }

    [Header("땅 지도 (메뉴 Dokdo > 발걸음 효과 보기 에서 다시 만들기)")]
    public Texture2D groundMap;
    [Tooltip("땅 지도가 덮는 월드 사각형")] public Rect groundMapRect = new Rect(-90, -32, 136, 198);

    [Header("발 위치·박자")]
    public Vector2 feetOffset = new Vector2(0f, -0.42f);
    [Tooltip("걷기: 애니메이션 몇 프레임마다 한 걸음")] public float framesPerStep = 2f;
    public float walkFramesPerSecond = 8f;
    public float runFramesPerSecond = 12f;
    [Tooltip("달릴 때 알갱이 수 배율")] public float runCountMultiplier = 1.5f;

    [Header("땅별 모양")]
    public Style grass = new Style { colors = new[] { new Color32(150, 172, 58, 255), new Color32(176, 190, 74, 255), new Color32(118, 146, 44, 255) }, count = new Vector2Int(2, 3), size = new Vector2Int(1, 2), speed = 1.3f, hop = 1.8f, life = new Vector2(0.3f, 0.45f) };
    public Style dirt = new Style { colors = new[] { new Color32(204, 178, 132, 255), new Color32(186, 158, 112, 255), new Color32(222, 200, 158, 255) }, count = new Vector2Int(3, 5), size = new Vector2Int(2, 2), speed = 1.6f, hop = 1.4f, life = new Vector2(0.28f, 0.42f), puff = true, puffColor = new Color32(214, 190, 146, 190) };
    public Style gravel = new Style { colors = new[] { new Color32(206, 200, 190, 255), new Color32(176, 170, 162, 255), new Color32(226, 220, 210, 255) }, count = new Vector2Int(3, 4), size = new Vector2Int(2, 1), speed = 1.7f, hop = 1.2f, life = new Vector2(0.22f, 0.34f), puff = true, puffColor = new Color32(214, 210, 202, 170) };

    [Header("개발 확인용")]
    [Tooltip("알갱이 수 배율")] public float devCountScale = 1f;
    [Tooltip("멈춰 있어도 계속 발걸음 효과를 냄 (확인용)")] public bool devAlwaysStep;

    public Ground CurrentGround { get; private set; }
    public int StepCount { get; private set; }

    const float PX = 1f / 32f;
    Move move;
    SpriteRenderer playerRenderer;
    Rigidbody2D body;
    Vector2 lastPos;
    float stepTimer;
    bool leftFoot;
    Sprite dot;
    Transform poolRoot;
    readonly List<Bit> bits = new List<Bit>();

    class Bit { public SpriteRenderer sr; public Vector2 ground, vel; public float h, vh, age, life, feetY; public int order; public Color col; public bool alive, puff; }
    Sprite cloud;

    void Awake()
    {
        move = GetComponent<Move>();
        body = GetComponent<Rigidbody2D>();
        playerRenderer = GetComponentInChildren<SpriteRenderer>();
        var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white); tex.Apply();
        dot = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0f), 32f);
        // 5x3 먼지 구름 도트
        var ct = new Texture2D(5, 3) { filterMode = FilterMode.Point };
        string[] rows = { ".XXX.", "XXXXX", ".XXX." };
        for (int y = 0; y < 3; y++) for (int x = 0; x < 5; x++) ct.SetPixel(x, y, rows[y][x] == 'X' ? Color.white : Color.clear);
        ct.Apply();
        cloud = Sprite.Create(ct, new Rect(0, 0, 5, 3), new Vector2(0.5f, 0f), 32f);
        var go = new GameObject("발걸음_효과");
        go.hideFlags = HideFlags.DontSave;
        poolRoot = go.transform;
        for (int i = 0; i < 48; i++)
        {
            var b = new GameObject("알갱이"); b.hideFlags = HideFlags.DontSave;
            b.transform.SetParent(poolRoot, false);
            var sr = b.AddComponent<SpriteRenderer>(); sr.sprite = dot; sr.enabled = false;
            bits.Add(new Bit { sr = sr });
        }
        lastPos = transform.position;
    }

    void OnDestroy() { if (poolRoot != null) Destroy(poolRoot.gameObject); }

    public Ground GroundAt(Vector2 world)
    {
        if (groundMap == null || !groundMapRect.Contains(world)) return Ground.None;
        float u = (world.x - groundMapRect.xMin) / groundMapRect.width;
        float v = (world.y - groundMapRect.yMin) / groundMapRect.height;
        var c = groundMap.GetPixel(Mathf.FloorToInt(u * groundMap.width), Mathf.FloorToInt(v * groundMap.height));
        int t = Mathf.RoundToInt(c.r * 255f / 60f);
        return (Ground)Mathf.Clamp(t, 0, 3);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector2 pos = transform.position;
        Vector2 feet = pos + feetOffset;
        CurrentGround = GroundAt(feet);
        float moved = (pos - lastPos).magnitude;
        Vector2 dir = moved > 0.0001f ? (pos - lastPos) / moved : -(Vector2)move.FacingDirection;
        lastPos = pos;

        bool walking = move.IsMoving && moved > 0.2f * dt;   // 벽에 막혀 제자리걸음이면 안 냄
        if (walking || devAlwaysStep)
        {
            float fps = move.IsRunning ? runFramesPerSecond : walkFramesPerSecond;
            stepTimer += dt * fps / Mathf.Max(0.5f, framesPerStep);
            if (stepTimer >= 1f)
            {
                stepTimer -= 1f;
                Step(feet, walking ? dir : (Vector2)(move.FacingDirection == Vector2.zero ? Vector2.down : move.FacingDirection), move.IsRunning);
            }
        }
        else stepTimer = 0.6f;   // 다시 걷기 시작하면 곧 첫 걸음

        UpdateBits(dt);
    }

    Style StyleFor(Ground g) { return g == Ground.Grass ? grass : g == Ground.Dirt ? dirt : g == Ground.Gravel ? gravel : null; }

    void Step(Vector2 feet, Vector2 moveDir, bool running)
    {
        var st = StyleFor(CurrentGround);
        leftFoot = !leftFoot;
        StepCount++;
        if (st == null || st.colors == null || st.colors.Length == 0) return;
        Vector2 side = new Vector2(-moveDir.y, moveDir.x);
        Vector2 foot = feet + side * (leftFoot ? 0.09f : -0.09f);
        int n = Random.Range(st.count.x, st.count.y + 1);
        n = Mathf.RoundToInt(n * (running ? runCountMultiplier : 1f) * Mathf.Max(0f, devCountScale));
        int order = playerRenderer != null ? playerRenderer.sortingOrder - 1 : 4;
        int layer = playerRenderer != null ? playerRenderer.sortingLayerID : 0;
        if (st.puff)
        {
            var pb = Free();
            if (pb != null)
            {
                pb.puff = true; pb.sr.sprite = cloud;
                pb.ground = foot - moveDir * 0.05f; pb.vel = -moveDir * 0.25f; pb.h = 0f; pb.vh = 0f;
                pb.age = 0f; pb.life = 0.32f; pb.col = st.puffColor; pb.alive = true; pb.feetY = foot.y + 1f;
                pb.order = order; pb.sr.enabled = true; pb.sr.sortingLayerID = layer; pb.sr.transform.localScale = Vector3.one;
            }
        }
        for (int i = 0; i < n; i++)
        {
            var b = Free(); if (b == null) return;
            b.puff = false; b.sr.sprite = dot;
            // 진행 방향 반대쪽(뒤)으로, 양옆으로 조금 퍼짐
            float spread = Random.Range(-1.3f, 1.3f);
            Vector2 back = (-moveDir + side * spread).normalized;
            b.ground = foot + new Vector2(Random.Range(-0.04f, 0.04f), Random.Range(-0.03f, 0.03f));
            b.vel = back * st.speed * Random.Range(0.6f, 1.2f) * (running ? 1.3f : 1f);
            b.h = 0f; b.vh = st.hop * Random.Range(0.6f, 1.2f);
            b.age = 0f; b.life = Random.Range(st.life.x, st.life.y);
            b.col = st.colors[Random.Range(0, st.colors.Length)];
            b.alive = true;
            b.sr.enabled = true; b.sr.sortingLayerID = layer; b.order = order; b.feetY = foot.y;
            b.sr.transform.localScale = new Vector3(Random.Range(1, st.size.x + 1), Random.Range(1, st.size.y + 1), 1f);
        }
    }

    Bit Free() { foreach (var b in bits) if (!b.alive) return b; return null; }

    void UpdateBits(float dt)
    {
        foreach (var b in bits)
        {
            if (!b.alive) continue;
            b.age += dt;
            if (b.age >= b.life) { b.alive = false; b.sr.enabled = false; continue; }
            b.ground += b.vel * dt;
            b.vel *= Mathf.Exp(-3.5f * dt);            // 땅에 끌려 느려짐
            b.vh -= 9f * dt; b.h = Mathf.Max(0f, b.h + b.vh * dt);
            Vector2 p = b.ground + new Vector2(0f, b.h * 0.5f);
            if (b.puff) { float s = 1f + b.age / b.life * 0.8f; b.sr.transform.localScale = new Vector3(Mathf.Round(s * 2f) / 2f, Mathf.Round(s * 2f) / 2f, 1f); }
            p.x = Mathf.Round(p.x / PX) * PX; p.y = Mathf.Round(p.y / PX) * PX;   // 도트 칸에 맞춤
            b.sr.transform.position = new Vector3(p.x, p.y, 0f);
            // 발보다 앞(화면 아래)으로 튄 알갱이는 캐릭터 앞에, 뒤로 튄 알갱이는 캐릭터 뒤에
            b.sr.sortingOrder = b.ground.y < b.feetY - 0.02f ? b.order + 2 : b.order;
            float f = b.age / b.life;
            var c = b.col; float a0 = b.col.a; c.a = a0 * (b.puff ? Mathf.Clamp01(1f - f) : (f < 0.6f ? 1f : Mathf.Clamp01((1f - f) / 0.4f)));
            b.sr.color = c;
        }
    }
}
