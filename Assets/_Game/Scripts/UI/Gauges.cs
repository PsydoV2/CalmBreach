using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Ein Strich je Patrone, verschossene bleiben blass stehen.</summary>
    public sealed class RoundsGauge : VisualElement
    {
        public Color full = Color.white;
        int rounds = -1, size;

        public RoundsGauge()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("gear__rounds");
            generateVisualContent += Draw;
        }

        public void Set(int left, int capacity, Color color)
        {
            if (left == rounds && capacity == size && color == full) return;
            rounds = left;
            size = capacity;
            full = color;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            if (size <= 0) return;
            var painter = context.painter2D;
            var area = contentRect;
            float step = Mathf.Min(area.width / size, 18f);
            float width = Mathf.Max(2f, step * 0.55f);
            for (int i = 0; i < size; i++)
            {
                var color = full;
                if (i >= rounds) color.a *= 0.2f;
                painter.fillColor = color;
                float x = area.xMin + i * step;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, area.yMin));
                painter.LineTo(new Vector2(x + width, area.yMin));
                painter.LineTo(new Vector2(x + width, area.yMax));
                painter.LineTo(new Vector2(x, area.yMax));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }

    /// <summary>Figur in der aktuellen Haltung, geneigt beim Lehnen, daneben Bögen für die eigene Lautstärke.</summary>
    public sealed class PostureGauge : VisualElement
    {
        // Je Haltung: Kopf, Schulter, Hüfte, Knie, Fuß. Einheit: Pixel ab Bodenmitte, y nach oben.
        static readonly Vector2[][] Poses =
        {
            new[] { new Vector2(0f, 66f), new Vector2(0f, 52f), new Vector2(0f, 30f), new Vector2(2f, 15f), new Vector2(0f, 0f) },
            new[] { new Vector2(6f, 48f), new Vector2(3f, 35f), new Vector2(-7f, 17f), new Vector2(9f, 15f), new Vector2(2f, 0f) },
            new[] { new Vector2(27f, 13f), new Vector2(15f, 7f), new Vector2(-6f, 5f), new Vector2(-19f, 4f), new Vector2(-31f, 3f) }
        };

        public Color color = Color.white;
        float posture, lean, noise;

        public PostureGauge()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("posture");
            generateVisualContent += Draw;
        }

        public void Set(float wantedPosture, float wantedLean, float wantedNoise, float dt)
        {
            float ease = 1f - Mathf.Exp(-16f * dt);
            float p = Mathf.Lerp(posture, wantedPosture, ease), l = Mathf.Lerp(lean, wantedLean, ease), n = Mathf.Lerp(noise, wantedNoise, 1f - Mathf.Exp(-9f * dt));
            if (Mathf.Abs(p - posture) + Mathf.Abs(l - lean) + Mathf.Abs(n - noise) < 0.0005f) return;
            posture = p;
            lean = l;
            noise = n;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var ground = new Vector2(contentRect.xMin + 46f, contentRect.yMax - 16f);
            int from = Mathf.Clamp((int)posture, 0, 1);
            var turn = Quaternion.Euler(0f, 0f, -lean * 16f);
            var joints = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                Vector2 at = turn * Vector2.Lerp(Poses[from][i], Poses[from + 1][i], posture - from);
                joints[i] = ground + new Vector2(at.x, -at.y);
            }

            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.fillColor = painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(joints[0], 7f, 0f, 360f);
            painter.Fill();
            painter.lineWidth = 11f;
            painter.BeginPath();
            painter.MoveTo(joints[1]);
            painter.LineTo(joints[2]);
            painter.Stroke();
            painter.lineWidth = 7f;
            painter.BeginPath();
            painter.MoveTo(joints[2]);
            painter.LineTo(joints[3]);
            painter.LineTo(joints[4]);
            painter.Stroke();

            // Drei Bögen: schleichen, gehen, sprinten
            var source = new Vector2(contentRect.xMin + 78f, contentRect.yMax - 22f);
            painter.lineWidth = 3.5f;
            for (int i = 0; i < 3; i++)
            {
                var arc = color;
                arc.a *= Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(noise * 3.4f - i));
                painter.strokeColor = arc;
                painter.BeginPath();
                painter.Arc(source, 8f + i * 9f, -58f, 14f);
                painter.Stroke();
            }
        }
    }
}
