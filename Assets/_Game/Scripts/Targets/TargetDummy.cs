using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Zielpuppe: das getroffene Körperteil zuckt, sie blutet, fällt als Ragdoll in Schussrichtung und kann wieder aufgestellt werden.</summary>
    public sealed partial class TargetDummy : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const float FlinchFrequency = 2.6f; // der Körper gibt nach und federt zurück
        const float FlashTime = 0.09f;
        const float PopTime = 0.28f;

        public float maxHealth = 100f;
        [Tooltip("Geisel: Treffer geben keine Rückmeldung als Erfolg")] public bool friendly;
        public Hitbox[] bones;
        public Transform pelvis;
        public Transform chest;
        public Transform head;
        [Tooltip("Färbung in der Zeitlupe")] [ColorUsage(false, true)] public Color focusColor = new Color(2.6f, 0.75f, 0.25f);
        [Tooltip("Beide Oberarme, danach beide Unterarme")] public Transform[] arms;

        Renderer[] renderers;
        Color[] colors;
        MaterialPropertyBlock block;
        Vector3[] restPositions;
        Quaternion[] restRotations;
        float health;
        float stunnedUntil;
        float stun;
        [HideInInspector] public Hitbox chestBone;
        float flash;
        Spring[] flinch;
        float poolAt = float.PositiveInfinity;
        float pop = 1f;
        float nextThud;
        bool wasTinted;
        Tumble tumble;
        int[] legs;

        /// <summary>Haltung je Knochen, wird vor Atmung und Zucken angewendet.</summary>
        public Quaternion[] Pose { get; private set; }
        /// <summary>So tief sitzt das Becken unter der stehenden Höhe.</summary>
        public float Drop { get; set; }
        public float StunWeight => Mathf.SmoothStep(0f, 1f, stun);

        public event Action<TargetDummy> Died;
        public event Action<TargetDummy> Hurt;
        public bool Alive { get; private set; } = true;
        public float Health => health;
        public bool Stunned => Alive && Time.time < stunnedUntil;
        /// <summary>Umgeworfen und noch nicht wieder auf den Beinen.</summary>
        public bool Tumbling => Alive && tumble.Active;
        /// <summary>Liegt umgeworfen am Boden, lebt aber.</summary>
        public bool Floored => Alive && tumble.Down;

        void Awake()
        {
            health = maxHealth;
            chestBone = chest.GetComponent<Hitbox>();
            restPositions = new Vector3[bones.Length];
            restRotations = new Quaternion[bones.Length];
            flinch = new Spring[bones.Length];
            Pose = new Quaternion[bones.Length];
            for (int i = 0; i < Pose.Length; i++) Pose[i] = Quaternion.identity;
            for (int i = 0; i < bones.Length; i++)
            {
                restPositions[i] = bones[i].transform.localPosition;
                restRotations[i] = bones[i].transform.localRotation;
                bones[i].body.solverIterations = 14;
                bones[i].body.solverVelocityIterations = 4;
                bones[i].body.maxAngularVelocity = 30f;
                bones[i].body.maxDepenetrationVelocity = 3f;
            }

            legs = Array.ConvertAll(new[] { "Oberschenkel links", "Oberschenkel rechts", "Unterschenkel links", "Unterschenkel rechts" }, n => Array.FindIndex(bones, b => b.name == n));

            PrepareRagdoll();
            PrepareUnstick();
            block = new MaterialPropertyBlock();
            renderers = pelvis.GetComponentsInChildren<Renderer>();
            colors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) colors[i] = renderers[i].sharedMaterial.GetColor(BaseColor);
            SetPhysics(false);
        }

        public HitResult TakeHit(in HitInfo hit, Hitbox bone)
        {
            flash = 1f;
            var game = Game.I;
            if (!hit.Blunt)
            {
                game.fx.Blood(hit.Point, hit.Direction, (bone.head ? 1.5f : 1f) * Mathf.Clamp(hit.Damage / 45f, 0.35f, 1.6f), bone.body.GetComponent<Collider>());
                game.fx.Wound(hit.Point, hit.Normal, bone.transform, hit.Direction, bone.body.GetComponent<Collider>());
                Bleed(hit.Point, bone.transform);
            }
            game.sound.Play(game.sounds.impactBody, game.feel.volumeFeedback * 0.8f, 0.1f, hit.Point);

            if (!Alive)
            {
                // Liegende Puppen reagieren noch, geben aber keine Trefferwertung mehr.
                Loosen();
                bone.body.AddForceAtPosition(hit.Direction * (game.feel.ragdollForce * (bone.damageFactor < 1f ? 0.6f : 0.38f) * hit.ImpactFactor), hit.Point, ForceMode.VelocityChange);
                return HitResult.None;
            }

            health -= hit.Damage * bone.damageFactor;
            if (health > 0f)
            {
                Flinch(hit.Direction, bone);
                Hurt?.Invoke(this);
                if (friendly) return HitResult.None;
                return bone.head ? HitResult.Head : HitResult.Body;
            }

            Fall(hit, bone);
            if (friendly) return HitResult.None;
            return bone.head ? HitResult.HeadKill : HitResult.Kill;
        }

        void Fall(in HitInfo hit, Hitbox bone)
        {
            Alive = false;
            tumble = default;
            pop = 1f;
            pelvis.localScale = Vector3.one;
            SetPhysics(true);
            Collapse(hit, bone);

            if (!hit.Blunt) poolAt = Time.time + 1.1f;
            nextThud = Time.time + 0.12f;
            Died?.Invoke(this);
        }

        /// <summary>Das getroffene Teil schlägt aus, der Oberkörper geht etwas mit.</summary>
        void Flinch(Vector3 direction, Hitbox bone)
        {
            var axis = transform.InverseTransformDirection(Vector3.Cross(Vector3.up, direction)) * Game.I.feel.flinchAngle;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == bone) flinch[i].Hit(axis * (bone.damageFactor < 1f ? 1.4f : 0.7f), FlinchFrequency);
                else if (bones[i].transform == chest) flinch[i].Hit(axis * 0.35f, FlinchFrequency);
            }
        }

        /// <summary>Geblendet oder überrumpelt: hält sich die Augen zu und taumelt.</summary>
        public void Stun(float seconds)
        {
            if (Alive) stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
        }

        /// <summary>Wieder bei Sinnen, die Haltung blendet weich zurück.</summary>
        public void Recover() => stunnedUntil = 0f;

        /// <summary>Eine Druckwelle wirft ihn um, ohne ihn zu töten. Er liegt seconds lang und steht dann wieder auf.</summary>
        public void Knock(Vector3 direction, float seconds)
        {
            if (Alive) Stun(tumble.Begin(transform.InverseTransformDirection(direction), seconds));
        }

        public void OnBoneCollision(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (Alive || Time.time < nextThud || speed < 1.6f) return;
            nextThud = Time.time + 0.22f;
            var contact = collision.GetContact(0);
            Game.I.sound.Play(Game.I.sounds.bodyFall, Game.I.feel.volumeMechanics * Mathf.Lerp(0.25f, 0.9f, Mathf.InverseLerp(1.6f, 5f, speed)), 0.1f, contact.point);
            if (speed > 3f) Game.I.fx.Dust(contact.point, contact.normal, 3);
        }

        /// <summary>Stellt die Puppe an ihrem Platz wieder auf.</summary>
        public void StandUp()
        {
            Game.I.fx.ReleaseWounds(transform);
            bleeding = 0f;
            Release(true);
            pulling = 0f;
            slides = 0;
            woundBone = null;
            poolAt = float.PositiveInfinity;
            SetPhysics(false);
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].transform.SetLocalPositionAndRotation(restPositions[i], restRotations[i]);
                flinch[i] = default;
            }
            health = maxHealth;
            stunnedUntil = stun = 0f;
            tumble = default;
            pop = 0f;
            pelvis.localScale = Vector3.one * 0.01f;
            Alive = true;
            for (int i = 0; i < bones.Length; i++)
            {
                seenAt[i] = bones[i].transform.position;
                moving[i] = Vector3.zero;
            }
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
                stun = Mathf.MoveTowards(stun, Stunned ? 1f : 0f, dt / 0.25f);
                float breath = Mathf.Sin(Time.time * 1.6f + transform.position.x) * 1.2f;
                if (tumble.Active)
                {
                    tumble.Step(dt);
                    if (tumble.Landed)
                    {
                        Game.I.sound.Play(Game.I.sounds.bodyFall, Game.I.feel.volumeMechanics * 0.8f, 0.1f, pelvis.position);
                        Game.I.fx.Dust(pelvis.position, Vector3.up, 6);
                    }
                }
                for (int i = 0; i < bones.Length; i++)
                {
                    flinch[i].Step(FlinchFrequency, 0.55f, dt);
                    var turn = flinch[i].Value;
                    if (bones[i].transform == chest) turn.x += breath;
                    if (stun > 0f) turn += StunPose(bones[i].transform) * (Mathf.SmoothStep(0f, 1f, stun) * (tumble.Active ? 1f - 0.8f * tumble.Weight : 1f));
                    var pose = Pose[i];
                    int leg = tumble.Active ? Array.IndexOf(legs, i) : -1;
                    if (leg >= 0) pose = Quaternion.Slerp(pose, Quaternion.Euler(leg < 2 ? tumble.Bend : -2f * tumble.Bend, 0f, 0f), tumble.Weight);
                    bones[i].transform.localRotation = Quaternion.AngleAxis(turn.magnitude, turn) * pose * restRotations[i];
                }
                pelvis.localPosition = restPositions[0] + Vector3.down * Drop;
                if (tumble.Active) tumble.Place(pelvis, restPositions[0]);

                if (pop < 1f)
                {
                    pop = Mathf.Min(1f, pop + dt / PopTime);
                    float p = pop - 1f;
                    pelvis.localScale = Vector3.one * Mathf.Max(0.01f, 1f + 2.7f * p * p * p + 1.7f * p * p);
                }
            }

            UpdateBleeding(dt);
            if (Time.time >= poolAt)
            {
                poolAt = float.PositiveInfinity;
                Game.I.fx.Pool(WoundPoint);
            }

            flash = Mathf.MoveTowards(flash, 0f, dt / FlashTime);
            float glow = Alive ? Game.I.clock.Focus * Game.I.feel.focusLook : 0f;
            bool tinted = flash > 0f || glow > 0f;
            if (tinted || wasTinted) ApplyTint(glow);
            wasTinted = tinted;
        }

        // Vorne ist -Z, positive Drehung um X hebt die Arme nach vorn.
        Vector3 StunPose(Transform bone)
        {
            float t = Time.time * 2.6f + transform.position.x;
            if (bone == chest) return new Vector3(-16f + Mathf.Sin(t) * 5f, 0f, Mathf.Cos(t * 0.8f) * 9f);
            if (bone == head) return new Vector3(-18f, Mathf.Sin(t * 1.3f) * 12f, 0f);
            int arm = Array.IndexOf(arms, bone);
            if (arm < 0) return Vector3.zero;
            return new Vector3(arm < 2 ? 62f : 108f, 0f, 0f);
        }

        /// <summary>Kurzes Aufhellen beim Treffer. Im Fokus heben sich lebende Ziele farbig vom entsättigten Raum ab.</summary>
        void ApplyTint(float glow)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (flash > 0f || glow > 0f)
                {
                    var color = Color.Lerp(colors[i], focusColor, glow * 0.55f);
                    block.SetColor(BaseColor, Color.Lerp(color, new Color(1.7f, 1.35f, 0.95f), flash * 0.12f));
                    renderers[i].SetPropertyBlock(block);
                }
                else renderers[i].SetPropertyBlock(null);
            }
        }
    }
}
