using UnityEngine;

namespace CalmBreach
{
    /// <summary>Schutzschild in der linken Hand, die Pistole bleibt in der rechten einsatzbereit. F stößt mit dem Schild zu.</summary>
    [DefaultExecutionOrder(55)]
    public sealed class Shield : HeldItem
    {
        const float BashTime = 0.6f;
        const float StrikeAt = 0.12f;

        public Weapon pistol;
        public GameObject pistolLeftHand;
        public Transform eye;
        public HandMotion motion;
        public Vector3 restPosition = new Vector3(-0.31f, -0.17f, 0.58f);
        public Vector3 aimPosition = new Vector3(-0.37f, -0.2f, 0.58f);

        float clock = 10f;
        float lowered;
        bool struck = true;

        public override Weapon Gun => pistol;
        public override float AimBlend => pistol.AimBlend;
        public override float Zoom => pistol.Zoom;
        public override float SpeedFactor => 0.82f;

        public override bool Ready
        {
            get => pistol.Ready;
            set => pistol.Ready = value;
        }

        public override void SetTrigger(bool held, bool pressed) => pistol.SetTrigger(held, pressed);
        public override void SetAim(bool held) => pistol.SetAim(held);
        public override void Reload() => pistol.Reload();

        public override void Bash()
        {
            if (!Ready || clock < BashTime || pistol.Reloading) return;
            clock = 0f;
            struck = false;
            Game.I.sound.Play(Game.I.sounds.whoosh, Game.I.feel.volumeMechanics * 0.6f, 0.08f);
        }

        public override void Show(bool visible)
        {
            base.Show(visible);
            pistol.Show(visible && !motion.Inspecting);
            if (!visible) pistol.HiddenHand = null;
            clock = 10f;
            struck = true;
        }

        void Update()
        {
            clock += Game.I.clock.PlayerDelta;
            if (struck || clock < StrikeAt) return;
            struck = true;
            Melee.Strike(eye, 1.35f, 60f, 1.2f, 0f);
        }

        void LateUpdate()
        {
            // Zum Nachladen sinkt der Schild, weil die linke Hand gebraucht wird.
            lowered = Mathf.MoveTowards(lowered, pistol.Reloading ? 1f : 0f, Game.I.clock.PlayerDelta / 0.18f);
            pistol.HiddenHand = lowered < 0.5f ? pistolLeftHand : null;

            float push = Mathf.SmoothStep(0f, 1f, clock / StrikeAt) * (1f - Mathf.SmoothStep(0f, 1f, (clock - StrikeAt - 0.04f) / 0.3f));
            float aim = Mathf.SmoothStep(0f, 1f, pistol.AimBlend);
            var position = Vector3.Lerp(restPosition, aimPosition, aim) + new Vector3(0.1f, 0.05f, 0.25f) * push
                + new Vector3(-0.1f, -0.45f, 0f) * Mathf.SmoothStep(0f, 1f, lowered) + motion.Bob * 1.2f + new Vector3(-0.05f, -0.06f, 0f) * motion.Run;
            motion.Place(this, position, Quaternion.Euler(motion.Sway * 0.8f + new Vector3(0f, 6f, 0f)));
        }
    }
}
