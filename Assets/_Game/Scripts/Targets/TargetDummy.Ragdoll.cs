using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Zusammenbrechen: Die Kugel stößt vor allem das getroffene Teil, der Körper behält seinen Schwung, die Knie geben nach und
    /// der Oberkörper verliert erst nach einem Moment die Spannung. Nur Druckwellen werfen den ganzen Körper.
    /// </summary>
    public sealed partial class TargetDummy
    {
        const float MaxCarry = 5.5f;      // m/s, die ein Laufender in den Sturz mitnimmt
        const float SettleTime = 1.6f;    // ab dann liegt er schwer und rollt nicht mehr
        const float CalmTime = 7f;
        const float SlumpFrom = 0.45f, SlumpTo = 2.4f, SlumpForce = 5f;
        const float StillTime = 0.5f;
        const float Support = 1.15f;     // Anteil der Schwerkraft an Becken und Brust
        const float LooseDrag = 0.05f, LooseSpin = 0.25f, HeavyDrag = 0.9f, HeavySpin = 5f;

        const float BuckleTime = 0.5f, BuckleForce = 5f;

        readonly float[] buckle = new float[2];
        Vector3[] seenAt, moving;
        int[] parents;
        float limp;       // Sekunden seit dem Sturz
        float footing;
        float still;
        bool resting;
        float slump;      // Seite, zu der die Knie kippen
        float tension;    // so lange hält der Oberkörper noch Spannung

        /// <summary>Sekunden seit dem Zusammenbrechen.</summary>
        public float LimpFor => Alive ? 0f : limp;
        /// <summary>Schwerpunkt des ganzen Körpers.</summary>
        public Vector3 MassCenter
        {
            get
            {
                var sum = Vector3.zero;
                float mass = 0f;
                foreach (var part in bones)
                {
                    sum += part.body.worldCenterOfMass * part.body.mass;
                    mass += part.body.mass;
                }
                return sum / mass;
            }
        }

        void PrepareRagdoll()
        {
            seenAt = new Vector3[bones.Length];
            moving = new Vector3[bones.Length];
            parents = new int[bones.Length];
            // Stiefel rutschen weg, sonst bliebe er mit aufgestellten Knien liegen.
            var slick = new PhysicsMaterial("Stiefel") { dynamicFriction = 0.12f, staticFriction = 0.12f, frictionCombine = PhysicsMaterialCombine.Minimum };
            foreach (int shin in new[] { legs[2], legs[3] })
                if (bones[shin].TryGetComponent<Collider>(out var boot)) boot.sharedMaterial = slick;
            for (int i = 0; i < bones.Length; i++)
            {
                var up = bones[i].transform.parent != null ? bones[i].transform.parent.GetComponent<Hitbox>() : null;
                parents[i] = up != null ? System.Array.IndexOf(bones, up) : -1;
                seenAt[i] = bones[i].transform.position;
                // Dünne Arme drehen sich sonst um ihre Längsachse, als hätten sie kein Gewicht, und zittern in den Gelenken.
                var inertia = bones[i].body.inertiaTensor;
                float most = Mathf.Max(inertia.x, inertia.y, inertia.z);
                bones[i].body.inertiaTensor = Vector3.Max(inertia, Vector3.one * (most * 0.4f)) * 1.25f;
            }
        }

        /// <summary>Merkt sich den Schwung jedes Körperteils, solange noch die Animation führt.</summary>
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!Alive || dt <= 0f) return;
            for (int i = 0; i < bones.Length; i++)
            {
                var now = bones[i].transform.position;
                moving[i] = Vector3.Lerp(moving[i], Vector3.ClampMagnitude((now - seenAt[i]) / dt, MaxCarry), 1f - Mathf.Exp(-25f * dt));
                seenAt[i] = now;
            }
        }

        void Collapse(in HitInfo hit, Hitbox bone)
        {
            var feel = Game.I.feel;
            float force = feel.ragdollForce * hit.ImpactFactor;
            var way = hit.Direction;
            var flat = Vector3.ProjectOnPlane(way, Vector3.up);
            limp = 0f;
            buckle[0] = buckle[1] = 0f;
            footing = transform.position.y;
            Wake();
            slump = Random.value < 0.5f ? -1f : 1f;
            // Ein Kopftreffer nimmt sofort jede Spannung, eine Druckwelle auch.
            tension = bone.head || hit.Blast ? 0f : feel.ragdollTension * Random.Range(0.7f, 1.3f);

            var push = hit.Blast ? way * (force * 0.6f) + Vector3.up * (feel.ragdollLift * 1.4f) : flat * (force * (hit.Blunt ? 0.25f : 0.05f));
            for (int i = 0; i < bones.Length; i++)
            {
                var body = bones[i].body;
                body.linearDamping = LooseDrag;
                body.angularDamping = LooseSpin;
                body.linearVelocity = moving[i] + push;
                body.angularVelocity = Vector3.zero;
            }

            float share = hit.Blast ? 0.35f : bone.head ? 0.55f : bone.damageFactor < 1f ? 0.7f : hit.Blunt ? 0.45f : 0.3f;
            bone.body.AddForceAtPosition(way * (force * share), hit.Point, ForceMode.VelocityChange);
            int struck = System.Array.IndexOf(bones, bone);
            if (parents[struck] >= 0) bones[parents[struck]].body.AddForce(way * (force * share * 0.3f), ForceMode.VelocityChange);

            // Beide Knie knicken ein, nie genau gleich. Ist ein Bein getroffen, geht dieses zuerst weg.
            var right = pelvis.right;
            for (int leg = 0; leg < 2; leg++)
            {
                bool hurt = struck == legs[leg] || struck == legs[leg + 2];
                float give = Random.Range(1.3f, 3f) * (hurt ? 1.6f : 1f) * (hit.Blast ? 0.3f : 1f);
                if (!hit.Blast) buckle[leg] = give;
                bones[legs[leg]].body.AddTorque(right * give, ForceMode.VelocityChange);
                bones[legs[leg + 2]].body.AddTorque(right * (-1.8f * give), ForceMode.VelocityChange);
            }

            // Wer außen getroffen wird, dreht sich weg.
            float spin = feel.ragdollSpin * (hit.Blast ? 1f : 0.35f);
            var chestBody = chestBone.body;
            float side = Mathf.Clamp(Vector3.Dot(Vector3.Cross(hit.Point - chestBody.worldCenterOfMass, way), Vector3.up) * 6f, -1f, 1f);
            chestBody.AddTorque(Vector3.up * (side * spin) + Random.insideUnitSphere * (spin * 0.4f), ForceMode.VelocityChange);
            if (!hit.Blast) return;
            foreach (var part in bones)
                if (part.damageFactor < 1f) part.body.AddTorque(Random.insideUnitSphere * spin, ForceMode.VelocityChange);
        }

        void Wake()
        {
            still = 0f;
            resting = false;
        }

        /// <summary>Ein weiterer Treffer rüttelt den Liegenden noch einmal auf, danach wird er wieder schwer.</summary>
        void Loosen()
        {
            limp = Mathf.Min(limp, SettleTime * 0.5f);
            Wake();
            foreach (var part in bones)
            {
                part.body.linearDamping = LooseDrag;
                part.body.angularDamping = LooseSpin;
            }
        }

        /// <summary>Unter seinem Gewicht geben die Knie immer weiter nach, sonst stünden die Beine steif und er kippte wie ein Brett.</summary>
        void Buckle()
        {
            var right = pelvis.right;
            float fade = 1f - limp / BuckleTime;
            for (int leg = 0; leg < 2; leg++)
            {
                Transform thigh = bones[legs[leg]].transform, shin = bones[legs[leg + 2]].transform;
                if (Quaternion.Angle(thigh.rotation, shin.rotation) > 65f) continue;
                float force = buckle[leg] * BuckleForce * fade;
                bones[legs[leg]].body.AddTorque(right * force, ForceMode.Acceleration);
                bones[legs[leg + 2]].body.AddTorque(right * (-1.6f * force), ForceMode.Acceleration);
            }
        }

        /// <summary>Gelenke sind nicht geölt: Muskeln und Kleidung bremsen jede Bewegung zwischen zwei Körperteilen.</summary>
        void FixedUpdate()
        {
            if (Alive) return;
            if (resting)
            {
                WatchSupport();
                return;
            }
            var feel = Game.I.feel;
            float dt = Time.fixedDeltaTime;
            limp += dt;
            Untangle(dt);
            float tone = tension > 0f ? Mathf.Clamp01(1f - limp / tension) : 0f;
            // Die Beine tragen noch einen Augenblick mit, deshalb sackt er weg, statt frei zu fallen.
            if (tone > 0f && pelvis.position.y > Mathf.Min(footing + 0.35f, seenAt[0].y))
            {
                bones[0].body.AddForce(Physics.gravity * (-Support * tone), ForceMode.Acceleration);
                chestBone.body.AddForce(Physics.gravity * (-Support * tone), ForceMode.Acceleration);
            }
            if (limp < BuckleTime) Buckle();
            float late = Mathf.InverseLerp(SettleTime, SettleTime * 1.5f, limp);
            for (int i = 0; i < bones.Length && !resting; i++)
            {
                if (parents[i] < 0) continue;
                Rigidbody part = bones[i].body, rest = bones[parents[i]].body;
                if (part.IsSleeping()) continue;
                bool leg = System.Array.IndexOf(legs, i) >= 0;
                float hold = 1f - Mathf.Exp(-(feel.ragdollFriction + (leg ? 0f : 10f * tone) + 14f * late) * dt);
                var turn = (part.angularVelocity - rest.angularVelocity) * hold;
                float share = rest.mass / (part.mass + rest.mass);
                part.angularVelocity -= turn * share;
                rest.angularVelocity += turn * (1f - share);
            }

            // Aufgestellte Knie fallen zur Seite.
            if (limp > SlumpFrom && limp < SlumpTo)
                for (int leg = 0; leg < 2; leg++)
                {
                    var knee = bones[legs[leg + 2]];
                    if (knee.transform.position.y < pelvis.position.y + 0.12f) continue;
                    knee.body.AddForce(pelvis.right * (slump * SlumpForce), ForceMode.Acceleration);
                }

            // Ein frei hängender Kopf kreist sonst endlos in seinen Gelenkgrenzen. Bewegt sich der Körper nicht mehr, ruht er ganz.
            still = limp > SettleTime && chestBone.body.linearVelocity.magnitude < 0.15f && bones[0].body.linearVelocity.magnitude < 0.15f ? still + dt : 0f;
            if (caught.Count == 0 && (still > StillTime || limp > CalmTime && chestBone.body.linearVelocity.magnitude < 0.5f))
            {
                if (!SlideOff()) Rest();
                return;
            }

            float heavy = Mathf.InverseLerp(SettleTime * 0.5f, SettleTime * 1.5f, limp);
            if (heavy <= 0f) return;
            foreach (var part in bones)
            {
                part.body.linearDamping = Mathf.Lerp(LooseDrag, HeavyDrag, heavy);
                part.body.angularDamping = Mathf.Lerp(LooseSpin, HeavySpin, heavy);
            }
        }
    }
}
