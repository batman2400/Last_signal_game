using UnityEngine;
using UnityEngine.UI;

public enum MapSymbolShape
{
    Arrow,
    Diamond,
    Ring,
    Circle
}

/// <summary>Small allocation-free UI symbols used by the in-game map.</summary>
public sealed class MapSymbolGraphic : Graphic
{
    [SerializeField] private MapSymbolShape shape;
    [SerializeField, Range(1f, 12f)] private float ringThickness = 3f;

    public void SetShape(MapSymbolShape value)
    {
        if (shape == value)
            return;
        shape = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        if (shape == MapSymbolShape.Ring)
            AddRing(vh, rect);
        else if (shape == MapSymbolShape.Circle)
            AddCircle(vh, rect);
        else if (shape == MapSymbolShape.Diamond)
            AddDiamond(vh, rect);
        else
            AddArrow(vh, rect);
    }

    private void AddDiamond(VertexHelper vh, Rect rect)
    {
        AddVertex(vh, new Vector2(rect.center.x, rect.yMax));
        AddVertex(vh, new Vector2(rect.xMax, rect.center.y));
        AddVertex(vh, new Vector2(rect.center.x, rect.yMin));
        AddVertex(vh, new Vector2(rect.xMin, rect.center.y));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(0, 2, 3);
    }

    private void AddArrow(VertexHelper vh, Rect rect)
    {
        AddVertex(vh, new Vector2(rect.center.x, rect.yMax));
        AddVertex(vh, new Vector2(rect.xMax, rect.yMin));
        AddVertex(vh, new Vector2(rect.center.x, rect.yMin + rect.height * 0.28f));
        AddVertex(vh, new Vector2(rect.xMin, rect.yMin));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(0, 2, 3);
    }

    private void AddRing(VertexHelper vh, Rect rect)
    {
        const int segments = 32;
        float outerRadius = Mathf.Min(rect.width, rect.height) * 0.5f;
        float innerRadius = Mathf.Max(0f, outerRadius - ringThickness);
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / segments);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            AddVertex(vh, rect.center + direction * outerRadius);
            AddVertex(vh, rect.center + direction * innerRadius);
        }

        for (int i = 0; i < segments; i++)
        {
            int outer = i * 2;
            int inner = outer + 1;
            int nextOuter = outer + 2;
            int nextInner = outer + 3;
            vh.AddTriangle(outer, nextOuter, inner);
            vh.AddTriangle(inner, nextOuter, nextInner);
        }
    }

    private void AddCircle(VertexHelper vh, Rect rect)
    {
        const int segments = 24;
        AddVertex(vh, rect.center);
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / segments);
            Vector2 point = rect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                * (Mathf.Min(rect.width, rect.height) * 0.5f);
            AddVertex(vh, point);
        }
        for (int i = 0; i < segments; i++)
            vh.AddTriangle(0, i + 1, (i + 1) % segments + 1);
    }

    private void AddVertex(VertexHelper vh, Vector2 position)
    {
        vh.AddVert(position, color, Vector2.zero);
    }
}
