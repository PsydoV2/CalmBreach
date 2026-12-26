using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Jeder Einschuss und jeder Blutfleck merkt sich, worauf er liegt. Bewegt sich diese Fläche, zerbricht sie oder reißt dort ein Loch auf,
    /// verschwindet er mit ihr, statt in der Luft zu hängen.
    /// </summary>
    public sealed partial class FxDirector
    {
        const int Turns = 6; // so viele Bilder dauert eine Runde über alle Flecken

        struct Anchor
        {
            public Collider On;
            public PerforatedPanel Panel;
            public Vector3 At;
            public Quaternion Turn;

            public static Anchor To(Collider on)
            {
                on.TryGetComponent<PerforatedPanel>(out var panel);
                return new Anchor { On = on, Panel = panel, At = on.transform.position, Turn = on.transform.rotation };
            }

            /// <summary>Die Fläche ist noch da, wo sie war.</summary>
            public bool Holds
            {
                get
                {
                    var body = Panel != null ? Panel.transform : On != null && On.enabled ? On.transform : null;
                    return body != null && body.gameObject.activeInHierarchy && (body.position - At).sqrMagnitude < 1e-5f && Quaternion.Angle(body.rotation, Turn) < 0.3f;
                }
            }
        }

        Anchor[] holeOn, scorchOn;
        int round;

        void PrepareAnchors()
        {
            holeOn = new Anchor[holes.Length];
            scorchOn = new Anchor[scorches.Length];
        }

        void CheckAnchors()
        {
            round = (round + 1) % Turns;
            Check(holes, holeOn);
            Check(scorches, scorchOn);
            Check(splats);
            Check(runs);
            Check(pools);
        }

        void Check(Transform[] marks, Anchor[] on)
        {
            for (int i = round; i < marks.Length; i += Turns)
                if (marks[i].gameObject.activeSelf && !(on[i].Holds && Covered(on[i].Panel, marks[i], marks[i].localScale * (marks == holes ? 0f : 1f)))) marks[i].gameObject.SetActive(false);
        }

        void Check(Stain[] stains)
        {
            for (int i = round; i < stains.Length; i += Turns)
            {
                ref var stain = ref stains[i];
                if (!stain.Busy && !stain.Body.gameObject.activeSelf) continue;
                if (!stain.On.Holds || !(stains == runs ? Covered(stain.On.Panel, stain.Body, stain.Size.z) : Covered(stain.On.Panel, stain.Body, stain.Size))) Wipe(ref stain);
            }
        }

        /// <summary>Mitte noch da und höchstens ein Stück vom Rand über einem Loch.</summary>
        static bool Covered(PerforatedPanel panel, Transform mark, Vector3 size)
        {
            if (panel == null) return true;
            if (panel.IsOpen(mark.position)) return false;
            if (size.x < 0.06f) return true;
            Vector3 side = mark.right * (size.x * 0.32f), ahead = mark.forward * (size.z * 0.32f);
            int open = 0;
            if (panel.IsOpen(mark.position + side)) open++;
            if (panel.IsOpen(mark.position - side)) open++;
            if (panel.IsOpen(mark.position + ahead)) open++;
            if (panel.IsOpen(mark.position - ahead)) open++;
            return open < 2;
        }

        /// <summary>Ein Rinnsal beginnt an seinem Platz und reicht von dort nach unten.</summary>
        static bool Covered(PerforatedPanel panel, Transform run, float length) =>
            panel == null || !panel.IsOpen(run.position) && !panel.IsOpen(run.position - run.forward * (length * 0.5f)) && !panel.IsOpen(run.position - run.forward * length);

        /// <summary>Wie groß ein Fleck hier sein darf, ohne über eine Kante zu ragen. 0, wenn gar kein Platz ist.</summary>
        static float Room(in RaycastHit hit, Vector3 along, float width, float length)
        {
            var ahead = along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.Cross(hit.normal, Mathf.Abs(hit.normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var side = Vector3.Cross(hit.normal, ahead);
            for (float part = 1f; part > 0.15f; part *= 0.68f)
            {
                float w = width * part * 0.46f, l = length * part * 0.46f;
                if (Mathf.Max(w, l) < 0.02f) return part;
                if (Backed(hit, side * w) && Backed(hit, -side * w) && Backed(hit, ahead * l) && Backed(hit, -ahead * l)
                    && Backed(hit, (side * w + ahead * l) * 0.7f) && Backed(hit, (side * w - ahead * l) * 0.7f) && Backed(hit, (ahead * l - side * w) * 0.7f) && Backed(hit, (side * w + ahead * l) * -0.7f)) return part;
            }
            return 0f;
        }
    }
}
