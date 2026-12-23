using UnityEngine;

namespace CalmBreach
{
    /// <summary>Türramme: ein Stoß öffnet jede Tür, bricht Trockenbau auf und wirft Gegner um.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class Ram : HeldItem
    {
        const float StrikeAt = 0.17f;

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
            Melee.Strike(eye, range, 250f, 1.5f, 0.24f);
        }

        void LateUpdate()
        {
            // Kurz ausholen, zustoßen, ruhig zurück.
            float pull = Mathf.SmoothStep(0f, 1f, clock / 0.09f) * (1f - Mathf.SmoothStep(0f, 1f, (clock - 0.09f) / 0.08f));
            float push = Mathf.SmoothStep(0f, 1f, (clock - 0.09f) / (StrikeAt - 0.09f)) * (1f - Mathf.SmoothStep(0f, 1f, (clock - StrikeAt - 0.05f) / 0.4f));
            var position = restPosition + new Vector3(0f, 0f, -0.12f) * pull + new Vector3(-0.12f, 0.1f, 0.34f) * push + motion.Bob * 1.4f + new Vector3(0f, -0.05f, 0f) * motion.Run;
            var euler = restEuler * (1f - push) + motion.Sway * 1.2f + new Vector3(10f, 0f, 0f) * motion.Run;
            motion.Place(this, position, Quaternion.Euler(euler));
        }
    }
}
