using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Klettern: Springen vor einer Fensterbank, einem Tresen oder einer niedrigen Mauer bringt den Spieler hinüber. Es geht nur dorthin,
    /// wo man auch stehen und weitergehen kann. Eine heile Scheibe geht dabei laut zu Bruch.
    /// </summary>
    public sealed partial class PlayerMotor
    {
        const float LowestEdge = 0.45f, HighestEdge = 1.3f, DeepestDrop = 1.9f;
        const float FarthestLanding = 1.75f, ClimbReach = 0.55f;
        const float ClimbRadius = 0.24f;

        readonly Collider[] around = new Collider[12];
        Vector3 climbFrom, climbTo;
        float climbTop, climbClock = 1f, climbTime = 1f;
        Stance climbStance;
        float climbCheck;
        bool climbable;

        /// <summary>Wie oft der Spieler schon über etwas geklettert ist.</summary>
        public int Climbs { get; private set; }
        /// <summary>Wie oft davon durch ein Fenster.</summary>
        public int WindowClimbs { get; private set; }

        /// <summary>Unterwegs über ein Hindernis: Waffe unten, keine Schritte.</summary>
        public bool Climbing => climbClock < 1f;

        /// <summary>Hier brächte Springen den Spieler hinüber. Für den Hinweis, deshalb nur ein paarmal je Sekunde geprüft.</summary>
        public bool CanClimb
        {
            get
            {
                if (Climbing || Held || !body.isGrounded) return climbable = false;
                if (Time.unscaledTime < climbCheck) return climbable;
                climbCheck = Time.unscaledTime + 0.12f;
                return climbable = FindClimb(out _, out _);
            }
        }

        /// <summary>Dasselbe, sofort geprüft.</summary>
        public bool CanClimbNow => FindClimb(out _, out _);

        bool FindClimb(out Vector3 landing, out float top)
        {
            landing = default;
            top = 0f;
            if (Game.I.mission == null || Stance == Stance.Liegend) return false;
            var feet = transform.position;
            var ahead = transform.forward;

            // Die Kante davor, auf Hüfthöhe gesucht
            float near = body.radius + ClimbReach;
            if (!Physics.SphereCast(feet + Vector3.up * (LowestEdge + 0.12f) - ahead * 0.1f, 0.1f, ahead, out var front, near + 0.1f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (Vector3.Dot(front.normal, -ahead) < 0.7f || front.collider.GetComponentInParent<Door>() != null) return false;
            float edge = Vector3.Dot(front.point - feet, ahead);

            // Oberkante knapp dahinter
            var above = feet + ahead * (edge + 0.07f) + Vector3.up * (HighestEdge + 0.25f);
            if (Blocked(above, 0.05f) || !Physics.SphereCast(above, 0.05f, Vector3.down, out var rim, HighestEdge + 0.25f - LowestEdge, Solid, QueryTriggerInteraction.Ignore)) return false;
            top = rim.point.y;
            if (top - feet.y < LowestEdge || top - feet.y > HighestEdge) return false;

            // Dahinter muss Boden sein, auf dem man gehen kann
            for (float far = edge + body.radius + 0.1f; far <= FarthestLanding; far += 0.12f)
            {
                var over = feet + ahead * far;
                over.y = top + ClimbRadius + 0.1f;
                if (!Physics.SphereCast(over, ClimbRadius, Vector3.down, out var ground, DeepestDrop + ClimbRadius, Solid, QueryTriggerInteraction.Ignore)) continue;
                if (ground.point.y > top - 0.3f || ground.normal.y < 0.8f) continue;
                var place = new Vector3(over.x, ground.point.y + 0.03f, over.z);
                if (!NavMesh.SamplePosition(place, out var walkable, 0.35f, NavMesh.AllAreas)) continue;
                place.x = walkable.position.x;
                place.z = walkable.position.z;
                if (Crowded(place + Vector3.up * 0.05f) || !WayOver(feet, place, top)) continue;
                landing = place;
                return true;
            }
            return false;
        }

        /// <summary>Geduckt über der Kante entlang: Nur Scheiben dürfen im Weg sein.</summary>
        bool WayOver(Vector3 from, Vector3 to, float top)
        {
            from.y = to.y = top + 0.04f;
            var way = to - from;
            int steps = Mathf.CeilToInt(way.magnitude / 0.2f);
            for (int i = 0; i <= steps; i++)
                if (Crowded(from + way * ((float)i / steps))) return false;
            return true;
        }

        bool Crowded(Vector3 feet)
        {
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * ClimbRadius, feet + Vector3.up * (BodyHeights[1] - ClimbRadius), ClimbRadius * 0.9f, around, Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!Pane(around[i])) return true;
            return false;
        }

        bool Blocked(Vector3 at, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(at, radius, around, Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!Pane(around[i])) return true;
            return false;
        }

        static bool Pane(Collider shape) => shape.TryGetComponent<Breakable>(out var pane) && pane.glass;

        /// <summary>false, wenn davor nichts zum Klettern ist.</summary>
        bool TryClimb()
        {
            if (Climbing || !body.isGrounded || !FindClimb(out climbTo, out climbTop)) return false;
            climbFrom = transform.position;
            climbStance = Stance;
            Climbs++;
            if (UnderLintel()) WindowClimbs++;
            Stance = Stance.Geduckt;
            climbClock = 0f;
            var flat = climbTo - climbFrom;
            flat.y = 0f;
            climbTime = 0.5f + 0.16f * flat.magnitude + 0.1f * Mathf.Max(0f, climbTop - climbTo.y - 1f);
            planar = steer = steerSpeed = Vector3.zero;
            vertical = lift = liftSpeed = 0f;
            Clear(flat.normalized);
            var sounds = Game.I.sounds;
            Game.I.sound.Play(sounds.stance, Game.I.feel.volumeMechanics * 0.8f, 0.08f);
            Game.I.sound.Play(sounds.stepGear, Game.I.feel.volumeSteps, 0.06f);
            Game.I.Noise(climbFrom + Vector3.up, 5f);
            return true;
        }

        /// <summary>Über einem Fenster liegt der Sturz, über einem Tresen oder einer Mauer ist frei bis zur Decke.</summary>
        bool UnderLintel()
        {
            const float lintel = 2.4f;
            for (int i = 1; i < 10; i++)
            {
                var at = Vector3.Lerp(climbFrom, climbTo, i * 0.1f);
                at.y = climbTop + 0.2f;
                if (Physics.Raycast(at, Vector3.up, out var above, climbFrom.y + lintel - at.y, Solid, QueryTriggerInteraction.Ignore) && !Pane(above.collider)) return true;
            }
            return false;
        }

        /// <summary>Drückt die Scheibe samt Sprossen aus dem Rahmen.</summary>
        void Clear(Vector3 direction)
        {
            var at = new Vector3(climbFrom.x, climbTop + 0.55f, climbFrom.z);
            var end = new Vector3(climbTo.x, at.y, climbTo.z);
            foreach (var shape in Physics.OverlapCapsule(at, end, 0.45f, Solid, QueryTriggerInteraction.Collide))
            {
                if (shape.TryGetComponent<Sash>(out var sash)) sash.Break(direction);
                if (!Pane(shape)) continue;
                shape.GetComponent<Breakable>().TakeHit(new HitInfo { Point = shape.bounds.center, Normal = -direction, Direction = direction, Damage = 1f });
            }
        }

        void Climb(float dt)
        {
            climbClock = Mathf.Min(1f, climbClock + dt / climbTime);
            float t = climbClock;
            var at = Vector3.Lerp(climbFrom, climbTo, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.9f, t)));
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.45f, t)), down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, t));
            at.y = Mathf.Lerp(Mathf.Lerp(climbFrom.y, climbTop + 0.03f, up), climbTo.y, down);
            transform.position = at;
            posture = Mathf.SmoothDamp(posture, 1f, ref postureSpeed, 0.08f, Mathf.Infinity, dt);
            body.height = Blend(BodyHeights);
            body.center = Vector3.up * (body.height * 0.5f);
            MoveWeight = gait = 0f;
            jump = false;
            if (Climbing) return;

            Physics.SyncTransforms();
            vertical = -2f;
            var flat = climbTo - climbFrom;
            flat.y = 0f;
            planar = flat.normalized * 1.2f; // der Schwung trägt noch einen halben Schritt
            Landed?.Invoke(Mathf.Clamp(3f * (climbTop - climbTo.y), 2f, 6f));
            Tread(1f);
            Game.I.Noise(climbTo + Vector3.up, 6f);
            if (climbStance == Stance.Stehend) TrySetStance(Stance.Stehend);
        }
    }
}
