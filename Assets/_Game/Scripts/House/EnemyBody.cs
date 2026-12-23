using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Körperhaltung eines Gegners: Gehen, Knien, Hocken, Zielen. Beine und Rumpf laufen über die Haltung der Zielpuppe,
    /// die Arme greifen danach an die Waffe. Die Puppe schaut entlang -Z, dieser Körper entlang +Z.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class EnemyBody : MonoBehaviour
    {
        // Je Haltung stehend, kniend, hockend: Oberschenkel und Knie rechts, dann links, Rumpfneigung, Beckenhöhe nach unten
        static readonly float[] Stand = { 3f, -5f, 3f, -5f, 0f, 0f };
        static readonly float[] Knee = { 6f, -96f, 84f, -84f, -6f, 0.36f };
        static readonly float[] Squat = { 74f, -148f, 82f, -150f, -30f, 0.62f };

        public TargetDummy dummy;
        public Transform gun;
        [Tooltip("Vordere Hand, in Koordinaten der Waffe")] public Vector3 supportGrip = new Vector3(0f, 0f, 0.3f);
        [Tooltip("Waffenhand, in Koordinaten der Waffe")] public Vector3 grip = new Vector3(0f, -0.07f, 0f);
        [Tooltip("Platz der Waffe im Anschlag, in Koordinaten der Brust")] public Vector3 hold = new Vector3(-0.13f, 0.4f, -0.27f);
        [Tooltip("Oberschenkel rechts, links, Unterschenkel rechts, links")] public Transform[] legs;

        readonly int[] legIndex = new int[4];
        readonly float[] joints = new float[6];
        int chestIndex;
        float phase, pace, kneel, squat, aim, kick;
        Vector3 lookAt;
        bool hasLook;
        Vector3 lastPosition;

        public bool Kneeling { get; set; }
        public bool Hiding { get; set; }
        /// <summary>0 = Waffe gesenkt, 1 = im Anschlag.</summary>
        public float Aiming { get; set; }
        public Vector3 AimPoint { get; set; }
        public float AimBlend => aim;
        /// <summary>Waagerechte Blickrichtung des Kopfes. Der Knochen selbst wird jedes Bild kurz auf seine Grundhaltung gesetzt.</summary>
        public Vector3 Gaze { get; private set; }

        void Start()
        {
            for (int i = 0; i < 4; i++) legIndex[i] = IndexOf(legs[i]);
            chestIndex = IndexOf(dummy.chest);
            lastPosition = transform.position;
        }

        int IndexOf(Transform bone) => Array.FindIndex(dummy.bones, b => b.transform == bone);

        public void Recoil() => kick = 1f;

        void Update()
        {
            if (!dummy.Alive) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            kneel = Mathf.MoveTowards(kneel, Kneeling && !Hiding ? 1f : 0f, dt / 0.35f);
            squat = Mathf.MoveTowards(squat, Hiding ? 1f : 0f, dt / 0.3f);
            aim = Mathf.MoveTowards(aim, Aiming, dt / 0.3f);
            kick = Mathf.MoveTowards(kick, 0f, dt / 0.12f);

            var moved = transform.position - lastPosition;
            lastPosition = transform.position;
            moved.y = 0f;
            float speed = Mathf.Min(moved.magnitude / dt, 5f);
            pace = Mathf.Lerp(pace, Mathf.Clamp01(speed / 2.2f), 1f - Mathf.Exp(-9f * dt));
            float before = phase;
            phase += moved.magnitude * 4.1f * (Vector3.Dot(moved, transform.forward) < -0.3f * moved.magnitude ? -1f : 1f);
            // Jeder Schritt ist zu hören, im Laufen lauter als auf Streife.
            if (Mathf.FloorToInt(phase / Mathf.PI) != Mathf.FloorToInt(before / Mathf.PI))
                Game.I.sound.Play(PlayerMotor.StepSound(transform.position), Game.I.feel.volumeMechanics * Mathf.Lerp(0.35f, 0.8f, pace), 0.06f, transform.position, 0.7f);

            float k = Mathf.SmoothStep(0f, 1f, kneel), s = Mathf.SmoothStep(0f, 1f, squat);
            for (int i = 0; i < 6; i++) joints[i] = Mathf.Lerp(Mathf.Lerp(Stand[i], Knee[i], k), Squat[i], s);
            float walk = pace * (1f - Mathf.Max(k, s));
            for (int side = 0; side < 2; side++)
            {
                float swing = phase + side * Mathf.PI;
                dummy.Pose[legIndex[side]] = Quaternion.Euler(joints[side * 2] + Mathf.Sin(swing) * 30f * walk, 0f, 0f);
                dummy.Pose[legIndex[side + 2]] = Quaternion.Euler(joints[side * 2 + 1] - Mathf.Max(0f, Mathf.Cos(swing)) * 48f * walk, 0f, 0f);
            }
            dummy.Pose[chestIndex] = Quaternion.Euler(joints[4] - 5f * aim - 4f * walk, Mathf.Sin(phase) * 4f * walk, 0f);
            dummy.Drop = joints[5] + 0.022f * walk * (1f - Mathf.Cos(phase * 2f));
        }

        void LateUpdate()
        {
            if (!dummy.Alive) return;
            float ease = 1f - Mathf.Exp(-10f * Time.deltaTime);
            var wanted = AimPoint == Vector3.zero ? dummy.head.position + transform.forward * 4f : AimPoint;
            lookAt = hasLook ? Vector3.Lerp(lookAt, wanted, ease) : wanted;
            hasLook = true;

            var chest = dummy.chest;
            float stun = dummy.StunWeight;
            var forward = transform.forward;
            var headWay = lookAt - (dummy.head.position + Vector3.up * 0.15f);
            var gaze = Vector3.RotateTowards(forward, headWay.normalized, 65f * Mathf.Deg2Rad, 0f);
            Gaze = Vector3.ProjectOnPlane(gaze, Vector3.up).normalized;
            dummy.head.rotation = Quaternion.Slerp(Quaternion.LookRotation(-gaze, Vector3.up), dummy.head.rotation, stun);

            // Waffe: gesenkt schräg vor dem Bauch, im Anschlag an der Schulter
            float up = Mathf.SmoothStep(0f, 1f, aim) * (1f - stun);
            var shoulder = chest.TransformPoint(hold);
            var low = chest.TransformPoint(new Vector3(-0.12f, 0.13f, -0.25f));
            var aimed = Vector3.RotateTowards(forward, (lookAt - shoulder).normalized, 60f * Mathf.Deg2Rad, 0f);
            var lowered = transform.rotation * Quaternion.Euler(38f, -28f, 0f) * Vector3.forward;
            var direction = Vector3.Slerp(lowered, aimed, up);
            var position = Vector3.Lerp(low, shoulder, up) - direction * (0.05f * kick);
            gun.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(-5f * kick, 0f, 0f));

            Reach(0, gun.TransformPoint(grip), 1f);
            Reach(1, gun.TransformPoint(supportGrip), 1f - stun);
        }

        /// <summary>Führt eine Hand an einen Punkt. Der Ellbogen zeigt nach unten außen.</summary>
        void Reach(int side, Vector3 target, float weight)
        {
            if (weight <= 0f) return;
            Transform upper = dummy.arms[side], lower = dummy.arms[side + 2];
            Quaternion upperBefore = upper.rotation, lowerBefore = lower.rotation;
            float a = lower.localPosition.magnitude;
            const float b = 0.3f;
            var way = target - upper.position;
            float distance = Mathf.Clamp(way.magnitude, 0.12f, a + b - 0.005f);
            var direction = way.normalized;
            var outward = transform.right * (side == 0 ? 1f : -1f);
            var bend = Vector3.ProjectOnPlane(Vector3.down + outward * 0.45f, direction).normalized;
            float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            var elbow = direction * cos + bend * Mathf.Sqrt(1f - cos * cos);

            upper.rotation = Quaternion.Slerp(upperBefore, Along(elbow, direction), weight);
            lower.rotation = Quaternion.Slerp(lowerBefore, Along((target - lower.position).normalized, transform.forward + Vector3.up * 0.3f), weight);
        }

        /// <summary>Drehung eines Knochens, der entlang -Y liegt und dessen Vorderseite -Z ist.</summary>
        static Quaternion Along(Vector3 bone, Vector3 front)
        {
            var back = Vector3.ProjectOnPlane(-front, bone);
            if (back.sqrMagnitude < 0.0001f) back = Vector3.ProjectOnPlane(Vector3.up, bone);
            return Quaternion.LookRotation(back, -bone);
        }
    }
}
