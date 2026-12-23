using UnityEngine;

namespace CalmBreach
{
    /// <summary>Laufen, Sprinten, Springen und die Schrittphase für Gangbewegung und Schrittgeräusche.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float Acceleration = 48f;
        const float Gravity = 19f;
        const float JumpSpeed = 5.6f;
        const float StepLength = 1.9f;

        CharacterController body;
        Vector2 move;
        bool sprint;
        bool jump;
        Vector3 planar;
        float vertical;
        int lastStep;

        /// <summary>Läuft pro Schritt um 1 weiter.</summary>
        public float StepPhase { get; private set; }
        /// <summary>0 = steht, 1 = Gehtempo oder schneller.</summary>
        public float MoveWeight { get; private set; }
        public bool Sprinting => sprint && body.isGrounded && planar.sqrMagnitude > 4f;
        public Vector3 Velocity => body.velocity;

        void Awake() => body = GetComponent<CharacterController>();

        public void SetInput(Vector2 moveInput, bool sprintHeld, bool jumpPressed)
        {
            move = Vector2.ClampMagnitude(moveInput, 1f);
            sprint = sprintHeld;
            jump |= jumpPressed;
        }

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.deltaTime;

            float speed = sprint ? feel.sprintSpeed : feel.walkSpeed;
            var wish = (transform.right * move.x + transform.forward * move.y) * speed;
            planar = Vector3.MoveTowards(planar, wish, Acceleration * dt);

            if (body.isGrounded)
            {
                vertical = jump ? JumpSpeed : -2f;
            }
            else
            {
                vertical -= Gravity * dt;
            }
            jump = false;

            body.Move((planar + Vector3.up * vertical) * dt);

            float pace = body.isGrounded ? planar.magnitude : 0f;
            MoveWeight = Mathf.MoveTowards(MoveWeight, Mathf.Clamp01(pace / feel.walkSpeed), 6f * dt);
            StepPhase += pace * dt / StepLength;
            if ((int)StepPhase != lastStep)
            {
                lastStep = (int)StepPhase;
                Game.I.sound.Play(Game.I.sounds.footstep, feel.volumeMechanics * 0.4f, 0.08f);
            }
        }
    }
}
