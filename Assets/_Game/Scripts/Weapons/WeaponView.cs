using UnityEngine;

namespace CalmBreach
{
    /// <summary>Bewegt das sichtbare Gewehr: Rückstoßfeder, Anlegen, Mitschwingen, Nachladen, Mündungsfeuer, Hülsen.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class WeaponView : MonoBehaviour
    {
        const float FlashTime = 0.045f;

        public Weapon weapon;
        public PlayerMotor motor;
        public PlayerLook look;

        [Header("Haltung")]
        public Vector3 hipPosition = new Vector3(0.14f, -0.175f, 0.33f);
        public Vector3 hipEuler = new Vector3(0f, -1.5f, 0f);
        public float aimDistance = 0.29f;
        public Vector3 sprintOffset = new Vector3(-0.03f, -0.03f, -0.04f);
        public Vector3 sprintEuler = new Vector3(14f, -32f, 12f);

        [Header("Teile")]
        public Transform sight;
        [Tooltip("Ring und Punkt, gebaut für 1 m Abstand")] public Transform reticle;
        public float sightRadius = 0.021f;
        public Transform magazine;
        public Transform bolt;
        public Transform leftHand;
        public Transform ejector;
        public GameObject flash;
        public Light flashLight;

        Spring kickPosition;
        Spring kickRotation;
        Vector3 sway;
        float sprintBlend;
        float flashClock = 1f;
        float flashIntensity;
        float boltKick;
        Vector3 magazineRest, boltRest, handRest;

        void Awake()
        {
            magazineRest = magazine.localPosition;
            boltRest = bolt.localPosition;
            handRest = leftHand.localPosition;
            flashIntensity = flashLight.intensity;
            flash.SetActive(false);
            flashLight.enabled = false;
        }

        void OnEnable()
        {
            weapon.Fired += OnFired;
            weapon.ReloadStageReached += OnReloadStage;
        }

        void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.ReloadStageReached -= OnReloadStage;
        }

        void OnFired()
        {
            var feel = Game.I.feel;
            float factor = weapon.data.recoilFactor;
            float back = Mathf.Lerp(1f, 0.6f, weapon.AimBlend);
            float turn = Mathf.Lerp(1f, 0.35f, weapon.AimBlend);

            kickPosition.Hit(new Vector3(Random.Range(-0.1f, 0.1f) * back, 0.08f, -1f) * (feel.gunKickBack * factor * back), feel.gunSpringFrequency);
            kickRotation.Hit(new Vector3(-feel.gunKickPitch, Random.Range(-0.35f, 0.35f) * feel.gunKickPitch, Random.Range(-1f, 1f) * feel.gunKickRoll) * (factor * turn), feel.gunSpringFrequency);
            boltKick = 1f;

            flashClock = 0f;
            flash.SetActive(true);
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flash.transform.localScale = Vector3.one * Random.Range(0.8f, 1.25f) * Mathf.Lerp(1f, 0.55f, weapon.AimBlend);
            flashLight.enabled = true;

            Game.I.fx.EjectCasing(ejector.position, ejector.rotation, motor.Velocity);
            Game.I.fx.MuzzleSmoke(weapon.muzzle.position, weapon.muzzle.forward);
        }

        void OnReloadStage(ReloadStage stage)
        {
            float frequency = Game.I.feel.gunSpringFrequency;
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
            float dt = Time.deltaTime;
            float aim = Mathf.SmoothStep(0f, 1f, weapon.AimBlend);
            float calm = Mathf.Lerp(1f, 0.12f, aim);

            kickPosition.Step(feel.gunSpringFrequency, feel.gunSpringDamping, dt);
            kickRotation.Step(feel.gunSpringFrequency, feel.gunSpringDamping, dt);

            // Mitschwingen: Die Waffe hängt der Blickbewegung leicht nach.
            var delta = look.FrameDelta;
            var swayTarget = new Vector3(Mathf.Clamp(delta.y, -4f, 4f), Mathf.Clamp(-delta.x, -4f, 4f), Mathf.Clamp(-delta.x, -4f, 4f) * 0.8f) * feel.swayAmount;
            sway = Vector3.Lerp(sway, swayTarget, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));

            float phase = motor.StepPhase * Mathf.PI;
            float walk = motor.MoveWeight * feel.bobAmount * calm;
            var bob = new Vector3(Mathf.Sin(phase) * 0.009f, -Mathf.Abs(Mathf.Cos(phase)) * 0.011f + 0.005f, 0f) * walk;
            float breath = Mathf.Sin(Time.time * 1.7f) * 0.0016f * calm;

            bool sprinting = motor.Sprinting && !weapon.Reloading;
            sprintBlend = Mathf.MoveTowards(sprintBlend, sprinting ? 1f : 0f, dt * (sprinting ? 6f : 14f));
            float run = Mathf.SmoothStep(0f, 1f, sprintBlend) * (1f - aim);

            var reloadPose = AnimateReload(out var reloadEuler);

            var euler = Vector3.Lerp(hipEuler, Vector3.zero, aim) + sprintEuler * run + reloadEuler + sway * calm;
            var rotation = Quaternion.Euler(euler) * Quaternion.Euler(kickRotation.Value);
            var aimPosition = new Vector3(0f, 0f, aimDistance) - transform.InverseTransformPoint(sight.position);
            transform.localRotation = rotation;
            transform.localPosition = Vector3.Lerp(hipPosition, aimPosition, aim) + sprintOffset * run + reloadPose + bob + Vector3.up * breath + kickPosition.Value;

            boltKick = Mathf.MoveTowards(boltKick, 0f, dt / 0.06f);
            if (!weapon.Reloading) bolt.localPosition = boltRest + Vector3.back * (0.055f * boltKick);

            UpdateFlash(dt);
            UpdateReticle();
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
            float main = weapon.ReloadClock / data.reloadTime;
            float total = data.reloadTime + (weapon.ReloadCharges ? data.chargeTime : 0f);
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
                ? Mathf.SmoothStep(0f, 1f, (weapon.ReloadClock - data.reloadTime) / 0.12f)
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, main));
            leftHand.localPosition = Vector3.Lerp(handRest, handAtMag, grab * (1f - release));

            if (weapon.ReloadCharges)
            {
                float charge = (weapon.ReloadClock - data.reloadTime) / data.chargeTime;
                float pull = Mathf.InverseLerp(0.05f, Weapon.BoltBackAt, charge) * (1f - Mathf.InverseLerp(Weapon.BoltForwardAt - 0.05f, Weapon.BoltForwardAt, charge));
                bolt.localPosition = boltRest + Vector3.back * (0.07f * pull);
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
            var eye = weapon.eye;
            var plane = new Plane(sight.forward, sight.position);
            var ray = new Ray(eye.position, eye.forward);
            bool visible = plane.Raycast(ray, out float distance) && Vector3.Distance(ray.GetPoint(distance), sight.position) < sightRadius;
            visible &= weapon.AimBlend > 0.4f;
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
