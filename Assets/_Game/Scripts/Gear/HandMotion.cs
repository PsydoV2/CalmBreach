using UnityEngine;

namespace CalmBreach
{
    /// <summary>Gemeinsame Bewegung aller Gegenstände in der Hand: Mitschwingen, Gang, Sprint, Wegstecken und Menü-Ansicht.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class HandMotion : MonoBehaviour
    {
        // Im Menü rückt der Gegenstand verkleinert nah vor die Kamera. Das Bild ist dasselbe, aber er ragt nicht in Wände.
        const float InspectScale = 0.3f;
        const float InspectView = 0.4316f; // halbe Bildhöhe je Meter beim Standardsichtfeld von 75 Grad

        public PlayerMotor motor;
        public PlayerLook look;

        const float JoltFrequency = 3f;

        Spring sway, driftShift, driftTurn, joltShift, joltTurn;
        float run, runSpeed;
        float tuck, tuckSpeed, crowding;
        Vector3 touchPoint;
        float touchUntil, touch, touchSpeed;

        /// <summary>Drehung aus Umsehen, Gang, Trägheit und Atem, in Grad.</summary>
        public Vector3 Sway { get; private set; }
        /// <summary>Versatz aus Gang, Trägheit und Atem, in Metern.</summary>
        public Vector3 Bob { get; private set; }
        public float Run { get; private set; }
        /// <summary>0 = in der Hand, 1 = weggesteckt.</summary>
        public float Drop { get; set; }
        public bool Inspecting { get; set; }
        /// <summary>Vom Spieler im Menü gedreht, in Grad.</summary>
        public float InspectSpin { get; set; }
        public bool BlockSprintPose { get; set; }
        /// <summary>1 = die Mündung steht dicht vor einer Wand.</summary>
        public float Tuck => tuck;

        /// <summary>Die linke Hand greift kurz dorthin, etwa an eine Tür. Für längeres Halten jedes Bild aufrufen.</summary>
        public void Touch(Vector3 point, float seconds)
        {
            touchPoint = point;
            touchUntil = Game.I.clock.PlayerTime + seconds;
        }

        /// <summary>Weicher Stoß auf alles in der Hand, etwa beim Landen oder Ziehen.</summary>
        public void Nudge(Vector3 shift, Vector3 turn)
        {
            joltShift.Push(shift, JoltFrequency);
            joltTurn.Push(turn, JoltFrequency);
        }

        void OnEnable()
        {
            motor.Landed += OnLanded;
            motor.Jumped += OnJumped;
        }

        void OnDisable()
        {
            motor.Landed -= OnLanded;
            motor.Jumped -= OnJumped;
        }

        void OnLanded(float speed)
        {
            float hard = Mathf.Clamp01(speed / 9f) * Game.I.feel.landingDip;
            Nudge(new Vector3(0f, -0.06f, 0f) * hard, new Vector3(6f, 0f, 2f) * hard);
        }

        void OnJumped() => Nudge(new Vector3(0f, -0.018f, 0f) * Game.I.feel.landingDip, new Vector3(-2.5f, 0f, 0f) * Game.I.feel.landingDip);

        void LateUpdate()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;
            if (dt <= 0f) return;

            // Drehtempo statt Weg je Bild, damit es bei jeder Bildrate gleich schwingt
            var turn = Vector2.ClampMagnitude(look.FrameDelta / Mathf.Max(dt, 0.001f) * 0.009f, 5f);
            sway.Step(3.4f, 0.68f, dt, new Vector3(turn.y, -turn.x, -turn.x * 0.8f) * feel.swayAmount);

            // Die Waffe bleibt beim Antritt zurück und schwingt beim Anhalten sanft nach.
            var pace = motor.LocalVelocity;
            driftShift.Step(2.3f, 0.62f, dt, new Vector3(-pace.x * 0.0026f, -Mathf.Abs(pace.z) * 0.0009f, -pace.z * 0.0024f) * feel.gunInertia);
            driftTurn.Step(2.3f, 0.62f, dt, new Vector3(pace.z * 0.12f, 0f, -pace.x * 0.55f) * feel.gunInertia);
            joltShift.Step(JoltFrequency, 0.6f, dt);
            joltTurn.Step(JoltFrequency, 0.6f, dt);

            bool sprinting = motor.Sprinting && !BlockSprintPose;
            run = Mathf.SmoothDamp(run, sprinting ? 1f : 0f, ref runSpeed, sprinting ? 0.09f : 0.045f, Mathf.Infinity, dt);
            Run = Mathf.Clamp01(run);

            // Gang als liegende Acht: tiefster Punkt beim Auftreten, nirgends ein Knick
            float phase = motor.StepPhase * Mathf.PI, time = Time.time;
            float walk = motor.MoveWeight * feel.bobAmount * (1f + 0.9f * Run);
            var stride = new Vector3(Mathf.Sin(phase) * 0.008f, -Mathf.Cos(phase * 2f) * 0.0055f, 0f) * walk;
            var strideTurn = new Vector3(Mathf.Cos(phase * 2f + 0.7f) * 0.35f, Mathf.Sin(phase - 0.4f) * 0.55f, Mathf.Sin(phase - 0.2f) * 0.8f) * walk;
            // Ruhiger Atem
            var breath = new Vector3(Mathf.Sin(time * 0.85f) * 0.0009f, Mathf.Sin(time * 1.7f) * 0.0017f, 0f);
            var breathTurn = new Vector3(Mathf.Sin(time * 1.7f + 0.8f) * 0.22f, Mathf.Sin(time * 0.85f + 0.5f) * 0.18f, 0f);

            tuck = Mathf.SmoothDamp(tuck, crowding, ref tuckSpeed, 0.13f, Mathf.Infinity, dt);
            crowding = 0f;
            bool reaching = Game.I.clock.PlayerTime < touchUntil;
            touch = Mathf.SmoothDamp(touch, reaching ? 1f : 0f, ref touchSpeed, reaching ? 0.05f : 0.1f, Mathf.Infinity, dt);

            // Beim Lehnen bleibt die Waffe einen Hauch zurück und dreht sich mit.
            float lean = look.Lean;
            Bob = stride + breath + driftShift.Value + joltShift.Value + new Vector3(-0.006f * lean, -0.004f * Mathf.Abs(lean), 0f) + new Vector3(sway.Value.y, -sway.Value.x, 0f) * 0.0012f;
            Sway = sway.Value + strideTurn + breathTurn + driftTurn.Value + joltTurn.Value + new Vector3(0f, 0f, 2.5f * lean);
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
                // Bei jedem eingestellten Sichtfeld gleich groß, sonst passte die Waffe nicht mehr zwischen die Schilder.
                float near = InspectView / Mathf.Tan(look.cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                var place = new Vector3(0.01f, 0.11f, near) * (item.inspect.distance * 1.12f);
                target.localRotation = turn;
                target.localScale = Vector3.one * InspectScale;
                target.localPosition = (place - turn * item.inspect.center) * InspectScale;
                return;
            }

            // Beim Wegstecken kippt die Mündung zuerst, beim Ziehen richtet sie sich zuletzt auf.
            position += item.stowPosition * Mathf.SmoothStep(0f, 1f, Drop);
            rotation = Quaternion.Euler(item.stowEuler * Mathf.SmoothStep(0f, 1f, Drop * 1.3f)) * rotation;
            float scale = Clearance(item, position, rotation);
            target.localScale = Vector3.one * scale;
            target.localPosition = position * scale;
            target.localRotation = rotation;
        }

