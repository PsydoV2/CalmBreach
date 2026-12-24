using UnityEngine;

namespace CalmBreach
{
    /// <summary>Freie Sicht zwischen zwei Punkten. Scheiben und Löcher in Wänden sind durchsichtig.</summary>
    public static class Sight
    {
        const int Mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        /// <summary>glassToo: auch durch spiegelnde Fenster. Glaswände im Haus sind immer durchsichtig, Rauch nimmt die Sicht wie eine Wand.</summary>
        public static bool Clear(Vector3 from, Vector3 to, bool glassToo = true) => Open(from, to, glassToo) && !SmokeCloud.Blocks(from, to);

        /// <summary>Nur Festes zählt, Rauch nicht.</summary>
        public static bool Open(Vector3 from, Vector3 to, bool glassToo = true) => Free(from, to, glassToo ? Panes.Alle : Panes.Innen);

        /// <summary>Wie Open, aber keine Scheibe dazwischen: Was dahinter liegt, kann man nicht greifen.</summary>
        public static bool Reachable(Vector3 from, Vector3 to) => Free(from, to, Panes.Keine);

        enum Panes { Keine, Innen, Alle }

        static bool Free(Vector3 from, Vector3 to, Panes panes)
        {
            var way = to - from;
            float left = way.magnitude;
            var direction = way / Mathf.Max(left, 0.001f);
            for (int i = 0; i < 6; i++)
            {
                if (!Physics.Raycast(from, direction, out var hit, left, Mask, QueryTriggerInteraction.Ignore)) return true;
                if (!SeeThrough(hit, panes)) return false;
                from = hit.point + direction * 0.05f;
                left -= hit.distance + 0.05f;
                if (left <= 0f) return true;
            }
            return false;
        }

        /// <summary>Wie weit der Blick in diese Richtung reicht, höchstens max.</summary>
        public static float Reach(Vector3 from, Vector3 direction, float max)
        {
            float gone = 0f;
            for (int i = 0; i < 4 && gone < max; i++)
            {
                if (!Physics.Raycast(from + direction * gone, direction, out var hit, max - gone, Mask, QueryTriggerInteraction.Ignore)) return max;
                gone += hit.distance;
                if (!hit.collider.TryGetComponent<Breakable>(out _) || !SeeThrough(hit, Panes.Innen)) return gone;
                gone += 0.05f;
            }
            return Mathf.Min(gone, max);
        }

        static bool SeeThrough(in RaycastHit hit, Panes panes)
        {
            if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel)) return panel.IsOpen(hit.point);
            return panes != Panes.Keine && hit.collider.TryGetComponent<Breakable>(out var pane) && pane.glass && (panes == Panes.Alle || pane.clear);
        }
    }
}
