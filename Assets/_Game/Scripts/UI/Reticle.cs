using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Zeichnet Fadenkreuz, Hitmarker und den Fortschritt beim Nachladen in die Bildmitte.</summary>
    public sealed class Reticle : VisualElement
    {
        static readonly Vector2[] Straight = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        static readonly Vector2[] Diagonal = { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) };

        public Color lineColor = Color.white;
        public Color hitColor = Color.white;
        public float gap = 8f;
        public float crosshairAlpha = 1f;
        public float markerAlpha;
        public float markerSize = 1f;
        /// <summary>0 bis 1, negativ blendet den Ring aus.</summary>
        public float reload = -1f;

        public Reticle()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var center = contentRect.center;
            painter.lineCap = LineCap.Round;

            if (crosshairAlpha > 0.01f)
            {
                // Dunkle Kontur, damit das Kreuz auch vor hellen Wänden steht
                foreach (var (width, color) in new[] { (4.5f, new Color(0f, 0f, 0f, 0.35f)), (2f, lineColor) })
                    foreach (var dir in Straight) Line(painter, center + dir * gap, center + dir * (gap + 8f), width, Fade(color, crosshairAlpha));
            }

            if (reload >= 0f)
            {
                Arc(painter, center, 24f, 0f, 360f, 3f, new Color(0f, 0f, 0f, 0.4f));
                Arc(painter, center, 24f, -90f, -90f + 360f * Mathf.Clamp01(reload), 3f, lineColor);
            }

            if (markerAlpha > 0.01f)
                foreach (var dir in Diagonal)
                    Line(painter, center + dir * (7f * markerSize), center + dir * (17f * markerSize), 3f, Fade(hitColor, markerAlpha));
        }

        static Color Fade(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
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

        static void Arc(Painter2D painter, Vector2 center, float radius, float from, float to, float width, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.Arc(center, radius, from, to);
            painter.Stroke();
        }
    }
}
