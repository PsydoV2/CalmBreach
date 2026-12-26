using UnityEngine;

namespace CalmBreach
{
    /// <summary>Blickrichtung, Lehnen, Kamera-Rückstoß, Wackeln und Sichtfeld.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class PlayerLook : MonoBehaviour
    {
        public const float DegreesPerCount = 0.06f;
        const float HeadRadius = 0.16f;
        const float DipFrequency = 2.4f, PullFrequency = 2.2f, RollFrequency = 5.5f, PunchFrequency = 2.1f;

        public Transform body;
        public Camera cam;
        public PlayerMotor motor;
        public Arsenal arsenal;

        float yaw;
        float pitch;
        Vector2 pending;
        Vector2 recoilTarget;   // x = hoch, y = seitlich
        Vector2 recoilCurrent;
        Vector2 climb;          // bleibt stehen, bis der Spieler gegenhält
        float recoverFactor = 1f;
        float trauma;
        float leanInput;
        float lean, leanSpeed;
        float tilt, tiltSpeed;
        float wide, wideSpeed;
        float zoom, zoomSpeed;
        Spring dip, pull, roll, punch;
        Vector3 bob;
        float bobRoll;
        Vector3 eyeRest;

        public Vector2 Recoil => recoilCurrent;
        /// <summary>Blickbewegung dieses Frames in Grad, für das Mitschwingen der Waffe.</summary>
        public Vector2 FrameDelta { get; private set; }

        void Awake()
        {
            yaw = body.eulerAngles.y;
            pitch = 0f;
            eyeRest = cam.transform.localPosition;
            eyeRest.x = eyeRest.z = 0f;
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

        // Die Knie fangen den Aufprall ab.
        void OnLanded(float speed) => dip.Push(Vector3.down * (0.13f * Mathf.Clamp01(speed / 9f) * Game.I.feel.landingDip * Settings.Now.headMotion), DipFrequency);
        void OnJumped() => dip.Push(Vector3.down * (0.03f * Game.I.feel.landingDip * Settings.Now.headMotion), DipFrequency);

        /// <summary>Das Bild rückt weich ein Stück heran, etwa nach einem Kill.</summary>
        public void Pull(float degrees) => pull.Push(Vector3.left * degrees, PullFrequency);

        /// <summary>-1 = links, 1 = rechts.</summary>
        public void SetLean(float direction) => leanInput = Mathf.Clamp(direction, -1f, 1f);

        public float Lean => lean;

        public void AddLook(Vector2 mouseDelta) => AddTurn(mouseDelta * (DegreesPerCount * Game.I.feel.mouseSensitivity));

        /// <summary>Drehung in Grad. Beim Zielen wird sie feiner.</summary>
        public void AddTurn(Vector2 degrees) => pending += degrees * Mathf.Lerp(1f, Game.I.feel.aimSensitivity * arsenal.Zoom, arsenal.AimBlend);

        /// <summary>Setzt die Blickrichtung direkt auf einen Punkt.</summary>
        public void LookAt(Vector3 point)
        {
            var dir = point - cam.transform.position;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = Mathf.Asin(dir.normalized.y) * Mathf.Rad2Deg;
            recoilTarget = recoilCurrent = climb = pending = Vector2.zero;
            roll = punch = default;
            ApplyRotation(Vector3.zero);
        }

        /// <summary>Dreht den Blick mit, ohne die Bewegung der Maus zu ersetzen.</summary>
        public void Turn(float right, float up)
        {
            yaw += right;
            pitch += up;
        }

        /// <summary>Rückstoß eines Schusses in Grad. stay: Anteil, der stehen bleibt, bis der Spieler gegenhält.</summary>
        public void Kick(float up, float side, float stay, float recovery)
        {
            var kick = new Vector2(up, side);
            climb += kick * stay;
            recoilTarget += kick * (1f - stay);
            recoverFactor = recovery;
            float force = kick.magnitude;
            roll.Hit(Vector3.forward * (Mathf.Clamp(-side * 0.8f + Random.Range(-0.35f, 0.35f) * force, -2.5f, 2.5f)), RollFrequency);
            Shake(Game.I.feel.shakePerShot * force);
        }

        /// <summary>Ein Treffer stößt den Kopf in Flugrichtung der Kugel. Danach federt der Blick genau dorthin zurück, wo er war.</summary>
        public void Punch(Vector3 way, float force)
        {
            var local = body.InverseTransformDirection(way);
            float angle = Game.I.feel.hurtPunch * force;
            punch.Hit(new Vector3(local.z * 0.8f, local.x * 0.5f, -local.x * 1.1f) * angle, PunchFrequency);
            dip.Push(Vector3.down * (0.03f * force), DipFrequency);
        }

        /// <summary>Auslenkung des Blicks durch Treffer in Grad.</summary>
        public Vector3 Punched => punch.Value;

        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;

            float follow = feel.lookSmoothing > 0.002f ? 1f - Mathf.Exp(-Time.unscaledDeltaTime / feel.lookSmoothing) : 1f;
            var delta = pending * follow;
            FrameDelta = delta;
            pending -= delta;

            // Zieht der Spieler gegen den Rückstoß, wird zuerst dieser abgebaut. Sonst sackt der Blick danach ab.
            if (delta.y < 0f && recoilTarget.x > 0f)
            {
                float used = Mathf.Min(-delta.y, recoilTarget.x);
                recoilTarget.x -= used;
                recoilCurrent.x -= used;
                delta.y += used;
            }

            yaw += delta.x;
            pitch = Mathf.Clamp(pitch + delta.y, Mathf.Lerp(-85f, -28f, motor.ProneBlend), Mathf.Lerp(85f, 60f, motor.ProneBlend));

            float settle = 1f - Mathf.Exp(-feel.recoilSnap * dt);
            pitch = Mathf.Clamp(pitch + climb.x * settle, -85f, 85f);
            yaw += climb.y * settle;
            climb *= 1f - settle;
            recoilTarget *= Mathf.Exp(-feel.recoilRecovery * recoverFactor * dt);
            recoilCurrent = Vector2.Lerp(recoilCurrent, recoilTarget, settle);
            roll.Step(RollFrequency, 0.5f, dt);
            punch.Step(PunchFrequency, 0.62f, dt);

            trauma = Mathf.Max(0f, trauma - feel.shakeFalloff * trauma * dt - 0.05f * dt);
            float t = Time.time * feel.shakeFrequency;
            var shake = new Vector3(Noise(0f, t), Noise(17f, t), Noise(43f, t)) * (feel.shakeAngle * trauma * Settings.Now.shake);
            UpdateBody(dt);
            UpdateLean(dt);
            ApplyRotation(shake);

            zoom = Mathf.SmoothDamp(zoom, arsenal.AimBlend, ref zoomSpeed, 0.04f, Mathf.Infinity, dt + 1e-6f);
            wide = Mathf.SmoothDamp(wide, motor.Sprinting ? feel.sprintFov : 0f, ref wideSpeed, 0.16f, Mathf.Infinity, dt + 1e-6f);
            pull.Step(PullFrequency, 0.85f, dt);
            cam.fieldOfView = VerticalFov(Mathf.Lerp(feel.fovHip + wide, feel.fovAim * arsenal.Zoom, zoom) + pull.Value.x);
        }

        /// <summary>Gang, Neigung beim Seitgehen und das Federn der Knie.</summary>
        void UpdateBody(float dt)
        {
            var feel = Game.I.feel;
            dip.Step(DipFrequency, 0.75f, dt);
            float side = Mathf.Clamp(motor.LocalVelocity.x / feel.walkSpeed, -1.2f, 1.2f);
            tilt = Mathf.SmoothDamp(tilt, -side * feel.strafeTilt * Settings.Now.headMotion, ref tiltSpeed, 0.12f, Mathf.Infinity, dt + 1e-6f);

            // Liegende Acht ohne Knick: tiefster Punkt genau beim Auftreten
            float phase = motor.StepPhase * Mathf.PI;
            float weight = motor.MoveWeight * feel.headBob * Settings.Now.headMotion * Mathf.Lerp(1f, 0.25f, arsenal.AimBlend);
            weight *= Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(feel.walkSpeed, feel.sprintSpeed, motor.LocalVelocity.magnitude));
            bob = new Vector3(Mathf.Sin(phase) * 0.006f, -Mathf.Cos(phase * 2f) * 0.009f, 0f) * weight;
            bobRoll = Mathf.Sin(phase) * 0.12f * weight;
        }

