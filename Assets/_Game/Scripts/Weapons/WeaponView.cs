using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CalmBreach
{
    /// <summary>Bewegt die sichtbare Waffe und zeigt ihre Anbauteile: Rückstoßfeder, Anlegen, Mitschwingen, Nachladen, Mündungsfeuer, Hülsen.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class WeaponView : MonoBehaviour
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

        [Header("Teile")]
        public Transform sight;
        public Fitting[] fittings = new Fitting[0];
        public Transform magazine;
        public Transform bolt;
        public float boltTravel = 0.055f;
        [Tooltip("Vorderschaft, der nach jedem Schuss repetiert wird")] public Transform pump;
        public Transform leftHand;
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

        void Awake()
        {
            magazineRest = magazine.localPosition;
            boltRest = bolt.localPosition;
            handRest = leftHand.localPosition;
            if (pump != null) pumpRest = pump.localPosition;
            flashIntensity = flashLight.intensity;
            flash.SetActive(false);
            flashLight.enabled = false;
        }

        /// <summary>Zeigt genau die gewählten Teile.</summary>
        public void Mount(List<AttachmentData> parts)
        {
            if (bareMuzzle == null) bareMuzzle = weapon.muzzle;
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
        }

        /// <summary>Wo ein Anbauplatz sitzt, in Koordinaten der Waffe. Ist nichts angebaut, zählt die Stelle, an der etwas säße.</summary>
        public Vector3 AnchorOf(AttachmentSlot slot)
        {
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
            boltKick = 0f;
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

        void OnFired()
        {
            var feel = Game.I.feel;
            float factor = weapon.Stats.recoil;
            float back = Mathf.Lerp(1f, 0.6f, weapon.AimBlend);
            float turn = Mathf.Lerp(1f, 0.35f, weapon.AimBlend);

            kickPosition.Hit(new Vector3(Random.Range(-0.1f, 0.1f) * back, 0.08f, -1f) * (feel.gunKickBack * factor * back), feel.gunSpringFrequency);
            kickRotation.Hit(new Vector3(-feel.gunKickPitch, Random.Range(-0.35f, 0.35f) * feel.gunKickPitch, Random.Range(-1f, 1f) * feel.gunKickRoll) * (factor * turn), feel.gunSpringFrequency);
            boltKick = 1f;
            pumpClock = 0f;

            flashClock = 0f;
            flash.SetActive(!weapon.Stats.suppressed);
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flash.transform.localScale = Vector3.one * Random.Range(0.8f, 1.25f) * Mathf.Lerp(1f, 0.55f, weapon.AimBlend);
            flashLight.enabled = !weapon.Stats.suppressed;

            if (pump == null) Eject();
            Game.I.fx.MuzzleSmoke(weapon.muzzle.position, weapon.muzzle.forward);
        }

        void Eject() => Game.I.fx.EjectCasing(ejector.position, ejector.rotation, motor.Velocity, weapon.data);

        void OnReloadStage(ReloadStage stage)
        {
            float frequency = Game.I.feel.gunSpringFrequency;
            if (stage == ReloadStage.Start && pump != null)
            {
                if (pumpClock < PumpBackAt) Eject();
                pumpClock = 10f;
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

        void LateUpdate()
        {
            var feel = Game.I.feel;
            float dt = Game.I.clock.PlayerDelta;
            float aim = Mathf.SmoothStep(0f, 1f, weapon.AimBlend);
            float calm = Mathf.Lerp(1f, 0.12f, aim);

            kickPosition.Step(feel.gunSpringFrequency, feel.gunSpringDamping, dt);
            kickRotation.Step(feel.gunSpringFrequency, feel.gunSpringDamping, dt);

            motion.BlockSprintPose = weapon.Reloading;
            float run = motion.Run * (1f - aim);

            var reloadPose = AnimateReload(out var reloadEuler);

            var euler = Vector3.Lerp(hipEuler, Vector3.zero, aim) + sprintEuler * run + reloadEuler + motion.Sway * calm;
            var rotation = Quaternion.Euler(euler) * Quaternion.Euler(kickRotation.Value);
            var line = optic != null ? optic.sight : sight;
            var aimPosition = new Vector3(0f, 0f, optic != null ? optic.aimDistance : aimDistance) - transform.InverseTransformPoint(line.position);
            var position = Vector3.Lerp(hipPosition, aimPosition, aim) + sprintOffset * run + reloadPose + motion.Bob * calm + kickPosition.Value;

            boltKick = Mathf.MoveTowards(boltKick, 0f, dt / 0.06f);
            if (!weapon.Reloading)
            {
                // Bei leerem Magazin bleibt der Verschluss hinten stehen.
                float back = weapon.Ammo == 0 ? 1f : boltKick;
                bolt.localPosition = boltRest + Vector3.back * (boltTravel * back);
                AnimatePump(dt);
            }
            motion.Place(weapon, position, rotation);

            UpdateFlash(dt);
            UpdateReticle();
        }

        void AnimatePump(float dt)
        {
            if (pump == null) return;
            const float forwardAt = 0.34f, end = 0.5f;
            float before = pumpClock;
            pumpClock += dt;
            if (before < PumpBackAt && pumpClock >= PumpBackAt)
            {
                Game.I.sound.Play(weapon.data.boltBack, Game.I.feel.volumeMechanics, 0.03f);
                Eject();
            }
            if (before < forwardAt + 0.08f && pumpClock >= forwardAt + 0.08f) Game.I.sound.Play(weapon.data.boltForward, Game.I.feel.volumeMechanics, 0.03f);
            float pull = Mathf.SmoothStep(0f, 1f, (pumpClock - PumpBackAt) / 0.1f) * (1f - Mathf.SmoothStep(0f, 1f, (pumpClock - forwardAt) / (end - forwardAt)));
            var offset = Vector3.back * (PumpTravel * pull);
            pump.localPosition = pumpRest + offset;
            leftHand.localPosition = handRest + offset;
        }

        Vector3 AnimateReload(out Vector3 euler)
        {
            euler = Vector3.zero;
            if (!weapon.Reloading)
            {
                magazine.localPosition = magazineRest;
                magazine.gameObject.SetActive(true);
                leftHand.localPosition = handRest;
                return Vector3.zero;
            }

            var data = weapon.data;
            float time = weapon.Stats.reloadTime;
            float main = weapon.ReloadClock / time;
            float total = time + (weapon.ReloadCharges ? data.chargeTime : 0f);
            float remaining = total - weapon.ReloadClock;
            float raised = Mathf.SmoothStep(0f, 1f, weapon.ReloadClock / 0.18f) * Mathf.SmoothStep(0f, 1f, remaining / 0.2f);

            // Altes Magazin fällt, neues kommt mit der linken Hand von unten.
            float drop = Mathf.Clamp01(Mathf.InverseLerp(Weapon.MagOutAt, 0.4f, main));
            float insert = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, Weapon.MagInAt, main));
            bool fresh = main > 0.45f;
            var magOffset = fresh ? new Vector3(-0.05f, -0.24f, -0.03f) * (1f - insert) : Vector3.down * (0.5f * drop * drop);
            magazine.gameObject.SetActive(fresh || drop < 1f);
            magazine.localPosition = magazineRest + magOffset;

            var handAtMag = magazineRest + new Vector3(0f, -0.1f, 0f) + (fresh ? magOffset : Vector3.down * 0.05f);
            float grab = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, Weapon.MagOutAt, main));
            float release = weapon.ReloadCharges
                ? Mathf.SmoothStep(0f, 1f, (weapon.ReloadClock - time) / 0.12f)
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, main));
            leftHand.localPosition = Vector3.Lerp(handRest, handAtMag, grab * (1f - release));

            if (weapon.ReloadCharges)
            {
                float charge = (weapon.ReloadClock - time) / data.chargeTime;
                float pull = Mathf.InverseLerp(0.05f, Weapon.BoltBackAt, charge);
                float shut = 1f - Mathf.InverseLerp(Weapon.BoltForwardAt - 0.05f, Weapon.BoltForwardAt, charge);
                // Der Verschluss steht nach dem letzten Schuss schon offen.
                bolt.localPosition = boltRest + Vector3.back * (boltTravel * (1f + 0.27f * pull) * shut);
                if (pump != null)
                {
                    var offset = Vector3.back * (PumpTravel * pull * shut);
                    pump.localPosition = pumpRest + offset;
                    leftHand.localPosition += offset;
                }
            }

            euler = new Vector3(-16f, 10f, -38f) * raised;
            return new Vector3(-0.02f, 0.075f, 0.03f) * raised;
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
            bool visible = plane.Raycast(ray, out float distance) && Vector3.Distance(ray.GetPoint(distance), line.position) < optic.sightRadius;
            visible &= weapon.AimBlend > 0.4f && !motion.Inspecting;
            reticle.gameObject.SetActive(visible);
            if (!visible) return;
            reticle.SetPositionAndRotation(ray.GetPoint(distance), eye.rotation);
            reticle.localScale = Vector3.one * (distance * Game.I.feel.reticleSize);
        }

        /// <summary>Gedämpfte Feder, unabhängig von der Bildrate.</summary>
        struct Spring
        {
            const float MaxStep = 1f / 240f;
            public Vector3 Value;
            Vector3 velocity;

            public void Hit(Vector3 amount, float frequency)
            {
                Value += amount * 0.35f; // sofort sichtbar, ohne einen Frame zu warten
                velocity += amount * (frequency * 2f * Mathf.PI * 1.1f);
            }

            public void Step(float frequency, float damping, float dt)
            {
                float w = frequency * 2f * Mathf.PI;
                int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxStep), 1, 32);
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    velocity += (-w * w * Value - 2f * damping * w * velocity) * h;
                    Value += velocity * h;
                }
            }
        }
    }
}
