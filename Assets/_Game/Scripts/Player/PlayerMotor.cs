using UnityEngine;

namespace CalmBreach
{
    public enum Stance { Stehend, Geduckt, Liegend }

    /// <summary>Laufen, Sprinten, Springen, Ducken, Hinlegen, Schleichen und die Schrittphase für Gangbewegung und Schrittgeräusche.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float Acceleration = 48f;
        const float Gravity = 19f;
        const float JumpSpeed = 5.6f;

        // Je Haltung: stehend, geduckt, liegend
        static readonly float[] BodyHeights = { 1.8f, 1.15f, 0.64f };
        static readonly float[] EyeHeights = { 1.68f, 1.02f, 0.36f };
        static readonly float[] StepLengths = { 1.9f, 1.4f, 0.9f };
        static readonly float[] StepLoudness = { 0.6f, 0.35f, 0.25f };

        public Arsenal arsenal;

        CharacterController body;
        Vector2 move;
        bool sprint;
        bool jump;
        Vector3 planar;
        float vertical;
        float posture; // gleitet zwischen den Haltungen: 0 stehend, 1 geduckt, 2 liegend
        int lastStep;

        /// <summary>Hängt am Seil: Ein anderes Skript führt den Spieler, die eigenen Beine ruhen.</summary>
        public bool Held
        {
            get => !enabled;
            set
            {
                enabled = body.enabled = !value;
                planar = Vector3.zero;
                vertical = 0f;
            }
        }

        public Stance Stance { get; private set; }
        public bool Sneaking { get; private set; }
        /// <summary>Läuft pro Schritt um 1 weiter.</summary>
        public float StepPhase { get; private set; }
        /// <summary>0 = steht, 1 = Gehtempo oder schneller.</summary>
        public float MoveWeight { get; private set; }
        /// <summary>Wie laut die Schritte sind, 0 bis 1. Daran hören Gegner den Spieler.</summary>
        public float Loudness => Sneaking ? 0.1f : Sprinting ? 0.85f : Blend(StepLoudness);
        public bool Sprinting => sprint && Stance == Stance.Stehend && body.isGrounded && planar.sqrMagnitude > 4f;
        public Vector3 Velocity => body.velocity;
        public float EyeHeight => Blend(EyeHeights);
        /// <summary>0 = nicht liegend, 1 = ganz am Boden.</summary>
        public float ProneBlend => Mathf.Clamp01(posture - 1f);
        public float RecoilFactor
        {
            get
            {
                var feel = Game.I.feel;
                return posture <= 1f ? Mathf.Lerp(1f, feel.crouchRecoil, posture) : Mathf.Lerp(feel.crouchRecoil, feel.proneRecoil, posture - 1f);
            }
        }

        void Awake() => body = GetComponent<CharacterController>();

        public void SetInput(Vector2 moveInput, bool sprintHeld, bool sneakHeld, bool jumpPressed)
        {
            move = Vector2.ClampMagnitude(moveInput, 1f);
            Sneaking = sneakHeld;
            // Sprinten und Springen richten den Spieler zuerst auf.
            if ((sprintHeld || jumpPressed) && Stance != Stance.Stehend)
            {
                TrySetStance(Stance.Stehend);
                jumpPressed = false;
            }
            sprint = sprintHeld && Stance == Stance.Stehend;
            jump |= jumpPressed;
        }

        public void Toggle(Stance wanted) => TrySetStance(Stance == wanted ? Stance.Stehend : wanted);

        /// <summary>Wechselt die Haltung. Zum Aufrichten muss über dem Kopf Platz sein.</summary>
        public bool TrySetStance(Stance wanted)
        {
            if (wanted == Stance) return true;
            if (wanted < Stance && !HasRoom(BodyHeights[(int)wanted])) return false;
            Stance = wanted;
            Game.I.sound.Play(Game.I.sounds.stance, Game.I.feel.volumeMechanics * (Sneaking ? 0.25f : 0.5f), 0.08f);
            return true;
        }

        bool HasRoom(float height)
        {
            const int mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));
            float radius = body.radius * 0.9f;
            var feet = transform.position;
            return !Physics.CheckCapsule(feet + Vector3.up * (body.height - radius), feet + Vector3.up * (height - radius), radius, mask, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;

            posture = Mathf.MoveTowards(posture, (int)Stance, dt / Mathf.Max(0.02f, feel.stanceTime));
            body.height = Blend(BodyHeights);
            body.center = Vector3.up * (body.height * 0.5f);
            body.stepOffset = Mathf.Lerp(0.35f, 0.15f, ProneBlend);

            float speed = posture <= 1f ? Mathf.Lerp(feel.walkSpeed, feel.crouchSpeed, posture) : Mathf.Lerp(feel.crouchSpeed, feel.proneSpeed, posture - 1f);
            if (sprint) speed = feel.sprintSpeed;
            else if (Sneaking) speed = Mathf.Min(speed, feel.sneakSpeed);
            speed *= arsenal.SpeedFactor;

            var wish = (transform.right * move.x + transform.forward * move.y) * speed;
            planar = Vector3.MoveTowards(planar, wish, Acceleration * dt);

            if (body.isGrounded) vertical = jump ? JumpSpeed : -2f;
            else vertical -= Gravity * dt;
            jump = false;

            float falling = -vertical;
            bool airborne = !body.isGrounded;
            // Treppab am Boden bleiben, statt von Stufe zu Stufe zu fallen
            float cling = body.isGrounded && vertical < 0f ? planar.magnitude : 0f;
            body.Move((planar + Vector3.up * (vertical - cling)) * dt);
            if (airborne && body.isGrounded && falling > 2.5f)
                Game.I.sound.Play(Game.I.sounds.land, feel.volumeMechanics * Mathf.Clamp(falling / 9f, 0.3f, 1f), 0.05f, null, 0.8f);

            float pace = body.isGrounded ? planar.magnitude : 0f;
            MoveWeight = Mathf.MoveTowards(MoveWeight, Mathf.Clamp01(pace / feel.walkSpeed), 6f * dt);
            StepPhase += pace * dt / Blend(StepLengths);
            if ((int)StepPhase == lastStep) return;
            lastStep = (int)StepPhase;
            Game.I.sound.Play(StepSound(transform.position), feel.volumeMechanics * 0.8f * Loudness, 0.05f, null, 0.8f);
            Game.I.Noise(transform.position, Loudness * 9f);
        }

        /// <summary>Der Schritt klingt nach dem Boden, auf dem er landet.</summary>
        public static AudioClip[] StepSound(Vector3 feet)
        {
            var sounds = Game.I.sounds;
            const int mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));
            if (!Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var ground, 0.8f, mask, QueryTriggerInteraction.Ignore)) return sounds.stepConcrete;
            return Surface.Of(ground.collider) switch
            {
                SurfaceKind.Teppich => sounds.stepCarpet,
                SurfaceKind.Holz => sounds.stepWood,
                _ => sounds.stepConcrete
            };
        }

        /// <summary>Wert der aktuellen Haltung, weich überblendet.</summary>
        float Blend(float[] values)
        {
            int from = Mathf.Min((int)posture, values.Length - 2);
            return Mathf.Lerp(values[from], values[from + 1], Mathf.SmoothStep(0f, 1f, posture - from));
        }
    }
}
