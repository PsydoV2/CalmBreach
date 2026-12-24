using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Umgeworfen, aber am Leben: Die Figur kippt über die Füße, bleibt kurz liegen und rappelt sich über die Hocke wieder auf.
    /// Rechnet nur die Haltung aus, TargetDummy wendet sie an.
    /// </summary>
    public struct Tumble
    {
        const float FallTime = 0.5f, RiseTime = 1.5f, Flat = 84f;
        const float Leg = 0.88f, Ankle = 0.08f;

        Vector3 axis;
        float clock, lie;

        public bool Active { get; private set; }
        /// <summary>Dieses Bild aufgeschlagen.</summary>
        public bool Landed { get; private set; }
        /// <summary>So stark überlagert der Sturz die normale Haltung.</summary>
        public float Weight { get; private set; }
        public bool Down => Active && clock > FallTime && clock < FallTime + lie;
        /// <summary>Oberschenkel nach vorn in Grad, das Knie beugt doppelt so weit zurück.</summary>
        public float Bend { get; private set; }

        float tilt;

        /// <summary>direction in Koordinaten der Figur. Gibt zurück, wie lange es bis zum Stehen dauert.</summary>
        public float Begin(Vector3 direction, float seconds)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            if (Active && clock < FallTime + lie)
            {
                lie = Mathf.Max(lie, clock - FallTime + seconds);
                return FallTime + lie + RiseTime - clock;
            }
            axis = Vector3.Cross(Vector3.up, direction.normalized);
            clock = 0f;
            lie = seconds;
            Active = true;
            return FallTime + lie + RiseTime;
        }

        public void Step(float dt)
        {
            float before = clock;
            clock += dt;
            Landed = before < FallTime && clock >= FallTime;
            float fall = Mathf.Clamp01(clock / FallTime), rise = Mathf.Clamp01((clock - FallTime - lie) / RiseTime);
            // Fällt immer schneller, federt beim Aufschlag leicht nach.
            float settle = Mathf.Max(0f, clock - FallTime);
            tilt = Flat * fall * fall - 7f * Mathf.Sin(Mathf.Min(settle / 0.22f, 1f) * Mathf.PI) * (fall < 1f ? 0f : 1f);
            tilt *= 1f - Mathf.SmoothStep(0f, 1f, (rise - 0.08f) / 0.7f);
            Bend = 34f * Mathf.Sin(fall * Mathf.PI) + 10f * fall * (1f - rise) + 74f * Mathf.Sin(Mathf.SmoothStep(0f, 1f, rise) * Mathf.PI);
            Weight = Mathf.SmoothStep(0f, 1f, clock / 0.15f) * (1f - Mathf.SmoothStep(0f, 1f, (rise - 0.85f) / 0.15f));
            Active = rise < 1f;
        }

        /// <summary>Kippt das Becken um die Füße, die an ihrem Platz bleiben.</summary>
        public void Place(Transform pelvis, Vector3 rest)
        {
            var turn = Quaternion.AngleAxis(tilt, axis);
            float height = Ankle + Leg * Mathf.Cos(Bend * Mathf.Deg2Rad);
            var place = new Vector3(rest.x, 0.13f * Mathf.Sin(tilt * Mathf.Deg2Rad), rest.z) + turn * (Vector3.up * height);
            pelvis.localPosition = Vector3.Lerp(pelvis.localPosition, place, Weight);
            pelvis.localRotation = Quaternion.Slerp(Quaternion.identity, turn, Weight) * pelvis.localRotation;
        }
    }
}
