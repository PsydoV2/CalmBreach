using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Was erfahrene Gegner können: von der Seite kommen, nachstoßen, ausweichen, Granaten werfen und mit jedem Augenblick besser treffen.
    /// Wie oft sie das tun, steht je Schwierigkeitsgrad in Challenge. Auf der ruhigsten Stufe tun sie nichts davon.
    /// </summary>
    public sealed partial class Enemy
    {
        const float ThrowNear = 4.5f, ThrowFar = 14f, Flight = 0.95f;
        const int WallMask = Layers.ShotMask & ~(1 << Layers.Target);

        bool advancing;
        float advanceUntil;
        float sightBegan;
        float pressAgain;
        Vector3 throwAt;
        bool throwsGas;

        /// <summary>Ist auf dem Weg um den Spieler herum oder direkt zu ihm.</summary>
        public bool Advancing => advancing;
        public bool Throwing => body.Throwing;

        /// <summary>Trefferchance in diesem Moment: Je länger er den Spieler sieht, desto ruhiger zielt er. Entfernung und Rennen helfen dem Spieler.</summary>
        public float Aim
        {
            get
            {
                if (role == Role.Scharfschütze) return ScopeAim;
                float chance = Mission.HitChance * Mathf.Lerp(1f, 0.6f, Mission.Gloom) * (Choking ? 0.4f : 1f);
                if (!Mission.Challenge.Skilled) return chance;
                float distance = Vector3.Distance(Head, Mission.Eye);
                var pace = Mission.player.motor.Velocity;
                pace.y = 0f;
                chance *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(9f, 26f, distance)) * Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(2f, 4.5f, pace.magnitude));
                if (duty == Duty.Weg) chance *= 0.65f;
                return Mathf.Clamp01(chance * (Sees ? Mathf.Lerp(0.8f, 1.2f, (Time.time - sightBegan) / 1.2f) : 0.65f));
            }
        }

        /// <summary>Der Spieler ist aus dem Blick: Granate, durch die Wand, um ihn herum, hinterher oder den Platz wechseln.</summary>
        void PressOn()
        {
            pressed = true;
            pressAgain = Time.time + Random.Range(1.6f, 3f);
            var skill = Mission.Challenge;
            if (Random.value < skill.Throw && TryThrow()) return;
            if (Random.value >= skill.Pressure) return;
            if (Random.value < skill.Push && Advance()) return;
            if (Random.value < 0.5f && Vector3.Distance(Head, lastSeen) < 12f && Mathf.Abs(Head.y - lastSeen.y) < 1.8f && Mission.MayAttack()) Open();
            else Relocate();
        }

        // --- Vorstoßen -----------------------------------------------------------------

        /// <summary>Sucht einen Weg zum Spieler, möglichst aus einer anderen Richtung als der, die er gerade bewacht.</summary>
        bool Advance()
        {
            if (shy || !agent.isOnNavMesh || !Mission.MayAdvance(this)) return false;
            path ??= new NavMeshPath();
            var direct = Vector3.ProjectOnPlane(lastSeen - Head, Vector3.up);
            float top = 0f;
            var best = Vector3.zero;
            for (int i = 0; i < 14; i++)
            {
                var wish = lastSeen + Vector3.down * 1.2f + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * (Smart ? Random.Range(3.5f, 8f) : Random.Range(1.5f, 6f));
                if (!NavMesh.SamplePosition(wish, out var spot, 1f, agent.areaMask) || !agent.CalculatePath(spot.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0f;
                var corners = path.corners;
                for (int c = 1; c < corners.Length; c++) length += Vector3.Distance(corners[c - 1], corners[c]);
                if (length < 1.5f || length > 24f || corners.Length < 2) continue;
                var arrival = Vector3.ProjectOnPlane(lastSeen - spot.position, Vector3.up);
                float value = 0.6f + Vector3.Angle(direct, arrival) / 90f - 0.045f * length + (Sight.Clear(spot.position + Vector3.up * 1.5f, lastSeen) ? 0.8f : 0f);
                if (value <= top) continue;
                top = value;
                best = spot.position;
            }
            if (top <= 0f) return false;
            advancing = true;
            advanceUntil = Time.time + 12f;
            cover = null;
            body.Hiding = body.Kneeling = false;
            voice.Say(Sounds.voiceMove, 0.6f);
            Walk(best, Mission.Challenge.Pace * 1.05f);
            return true;
        }

        void KeepAdvancing()
        {
            if (Sees)
            {
                // Er hat ihn wieder: stehen bleiben und schießen.
                advancing = false;
                Stop();
                return;
            }
            Face(Sight.Clear(Head, lastSeen) ? lastSeen : Ahead());
            // Dicht dran und noch nichts zu sehen: nicht blind weiter, sondern den Winkel halten.
            bool near = Smart && Vector3.Distance(Head, lastSeen) < 3.2f;
            if (Walking && !near && Time.time < advanceUntil) return;
            advancing = false;
            Stop();
            if (Smart) pressAgain = Time.time + Random.Range(5f, 9f);
            else LoseTrack();
        }

        /// <summary>Verloren: nicht ewig auf dieselbe Stelle zielen, sondern nachsehen.</summary>
        void LoseTrack()
        {
            Mood = Mood.Aufmerksam;
            heardAt = lastSeen;
            calmAt = Time.time + 25f;
            listenUntil = nextSearch = sweepUntil = 0f;
            awareness = 0.3f;
        }

        /// <summary>Zwischen zwei Feuerstößen ein, zwei Schritte zur Seite. Wer stehen bleibt, ist leicht zu treffen.</summary>
        void Sidestep()
        {
            if (!agent.isOnNavMesh) return;
            float side = Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < 2; i++, side = -side)
            {
                var wish = transform.position + transform.right * (side * Random.Range(0.9f, 1.7f));
                if (!NavMesh.SamplePosition(wish, out var spot, 0.3f, agent.areaMask) || NavMesh.Raycast(transform.position, spot.position, out _, agent.areaMask)) continue;
                if (!Sight.Clear(spot.position + Vector3.up * 1.5f, Mission.Eye)) continue;
                body.Kneeling = false;
                Walk(spot.position, 2.4f);
                return;
            }
        }

        // --- Granate ---------------------------------------------------------------------

        /// <summary>Wirft dorthin, wo er den Spieler zuletzt sah, wenn dort weder Freunde noch Geiseln sind und die Bahn frei ist.</summary>
        bool TryThrow()
        {
            if (evasive || role != Role.Wache || Sees || body.Reloading || !Mission.MayThrow) return false;
            float distance = Vector3.Distance(Head, lastSeen);
            if (distance < ThrowNear || distance > ThrowFar || Mathf.Abs(Head.y - lastSeen.y) > 1.3f) return false;
            if (!Physics.Raycast(lastSeen, Vector3.down, out var floor, 3f, WallMask, QueryTriggerInteraction.Ignore)) return false;
            foreach (var friend in Mission.enemies)
                if (friend.Alive && friend.isActiveAndEnabled && Vector3.Distance(friend.transform.position, floor.point) < 4f) return false;
            foreach (var hostage in Mission.hostages)
                if (hostage.dummy.Alive && Vector3.Distance(hostage.transform.position, floor.point) < 6f) return false;
            throwAt = floor.point + Vector3.up * 0.15f;
            throwsGas = Masked && Random.value < 0.5f;
            if (!FreeArc(Hand, Pitch(Hand, throwAt))) return false;
            Mission.Thrown();
            body.Hiding = false;
            Stop();
            readyAt = Mathf.Max(readyAt, Time.time + EnemyBody.ThrowTime + 0.2f);
            voice.Insist(Sounds.voiceGrenade);
            body.Throw(Release);
            return true;
        }

        Vector3 Hand => Head + transform.forward * 0.35f + Vector3.up * 0.2f;

        static Vector3 Pitch(Vector3 from, Vector3 to) => (to - from) / Flight - Physics.gravity * (0.5f * Flight);

        static bool FreeArc(Vector3 from, Vector3 velocity)
        {
            const int steps = 9;
            var at = from;
            for (int i = 1; i < steps; i++)
            {
                float t = Flight * i / steps;
                var next = from + velocity * t + Physics.gravity * (0.5f * t * t);
                if (Physics.Linecast(at, next, WallMask, QueryTriggerInteraction.Ignore)) return false;
                at = next;
            }
            return true;
        }

        void Release()
        {
            if (!Alive || Surrendered || dummy.Stunned) return;
            var grenade = Instantiate(throwsGas ? Mission.player.arsenal.grenades.gasPrefab : Mission.player.arsenal.grenades.fragPrefab, Hand, Random.rotation);
            grenade.hostile = true;
            grenade.fuse = Flight + Mission.Challenge.Fuse;
            grenade.Launch(Pitch(Hand, throwAt));
        }
    }
}
