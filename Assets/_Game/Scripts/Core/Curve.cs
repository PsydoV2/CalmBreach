using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Bewegung durch feste Punkte zu festen Zeiten. Das Tempo läuft durch, nur an Umkehrpunkten und Pausen kommt sie weich zur Ruhe.
    /// Schießt nie über einen Punkt hinaus.
    /// </summary>
    public sealed class Curve
    {
        readonly float[] times;
        readonly Vector3[] points, slopes;

        public Curve(params (float time, Vector3 point)[] keys)
        {
            times = new float[keys.Length];
            points = new Vector3[keys.Length];
            slopes = new Vector3[keys.Length];
            for (int i = 0; i < keys.Length; i++) (times[i], points[i]) = keys[i];
            Smooth();
        }

        /// <summary>Setzt neue Punkte zu denselben Zeiten.</summary>
        public void Set(params Vector3[] moved)
        {
            moved.CopyTo(points, 0);
            Smooth();
        }

        void Smooth()
        {
            for (int i = 1; i < points.Length - 1; i++)
            {
                var before = (points[i] - points[i - 1]) / (times[i] - times[i - 1]);
                var after = (points[i + 1] - points[i]) / (times[i + 1] - times[i]);
                for (int axis = 0; axis < 3; axis++)
                    slopes[i][axis] = before[axis] * after[axis] <= 0f ? 0f : 2f * before[axis] * after[axis] / (before[axis] + after[axis]);
            }
        }

        public Vector3 At(float time)
        {
            int last = times.Length - 1;
            if (time <= times[0]) return points[0];
            if (time >= times[last]) return points[last];
            int i = 0;
            while (time > times[i + 1]) i++;
            float span = times[i + 1] - times[i], t = (time - times[i]) / span, u = 1f - t;
            return points[i] * ((1f + 2f * t) * u * u) + slopes[i] * (span * t * u * u) + points[i + 1] * (t * t * (3f - 2f * t)) - slopes[i + 1] * (span * t * t * u);
        }

        /// <summary>0 vor from, 1 nach to, dazwischen weich.</summary>
        public static float Step(float from, float to, float time) => Mathf.SmoothStep(0f, 1f, (time - from) / (to - from));

        /// <summary>Steigt zwischen in und full an, bleibt oben und fällt zwischen fade und end wieder ab.</summary>
        public static float Window(float from, float full, float fade, float end, float time) => Step(from, full, time) * (1f - Step(fade, end, time));
    }
}
