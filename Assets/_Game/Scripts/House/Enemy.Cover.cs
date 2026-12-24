using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Gefecht auf Fordernd und Meisterlich: Wer Schüsse hört, weiß, woher sie kommen, läuft hinter Deckung und erwidert das Feuer von dort. Er lehnt sich
    /// seitlich heraus oder kommt nach oben hoch, schießt und verschwindet wieder. Nur einzelne stoßen vor. Vor Granaten rennen sie weg.
    /// </summary>
    public sealed partial class Enemy
    {
        enum Duty { Offen, Weg, Versteckt, Heraus }

        const float Forget = 15f; // so lange nach dem letzten Kontakt gilt es noch als Gefecht
        const float LocateRange = 24f;

        CoverSearch search;
        CoverSpot spot;
        Duty duty;
        float dutyUntil, nextSearchAt, spotSince;
        int peeks, burstsInPeek;
        Vector3 danger;
        float dangerCheck;
        float heardFire = -100f;
        float holdUntil;
        float seenHiding;
        float fleeUntil, fleeAt = float.PositiveInfinity;
        Vector3 fleeFrom;
        Vector3 sideSpeed;

        /// <summary>Platz, den er hält oder zu dem er läuft.</summary>
        public CoverSpot Spot => spot;
        public bool InCover => spot != null && (duty == Duty.Versteckt || duty == Duty.Heraus);
        /// <summary>Lehnt sich gerade heraus oder schaut über die Deckung.</summary>
        public bool Peeking => duty == Duty.Heraus;
        public bool Fleeing => Time.time < fleeUntil;
        /// <summary>Worauf er achtet: der Spieler oder die Stelle, an der er auftauchen muss.</summary>
        public Vector3 Danger => danger;

        static bool Smart => Mission.Challenge.Skilled;

        Vector3 toldPoint;
        float toldAt = float.PositiveInfinity;

        /// <summary>Ein Kamerad ruft ihm zu, wo der Spieler steht. Das kommt mit etwas Verzögerung an.</summary>
        public void Tell(Vector3 point, float delay)
        {
            if (Mood == Mood.Kampf || toldAt < Time.time + delay) return;
            toldPoint = point;
            toldAt = Time.time + delay;
        }

        void HearTold()
        {
            if (Time.time < toldAt) return;
            toldAt = float.PositiveInfinity;
            if (Mood == Mood.Kampf || shy)
            {
                if (shy) Hear(toldPoint, true, true);
                return;
            }
            // Der Ort ist der von vorhin: Hat sich der Spieler inzwischen bewegt, stimmt er nicht mehr.
            if (Vector3.Distance(toldPoint, Head) < LocateRange && Mathf.Abs(toldPoint.y - Head.y) < 2.2f) Locate(toldPoint);
            else Hear(toldPoint, true, true);
        }

        /// <summary>Ein Schuss des Spielers war zu hören. Er weiß jetzt ungefähr, wo der Spieler steht, und geht in Stellung.</summary>
        void Locate(Vector3 point)
        {
            heardFire = Time.time;
            float vague = Vector3.Distance(point, Head) * 0.05f;
            var guess = point + new Vector3(Random.Range(-vague, vague), 0f, Random.Range(-vague, vague));
            guess.y = point.y - 0.35f;
            if (Mood == Mood.Kampf)
            {
                if (!Sees) lastSeen = guess;
                return;
            }
            Mood = Mood.Kampf;
            awareness = 1f;
            lastSeen = guess;
            seenAt = Time.time - 1.5f;
            readyAt = Time.time + Mission.ReactionTime;
            Searching = advancing = false;
            pressAgain = Time.time + Random.Range(5f, 9f);
            dangerCheck = 0f;
            body.Kneeling = false;
            Stop();
            Leave();
            voice.Say(Sounds.voiceAlert, 0.7f);
        }

        /// <summary>Gibt den Platz auf.</summary>
        void Leave()
        {
            spot = null;
            search?.Stop();
            duty = Duty.Offen;
            body.Tilt = 0f;
            body.Hiding = false;
            nextSearchAt = 0f;
        }

        void Defend()
        {
            body.Aiming = 1f;
            if (Fleeing || Time.time > fleeAt)
            {
                Flee();
                return;
            }
            if (Time.time > dangerCheck || Sees)
            {
                dangerCheck = Time.time + Random.Range(0.6f, 1f);
                danger = Sees || Sight.Open(Head, lastSeen) ? lastSeen : Entry();
            }
            Face(duty == Duty.Weg && Walking && !Sees && !Sight.Open(Head, danger) ? Ahead() : danger);
            if (body.Throwing) return;

            switch (duty)
            {
                case Duty.Offen: Exposed(); break;
                case Duty.Weg: Run(); break;
                case Duty.Versteckt: Wait(); break;
                default: Peek(); break;
            }

            if (duty == Duty.Heraus || shotsLeft > 0 || Time.time < Mathf.Max(seenAt, heardFire) + Forget) return;
            // Lange Ruhe: Er bleibt noch eine Weile in Stellung und lauert.
            holdUntil = Time.time + Random.Range(10f, 22f);
            var keep = danger;
            LoseTrack();
            danger = keep;
            body.Tilt = 0f;
        }

        /// <summary>Hier muss der Spieler durch, wenn er kommt: die erste Stelle auf seinem Weg, die man von hier aus sieht.</summary>
        Vector3 Entry()
        {
            path ??= new NavMeshPath();
            if (!agent.isOnNavMesh || !NavMesh.SamplePosition(lastSeen + Vector3.down * 1.2f, out var from, 1.6f, agent.areaMask)
                || !NavMesh.CalculatePath(from.position, transform.position, agent.areaMask, path) || path.status != NavMeshPathStatus.PathComplete) return lastSeen;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                float length = Vector3.Distance(corners[i - 1], corners[i]);
                for (float at = 0f; at < length; at += 0.45f)
                {
                    var point = Vector3.Lerp(corners[i - 1], corners[i], at / length) + Vector3.up * 1.35f;
                    if (Vector3.Distance(point, Head) < 2.4f) return point;
                    if (Sight.Open(Head, point)) return point;
                }
            }
            return lastSeen;
        }

        bool MaySeeAndShoot => Sees && Time.time >= readyAt && body.AimBlend > 0.9f && Mission.MayAttack();

        /// <summary>Ohne Deckung: schießen, was geht, und dabei nach einem Platz suchen.</summary>
        void Exposed()
        {
            body.Hiding = false;
            body.Tilt = 0f;
            search ??= new CoverSearch(this);
            if (search.Running)
            {
                if (search.Step() && search.Best != null)
                {
                    spot = search.Best;
                    duty = Duty.Weg;
                    dutyUntil = Time.time + 6f;
                    body.Kneeling = false;
                    voice.Say(Sounds.voiceCover, 0.4f);
                    Walk(spot.Position, Mission.Challenge.Dash);
                    return;
                }
                if (!search.Running)
                {
                    nextSearchAt = Time.time + Random.Range(1.6f, 2.6f);
                    body.Kneeling = Random.value < 0.6f; // wenigstens klein machen
                }
            }
            else if (Time.time > nextSearchAt) search.Begin(danger, lastSeen);

            if (shotsLeft > 0) Shoot();
            else if (MaySeeAndShoot) Open(false);
        }

        /// <summary>Auf dem Weg in Deckung schießt er weiter, wenn er den Spieler sieht. Das trifft schlechter, hält aber den Kopf unten.</summary>
        void Run()
        {
            body.Hiding = body.Kneeling = false;
            // Läuft er dem Spieler unterwegs in die Arme, bleibt er stehen und schießt.
            var ahead = Vector3.ProjectOnPlane(lastSeen - transform.position, Vector3.up);
            if (Sees && ahead.magnitude < 3.2f && Vector3.Dot(agent.velocity, ahead) > 0f)
            {
                Stop();
                Leave();
                nextSearchAt = Time.time + 1.2f;
                return;
            }
            if (shotsLeft > 0) Shoot();
            else if (MaySeeAndShoot) Open(false);
            if (!Arrived && Time.time < dutyUntil) return;
            if (Vector3.Distance(transform.position, spot.Position) > 0.6f)
            {
                Leave();
                return;
            }
            Stop();
            peeks = 0;
            spotSince = Time.time;
            Hide(Random.Range(0.25f, 0.8f));
        }

        void Hide(float seconds)
        {
            duty = Duty.Versteckt;
            dutyUntil = Time.time + seconds;
            seenHiding = 0f;
            shotsLeft = 0;
            body.Tilt = 0f;
            body.Kneeling = false;
        }

        /// <summary>Hinter der Deckung. Hier lädt er nach, wirft Granaten und entscheidet, wie es weitergeht.</summary>
        void Wait()
        {
            // Hinter einer hohen Ecke bleibt er oft stehen, sonst duckt er sich weg.
            body.Hiding = !spot.Tall || body.Reloading;
            Slide(0f);
            if (Sees)
            {
                // Der Spieler hat ihn umgangen: Hier ist er nicht mehr sicher.
                seenHiding += Time.deltaTime;
                if (seenHiding > 0.25f)
                {
                    var old = spot.Position;
                    Leave();
                    search.Begin(lastSeen, lastSeen, old);
                    return;
                }
            }
            if (burstsLeft <= 0) Recharge();
            if (body.Reloading || Time.time < dutyUntil) return;

            float quiet = Time.time - Mathf.Max(seenAt, heardFire);
            var skill = Mission.Challenge;
            if (!Sees && Time.time > pressAgain)
            {
                pressAgain = Time.time + Random.Range(4f, 7f);
                if (quiet < 9f && Random.value < skill.Throw && TryThrow()) return;
                if (Time.time > seenAt + 3f && Random.value < skill.Push && Mission.Holding(this) && Advance())
                {
                    Leave();
                    return;
                }
            }
            if (peeks >= 4 && Random.value < 0.5f)
            {
                // Immer dieselbe Stelle ist berechenbar.
                var old = spot.Position;
                Leave();
                search.Begin(danger, lastSeen, old);
                return;
            }
            duty = Duty.Heraus;
            peeks++;
            burstsInPeek = 0;
            dutyUntil = Time.time + Random.Range(1.6f, 3.4f);
            readyAt = Mathf.Max(readyAt, Time.time + 0.3f);
        }

        /// <summary>Herausgelehnt oder über der Kante: schießen, sonst den Winkel halten.</summary>
        void Peek()
        {
            body.Hiding = false;
            body.Kneeling = spot.Low;
            body.Tilt = spot.Side;
            Slide(spot.Side * CoverSearch.StepOut);
            if (shotsLeft > 0)
            {
                Shoot();
                return;
            }
            if (body.Reloading) return;
            if (burstsLeft <= 0 || burstsInPeek > 0 && Time.time > dutyUntil)
            {
                Hide(Random.Range(0.9f, 2f) * Mission.Challenge.Pause);
                return;
            }
            if (MaySeeAndShoot)
            {
                Open(false);
                return;
            }
            if (Time.time < dutyUntil) return;
            // Nichts zu sehen. Weiß er, wo der Spieler steckt, hält er trotzdem hin.
            if (burstsInPeek == 0 && Time.time < Mathf.Max(seenAt, heardFire) + 5f && Random.value < Mission.Challenge.Pressure * 0.6f && Vector3.Distance(Head, danger) < 16f && Mission.MayAttack())
            {
                Open(false);
                return;
            }
            Hide(Random.Range(0.8f, 2.2f));
        }

        /// <summary>Nach einem Feuerstoß: noch einer oder zurück in Deckung.</summary>
        void BurstDone()
        {
            var pause = Mission.Challenge.Pause;
            readyAt = Time.time + Random.Range(1.1f, 1.9f) * pause;
            burstsLeft--;
            if (duty != Duty.Heraus)
            {
                if (duty == Duty.Offen)
                {
                    nextSearchAt = Mathf.Min(nextSearchAt, Time.time);
                    if (burstsLeft <= 0) Recharge();
                    else if (Random.value < 0.6f && !search.Running) Sidestep();
                }
                return;
            }
            burstsInPeek++;
            if (burstsLeft > 0 && Sees && burstsInPeek < 3 && Random.value < 0.5f) readyAt = Time.time + Random.Range(0.25f, 0.45f);
            else Hide(Random.Range(0.9f, 2f) * pause);
        }

        void Recharge()
        {
            burstsLeft = Magazine;
            body.Reload();
            readyAt = Mathf.Max(readyAt, Time.time + EnemyBody.ReloadTime + 0.15f);
        }

        /// <summary>Schiebt sich seitlich aus der Deckung und wieder zurück.</summary>
        void Slide(float side)
        {
            if (!agent.isOnNavMesh) return;
            var way = Vector3.ProjectOnPlane(danger - spot.Position, Vector3.up).normalized;
            var goal = spot.Position + Vector3.Cross(Vector3.up, way) * side;
            var next = Vector3.SmoothDamp(transform.position, goal, ref sideSpeed, 0.13f, 2.2f);
            next.y = transform.position.y;
            agent.Move(next - transform.position);
        }

        /// <summary>Weiter lauern, nachdem es ruhig geworden ist.</summary>
        bool Hold()
        {
            if (!Smart || Time.time > holdUntil || Searching) return false;
            Face(danger);
            body.Aiming = 0.9f;
            body.Kneeling = spot == null || !spot.Tall;
            return true;
        }

        // --- Granaten des Spielers --------------------------------------------------------------

        /// <summary>Eine Granate liegt in der Nähe. Nach einer Schrecksekunde rennt er los, auch aus der besten Deckung.</summary>
        public void Dread(Vector3 grenade)
        {
            if (!Smart || !Alive || Surrendered || Threatening || dummy.Stunned || Fleeing) return;
            fleeFrom = grenade;
            fleeAt = Time.time + Random.Range(0.2f, 0.45f);
            if (Mood == Mood.Kampf) return;
            Mood = Mood.Kampf;
            awareness = 1f;
            lastSeen = Mission.Eye + Vector3.down * 0.35f;
            seenAt = Time.time - 1.5f;
            readyAt = Time.time + Mission.ReactionTime;
        }

        void Flee()
        {
            if (Time.time > fleeAt)
            {
                fleeAt = float.PositiveInfinity;
                Leave();
                advancing = false;
                shotsLeft = 0;
                body.Kneeling = false;
                if (!Escape(out var to)) return;
                fleeUntil = Time.time + (fumes > 0f ? 4f : 2.4f);
                Walk(to, 3.8f);
            }
            if (!Fleeing) return;
            body.Aiming = 0.4f;
            Face(Ahead());
            if (Arrived) fleeUntil = 0f;
        }

        bool Escape(out Vector3 best)
        {
            best = default;
            if (!agent.isOnNavMesh) return false;
            path ??= new NavMeshPath();
            float top = -100f;
            for (int i = 0; i < 24; i++)
            {
                var wish = transform.position + Quaternion.Euler(0f, i * 45f + Random.Range(-15f, 15f), 0f) * Vector3.forward * (2.4f + i / 8 * (fumes > 0f ? 3f : 1.7f));
                if (!NavMesh.SamplePosition(wish, out var spot, 0.6f, agent.areaMask) || !agent.CalculatePath(spot.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0f;
                var corners = path.corners;
                for (int c = 1; c < corners.Length; c++) length += Vector3.Distance(corners[c - 1], corners[c]);
                float value = Mathf.Min(7f, Vector3.Distance(spot.position, fleeFrom)) - 0.35f * length + (Sight.Open(spot.position + Vector3.up * 0.8f, fleeFrom + Vector3.up * 0.2f) ? 0f : 2.5f);
                if (!Masked) value -= 8f * SmokeCloud.GasAt(spot.position + Vector3.up * 1.4f);
                if (value <= top) continue;
                top = value;
                best = spot.position;
            }
            return top > -100f;
        }
    }
}
