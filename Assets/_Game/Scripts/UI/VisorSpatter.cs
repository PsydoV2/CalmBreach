using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Eigene Blutspritzer am Rand des Visiers, auf der Seite, von der der Treffer kam. Die Mitte bleibt frei. Sie laufen ein Stück
    /// herunter und verblassen von selbst.
    /// </summary>
    public sealed class VisorSpatter : VisualElement
    {
        const int Corners = 14, Most = 110;
        const float Life = 5.5f, FadeFrom = 1.6f;

        sealed class Drop
        {
            public Vector2 At;          // Anteil der halben Breite und Höhe, 0 = Mitte
            public float Size, Age, Life, Run;
            public readonly float[] Rim = new float[Corners];
        }

        public Color color = Color.red;
        readonly List<Drop> drops = new List<Drop>();

        public int Drops => drops.Count;

        public VisorSpatter()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
        }

        public void Splash(Transform eye, Vector3 from, float amount)
        {
            if (amount <= 0f) return;
            var local = eye.InverseTransformPoint(from);
            // Von vorn spritzt es an den unteren Rand, von der Seite an diese Seite.
            var toward = new Vector2(local.x, -Mathf.Abs(local.z) * 0.45f).normalized;
            for (int i = Mathf.RoundToInt(38f * amount); i > 0 && drops.Count < Most; i--)
            {
                float angle = Mathf.Atan2(toward.y, toward.x) + Random.Range(-0.75f, 0.75f) * Random.Range(0.3f, 1.2f);
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // Bis an den Rand des Rechtecks, von dort ein Stück nach innen
                float rim = 1f / Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y));
                float inward = Mathf.Pow(Random.value, 1.5f) * 0.4f;
                var drop = new Drop { At = way * (rim * (1.02f - inward)), Size = Mathf.Lerp(0.034f, 0.005f, Mathf.Sqrt(inward / 0.4f)) * Mathf.Lerp(0.2f, 1.2f, Mathf.Pow(Random.value, 1.6f)), Life = Life * Random.Range(0.6f, 1f) };
                drop.Run = drop.Size > 0.017f ? Random.Range(0.03f, 0.12f) : 0f;
                for (int c = 0; c < Corners; c++) drop.Rim[c] = Random.Range(0.86f, 1.08f);
                drops.Add(drop);
            }
            MarkDirtyRepaint();
        }

        public void Refresh(float dt)
        {
            if (drops.Count == 0) return;
            foreach (var drop in drops) drop.Age += dt;
            drops.RemoveAll(d => d.Age >= d.Life);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var half = contentRect.size * 0.5f;
            foreach (var drop in drops)
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Mathf.Min(FadeFrom, drop.Life * 0.4f), drop.Life, drop.Age));
                var at = contentRect.center + new Vector2(drop.At.x * half.x, -drop.At.y * half.y);
                float size = drop.Size * half.y * 2f * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(drop.Age / 0.06f));
                // So nah am Auge ist nichts scharf: mehrere Schichten geben einen weichen Rand.
                var tint = color;
                tint.a = 0.3f * fade;
                painter.fillColor = tint;
                for (int layer = 0; layer < 4; layer++) Blot(painter, drop, at, size * (1.3f - 0.17f * layer));
                if (drop.Run <= 0f) continue;

                // Ein schmaler Lauf nach unten
                tint.a = 0.5f * fade;
                painter.fillColor = tint;
                float ran = 1f - Mathf.Exp(-drop.Age * 1.1f), length = drop.Run * half.y * 2f * ran, width = size * 0.2f;
                painter.BeginPath();
                painter.MoveTo(at + new Vector2(-width * 1.6f, size * 0.5f));
                painter.LineTo(at + new Vector2(width * 1.6f, size * 0.5f));
                painter.LineTo(at + new Vector2(width * 0.7f, size + length));
                painter.LineTo(at + new Vector2(-width * 0.7f, size + length));
                painter.ClosePath();
                painter.Fill();
            }
        }

        static void Blot(Painter2D painter, Drop drop, Vector2 at, float size)
        {
            painter.BeginPath();
            for (int c = 0; c < Corners; c++)
            {
                float angle = c / (float)Corners * Mathf.PI * 2f;
                var corner = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (size * drop.Rim[c]);
                if (c == 0) painter.MoveTo(corner);
                else painter.LineTo(corner);
            }
            painter.ClosePath();
            painter.Fill();
        }
    }
}
