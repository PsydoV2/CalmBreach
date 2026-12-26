using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Zeichnet den Zielpunkt, Hitmarker und den Fortschritt beim Nachladen in die Bildmitte.</summary>
    public sealed class Reticle : VisualElement
    {
        static readonly Vector2[] Diagonal = { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) };

        static readonly Vector2[] Straight = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        public Color lineColor = Color.white;
        public Color hitColor = Color.white;
        public float crosshairAlpha = 1f;
        public Crosshair shape = Crosshair.Punkt;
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
                // Dunkler Saum, damit es auch vor hellen Wänden steht
                var rim = Fade(new Color(0f, 0f, 0f, 0.35f), crosshairAlpha);
                var fill = Fade(lineColor, crosshairAlpha * 0.9f);
                float radius = shape == Crosshair.Groß ? 3.6f : 2f;
                if (shape == Crosshair.Kreuz)
                {
                    foreach (var dir in Straight) Line(painter, center + dir * 5f, center + dir * 11f, 4.4f, rim);
                    foreach (var dir in Straight) Line(painter, center + dir * 5f, center + dir * 11f, 2f, fill);
                }
                else if (shape != Crosshair.Aus)
                {
                    Dot(painter, center, radius * 1.7f, rim);
                    Dot(painter, center, radius, fill);
                }
            }

            if (reload >= 0f)
            {
                Arc(painter, center, 15f, 0f, 360f, 2f, new Color(0f, 0f, 0f, 0.28f));
                Arc(painter, center, 15f, -90f, -90f + 360f * Mathf.Clamp01(reload), 2f, lineColor);
            }

            if (markerAlpha > 0.01f)
                foreach (var dir in Diagonal)
                    Line(painter, center + dir * (6f * markerSize), center + dir * (12f * markerSize), 2f, Fade(hitColor, markerAlpha));
        }

        static Color Fade(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        static void Dot(Painter2D painter, Vector2 at, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(at, radius, 0f, 360f);
            painter.Fill();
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
