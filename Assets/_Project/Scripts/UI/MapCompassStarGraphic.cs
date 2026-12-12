using UnityEngine;
using UnityEngine.UI;

/// <summary>Allocation-free procedural eight-point compass rose.</summary>
public sealed class MapCompassStarGraphic : Graphic
{
    [SerializeField] private MapConfig config;
    [SerializeField, Range(0, 7)] private int highlightedDirection;

    public void Configure(MapConfig mapConfig, int highlighted)
    {
        config = mapConfig;
        highlightedDirection = Mathf.Clamp(highlighted, 0, 7);
        SetVerticesDirty();
    }

    public void SetHighlightedDirection(int direction)
    {
        direction &= 7;
        if (highlightedDirection == direction) return;
        highlightedDirection = direction;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float radius = Mathf.Min(r.width, r.height) * 0.46f;
        Vector2 c = r.center;
        for (int i = 0; i < 8; i++)
        {
            MapConfig.DirectionStyle style = config != null ? config.GetDirection(i) : default;
            float scale = style.pointScale > 0f ? style.pointScale : (i % 2 == 0 ? 1f : 0.76f);
            float angle = i * 45f * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 side = new Vector2(d.y, -d.x);
            float half = radius * (i % 2 == 0 ? 0.105f : 0.078f) * scale;
            Vector2 tip = c + d * radius * scale;
            Vector2 inner = c + d * radius * 0.17f;
            Color edge = config != null ? config.CreamEdge : new Color(0.97f, 0.87f, 0.67f);
            Color fill = style.fill.a > 0f ? style.fill : new Color(0.28f, 0.2f, 0.14f);
            if (i == highlightedDirection)
            {
                Color glow = style.glow.a > 0f ? style.glow : new Color(1f, 0.12f, 0.08f, 0.22f);
                AddWedge(vh, c, tip, inner, half * 1.8f, glow);
            }
            AddWedge(vh, c, tip, inner, half * 1.3f, edge);
            AddWedge(vh, c, tip, inner, half, i == highlightedDirection && style.highlight.a > 0f ? style.highlight : fill);
        }
    }

    private static void AddWedge(VertexHelper vh, Vector2 center, Vector2 tip, Vector2 inner, float halfWidth, Color color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center, color, Vector2.zero);
        vh.AddVert(tip, color, Vector2.zero);
        vh.AddVert(inner + (tip - inner).normalized * halfWidth, color, Vector2.zero);
        vh.AddVert(inner - (tip - inner).normalized * halfWidth, color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
