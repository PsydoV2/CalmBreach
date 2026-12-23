using UnityEngine;

namespace CalmBreach
{
    /// <summary>Die Taste F: Tür leise öffnen, gehalten eintreten, Geiseln befreien, Einsatztafel lesen. Ohne etwas in Reichweite stößt der Schild zu.</summary>
    public sealed class Interaction : MonoBehaviour
    {
        const float Reach = 2f;
        const float BoardReach = 3f;
        const float HoldToKick = 0.24f;
        const float KickAt = 0.11f;
        const float KickTime = 0.42f;
        const int Mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        public Transform eye;
        public Arsenal arsenal;
        public PlayerMotor motor;
        [Tooltip("Bein, das beim Eintreten ins Bild kommt")] public Transform leg;

        Door door;
        Hostage hostage;
        MissionBoard board;
        Door kicked;
        bool wasHeld;
        bool spent;
        float heldFor;
        float kickClock = 10f;

        public Door Door => door;
        public Hostage Hostage => hostage;
        public MissionBoard Board => board;
        /// <summary>Fortschritt beim Befreien, sonst 0.</summary>
        public float Progress => hostage != null ? hostage.Progress : 0f;
        public string Hint => hostage != null ? "Halten: Geisel befreien" : board != null ? "Einsatz wählen" : door == null ? null : door.Open ? "Tür schließen" : "Tür öffnen, halten: eintreten";

        void Awake() => leg.gameObject.SetActive(false);

        /// <summary>Jeden Frame mit dem Zustand der Taste aufrufen.</summary>
        public void SetInput(bool held)
        {
            Find(held);
            if (held && !wasHeld)
            {
                heldFor = 0f;
                spent = false;
                if (board != null)
                {
                    spent = true;
                    Ui.Sound(s => s.uiTab);
                    Game.I.hud.MissionsOpen = true;
                }
                else if (hostage == null && door == null)
                {
                    spent = true;
                    arsenal.Current.Bash();
                }
                else if (hostage == null && !door.Open && motor.Sprinting) Kick();
            }
            if (held && !spent)
            {
                heldFor += Time.unscaledDeltaTime;
                if (hostage != null)
                {
                    hostage.Untie(Game.I.clock.PlayerDelta);
                    if (hostage.Free) spent = true;
                }
                else if (door != null && !door.Open && heldFor >= HoldToKick) Kick();
            }
            if (!held && wasHeld && !spent && door != null && hostage == null) door.Use(eye.forward);
            wasHeld = held;
        }

        void Kick()
        {
            spent = true;
            if (kickClock < KickTime) return;
            kicked = door;
            kickClock = 0f;
            leg.gameObject.SetActive(true);
            Game.I.sound.Play(Game.I.sounds.whoosh, Game.I.feel.volumeMechanics * 0.5f, 0.08f);
        }

        void Find(bool held)
        {
            // Beim Halten bleibt die Geisel ausgewählt, auch wenn der Blick kurz abschweift.
            if (hostage != null && (hostage.Free || !hostage.dummy.Alive || !InReach(hostage, held ? -0.2f : 0.55f))) hostage = null;
            var mission = Game.I.mission;
            if (hostage == null && mission != null)
                foreach (var candidate in mission.hostages)
                    if (!candidate.Free && candidate.dummy.Alive && InReach(candidate, 0.55f)) hostage = candidate;

            door = null;
            board = null;
            if (hostage != null || !Physics.Raycast(eye.position, eye.forward, out var hit, BoardReach, Mask, QueryTriggerInteraction.Ignore)) return;
            board = hit.collider.GetComponentInParent<MissionBoard>();
            if (hit.distance > Reach) return;
            var found = hit.collider.GetComponentInParent<Door>();
            if (found != null && !found.Breached) door = found;
        }

        bool InReach(Hostage candidate, float facing)
        {
            var way = Vector3.ProjectOnPlane(candidate.transform.position - eye.position, Vector3.up);
            var front = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            return way.magnitude < Reach && Vector3.Dot(way.normalized, front) > facing && Sight.Clear(eye.position, candidate.dummy.head.position + Vector3.up * 0.1f);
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
                if (kicked != null) kicked.Breach(Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized);
            }
            float push = Mathf.SmoothStep(0f, 1f, kickClock / KickAt) * (1f - Mathf.SmoothStep(0f, 1f, (kickClock - KickAt - 0.06f) / (KickTime - KickAt - 0.06f)));
            leg.localPosition = new Vector3(0.08f, Mathf.Lerp(-0.95f, -0.3f, push), Mathf.Lerp(0f, 0.58f, push));
            leg.localRotation = Quaternion.Euler(Mathf.Lerp(35f, -12f, push), 0f, 0f);
            if (kickClock >= KickTime) leg.gameObject.SetActive(false);
        }
    }
}
