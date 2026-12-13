using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Last Signal/Map Config", fileName = "MapConfig")]
public sealed class MapConfig : ScriptableObject
{
    [Serializable]
    public struct DirectionStyle
    {
        public string label;
        public Color fill;
        public Color highlight;
        public Color glow;
        [Range(0.5f, 1f)] public float pointScale;
        public bool diagonal;
    }

    [SerializeField] private DirectionStyle[] directions =
    {
        new DirectionStyle { label = "N",  fill = new Color(0.78f, 0.12f, 0.10f), highlight = new Color(1f, 0.16f, 0.12f), glow = new Color(1f, 0.12f, 0.08f, 0.22f), pointScale = 1f },
        new DirectionStyle { label = "NE", fill = new Color(0.66f, 0.50f, 0.29f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.76f, diagonal = true },
        new DirectionStyle { label = "E",  fill = new Color(0.28f, 0.20f, 0.14f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.92f },
        new DirectionStyle { label = "SE", fill = new Color(0.68f, 0.53f, 0.32f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.76f, diagonal = true },
        new DirectionStyle { label = "S",  fill = new Color(0.28f, 0.20f, 0.14f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.92f },
        new DirectionStyle { label = "SW", fill = new Color(0.66f, 0.50f, 0.29f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.76f, diagonal = true },
        new DirectionStyle { label = "W",  fill = new Color(0.28f, 0.20f, 0.14f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.92f },
        new DirectionStyle { label = "NW", fill = new Color(0.68f, 0.53f, 0.32f), highlight = new Color(1f, 0.22f, 0.16f), glow = new Color(1f, 0.12f, 0.08f, 0.2f), pointScale = 0.76f, diagonal = true }
    };

    [SerializeField] private Color creamEdge = new Color(0.97f, 0.87f, 0.67f, 1f);
    [SerializeField] private Color compassRing = new Color(0.25f, 0.18f, 0.11f, 0.95f);
    [SerializeField] private Color cardinalLabel = new Color(0.25f, 0.17f, 0.1f, 1f);
    [SerializeField] private Color diagonalLabel = new Color(0.52f, 0.39f, 0.23f, 1f);
    [SerializeField] private Color labelOutline = new Color(0.08f, 0.055f, 0.035f, 1f);

    public int DirectionCount => directions != null ? directions.Length : 0;
    public Color CreamEdge => creamEdge;
    public Color CompassRing => compassRing;
    public Color CardinalLabel => cardinalLabel;
    public Color DiagonalLabel => diagonalLabel;
    public Color LabelOutline => labelOutline;

    public DirectionStyle GetDirection(int index)
    {
        if (directions != null && index >= 0 && index < directions.Length)
            return directions[index];
        return default;
    }
}
