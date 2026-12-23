using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Zeichnet Fadenkreuz und Hitmarker in die Bildmitte.</summary>
    public sealed class Reticle : VisualElement
    {
        public Color lineColor = Color.white;
        public Color hitColor = Color.white;
        public float gap = 8f;
        public float crosshairAlpha = 1f;
        public float markerAlpha;
        public float markerSize = 1f;

        public Reticle()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var center = contentRect.center;
            painter.lineCap = LineCap.Round;

            if (crosshairAlpha > 0.01f)
            {
                var color = lineColor;
                color.a *= crosshairAlpha;
                foreach (var dir in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    Line(painter, center + dir * gap, center + dir * (gap + 7f), 2f, color);
            }

            if (markerAlpha > 0.01f)
            {
                var color = hitColor;
                color.a *= markerAlpha;
                foreach (var dir in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
                    Line(painter, center + dir * (6f * markerSize), center + dir * (14f * markerSize), 2.6f, color);
            }
        }

        static void Line(Painter2D painter, Vector2 from, Vector2 to, float width, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
