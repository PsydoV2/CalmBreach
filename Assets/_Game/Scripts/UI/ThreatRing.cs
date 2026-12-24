using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Bögen um die Bildmitte: Bernstein zeigt, wer dich gerade bemerkt, Koralle, woher ein Treffer kam.</summary>
    public sealed class ThreatRing : VisualElement
    {
        const float HurtTime = 1.3f;
        const float Radius = 120f;

        public Color notice = Color.yellow, hurt = Color.red;
        readonly List<(Vector3 from, float at)> hits = new List<(Vector3, float)>();
        readonly List<(float angle, float amount, bool isHit)> arcs = new List<(float, float, bool)>();

        public int Arcs => arcs.Count;

        public ThreatRing()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
        }

        public void AddHit(Vector3 from) => hits.Add((from, Time.unscaledTime));

        public void Refresh(Mission mission, Transform eye)
        {
            bool had = arcs.Count > 0;
            arcs.Clear();
            hits.RemoveAll(h => Time.unscaledTime > h.at + HurtTime);
            foreach (var (from, at) in hits) arcs.Add((Angle(from, eye), 1f - (Time.unscaledTime - at) / HurtTime, true));
            foreach (var enemy in mission.enemies)
                if (enemy.Alive && enemy.Sees && enemy.Awareness > 0.05f) arcs.Add((Angle(enemy.Head, eye), enemy.Awareness, false));
            foreach (var grenade in Grenade.Hostile)
                if (Vector3.Distance(grenade.transform.position, eye.position) < 7f) arcs.Add((Angle(grenade.transform.position, eye), 1f, true));
            if (had || arcs.Count > 0) MarkDirtyRepaint();
        }

        /// <summary>0 = vor dem Spieler, positiv im Uhrzeigersinn.</summary>
        static float Angle(Vector3 point, Transform eye) =>
            Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.forward, Vector3.up), Vector3.ProjectOnPlane(point - eye.position, Vector3.up), Vector3.up);

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var center = contentRect.center;
            foreach (var (angle, amount, isHit) in arcs)
            {
                float half = isHit ? 13f : Mathf.Lerp(2f, 8f, amount);
                float middle = angle - 90f;
                var color = isHit ? hurt : notice;
                color.a = isHit ? amount : Mathf.Lerp(0.25f, 0.85f, amount);
                painter.lineCap = LineCap.Round;
                painter.strokeColor = color;
                painter.lineWidth = isHit ? 4f : 2.5f;
                painter.BeginPath();
                painter.Arc(center, isHit ? Radius + 10f : Radius, middle - half, middle + half);
                painter.Stroke();
            }
        }
    }
}
