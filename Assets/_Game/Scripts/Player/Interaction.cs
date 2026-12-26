using UnityEngine;

namespace CalmBreach
{
    /// <summary>Die Taste F: Tür leise öffnen, gehalten eintreten, Geiseln befreien und anderes benutzen (Usable), Einsatztafel lesen, an die Werkbank gehen. Ohne etwas in Reichweite stößt der Schild zu.</summary>
    public sealed class Interaction : MonoBehaviour
    {
        const float Reach = 2f;
        const float StationReach = 3f;
        const float HoldToKick = 0.24f;
        const float KickAt = 0.11f;
        const float KickTime = 0.42f;
        const int Mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        public Transform eye;
        public Arsenal arsenal;
        public PlayerMotor motor;
        public DoorCamera doorCamera;
        [Tooltip("Bein, das beim Eintreten ins Bild kommt")] public Transform leg;

        Door door;
        Usable thing;
        Station station;
        Door kicked;
        Vector3 touched;
        bool wasHeld;
        bool spent;
        float heldFor;
        float kickClock = 10f;

        public Door Door => door;
        /// <summary>Geisel, Beweis und Ähnliches, das gerade in Reichweite ist.</summary>
        public Usable Thing => thing;
        public Hostage Hostage => thing as Hostage;
        /// <summary>Einsatztafel oder Werkbank, vor der man gerade steht.</summary>
        public Station Station => station;
        /// <summary>Fortschritt beim Halten, sonst 0.</summary>
        public float Progress => thing != null ? thing.Progress : 0f;
        public string Hint => thing != null ? thing.UseHint : station != null ? station.UseHint : door == null ? null : door.Open ? "Tür schließen" : "Tür öffnen, halten: eintreten";

        void Awake() => leg.gameObject.SetActive(false);

        /// <summary>Jeden Frame mit dem Zustand der Taste aufrufen.</summary>
        public void SetInput(bool held)
        {
            Find(held);
            if (held && !wasHeld)
            {
                heldFor = 0f;
                spent = false;
                if (station != null)
                {
                    spent = true;
                    arsenal.hands.Touch(touched, 0.2f);
                    Ui.Sound(s => s.uiTab);
                    station.Open();
                }
                else if (thing == null && door == null)
                {
                    spent = true;
                    arsenal.Current.Bash();
                }
                else if (thing == null && !door.Open && motor.Sprinting) Kick();
            }
            if (held && !spent)
            {
                heldFor += Time.unscaledDeltaTime;
                if (thing != null)
                {
                    arsenal.hands.Touch(thing.UsePoint, 0.1f);
                    thing.Use(Game.I.clock.PlayerDelta);
                    if (!thing.Ready) spent = true;
                }
                else if (door != null && !door.Open && heldFor >= HoldToKick) Kick();
            }
            if (!held && wasHeld && !spent && door != null && thing == null)
            {
                arsenal.hands.Touch(touched, 0.24f);
                door.Use(eye.forward);
            }
            wasHeld = held;
        }

        void Kick()
        {
            spent = true;
            if (kickClock < KickTime) return;
            kicked = door;
            kickClock = 0f;
            leg.gameObject.SetActive(true);
            arsenal.hands.Nudge(new Vector3(0f, 0.012f, -0.035f), new Vector3(-5f, 0f, 3f)); // die Arme gehen zum Körper
            Game.I.sound.Play(Game.I.sounds.whoosh, Game.I.feel.volumeMechanics * 0.5f, 0.08f);
        }

        void Find(bool held)
        {
            // Beim Halten bleibt die Auswahl, auch wenn der Blick kurz abschweift.
            if (thing != null && (!thing.isActiveAndEnabled || !thing.Ready || !InReach(thing, held ? -0.2f : thing.Facing, out _))) thing = null;
            if (thing == null)
            {
                float best = 0f;
                foreach (var candidate in Usable.All)
                    if (candidate.Ready && InReach(candidate, candidate.Facing, out float facing) && facing > best) { thing = candidate; best = facing; }
            }

            door = null;
            station = null;
            if (thing != null || !Physics.Raycast(eye.position, eye.forward, out var hit, StationReach, Mask, QueryTriggerInteraction.Ignore)) return;
            touched = hit.point;
            station = hit.collider.GetComponentInParent<Station>();
            if (hit.distance > Reach) return;
            var found = hit.collider.GetComponentInParent<Door>();
            if (found != null && !found.Breached) door = found;
        }

        bool InReach(Usable candidate, float least, out float facing)
        {
            var way = Vector3.ProjectOnPlane(candidate.UsePoint - eye.position, Vector3.up);
            var front = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            facing = Vector3.Dot(way.normalized, front);
            return way.magnitude < Reach && Mathf.Abs(candidate.UsePoint.y - eye.position.y) < Reach && facing > least && Sight.Reachable(eye.position, candidate.UsePoint);
        }

        void Update()
        {
            if (kickClock >= KickTime) return;
            float before = kickClock;
            kickClock += Game.I.clock.PlayerDelta;
            if (before < KickAt && kickClock >= KickAt)
            {
                Game.I.sound.Play(Game.I.sounds.kick, Game.I.feel.volumeMechanics, 0.05f);
                Game.I.look.Shake(0.4f);
                arsenal.hands.Nudge(new Vector3(0f, -0.02f, 0.02f), new Vector3(6f, 0f, -3f));
                if (kicked != null) kicked.Breach(Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized);
            }
            float push = Mathf.SmoothStep(0f, 1f, kickClock / KickAt) * (1f - Mathf.SmoothStep(0f, 1f, (kickClock - KickAt - 0.06f) / (KickTime - KickAt - 0.06f)));
            leg.localPosition = new Vector3(0.08f, Mathf.Lerp(-0.95f, -0.3f, push), Mathf.Lerp(0f, 0.58f, push));
            leg.localRotation = Quaternion.Euler(Mathf.Lerp(35f, -12f, push), 0f, 0f);
            if (kickClock >= KickTime) leg.gameObject.SetActive(false);
        }
    }
}
