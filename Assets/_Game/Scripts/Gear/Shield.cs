using UnityEngine;

namespace CalmBreach
{
    /// <summary>Schutzschild in der linken Hand, die Pistole bleibt in der rechten einsatzbereit. F stößt mit dem Schild zu.</summary>
    [DefaultExecutionOrder(55)]
    public sealed class Shield : HeldItem
    {
        const float BashTime = 0.6f;
        const float StrikeAt = 0.12f;

        static readonly Curve Push = new Curve((0f, default), (0.045f, new Vector3(-0.012f, -0.01f, -0.05f)), (StrikeAt, new Vector3(0.1f, 0.05f, 0.25f)), (0.16f, new Vector3(0.1f, 0.05f, 0.25f)), (0.34f, new Vector3(0.02f, 0f, 0.02f)), (0.5f, default));
        static readonly Curve PushTurn = new Curve((0f, default), (0.045f, new Vector3(4f, -4f, 0f)), (StrikeAt, new Vector3(-9f, 5f, 0f)), (0.16f, new Vector3(-9f, 5f, 0f)), (0.34f, new Vector3(1f, 0f, 0f)), (0.5f, default));

        public Weapon pistol;
        public GameObject pistolLeftHand;
        public Transform eye;
        public HandMotion motion;
        public Vector3 restPosition = new Vector3(-0.31f, -0.17f, 0.58f);
        public Vector3 aimPosition = new Vector3(-0.37f, -0.2f, 0.58f);

        float clock = 10f;
        float lowered, loweredSpeed;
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
        public override void SetCant(bool held) => pistol.SetCant(held);
        public override float Raised => pistol.Raised;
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
            if (!visible)
            {
                pistol.HiddenHand = null;
                pistol.view.LeftAway = 0f;
            }
            clock = 10f;
            struck = true;
        }

        void Update()
        {
            clock += Game.I.clock.PlayerDelta;
            if (struck || clock < StrikeAt) return;
            struck = true;
            if (Melee.Strike(eye, 1.35f, 60f, 1.2f, 0f)) motion.Nudge(new Vector3(0f, 0f, -0.025f), new Vector3(-2f, 0f, 1f));
        }

        void LateUpdate()
        {
            // Zum Nachladen sinkt der Schild, weil die linke Hand gebraucht wird.
            float dt = Game.I.clock.PlayerDelta;
            if (dt > 0f) lowered = Mathf.Clamp01(Mathf.SmoothDamp(lowered, pistol.Reloading ? 1f : 0f, ref loweredSpeed, 0.07f, Mathf.Infinity, dt));
            pistol.HiddenHand = lowered < 0.04f ? pistolLeftHand : null;
            pistol.view.LeftAway = 1f - lowered;

            float aim = Mathf.SmoothStep(0f, 1f, pistol.AimBlend);
            var position = Vector3.Lerp(restPosition, aimPosition, aim) + Push.At(clock)
                + new Vector3(-0.1f, -0.45f, 0f) * lowered + motion.Bob * 1.2f + new Vector3(-0.05f, -0.06f, 0f) * motion.Run;
            motion.Place(this, position, Quaternion.Euler(motion.Sway * 0.8f + new Vector3(0f, 6f, 0f) + PushTurn.At(clock) + new Vector3(10f, 0f, 12f) * lowered));
        }
    }
}
