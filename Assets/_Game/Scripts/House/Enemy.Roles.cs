using UnityEngine;

namespace CalmBreach
{
    public enum Role { Wache, Schildträger, Scharfschütze }

    /// <summary>
    /// Zwei Rollen, die ein anderes Vorgehen verlangen. Der Schildträger dreht sich langsam und schiebt sich als wandelnde Deckung näher, zum
    /// Schießen und Nachladen muss er den Schild etwas wegnehmen. Der Scharfschütze bleibt auf seinem Posten, sieht sehr weit und trifft hart,
    /// kündigt aber jeden Schuss mit einem Blitzen an und ist aus der Nähe unbeholfen.
    /// </summary>
    public sealed partial class Enemy
    {
        const float ShieldTurn = 62f, ShieldNear = 4.2f, ShieldFar = 6f, ShieldPace = 1.15f;
        const float SniperNear = 6f, SniperPause = 1.9f;

        [Header("Rolle")]
        public Role role;
        [Tooltip("Nur beim Schildträger")] public EnemyShield shield;
        [Tooltip("Nur beim Scharfschützen")] public EnemyScope scope;
        [Tooltip("So weit sieht er bei gutem Licht")] public float viewRange = ViewRange;

        float staggeredUntil, steady, nextStep, peekUntil;
        int shotsHere;

        public bool Staggered => Time.time < staggeredUntil;
        /// <summary>Wie weit der Scharfschütze mit dem Zielen ist, bei 1 schießt er.</summary>
        public float Steady => steady;

        /// <summary>Etwas prallt auf den Schild: Er weiß jetzt, woher es kommt.</summary>
        public void ShieldStruck(float force)
        {
            if (!Alive || Surrendered) return;
            body.Struck(force);
            if (Mood != Mood.Kampf) Engage(Mission.Eye);
            else
            {
                lastSeen = Mission.Eye;
                seenAt = Time.time;
            }
        }

        /// <summary>Der Druck war zu groß, der Schild klappt kurz zur Seite.</summary>
        public void Stagger(float seconds)
        {
            staggeredUntil = Time.time + seconds;
            shotsLeft = 0;
            readyAt = Mathf.Max(readyAt, staggeredUntil + 0.3f);
        }

        void DropShield()
        {
            if (shield != null) shield.Drop(transform.forward * 0.8f - transform.right * 0.4f + Vector3.up * 0.5f);
        }

        /// <summary>Stellt Schild und Zielfernrohr, in jeder Stimmung.</summary>
        void Bear()
        {
            if (shield != null)
            {
                body.ShieldUp = Mood == Mood.Ruhig && awareness < 0.35f ? 0f : 1f;
                body.ShieldAside = Staggered || dummy.Stunned ? 1f : body.Reloading ? 0.6f : Time.time < peekUntil || shotsLeft > 0 ? 0.35f : 0f;
            }
            if (scope == null) return;
            if (Mood != Mood.Kampf || dummy.Stunned) steady = 0f;
            scope.Steady = steady;
            scope.Target = lastSeen;
        }

        /// <summary>Kampf in einer der beiden Rollen.</summary>
        void PlayRole()
        {
            if (Fleeing || Time.time > fleeAt)
            {
                steady = 0f;
                Flee();
                return;
            }
            body.Aiming = 1f;
            body.Hiding = false;
            body.Tilt = 0f;
            if (role == Role.Schildträger) Bulwark();
            else Snipe();
        }

        // --- Schildträger -----------------------------------------------------------------

