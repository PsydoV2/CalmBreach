using UnityEngine;

namespace CalmBreach
{
    /// <summary>Türramme: ein Stoß öffnet jede Tür, bricht Trockenbau auf und wirft Gegner um.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class Ram : HeldItem
    {
        const float StrikeAt = 0.17f;

        // Ausholen aus der Hüfte, zustoßen, Rückprall abfangen
        static readonly Curve Swing = new Curve((0f, default), (0.085f, new Vector3(0.025f, -0.025f, -0.13f)), (StrikeAt, new Vector3(-0.12f, 0.1f, 0.34f)), (0.21f, new Vector3(-0.12f, 0.1f, 0.34f)),
            (0.36f, new Vector3(-0.07f, 0.03f, 0.08f)), (0.56f, new Vector3(0.008f, -0.02f, -0.03f)), (0.8f, default));
        static readonly Curve Tilt = new Curve((0f, default), (0.085f, new Vector3(-5f, 4f, -4f)), (StrikeAt, new Vector3(9f, 13f, 3f)), (0.21f, new Vector3(9f, 13f, 3f)), (0.36f, new Vector3(1f, 8f, 2f)), (0.56f, new Vector3(-2f, -1f, -1f)), (0.8f, default));

        public Transform eye;
        public HandMotion motion;
        public Vector3 restPosition = new Vector3(0.15f, -0.25f, 0.54f);
        public Vector3 restEuler = new Vector3(-9f, -13f, 0f);
        [Min(0.3f)] public float swingTime = 0.8f;
        public float range = 1.55f;

        float clock = 10f;
        float buffer;
        bool struck = true;

        public override float SpeedFactor => 0.92f;

        public override void SetTrigger(bool held, bool pressed)
        {
            if (pressed) buffer = 0.2f;
        }

        void OnDisable()
        {
            clock = 10f;
            struck = true;
            buffer = 0f;
        }

        void Update()
        {
            clock += Game.I.clock.PlayerDelta;
            buffer -= Time.unscaledDeltaTime;
            if (Ready && buffer > 0f && clock >= swingTime)
            {
                buffer = 0f;
                clock = 0f;
                struck = false;
                Game.I.sound.Play(Game.I.sounds.whoosh, Game.I.feel.volumeMechanics * 0.7f, 0.08f);
            }
            if (struck || clock < StrikeAt) return;
            struck = true;
            if (Melee.Strike(eye, range, 250f, 1.5f, 0.24f)) motion.Nudge(new Vector3(0f, 0.004f, -0.035f), new Vector3(-3f, 0f, 1.5f));
        }

        void LateUpdate()
        {
            var position = restPosition + Swing.At(clock) + motion.Bob * 1.4f + new Vector3(0f, -0.05f, 0f) * motion.Run;
            var euler = restEuler + Tilt.At(clock) + motion.Sway * 1.2f + new Vector3(10f, 0f, 0f) * motion.Run;
            motion.Place(this, position, Quaternion.Euler(euler));
        }
    }
}
