using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class DiscussionPanelBorder : BaseMeshEffect
{
    const float Width = 2f;
    static readonly Color32 BorderColor = new Color(.20f, .20f, .20f, .85f);

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount == 0) return;

        Rect rect = graphic.GetPixelAdjustedRect();
        float left = rect.xMin, right = rect.xMax;
        float bottom = rect.yMin, top = rect.yMax;

        // Keep the border outside the fill so the background blends only once.
        AddStrip(mesh, left - Width, bottom - Width, right + Width, bottom);
        AddStrip(mesh, left - Width, top, right + Width, top + Width);
        AddStrip(mesh, left - Width, bottom, left, top);
        AddStrip(mesh, right, bottom, right + Width, top);
    }

    static void AddStrip(VertexHelper mesh, float left, float bottom, float right, float top)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, bottom), BorderColor, Vector2.zero);
        mesh.AddVert(new Vector3(left, top), BorderColor, Vector2.zero);
        mesh.AddVert(new Vector3(right, top), BorderColor, Vector2.zero);
        mesh.AddVert(new Vector3(right, bottom), BorderColor, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
