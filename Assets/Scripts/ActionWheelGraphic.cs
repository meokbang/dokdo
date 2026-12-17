using UnityEngine;

/// <summary>원형 메뉴의 원과 아이콘을 UI 메시로 그립니다. 해상도별 텍스처가 필요하지 않습니다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ActionWheelGraphic : UnityEngine.UI.MaskableGraphic, ICanvasRaycastFilter
{
    public enum Shape { Disc, Ring, Eye, Sound, Cross, Notebook, Sun, Clock }
    public Shape shape;
    [Range(.005f, .3f)] public float thickness = .025f;

    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float radius = Mathf.Min(rect.width, rect.height) * .5f;
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center + a * radius, color, Vector2.zero);
            vh.AddVert(center + b * radius, color, Vector2.zero);
            vh.AddVert(center + c * radius, color, Vector2.zero);
            vh.AddVert(center + d * radius, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
        void Line(Vector2 a, Vector2 b, float width)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f;
            Quad(a - n, a + n, b + n, b - n);
        }
        void Arc(Vector2 origin, float r, float from, float to, float width)
        {
            int steps = Mathf.Max(8, Mathf.CeilToInt((to - from) * 24));
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps);
                float b = Mathf.Lerp(from, to, (float)(i + 1) / steps);
                Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 v = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Quad(origin + u * (r - width), origin + u * r, origin + v * r, origin + v * (r - width));
            }
        }
        switch (shape)
        {
            case Shape.Disc: Arc(Vector2.zero, 1, 0, Mathf.PI * 2, 1); break;
            case Shape.Ring: Arc(Vector2.zero, 1, 0, Mathf.PI * 2, thickness); break;
            case Shape.Eye:
                for (int i = 0; i < 32; i++)
                {
                    float x = -0.9f + i * 1.8f / 32;
                    float nx = -0.9f + (i + 1) * 1.8f / 32;
                    float y = Mathf.Sin(i * Mathf.PI / 32) * .5f;
                    float ny = Mathf.Sin((i + 1) * Mathf.PI / 32) * .5f;
                    Line(new Vector2(x,y),new Vector2(nx,ny),.09f);
                    Line(new Vector2(x,-y),new Vector2(nx,-ny),.09f);
                }
                Arc(Vector2.zero,.26f,0,Mathf.PI*2,.26f); break;
            case Shape.Sound:
                Quad(new Vector2(-.85f,-.25f),new Vector2(-.85f,.25f),new Vector2(-.35f,.25f),new Vector2(-.35f,-.25f));
                Quad(new Vector2(-.5f,-.25f),new Vector2(-.5f,.25f),new Vector2(.05f,.65f),new Vector2(.05f,-.65f));
                Arc(new Vector2(.05f,0),.48f,-.8f,.8f,.1f);
                Arc(new Vector2(.05f,0),.85f,-.8f,.8f,.1f); break;
            case Shape.Cross:
                Line(new Vector2(-.5f,-.5f),new Vector2(.5f,.5f),.12f);
                Line(new Vector2(-.5f,.5f),new Vector2(.5f,-.5f),.12f); break;
            case Shape.Notebook:
                // 다른 행동 아이콘과 같은 밝은 선으로 메모장 테두리와 글줄을 그립니다.
                Line(new Vector2(-.6f,-.75f),new Vector2(.6f,-.75f),.09f);
                Line(new Vector2(.6f,-.75f),new Vector2(.6f,.75f),.09f);
                Line(new Vector2(.6f,.75f),new Vector2(-.6f,.75f),.09f);
                Line(new Vector2(-.6f,.75f),new Vector2(-.6f,-.75f),.09f);
                for (int i=0;i<3;i++)
                {
                    float y=.4f-i*.4f;
                    Line(new Vector2(-.25f,y),new Vector2(.35f,y),.08f);
                    Line(new Vector2(-.78f,y),new Vector2(-.43f,y),.09f);
                }
                break;
            case Shape.Sun:
                Arc(Vector2.zero,.42f,0,Mathf.PI*2,.09f);
                for(int i=0;i<8;i++)
                {
                    float angle=i*Mathf.PI/4;
                    var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Line(direction*.61f,direction*.88f,.09f);
                }
                break;
            case Shape.Clock:
                // 원형 테두리 안에 시침과 분침을 그려 시간대 변경을 표시합니다.
                Arc(Vector2.zero,.84f,0,Mathf.PI*2,.09f);
                Line(Vector2.zero,new Vector2(0,.52f),.1f);
                Line(Vector2.zero,new Vector2(.38f,-.22f),.1f);
                break;
        }
    }

    public bool IsRaycastLocationValid(Vector2 point, Camera camera)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point, camera, out var local)) return false;
        return (local - rectTransform.rect.center).magnitude <= Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
    }
}
