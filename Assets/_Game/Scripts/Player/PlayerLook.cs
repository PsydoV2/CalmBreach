using UnityEngine;

namespace CalmBreach
{
    /// <summary>Blickrichtung, Lehnen, Kamera-Rückstoß, Wackeln und Sichtfeld.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class PlayerLook : MonoBehaviour
    {
        const float DegreesPerCount = 0.06f;
        const float HeadRadius = 0.16f;

        public Transform body;
        public Camera cam;
        public PlayerMotor motor;
        public Arsenal arsenal;

        float yaw;
        float pitch;
        Vector2 pending;
        Vector2 recoilTarget;   // x = hoch, y = seitlich
        Vector2 recoilCurrent;
        float trauma;
        float leanInput;
        float lean;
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

        /// <summary>-1 = links, 1 = rechts.</summary>
        public void SetLean(float direction) => leanInput = Mathf.Clamp(direction, -1f, 1f);

        public float Lean => lean;

        public void AddLook(Vector2 mouseDelta)
        {
            var feel = Game.I.feel;
            float aim = Mathf.Lerp(1f, feel.aimSensitivity * arsenal.Zoom, arsenal.AimBlend);
            pending += mouseDelta * (DegreesPerCount * feel.mouseSensitivity * aim);
        }

        /// <summary>Setzt die Blickrichtung direkt auf einen Punkt.</summary>
        public void LookAt(Vector3 point)
        {
            var dir = point - cam.transform.position;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = Mathf.Asin(dir.normalized.y) * Mathf.Rad2Deg;
            recoilTarget = recoilCurrent = Vector2.zero;
            ApplyRotation(Vector3.zero);
        }

        /// <summary>Dreht den Blick mit, ohne die Bewegung der Maus zu ersetzen.</summary>
        public void Turn(float right, float up)
        {
            yaw += right;
            pitch += up;
        }

        public void Kick(float factor)
        {
            var feel = Game.I.feel;
            factor *= Mathf.Lerp(1f, feel.recoilAimFactor, arsenal.AimBlend);
            recoilTarget.x += feel.recoilUp * factor * Random.Range(0.9f, 1.1f);
            recoilTarget.y += feel.recoilSide * factor * Random.Range(-1f, 1f);
            Shake(feel.shakePerShot * factor);
        }

        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;

            var delta = pending;
            FrameDelta = pending;
            pending = Vector2.zero;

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

            recoilTarget *= Mathf.Exp(-feel.recoilRecovery * dt);
            recoilCurrent = Vector2.Lerp(recoilCurrent, recoilTarget, 1f - Mathf.Exp(-feel.recoilSnap * dt));

            trauma = Mathf.Max(0f, trauma - feel.shakeFalloff * trauma * dt - 0.05f * dt);
            float t = Time.time * feel.shakeFrequency;
            var shake = new Vector3(Noise(0f, t), Noise(17f, t), Noise(43f, t)) * (feel.shakeAngle * trauma);
            UpdateLean(dt);
            ApplyRotation(shake);

            cam.fieldOfView = VerticalFov(Mathf.Lerp(feel.fovHip, feel.fovAim * arsenal.Zoom, arsenal.AimBlend));
        }

        void UpdateLean(float dt)
        {
            var feel = Game.I.feel;
            lean = Mathf.MoveTowards(lean, leanInput, dt / Mathf.Max(0.01f, feel.leanTime));

            // Vor einer Wand endet das Lehnen, bevor die Kamera hineinragt.
            eyeRest.y = motor.EyeHeight;
            float offset = LeanCurve * feel.leanOffset * Mathf.Lerp(1f, 0.75f, motor.ProneBlend);
            var origin = body.TransformPoint(eyeRest);
            var side = body.right * Mathf.Sign(offset);
            const int mask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));
            if (Physics.SphereCast(origin, HeadRadius, side, out var hit, Mathf.Abs(offset), mask, QueryTriggerInteraction.Ignore))
                offset = Mathf.Sign(offset) * hit.distance;
            cam.transform.localPosition = eyeRest + new Vector3(offset, -0.07f * Mathf.Abs(LeanCurve), 0f);
        }

        float LeanCurve => Mathf.Sign(lean) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(lean));

        void ApplyRotation(Vector3 shake)
        {
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localRotation = Quaternion.Euler(-(pitch + recoilCurrent.x) + shake.x, recoilCurrent.y + shake.y, shake.z - LeanCurve * Game.I.feel.leanAngle);
        }

        static float Noise(float seed, float t) => Mathf.PerlinNoise(seed, t) * 2f - 1f;

        // Die Regler geben das waagerechte Sichtfeld bei 16:9 an, Unity rechnet senkrecht.
        static float VerticalFov(float horizontal) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) * 9f / 16f) * Mathf.Rad2Deg;
    }
}
