using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class DrumRhythmGraphic : MaskableGraphic
{
    public enum Shape { Lane = 0, Note = 2, Target = 3 }

    [SerializeField] private Shape shape;
    [SerializeField] private Color laneBorder = new Color32(255, 223, 135, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (shape == Shape.Lane)
            DrawLane(mesh);
        else if (shape == Shape.Note || shape == Shape.Target)
            DrawRing(mesh);
    }

    private void DrawLane(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        float border = Mathf.Min(2f, Mathf.Min(rect.width, rect.height) * 0.5f);
        FillRect(mesh, Rect.MinMaxRect(rect.xMin, rect.yMin, rect.xMax, rect.yMin + border), laneBorder);
        FillRect(mesh, Rect.MinMaxRect(rect.xMin, rect.yMax - border, rect.xMax, rect.yMax), laneBorder);
        FillRect(mesh, Rect.MinMaxRect(rect.xMin, rect.yMin + border, rect.xMin + border, rect.yMax - border), laneBorder);
        FillRect(mesh, Rect.MinMaxRect(rect.xMax - border, rect.yMin + border, rect.xMax, rect.yMax - border), laneBorder);
        FillRect(mesh, Rect.MinMaxRect(rect.xMin + border, rect.yMin + border, rect.xMax - border, rect.yMax - border), color);
    }

    private void DrawRing(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        Vector2 radius = rect.size * 0.5f;
        bool target = shape == Shape.Target;
        Color outer = new Color(color.r, color.g, color.b, target ? 0.9f : 1f);
        Color inner = Color.Lerp(color, Color.white, 0.86f);
        Color center = new Color(color.r, color.g, color.b, target ? 0.14f : 0.96f);
        const int segments = 36;

        for (int index = 0; index < segments; index++)
        {
            float angle = 2f * Mathf.PI * index / segments;
            float nextAngle = 2f * Mathf.PI * (index + 1) / segments;
            Vector2 first = Vector2.Scale(radius, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            Vector2 second = Vector2.Scale(radius, new Vector2(Mathf.Cos(nextAngle), Mathf.Sin(nextAngle)));
            Vector2 middle = rect.center;

            Quad(mesh, middle + first, middle + second, middle + second * 0.86f,
                middle + first * 0.86f, outer, outer);
            Quad(mesh, middle + first * 0.86f, middle + second * 0.86f, middle + second * 0.68f,
                middle + first * 0.68f, inner, inner);
            int offset = mesh.currentVertCount;
            mesh.AddVert(middle, center, Vector2.zero);
            mesh.AddVert(middle + first * 0.68f, center, Vector2.zero);
            mesh.AddVert(middle + second * 0.68f, center, Vector2.zero);
            mesh.AddTriangle(offset, offset + 1, offset + 2);
        }
    }

    private static void FillRect(VertexHelper mesh, Rect rect, Color color)
    {
        Quad(mesh, rect.min, new Vector2(rect.xMin, rect.yMax), rect.max,
            new Vector2(rect.xMax, rect.yMin), color, color);
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
        Color first, Color second)
    {
        int offset = mesh.currentVertCount;
        mesh.AddVert(a, first, Vector2.zero);
        mesh.AddVert(b, second, Vector2.zero);
        mesh.AddVert(c, second, Vector2.zero);
        mesh.AddVert(d, first, Vector2.zero);
        mesh.AddTriangle(offset, offset + 1, offset + 2);
        mesh.AddTriangle(offset + 2, offset + 3, offset);
    }
}


