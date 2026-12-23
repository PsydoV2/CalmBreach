using UnityEngine;

namespace CalmBreach
{
    /// <summary>Gemeinsame Bewegung aller Gegenstände in der Hand: Mitschwingen, Gang, Sprint, Wegstecken und Menü-Ansicht.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class HandMotion : MonoBehaviour
    {
        // Im Menü rückt der Gegenstand verkleinert nah vor die Kamera. Das Bild ist dasselbe, aber er ragt nicht in Wände.
        const float InspectScale = 0.3f;

        public PlayerMotor motor;
        public PlayerLook look;

        float sprintBlend;

        public Vector3 Sway { get; private set; }
        public Vector3 Bob { get; private set; }
        public float Run { get; private set; }
        /// <summary>0 = in der Hand, 1 = weggesteckt.</summary>
        public float Drop { get; set; }
        public bool Inspecting { get; set; }
        /// <summary>Vom Spieler im Menü gedreht, in Grad.</summary>
        public float InspectSpin { get; set; }
        public bool BlockSprintPose { get; set; }

        void LateUpdate()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;

            var delta = look.FrameDelta;
            float side = Mathf.Clamp(-delta.x, -4f, 4f);
            var swayTarget = new Vector3(Mathf.Clamp(delta.y, -4f, 4f), side, side * 0.8f) * feel.swayAmount;
            Sway = Vector3.Lerp(Sway, swayTarget, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));

            float phase = motor.StepPhase * Mathf.PI;
            float walk = motor.MoveWeight * feel.bobAmount;
            Bob = new Vector3(Mathf.Sin(phase) * 0.009f, -Mathf.Abs(Mathf.Cos(phase)) * 0.011f + 0.005f, 0f) * walk
                + Vector3.up * (Mathf.Sin(Time.time * 1.7f) * 0.0016f);

            bool sprinting = motor.Sprinting && !BlockSprintPose;
            sprintBlend = Mathf.MoveTowards(sprintBlend, sprinting ? 1f : 0f, dt * (sprinting ? 6f : 14f));
            Run = Mathf.SmoothStep(0f, 1f, sprintBlend);
        }

        /// <summary>Setzt den Gegenstand an seine Stelle vor der Kamera.</summary>
        public void Place(HeldItem item, Vector3 position, Quaternion rotation)
        {
            foreach (var hand in item.hands) hand.SetActive(!Inspecting && hand != item.HiddenHand);

            var target = item.transform;
            if (Inspecting)
            {
                float t = Time.unscaledTime;
                var turn = Quaternion.Euler(Mathf.Sin(t * 0.5f) * 5f, -90f + item.inspect.turn + InspectSpin + Mathf.Sin(t * 0.7f) * 9f, 0f);
                var place = new Vector3(0.01f, 0.11f, 1f) * (item.inspect.distance * 1.12f);
                target.localRotation = turn;
                target.localScale = Vector3.one * InspectScale;
                target.localPosition = (place - turn * item.inspect.center) * InspectScale;
                return;
            }

            float drop = Mathf.SmoothStep(0f, 1f, Drop);
            target.localScale = Vector3.one;
            target.localPosition = position + new Vector3(0.02f, -0.36f, -0.06f) * drop;
            target.localRotation = Quaternion.Euler(32f * drop, 0f, 0f) * rotation;
        }
    }
}
