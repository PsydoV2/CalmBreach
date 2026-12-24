using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CalmBreach
{
    /// <summary>Bewegt die sichtbare Waffe und zeigt ihre Anbauteile: Rückstoßfeder, Anlegen, Mitschwingen, Nachladen, Mündungsfeuer, Hülsen.</summary>
    [DefaultExecutionOrder(50)]
    public sealed partial class WeaponView : MonoBehaviour
    {
        const float FlashTime = 0.045f;
        const float PumpBackAt = 0.16f;
        const float PumpTravel = 0.075f;

        public Weapon weapon;
        public PlayerMotor motor;
        public HandMotion motion;

        /// <summary>Verbindet ein Anbauteil mit seinen sichtbaren Teilen an dieser Waffe.</summary>
        [Serializable]
        public sealed class Fitting
        {
            public AttachmentData data;
            public GameObject part;
            [Header("Nur Visiere")]
            public Transform sight;
            [Tooltip("Für 1 m Abstand gebaut, leer bei Kimme und Korn")] public Transform reticle;
            public float sightRadius;
            public float aimDistance;
            [Header("Nur Schalldämpfer und Lampen")]
            public Transform muzzle;
            public Light lamp;
        }

        [Header("Haltung")]
        public Vector3 hipPosition = new Vector3(0.14f, -0.175f, 0.33f);
        public Vector3 hipEuler = new Vector3(0f, -1.5f, 0f);
        [Tooltip("Abstand des Visiers zum Auge, wenn kein Visier wählbar ist")] public float aimDistance = 0.29f;
        public Vector3 sprintOffset = new Vector3(-0.03f, -0.03f, -0.04f);
        public Vector3 sprintEuler = new Vector3(14f, -32f, 12f);
        [Tooltip("Um 45 Grad gekippt, der Lauf zeigt weiter auf den Zielpunkt")] public Vector3 cantPosition = new Vector3(0.125f, -0.15f, 0.31f), cantEuler = new Vector3(-0.9f, -0.7f, 45f);
        [Tooltip("Die linke Hand kommt erst beim Ziehen dazu, bei Pistolen")] public bool joinsLate;

        [Header("Teile")]
        public Transform sight;
        public Fitting[] fittings = new Fitting[0];
        public Transform magazine;
        public Transform bolt;
        public float boltTravel = 0.055f;
        public Transform leftHand;
        public Hand left, right;
        public Transform ejector;
        public GameObject flash;
        public Light flashLight;

        Spring kickPosition;
        Spring kickRotation;
        Fitting optic;
        Transform bareMuzzle;
        float pumpClock = 10f;
        Vector3 pumpRest;
        float flashClock = 1f;
        float flashIntensity;
        float boltKick;
        Vector3 magazineRest, boltRest, handRest;
        float shellPose, shellSpeed;
        float sinceShot = 10f;
        float rise, riseSpeed;

        void Awake()
        {
            magazineRest = magazine.localPosition;
            boltRest = bolt.localPosition;
            handRest = leftHand.localPosition;
            if (right != null) rightRest = right.transform.localPosition;
            magazineTurn = magazine.localRotation;
            if (pump != null) pumpRest = pump.localPosition;
            if (handle != null) handleRest = handle.localPosition;
            flashIntensity = flashLight.intensity;
            flash.SetActive(false);
            flashLight.enabled = false;
        }

        /// <summary>Zeigt genau die gewählten Teile.</summary>
        public void Mount(List<AttachmentData> parts)
        {
            if (bareMuzzle == null) bareMuzzle = weapon.muzzle;
            Paint(parts);
            weapon.muzzle = bareMuzzle;
            optic = null;
            foreach (var fitting in fittings)
            {
                bool chosen = parts.Contains(fitting.data);
                if (fitting.part != null) fitting.part.SetActive(chosen);
                if (!chosen) continue;
                if (fitting.sight != null) optic = fitting;
                if (fitting.muzzle != null) weapon.muzzle = fitting.muzzle;
            }
            foreach (var fitting in fittings)
                if (fitting.reticle != null) fitting.reticle.gameObject.SetActive(false);
            ApplyLight();
            PlanReload();
        }

        /// <summary>Wo ein Anbauplatz sitzt, in Koordinaten der Waffe. Ist nichts angebaut, zählt die Stelle, an der etwas säße.</summary>
        public Vector3 AnchorOf(AttachmentSlot slot)
        {
            if (slot == AttachmentSlot.Tarnung) return new Vector3(-0.018f, 0.03f, 0.005f);
            Fitting best = null;
            foreach (var fitting in fittings)
                if (fitting.data.slot == slot && fitting.part != null && (best == null || fitting.part.activeSelf)) best = fitting;
            if (best == null) return Vector3.zero;

            var filters = best.part.GetComponentsInChildren<MeshFilter>(true);
            if (best.part.activeSelf)
            {
                var sum = Vector3.zero;
                foreach (var filter in filters) sum += InWeapon(filter, filter.sharedMesh.bounds.center);
                return sum / filters.Length;
            }

            // Leerer Platz: dort, wo das Teil die Waffe berühren würde
            var nearest = Vector3.positiveInfinity;
            foreach (var filter in filters)
            {
                var point = InWeapon(filter, filter.sharedMesh.bounds.ClosestPoint(filter.transform.InverseTransformPoint(weapon.transform.position)));
                if (point.sqrMagnitude < nearest.sqrMagnitude) nearest = point;
            }
            return nearest;
        }

        [Header("Tarnung")]
        [Tooltip("Lacke, die eine Tarnfarbe überdeckt")] public Material[] coats = new Material[0];
        List<(Renderer part, Material plain)> painted;

        void Paint(List<AttachmentData> parts)
        {
            if (painted == null)
            {
                painted = new List<(Renderer, Material)>();
                foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
                    if (Array.IndexOf(coats, part.sharedMaterial) >= 0) painted.Add((part, part.sharedMaterial));
            }
            var camo = parts.Find(p => p.slot == AttachmentSlot.Tarnung)?.camo;
            foreach (var (part, plain) in painted) part.sharedMaterial = camo != null ? camo : plain;
        }

        Vector3 InWeapon(MeshFilter filter, Vector3 local) => weapon.transform.InverseTransformPoint(filter.transform.TransformPoint(local));

        /// <summary>Eine montierte Lampe ist an.</summary>
        public bool Shining
        {
            get
            {
                foreach (var fitting in fittings)
                    if (fitting.lamp != null && fitting.lamp.enabled && fitting.part.activeSelf) return true;
                return false;
            }
        }

        public void ApplyLight()
        {
            foreach (var fitting in fittings)
                if (fitting.lamp != null) fitting.lamp.enabled = weapon.LightOn;
        }

        void OnEnable()
        {
            pumpClock = 10f;
            drumAngle = drumTarget;
            shellPose = shellSpeed = 0f;
            boltKick = rise = riseSpeed = 0f;
            kickPosition = kickRotation = default;
            weapon.Fired += OnFired;
            weapon.ReloadStageReached += OnReloadStage;
        }

        void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.ReloadStageReached -= OnReloadStage;
            motion.BlockSprintPose = false;
        }

        /// <summary>So schnell federt die Waffe zurück, schwere langsamer.</summary>
        float Bounce => Game.I.feel.gunSpringFrequency * weapon.data.kickSpeed;

        void OnFired()
        {
            var feel = Game.I.feel;
            float factor = weapon.Jolt * (1f + 0.25f * weapon.Heat);
            float back = Mathf.Lerp(1f, 0.6f, weapon.AimBlend);
            float turn = Mathf.Lerp(1f, 0.5f, weapon.AimBlend) * weapon.data.kickFlip;

            kickPosition.Hit(new Vector3(Random.Range(-0.1f, 0.1f) * back, 0.08f, -1f) * (feel.gunKickBack * factor * back), Bounce);
            kickRotation.Hit(new Vector3(-feel.gunKickPitch, Random.Range(-0.35f, 0.35f) * feel.gunKickPitch, Random.Range(-1f, 1f) * feel.gunKickRoll) * (factor * turn), Bounce);
            boltKick = 1f;
            pumpClock = 0f;
            sinceShot = 0f;
            if (drum != null) SpinDrum();

            flashClock = 0f;
            flash.SetActive(!weapon.Stats.suppressed);
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flash.transform.localScale = Vector3.one * Random.Range(0.8f, 1.25f) * Mathf.Lerp(1f, 0.55f, weapon.AimBlend);
            flashLight.enabled = !weapon.Stats.suppressed;

            if (pump == null && drum == null && !Cycles) Eject();
            Game.I.fx.MuzzleSmoke(weapon.muzzle.position, weapon.muzzle.forward);
        }

        void Eject() => Game.I.fx.EjectCasing(ejector.position, ejector.rotation, motor.Velocity, weapon.data);

        void OnReloadStage(ReloadStage stage)
        {
            float frequency = Bounce;
            if (stage == ReloadStage.Start && pump != null)
            {
                if (pumpClock < PumpBackAt + 0.09f) Eject();
                pumpClock = 10f;
            }
            if (stage == ReloadStage.Start && Cycles)
            {
                if (pumpClock < CycleAt + EjectAt * CycleTime) Eject();
                pumpClock = 10f;
            }
            if (stage == ReloadStage.Shell)
            {
                kickPosition.Hit(new Vector3(0f, 0.006f, 0.008f), frequency);
                kickRotation.Hit(new Vector3(-1.1f, 0f, 0.8f), frequency);
            }
            if (stage == ReloadStage.MagOut) kickRotation.Hit(new Vector3(2f, 0f, -3f), frequency);
            if (stage == ReloadStage.MagIn)
            {
                kickPosition.Hit(new Vector3(0f, 0.022f, 0f), frequency);
                kickRotation.Hit(new Vector3(-3.5f, 0f, 2f), frequency);
            }
            if (stage == ReloadStage.BoltBack) kickPosition.Hit(new Vector3(0f, 0f, -0.018f), frequency);
            if (stage == ReloadStage.BoltForward)
            {
                kickPosition.Hit(new Vector3(0f, 0f, 0.022f), frequency);
                kickRotation.Hit(new Vector3(2.5f, 0f, 0f), frequency);
            }
        }

        /// <summary>1 = die linke Hand ist woanders beschäftigt, etwa am Schild.</summary>
        public float LeftAway { get; set; }

        void LateUpdate()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;
            float aim = weapon.AimBlend;
            float calm = Mathf.Lerp(1f, 0.12f, aim);
            float arc = Mathf.Sin(aim * Mathf.PI); // die Waffe schwingt im Bogen an die Schulter

            kickPosition.Step(Bounce, feel.gunSpringDamping, dt);
            kickRotation.Step(Bounce, feel.gunSpringDamping, dt);

            sinceShot += dt;
            motion.BlockSprintPose = weapon.Reloading;
            float run = motion.Run * (1f - aim);
            float cant = weapon.CantBlend * (1f - aim) * (1f - run);
            calm *= Mathf.Lerp(1f, 0.55f, cant);
            float tip = Mathf.Sin(weapon.CantBlend * Mathf.PI) * (1f - aim); // im Kippen geht sie kurz heran

            boltKick = Mathf.MoveTowards(boltKick, 0f, dt / 0.06f);
            // Im Feuerstoß arbeitet sie sich sichtbar nach oben, erst danach sinkt sie zurück.
            rise = Mathf.SmoothDamp(rise, weapon.Heat * weapon.Hold.x, ref riseSpeed, 0.09f, Mathf.Infinity, dt + 1e-6f);
            Vector3 busy, turn;
            if (weapon.Shells) busy = LoadShells(dt, out turn);
            else if (drum != null) busy = TurnDrum(dt, out turn);
            else if (weapon.Reloading) busy = SwapMagazine(out turn);
            else
            {
                busy = turn = Vector3.zero;
                RestMagazine();
                // Bei leerem Magazin bleibt der Verschluss hinten stehen.
                if (Cycles) busy = AnimateCycle(dt, out turn);
                else bolt.localPosition = boltRest + Vector3.back * (boltTravel * (weapon.Ammo == 0 ? 1f : boltKick));
                float late = joinsLate ? Curve.Step(0f, 0.75f, motion.Drop) : 0f;
                leftHand.SetLocalPositionAndRotation(handRest + new Vector3(-0.1f, -0.2f, -0.12f) * late, Quaternion.identity);
                if (left != null) left.Open = late;
            }

            // Dicht vor einer Wand sinkt die Mündung, bis wieder gezielt oder geschossen wird.
            float tuck = motion.Tuck * (1f - weapon.Raised) * (1f - run) * Curve.Step(0.25f, 0.8f, sinceShot) * (weapon.Reloading ? 0f : 1f);

            var euler = Vector3.Lerp(Vector3.Lerp(hipEuler, cantEuler, cant), Vector3.zero, aim) + sprintEuler * run + new Vector3(18f, -16f, 8f) * tuck + motion.Sway * calm
                + new Vector3(-3.2f, 0.4f * weapon.data.recoilDrift, 0f) * (rise * (1f - aim)) + new Vector3(1.5f, 0f, -5f) * arc + new Vector3(3f, -2f, 0f) * tip;
            var rotation = Quaternion.Euler(turn) * Quaternion.Euler(euler) * Quaternion.Euler(kickRotation.Value);
            var line = optic != null ? optic.sight : sight;
            var aimPosition = new Vector3(0f, 0f, optic != null ? optic.aimDistance : aimDistance) - transform.InverseTransformPoint(line.position);
            var position = Vector3.Lerp(Vector3.Lerp(hipPosition, cantPosition, cant), aimPosition, aim) + sprintOffset * run + new Vector3(-0.012f, -0.022f, -0.045f) * tuck + busy
                + motion.Bob * calm + kickPosition.Value + new Vector3(0f, -0.01f, 0.012f) * arc + new Vector3(-0.004f, -0.012f, -0.02f) * tip;

            if (right != null)
            {
                bool idle = Cycling || run > 0.3f || weapon.Reloading || !weapon.Ready || tuck > 0.5f;
                right.OnTrigger = idle ? 0f : 1f;
                right.Squeeze = Mathf.Clamp01(1f - sinceShot / 0.12f);
            }
            motion.Place(weapon, position, rotation);
            if (LeftAway > 0f) leftHand.localPosition += new Vector3(-0.14f, -0.26f, -0.1f) * LeftAway;
            if (!weapon.Reloading) motion.Reach(leftHand, left);

            UpdateFlash(dt);
            UpdateReticle();
        }

        void UpdateFlash(float dt)
        {
            if (flashClock > FlashTime) return;
            flashClock += dt;
            float left = Mathf.Clamp01(1f - flashClock / FlashTime);
            flashLight.intensity = flashIntensity * left;
            if (left > 0f) return;
            flash.SetActive(false);
            flashLight.enabled = false;
        }

        /// <summary>Wie bei einem echten Holovisier liegt das Absehen immer auf der Schusslinie, egal wie die Waffe steht.</summary>
        void UpdateReticle()
        {
            if (optic == null || optic.reticle == null) return;
            var eye = weapon.eye;
            var line = optic.sight;
            var reticle = optic.reticle;
            var plane = new Plane(line.forward, line.position);
            var ray = new Ray(eye.position, eye.forward);
            float scale = transform.localScale.x; // vor einer Wand steht die Waffe verkleinert näher am Auge
            bool visible = plane.Raycast(ray, out float distance) && Vector3.Distance(ray.GetPoint(distance), line.position) < optic.sightRadius * scale;
            visible &= weapon.AimBlend > 0.4f && !motion.Inspecting;
            reticle.gameObject.SetActive(visible);
            if (!visible) return;
            reticle.SetPositionAndRotation(ray.GetPoint(distance), eye.rotation);
            reticle.localScale = Vector3.one * (distance / scale * Game.I.feel.reticleSize);
        }
    }
}
