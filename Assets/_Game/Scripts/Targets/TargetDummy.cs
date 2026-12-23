using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Zielpuppe: zuckt bei Treffern, fällt als Ragdoll in Schussrichtung und kann wieder aufgestellt werden.</summary>
    public sealed class TargetDummy : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const float FlashTime = 0.09f;
        const float PopTime = 0.28f;

        public float maxHealth = 100f;
        public Hitbox[] bones;
        public Transform pelvis;
        public Transform chest;

        Renderer[] renderers;
        Color[] colors;
        MaterialPropertyBlock block;
        Vector3[] restPositions;
        Quaternion[] restRotations;
        float health;
        float flash;
        Vector3 flinch;
        float pop = 1f;
        float nextThud;
        bool wasFlashing;

        public event Action<TargetDummy> Died;
        public bool Alive { get; private set; } = true;
        public float Health => health;

        void Awake()
        {
            health = maxHealth;
            restPositions = new Vector3[bones.Length];
            restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                restPositions[i] = bones[i].transform.localPosition;
                restRotations[i] = bones[i].transform.localRotation;
                bones[i].body.solverIterations = 14;
                bones[i].body.maxAngularVelocity = 25f;
                bones[i].body.maxDepenetrationVelocity = 3f;
            }

            block = new MaterialPropertyBlock();
            renderers = pelvis.GetComponentsInChildren<Renderer>();
            colors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) colors[i] = renderers[i].sharedMaterial.GetColor(BaseColor);
            SetPhysics(false);
        }

        public HitResult TakeHit(in HitInfo hit, Hitbox bone)
        {
            flash = 1f;
            if (!Alive)
            {
                // Liegende Puppen reagieren noch, geben aber keine Trefferwertung mehr.
                bone.body.AddForceAtPosition(hit.Direction * (Game.I.feel.ragdollForce * 0.4f), hit.Point, ForceMode.VelocityChange);
                return HitResult.None;
            }

            health -= hit.Damage * bone.damageFactor;
            if (health > 0f)
            {
                var axis = transform.InverseTransformDirection(Vector3.Cross(Vector3.up, hit.Direction));
                flinch = axis * 16f;
                return bone.head ? HitResult.Head : HitResult.Body;
            }

            Fall(hit, bone);
            return bone.head ? HitResult.HeadKill : HitResult.Kill;
        }

        void Fall(in HitInfo hit, Hitbox bone)
        {
            Alive = false;
            var feel = Game.I.feel;
            float force = feel.ragdollForce * hit.ImpactFactor;
            var push = hit.Direction * (force * 0.65f) + Vector3.up * feel.ragdollLift;

            pop = 1f;
            pelvis.localScale = Vector3.one;
            SetPhysics(true);
            foreach (var part in bones) part.body.linearVelocity = push;
            bone.body.AddForceAtPosition(hit.Direction * force, hit.Point, ForceMode.VelocityChange);
            nextThud = Time.time + 0.12f;
            Died?.Invoke(this);
        }

        public void OnBoneCollision(Collision collision)
        {
            if (Alive || Time.time < nextThud || collision.relativeVelocity.sqrMagnitude < 4f) return;
            nextThud = Time.time + 0.35f;
            var contact = collision.GetContact(0);
            Game.I.sound.Play(Game.I.sounds.bodyFall, Game.I.feel.volumeMechanics * 0.8f, 0.1f, contact.point);
            Game.I.fx.Dust(contact.point, contact.normal, 5);
        }

        /// <summary>Stellt die Puppe an ihrem Platz wieder auf.</summary>
        public void StandUp()
        {
            SetPhysics(false);
            for (int i = 0; i < bones.Length; i++)
                bones[i].transform.SetLocalPositionAndRotation(restPositions[i], restRotations[i]);
            health = maxHealth;
            flinch = Vector3.zero;
            pop = 0f;
            pelvis.localScale = Vector3.one * 0.01f;
            Alive = true;
        }

        void SetPhysics(bool active)
        {
            foreach (var part in bones)
            {
                part.body.isKinematic = !active;
                part.body.interpolation = active ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
                part.body.collisionDetectionMode = active ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (Alive)
            {
                flinch = Vector3.Lerp(flinch, Vector3.zero, 1f - Mathf.Exp(-9f * dt));
                float breath = Mathf.Sin(Time.time * 1.6f + transform.position.x) * 1.2f;
                chest.localRotation = Quaternion.Euler(flinch + new Vector3(breath, 0f, 0f));

                if (pop < 1f)
                {
                    pop = Mathf.Min(1f, pop + dt / PopTime);
                    float p = pop - 1f;
                    pelvis.localScale = Vector3.one * Mathf.Max(0.01f, 1f + 2.7f * p * p * p + 1.7f * p * p);
                }
            }

            flash = Mathf.MoveTowards(flash, 0f, dt / FlashTime);
            if (flash > 0f || wasFlashing) ApplyFlash();
            wasFlashing = flash > 0f;
        }

        void ApplyFlash()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (flash > 0f)
                {
                    block.SetColor(BaseColor, Color.Lerp(colors[i], new Color(1.7f, 1.35f, 0.95f), flash * 0.6f));
                    renderers[i].SetPropertyBlock(block);
                }
                else renderers[i].SetPropertyBlock(null);
            }
        }
    }
}
