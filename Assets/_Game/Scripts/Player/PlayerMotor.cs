using UnityEngine;

namespace CalmBreach
{
    public enum Stance { Stehend, Geduckt, Liegend }

    /// <summary>Laufen, Sprinten, Springen, Ducken, Hinlegen, Schleichen und die Schrittphase für Gangbewegung und Schrittgeräusche.</summary>
    [DefaultExecutionOrder(-95)] // nach der Eingabe, vor dem Blick: sonst hinkt die Kamera ein Bild hinterher
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class PlayerMotor : MonoBehaviour
    {
        const float AirTime = 0.25f;
        const int Solid = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << Layers.Ajar) | (1 << 2));
        const float Gravity = 19f;
        const float JumpSpeed = 5.6f;

        // Je Haltung: stehend, geduckt, liegend
        static readonly float[] BodyHeights = { 1.62f, 1.1f, 0.64f }; // samt Stufenhöhe muss der Kopf unter jeden Türsturz (2,1 m) passen
        static readonly float[] EyeHeights = { 1.68f, 1.02f, 0.36f };
        static readonly float[] StepLengths = { 1.4f, 1.1f, 0.7f };
        static readonly float[] StepLoudness = { 0.6f, 0.35f, 0.25f };

        public Arsenal arsenal;

        CharacterController body;
        Vector2 move;
        bool sprint;
        bool jump;
        Vector3 planar;
        Vector3 steer, steerSpeed; // Kantenhilfe
        float vertical;
        float posture; // gleitet zwischen den Haltungen: 0 stehend, 1 geduckt, 2 liegend
        float postureSpeed;
        float lift, liftSpeed;
        float gait; // geglättetes Tempo für den Gang
        int lastStep;
        bool walking, left;

        /// <summary>Hängt am Seil: Ein anderes Skript führt den Spieler, die eigenen Beine ruhen.</summary>
        public bool Held
        {
            get => !enabled;
            set
            {
                enabled = body.enabled = !value;
                planar = steer = steerSpeed = Vector3.zero;
                vertical = lift = liftSpeed = 0f;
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
        public bool Sprinting => sprint && Stance == Stance.Stehend && body.isGrounded && planar.sqrMagnitude > 4f && gait > 1.2f;
        public Vector3 Velocity => body.velocity;
        /// <summary>Gewolltes Tempo in Blickrichtung des Körpers, weich und ohne Zittern an Kanten.</summary>
        public Vector3 LocalVelocity => transform.InverseTransformDirection(planar);
        /// <summary>Gleicht Stufen aus: So weit liegt der Blick noch unter (oder über) der Augenhöhe.</summary>
        public float EyeLift => lift;
        /// <summary>Aufgekommen, mit der Fallgeschwindigkeit in m/s.</summary>
        public event System.Action<float> Landed;
        public event System.Action Jumped;
        public float EyeHeight => Blend(EyeHeights);
        /// <summary>0 = nicht liegend, 1 = ganz am Boden.</summary>
        public float ProneBlend => Mathf.Clamp01(posture - 1f);
        /// <summary>0 = aufrecht, 1 = geduckt oder tiefer.</summary>
        public float CrouchBlend => Mathf.Clamp01(posture);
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
            if (Climbing) return;
            // Sprinten und Springen richten den Spieler zuerst auf.
            if ((sprintHeld || jumpPressed) && Stance != Stance.Stehend)
            {
                // Aus der Hocke geht es über eine Kante, ohne vorher aufzustehen.
                if (jumpPressed && FindClimb(out _, out _)) jump = true;
                else TrySetStance(Stance.Stehend);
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
            if (Climbing) return false;
            if (wanted < Stance && !HasRoom(BodyHeights[(int)wanted])) return false;
            Stance = wanted;
            Game.I.sound.Play(Game.I.sounds.stance, Game.I.feel.volumeMechanics * (Sneaking ? 0.25f : 0.5f), 0.08f);
            return true;
        }

        bool HasRoom(float height)
        {
            float radius = body.radius * 0.9f;
            var feet = transform.position;
            return !Physics.CheckCapsule(feet + Vector3.up * (body.height - radius), feet + Vector3.up * (height - radius), radius, Solid, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;

            if (dt <= 0f) return;
            if (Climbing)
            {
                Climb(dt);
                return;
            }
            if (jump && TryClimb())
            {
                jump = false;
                return;
            }

            posture = Mathf.SmoothDamp(posture, (int)Stance, ref postureSpeed, Mathf.Max(0.02f, feel.stanceTime) * 0.4f, Mathf.Infinity, dt);
            if (Mathf.Abs(posture - (int)Stance) < 0.002f) posture = (int)Stance;
            body.height = Blend(BodyHeights);
            body.center = Vector3.up * (body.height * 0.5f);
            body.stepOffset = Mathf.Lerp(0.27f, 0.15f, ProneBlend);

            float speed = posture <= 1f ? Mathf.Lerp(feel.walkSpeed, feel.crouchSpeed, posture) : Mathf.Lerp(feel.crouchSpeed, feel.proneSpeed, posture - 1f);
            if (sprint) speed = feel.sprintSpeed;
            else if (Sneaking) speed = Mathf.Min(speed, feel.sneakSpeed);
            speed *= arsenal.SpeedFactor;

            var wish = (transform.right * move.x + transform.forward * move.y) * speed;
            // Sofort spürbarer Antritt, danach weich ins Tempo und weich zum Stehen
            float ease = !body.isGrounded ? AirTime : wish.sqrMagnitude > 0.01f ? feel.startTime : feel.stopTime;
            planar = Vector3.Lerp(planar, wish, 1f - Mathf.Exp(-dt / Mathf.Max(0.005f, ease)));
            if (planar.sqrMagnitude < 1e-4f) planar = Vector3.zero;

            if (body.isGrounded && jump) Jumped?.Invoke();
            if (body.isGrounded) vertical = jump ? JumpSpeed : -2f;
            else vertical -= Gravity * dt;
            jump = false;

            float falling = -vertical;
            bool airborne = !body.isGrounded;
            // Treppab am Boden bleiben, statt von Stufe zu Stufe zu fallen
            float cling = body.isGrounded && vertical < 0f ? planar.magnitude : 0f;
            steer = Vector3.SmoothDamp(steer, AroundEdge(feel.edgeHelp), ref steerSpeed, 0.05f, Mathf.Infinity, dt);
            var from = transform.position;
            body.Move((planar + steer + Vector3.up * (vertical - cling)) * dt);
            var moved = transform.position - from;

            // Stufen und Schwellen hebt der Körper sprunghaft, der Blick gleitet hinterher.
            if (vertical <= 0f && vertical > -3f) lift = Mathf.Clamp(lift - moved.y, -0.4f, 0.4f);
            lift = feel.stepSmoothing > 0.005f ? Mathf.SmoothDamp(lift, 0f, ref liftSpeed, feel.stepSmoothing, Mathf.Infinity, dt) : 0f;

            if (airborne && body.isGrounded && falling > 2.5f) Landed?.Invoke(falling);
            if (airborne && body.isGrounded && falling > 2.5f)
                Game.I.sound.Play(Game.I.sounds.land, feel.volumeMechanics * Mathf.Clamp(falling / 9f, 0.3f, 1f), 0.05f, null, 0.8f);

            // Vor einer Wand geht niemand auf der Stelle weiter.
            moved.y = 0f;
            float pace = body.isGrounded ? Mathf.Min(planar.magnitude, moved.magnitude / dt) : 0f;
            gait = Mathf.Lerp(gait, pace, 1f - Mathf.Exp(-14f * dt));
            MoveWeight = Mathf.Lerp(MoveWeight, Mathf.Clamp01(gait / feel.walkSpeed), 1f - Mathf.Exp(-14f * dt));
            float stride = Blend(StepLengths) * Mathf.Lerp(1f, 1.22f, Mathf.InverseLerp(feel.walkSpeed, feel.sprintSpeed, gait));
            // Aus dem Stand setzt der erste Fuß bald auf, beim Anhalten kommt der zweite leise nach.
            if (gait > 0.35f && !walking)
            {
                walking = true;
                if (MoveWeight < 0.2f) StepPhase = Mathf.Floor(StepPhase) + 0.6f;
            }
            else if (gait < 0.3f && walking)
            {
                walking = false;
                if (body.isGrounded && StepPhase - lastStep > 0.25f) Tread(0.4f);
            }
            StepPhase += gait * dt / stride;
            if ((int)StepPhase == lastStep) return;
            lastStep = (int)StepPhase;
            Tread(1f);
            // Auf Brusthöhe, sonst schluckt jedes Möbelstück den Schall.
            Game.I.Noise(transform.position + Vector3.up, Loudness * 11f);
        }

        /// <summary>Ein Fuß setzt auf: Tritt nach Boden, dazu der Stoff der Ausrüstung. Links und rechts liegen leicht versetzt.</summary>
        void Tread(float force)
        {
            var feel = Game.I.feel;
            left = !left;
            float effort = Mathf.InverseLerp(feel.walkSpeed * 0.8f, feel.sprintSpeed, gait);
            float volume = feel.volumeSteps * Mathf.Sqrt(Loudness) * force;
            Game.I.sound.Step(StepSound(transform.position), volume, left ? -0.14f : 0.14f, 1f - 0.05f * effort);
            Game.I.sound.Step(Game.I.sounds.stepGear, volume * Mathf.Lerp(0.3f, 0.9f, effort), left ? 0.1f : -0.1f, 1f);
        }

        /// <summary>Wer knapp an einem Türrahmen oder einer Ecke hängen bliebe, gleitet seitlich daran vorbei. Liefert das nötige Tempo zur Seite.</summary>
        Vector3 AroundEdge(float reach)
        {
            float speed = planar.magnitude;
            if (reach <= 0f || speed < 0.8f || !body.isGrounded) return Vector3.zero;
            var ahead = planar / speed;
            float look = Mathf.Clamp(speed * 0.14f, 0.25f, 0.8f);
            if (Free(Vector3.zero, ahead, look)) return Vector3.zero;

            var right = Vector3.Cross(Vector3.up, ahead);
            const int tries = 4;
            for (int i = 1; i <= tries; i++)
                foreach (float side in Sides)
                {
                    float shift = reach * i / tries;
                    if (Free(right * (side * shift), ahead, look + 0.3f)) return right * (side * Mathf.Min(speed * 0.6f, shift / 0.09f));
                }
            return Vector3.zero;
        }

        static readonly float[] Sides = { -1f, 1f };

        /// <summary>Passt der Körper von hier aus um offset versetzt ein Stück voran? Stufen zählen nicht als Hindernis.</summary>
        bool Free(Vector3 offset, Vector3 direction, float distance)
        {
            float radius = body.radius + 0.01f;
            var feet = transform.position + offset;
            var low = feet + Vector3.up * Mathf.Min(body.stepOffset + radius + 0.03f, body.height * 0.5f);
            var high = feet + Vector3.up * Mathf.Max(body.height - radius, body.height * 0.5f);
            return !Physics.CheckCapsule(low, high, radius - 0.02f, Solid, QueryTriggerInteraction.Ignore)
                && !Physics.CapsuleCast(low, high, radius, direction, distance, Solid, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Der Schritt klingt nach dem Boden, auf dem er landet.</summary>
        public static AudioClip[] StepSound(Vector3 feet)
        {
            var sounds = Game.I.sounds;
            if (!Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var ground, 0.8f, Solid, QueryTriggerInteraction.Ignore)) return sounds.stepConcrete;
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
            return Mathf.Lerp(values[from], values[from + 1], posture - from);
        }
    }
}
