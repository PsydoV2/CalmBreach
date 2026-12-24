using UnityEngine;

namespace CalmBreach
{
    /// <summary>Stromkasten an der Außenwand. Mit gehaltenem F legt man den Hebel um: Im ganzen Haus geht das Licht aus und beim nächsten Mal wieder an.</summary>
    public sealed class FuseBox : Usable
    {
        public const float SwitchTime = 0.9f;
        const float UpAngle = -52f, DownAngle = 52f;

        [Tooltip("Dreht sich um X")] public Transform lever;
        [Tooltip("Leuchtet, solange Strom da ist")] public Renderer signal;
        public Material on, off;

        float held, lastTouch = -10f;
        bool wait;
        float angle = UpAngle, speed;
        bool shown = true;

        static Mission Mission => Game.I.mission;

        public override bool Ready => Mission != null && Mission.sky.Time != Daytime.Nacht && !Daily.Ruled(Rule.Stromausfall);
        public override string UseHint => Mission.sky.Power ? "Halten: Strom abschalten" : "Halten: Strom einschalten";
        public override Vector3 UsePoint => signal.transform.position;
        public override float Facing => 0.8f;
        public override float Progress => wait ? 0f : held / SwitchTime;

        public override void Use(float seconds)
        {
            lastTouch = Time.unscaledTime;
            if (wait) return;
            held += seconds;
            Game.I.look.arsenal.hands.Touch(lever.position, 0.1f);
            if (held < SwitchTime) return;
            held = 0f;
            wait = true; // erst wieder nach dem Loslassen
            bool power = !Mission.sky.Power;
            var game = Game.I;
            game.sound.Play(power ? game.sounds.powerOn : game.sounds.powerOff, game.feel.volumeMechanics * 1.2f, 0.02f, lever.position, 0.6f);
            game.look.arsenal.hands.Nudge(new Vector3(0f, -0.03f, 0.01f), new Vector3(5f, 0f, 0f));
            Mission.Switch(power);
        }

        void Update()
        {
            if (Time.unscaledTime > lastTouch + 0.15f)
            {
                wait = false;
                held = Mathf.MoveTowards(held, 0f, Time.deltaTime * 2f);
            }
            if (Mission == null) return;
            bool power = Mission.sky.Power;
            // Unter der Hand gibt der Hebel schon etwas nach.
            float goal = Mathf.Lerp(power ? UpAngle : DownAngle, power ? DownAngle : UpAngle, 0.25f * Progress);
            angle = Mathf.SmoothDamp(angle, goal, ref speed, 0.05f);
            lever.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (shown == power) return;
            shown = power;
            signal.sharedMaterial = power ? on : off;
        }
    }
}
