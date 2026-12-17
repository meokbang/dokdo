using System.Collections;
using UnityEngine;

// 등반 연출용 픽셀 갈매기. 몸과 양 날개를 따로 그려 어깨를 중심으로 움직인다.
public sealed class ClimbingGull : MonoBehaviour
{
    static readonly string[] Body = {
        "..............####....",
        ".............#wwww#...",
        "............#www#ww#..",
        "##.........#wwwwwwwyy#",
        "#gg###...##wwwwwwyyy#.",
        ".#gwww###wwwwwwww#....",
        "..#gwwwwwwwwwwww#.....",
        ".#ggggwwwwwwwww#......",
        ".####ggggggggg#.......",
        ".....#########........",
        ".......y...y..........",
        "......yy..yy.........."
    };
    static readonly string[] Wing = {
        "#######.........",
        ".#gggww####.....",
        "..##ggwwwww###..",
        "....##gwwwwwww#.",
        "......#ggwwwwww#",
        ".......###ggwww#",
        "..........#####."
    };
    Transform nearWing, farWing;
    Sprite bodySprite, wingSprite;

    public static ClimbingGull Create(Transform owner, SpriteRenderer player, float unit)
    {
        var go = new GameObject("ClimbingGull");
        // 보드 자체가 확대되어 있어도 플레이어의 월드 크기를 기준으로 그립니다.
        go.transform.localScale = Vector3.one * unit;
        go.transform.SetParent(owner, true);
        var bird = go.AddComponent<ClimbingGull>();
        bird.bodySprite = Draw(Body, new Vector2(.5f, .5f));
        bird.wingSprite = Draw(Wing, new Vector2(.95f, .32f));
        bird.Part(bird.bodySprite, player, 2);
        bird.nearWing = bird.Part(bird.wingSprite, player, 3);
        bird.farWing = bird.Part(bird.wingSprite, player, 1);
        bird.farWing.GetComponent<SpriteRenderer>().color = new Color(.73f,.82f,.9f);
        bird.farWing.localPosition = new Vector3(.12f,.12f,0);
        return bird;
    }

    Transform Part(Sprite sprite, SpriteRenderer player, int order)
    {
        var part = new GameObject(order == 2 ? "Body" : "Wing", typeof(SpriteRenderer));
        part.transform.SetParent(transform, false);
        var renderer = part.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = player.sortingLayerID;
        renderer.sortingOrder = player.sortingOrder + order;
        return part.transform;
    }

    static Sprite Draw(string[] rows, Vector2 pivot)
    {
        var texture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                texture.SetPixel(x, rows.Length - 1 - y, rows[y][x] switch {
                    '#' => new Color32(37, 47, 65, 255),
                    'g' => new Color32(158, 183, 203, 255),
                    'w' => new Color32(255, 253, 239, 255),
                    'y' => new Color32(255, 160, 33, 255),
                    _ => new Color32(0,0,0,0)
                });
        texture.Apply();
        return Sprite.Create(texture, new Rect(0,0,texture.width,texture.height), pivot, 20f, 0, SpriteMeshType.FullRect);
    }

    void Update()
    {
        float flap = Mathf.Sin(Time.unscaledTime * 22f);
        nearWing.localRotation = Quaternion.Euler(0, 0, -12f + flap * 50f);
        farWing.localRotation = Quaternion.Euler(0, 0, -40f + flap * 37f);
    }

    public IEnumerator Fly(Vector3 from, Vector3 to, float duration)
    {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / duration;
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (.45f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        transform.position = to;
    }

    void OnDestroy()
    {
        if (bodySprite != null) { Destroy(bodySprite.texture); Destroy(bodySprite); }
        if (wingSprite != null) { Destroy(wingSprite.texture); Destroy(wingSprite); }
    }
}
