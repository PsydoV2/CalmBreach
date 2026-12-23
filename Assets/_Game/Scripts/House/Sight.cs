using UnityEngine;

namespace CalmBreach
{
    /// <summary>Freie Sicht zwischen zwei Punkten. Scheiben und Löcher in Wänden sind durchsichtig.</summary>
    public static class Sight
    {
        const int Mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        public static bool Clear(Vector3 from, Vector3 to, bool glassToo = true)
        {
            var way = to - from;
            float left = way.magnitude;
            var direction = way / Mathf.Max(left, 0.001f);
            for (int i = 0; i < 6; i++)
            {
                if (!Physics.Raycast(from, direction, out var hit, left, Mask, QueryTriggerInteraction.Ignore)) return true;
                if (!SeeThrough(hit, glassToo)) return false;
                from = hit.point + direction * 0.05f;
                left -= hit.distance + 0.05f;
                if (left <= 0f) return true;
            }
            return false;
        }

        /// <summary>Wie weit der Blick in diese Richtung reicht, höchstens max.</summary>
        public static float Reach(Vector3 from, Vector3 direction, float max) =>
            Physics.Raycast(from, direction, out var hit, max, Mask, QueryTriggerInteraction.Ignore) ? hit.distance : max;

        static bool SeeThrough(in RaycastHit hit, bool glassToo)
        {
            if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel)) return panel.IsOpen(hit.point);
            return glassToo && hit.collider.TryGetComponent<Breakable>(out var pane) && pane.glass;
        }
    }
}