        void Bulwark()
        {
            Face(Sees || !Walking || Sight.Clear(Head, lastSeen) ? lastSeen : Ahead());
            var way = Vector3.ProjectOnPlane(lastSeen - transform.position, Vector3.up);
            // Steht er, kniet er sich hinter den Schild, sobald niemand mehr zu sehen ist.
            body.Kneeling = Smart && !Walking && !Sees && Time.time > seenAt + 1.2f;
            if (shotsLeft > 0)
            {
                peekUntil = Time.time + 0.4f;
                if (Time.time > nextShot - 0.05f) Shoot();
                return;
            }
            if (Sees && !Staggered && !body.Reloading && body.AimBlend > 0.9f && Vector3.Angle(transform.forward, way) < 24f)
            {
                // Erst schiebt er den Schild zur Seite, dann schießt er.
                if (Time.time > readyAt - 0.35f) peekUntil = Time.time + 0.2f;
                if (Time.time >= readyAt && Mission.MayAttack())
                {
                    Open(false);
                    nextShot = Time.time + 0.12f;
                    return;
                }
            }
            if (Time.time > nextStep && !Staggered)
            {
                nextStep = Time.time + 0.5f;
                float distance = way.magnitude;
                bool wants = Smart && Mathf.Abs(lastSeen.y - Head.y) < 2.2f && (Sees ? distance > ShieldFar : distance > ShieldNear && Time.time > seenAt + 2f);
                if (wants && (Walking || Mission.MayAdvance(this))) Walk(lastSeen + Vector3.down * 1.2f, ShieldPace);
                else if (Walking && distance < ShieldNear) Stop();
                if (!wants) Stop();
            }
            if (Time.time > Mathf.Max(seenAt, heardFire) + Forget)
            {
                Stop();
                LoseTrack();
            }
        }

        // --- Scharfschütze ----------------------------------------------------------------

        /// <summary>So lange braucht er zum Zielen. In dieser Zeit blitzt sein Fernrohr.</summary>
        float SteadyTime => 0.55f + 1.35f * Mission.Challenge.Reaction;

        void Snipe()
        {
            if (Walking)
            {
                steady = 0f;
                body.Kneeling = false;
                Face(Ahead());
                return;
            }
            Face(lastSeen);
            float near = Vector3.Distance(Head, lastSeen);
            // Kniend zittert nichts. Nur wenn er so noch etwas sieht.
            if (Time.time < readyAt - 0.6f) body.Kneeling = true;
            else if (!Sees && Time.time > seenAt + 0.5f) body.Kneeling = false;
            bool ready = Sees && Time.time >= readyAt && !body.Reloading && body.AimBlend > 0.9f;
            // Wer von der Seite kommt oder dicht vor ihm steht, bringt ihn aus der Ruhe.
            steady = ready ? steady + Time.deltaTime / (SteadyTime * (near < SniperNear ? 0.7f : 1f)) : Mathf.MoveTowards(steady, 0f, Time.deltaTime * 1.6f);
            if (steady >= 1f && Mission.MayAttack())
            {
                steady = 0f;
                shotsLeft = 1;
                nextShot = 0f;
                Shoot();
                return;
            }
            steady = Mathf.Min(steady, 1f);
            if (Time.time > Mathf.Max(seenAt, heardFire) + Forget)
            {
                holdUntil = Time.time + Random.Range(10f, 20f);
                LoseTrack();
            }
        }

        /// <summary>Nach einem Feuerstoß.</summary>
        void RoleBurstDone()
        {
            float pause = Mathf.Lerp(1f, Mission.Challenge.Pause, 0.6f);
            if (role == Role.Schildträger)
            {
                readyAt = Time.time + Random.Range(1f, 1.7f) * pause;
                peekUntil = Time.time + 0.25f;
                if (--burstsLeft > 0) return;
                Recharge();
                return;
            }
            Game.I.sound.Play(gun.data.boltForward, Game.I.feel.volumeMechanics * 1.2f, 0.04f, gun.transform.position, 1f);
            readyAt = Time.time + SniperPause * pause;
            // Auf höheren Stufen wechselt er nach ein paar Schüssen den Platz.
            if (++shotsHere < 3 || !Smart || places.Length < 2) return;
            shotsHere = 0;
            var next = places[Random.Range(0, places.Length)];
            if ((next.position - transform.position).sqrMagnitude > 1f && !Mission.Taken(next, this)) Walk(next.position, Mission.Challenge.Dash);
        }

        /// <summary>Trefferchance des Scharfschützen: weit weg sicher, aus der Nähe hinderlich.</summary>
        float ScopeAim
        {
            get
            {
                var pace = Mission.player.motor.Velocity;
                pace.y = 0f;
                float distance = Vector3.Distance(Head, Mission.Eye);
                return Mathf.Clamp01(0.85f * (distance < SniperNear ? 0.45f : 1f) * Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(1.8f, 4.2f, pace.magnitude)) * Mathf.Lerp(1f, 0.5f, Mission.Gloom) * (Choking ? 0.3f : 1f)) * Mathf.Lerp(0.75f, 1f, Mission.Challenge.Accuracy - 0.6f);
            }
        }
    }
}