        /// <summary>
        /// Steht eine Wand im Weg, rückt der Gegenstand verkleinert näher ans Auge. Im Bild ändert sich nichts, aber er steckt nie darin.
        /// </summary>
        float Clearance(HeldItem item, Vector3 position, Quaternion rotation)
        {
            var tip = item.Tip;
            if (tip == Vector3.zero) return 1f;
            tip = position + rotation * tip;
            var eye = item.transform.parent;
            float length = tip.magnitude;
            const float radius = 0.035f;
            if (!Physics.SphereCast(eye.position, radius, eye.TransformDirection(tip / length), out var hit, length * 1.35f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return 1f;
            crowding = Mathf.InverseLerp(1.3f, 0.75f, hit.distance / length);
            return Mathf.Clamp((hit.distance - 0.01f) / length, 0.28f, 1f);
        }

        /// <summary>Führt die linke Hand zum berührten Punkt, so weit der Arm reicht.</summary>
        public void Reach(Transform hand, Hand fingers)
        {
            if (touch < 0.01f || Inspecting) return;
            var eye = hand.parent.parent;
            float scale = hand.lossyScale.x;
            var point = eye.InverseTransformPoint(touchPoint);
            // Zu nah wäre die Hand groß im Bild, zu weit risse der Arm ab.
            point = Vector3.ClampMagnitude(point + new Vector3(-0.09f, -0.09f, -0.04f), 0.62f);
            point.z = Mathf.Max(point.z, 0.42f);
            point.x = Mathf.Clamp(point.x, -0.3f, 0.1f);
            point.y = Mathf.Clamp(point.y, -0.24f, 0.02f);
            // Offene Handfläche nach vorn, die Finger nach oben
            var palm = eye.rotation * Quaternion.LookRotation(new Vector3(1f, 1f, 0f), Vector3.forward);
            float weight = Mathf.Clamp01(touch);
            hand.SetPositionAndRotation(Vector3.Lerp(hand.position, eye.TransformPoint(point * scale), weight), Quaternion.Slerp(hand.rotation, palm, weight));
            if (fingers != null) fingers.Open = Mathf.Max(fingers.Open, weight);
        }
    }
}