        void UpdateLean(float dt)
        {
            var feel = Game.I.feel;
            lean = Mathf.SmoothDamp(lean, leanInput, ref leanSpeed, Mathf.Max(0.01f, feel.leanTime) * 0.38f, Mathf.Infinity, dt + 1e-6f);
            if (Mathf.Abs(lean - leanInput) < 0.002f) lean = leanInput;

            // Vor einer Wand endet das Lehnen, bevor die Kamera hineinragt.
            eyeRest.y = motor.EyeHeight;
            float offset = lean * feel.leanOffset * Mathf.Lerp(1f, 0.75f, motor.ProneBlend);
            var origin = body.TransformPoint(eyeRest);
            var side = body.right * Mathf.Sign(offset);
            const int mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));
            if (Physics.SphereCast(origin, HeadRadius, side, out var hit, Mathf.Abs(offset), mask, QueryTriggerInteraction.Ignore))
                offset = Mathf.Sign(offset) * hit.distance;
            float height = Mathf.Max(0.2f, eyeRest.y + motor.EyeLift + dip.Value.y);
            cam.transform.localPosition = new Vector3(offset, height - 0.07f * Mathf.Abs(lean), 0f) + bob;
        }

        void ApplyRotation(Vector3 shake)
        {
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localRotation = Quaternion.Euler(-(pitch + recoilCurrent.x) + shake.x + punch.Value.x, recoilCurrent.y + shake.y + punch.Value.y, shake.z + punch.Value.z + roll.Value.z + tilt + bobRoll - lean * Game.I.feel.leanAngle);
        }

        static float Noise(float seed, float t) => Mathf.PerlinNoise(seed, t) * 2f - 1f;

        // Die Regler geben das waagerechte Sichtfeld bei 16:9 an, Unity rechnet senkrecht.
        static float VerticalFov(float horizontal) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) * 9f / 16f) * Mathf.Rad2Deg;
    }
}
