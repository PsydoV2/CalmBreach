using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Aufgeben: Aus der Lage wächst Angst, und jeder hat andere Nerven. Reicht es, fällt die Waffe, die Hände gehen hoch, dann kniet er.
    /// Wer aufgegeben hat, greift nie wieder an. Im Visier zu stehen macht am meisten aus, deshalb genügt ruhiges Zielen als Aufforderung.
    /// </summary>
    public sealed partial class Enemy
    {
        const float PointRange = 11.5f;
        const float Grace = 0.6f; // so lange zählt ein Schuss noch zum Gefecht

        [Tooltip("Zielperson: weicht aus, versteckt sich und gibt fast immer auf")] public bool evasive;

        float hurtAt = -100f, surprisedAt = -100f, dazedAt = -100f, calledAt = -100f;
        float pointed, pointedSpeed;
        float cornerCheck;
        bool cornered, shy;
        float yieldedAt, kneelAt;

        /// <summary>Ab so viel Angst gibt er auf. Zu Beginn für jeden gewürfelt.</summary>
        public float Nerve { get; set; }
        public float Fear { get; private set; }

        void RollNerve()
        {
            Nerve = evasive ? Random.Range(0.1f, 0.35f) : Random.Range(0.3f, 1.2f) + (dummy.maxHealth > 100f || role != Role.Wache ? 0.25f : 0f);
            // Ganz selten wehrt sich auch die Zielperson, auf der ruhigsten Stufe nie.
            shy = evasive && Random.value >= (int)Mission.Level * 0.06f;
        }

        /// <summary>Der Spieler hat ihn mit der Waffe im Anschlag im Visier.</summary>
        bool AtGunpoint(float range)
        {
            if (Mission.player.arsenal.Current.Raised < 0.5f) return false;
            var eye = Mission.player.look.cam.transform;
            var chest = dummy.chest.position + Vector3.up * 0.25f;
            float distance = Vector3.Distance(chest, eye.position);
            float wide = Mathf.Max(3f, Mathf.Atan2(0.55f, distance) * Mathf.Rad2Deg);
            if (distance > range || Vector3.Angle(eye.forward, chest - eye.position) > wide && Vector3.Angle(eye.forward, Head - eye.position) > wide) return false;
            return Sight.Clear(eye.position, chest) || Sight.Clear(eye.position, Head);
        }

        bool LosesNerve()
        {
            if (dummy.Stunned) dazedAt = Time.time;
            float distance = Vector3.Distance(Head, Mission.Eye);
            float wanted = AtGunpoint(PointRange) ? Mathf.InverseLerp(PointRange, 5f, distance) : 0f;
            pointed = Mathf.SmoothDamp(pointed, wanted, ref pointedSpeed, 0.28f);
            // Wer noch nichts bemerkt hat, gibt nicht auf, wer gerade schießt, auch nicht. Bei einer Geiselnahme zählt nur die Geduld.
            bool hurt = Time.time < hurtAt + 1.5f;
            if (Mood != Mood.Kampf && !dummy.Stunned && !hurt || Attacking || Threatening)
            {
                Fear = 0f;
                return false;
            }

            if (Time.time > cornerCheck)
            {
                cornerCheck = Time.time + 0.5f;
                var back = Vector3.ProjectOnPlane(Head - Mission.Eye, Vector3.up).normalized;
                cornered = Sight.Reach(Head, back, 1.2f) < 1.1f && FindCover() == null;
            }
            int all = Mission.enemies.Length, left = Mission.Fighting;
            Fear = 0.45f * pointed
                + 0.3f * Mathf.Clamp01((surprisedAt + 4f - Time.time) * 0.5f)
                + 0.3f * Mathf.Clamp01(dazedAt + 2.5f - Time.time)
                + 0.15f * Mathf.Clamp01((hurtAt + 5f - Time.time) * 0.5f) + 0.35f * (1f - dummy.Health / dummy.maxHealth)
                + 0.3f * (all - left) / all + (left == 1 && all > 2 ? 0.3f : 0f)
                + (cornered ? 0.12f : 0f)
                + 0.3f * Mathf.Clamp01((calledAt + 3f - Time.time) * 0.6f)
                + (evasive && Sees ? 0.25f * Mathf.InverseLerp(6f, 2.5f, distance) : 0f);
            if (Fear < Nerve + Mission.Challenge.Grit || dummy.Tumbling) return false; // erst wieder aufrappeln
            // Nur vor den Augen des Spielers, sonst kniete im Nebenzimmer plötzlich jemand.
            return pointed > 0.3f || (hurt && distance < 16f || evasive && distance < 3.2f) && Sight.Clear(Mission.Eye, Head);
        }

        const float CallRange = 14f, CallAgain = 7f;

        /// <summary>Der Spieler ruft ihm zu, dass er aufgeben soll. Derselbe Ruf gleich noch einmal macht keinen Eindruck mehr.</summary>
        public void Challenged()
        {
            if (!Alive || Surrendered || Time.time < calledAt + CallAgain) return;
            float distance = Vector3.Distance(Head, Mission.Eye);
            if (distance > CallRange || !Sight.Clear(Mission.Eye, Head)) return;
            calledAt = Time.time;
            if (gripping)
            {
                patience += 1.5f;
                return;
            }
            if (Mood == Mood.Kampf || Threatening) return;
            // Ahnungslos und plötzlich angerufen: Er fährt herum, zum Schießen kommt er erst später.
            Engage(Mission.Eye);
            surprisedAt = Time.time;
            readyAt += 0.6f;
        }

        public void Surrender()
        {
            if (!Alive || Surrendered) return;
            LetGo();
            Surrendered = true;
            yieldedAt = Time.time;
            kneelAt = Time.time + Random.Range(1.4f, 2f);
            Sees = Searching = hidden = advancing = false;
            shotsLeft = 0;
            Leave();
            awareness = Fear = 0f;
            cover = null;
            Mood = Mood.Ruhig;
            Stop();
            agent.avoidancePriority = 0;
            dummy.Recover();
            body.GiveUp();
            DropShield();
            gun.Drop(transform.forward * 1.1f + transform.right * 0.3f + Vector3.up * 0.4f);
            // Sie soll zu Boden fallen und nicht an ihm lehnen bleiben. Erst jetzt, vorher ist ihr Collider aus.
            foreach (var bone in dummy.bones)
                foreach (var shape in bone.GetComponents<Collider>()) Physics.IgnoreCollision(gun.shape, shape);
            voice.Insist(Sounds.voiceSurrender);
        }

        /// <summary>Hände hoch, dann auf die Knie. Der Kopf folgt dem Spieler.</summary>
        void Yielding()
        {
            voice.Update();
            if (!dummy.friendly && Time.time > yieldedAt + Grace)
            {
                // Ab hier ist er kein Ziel mehr: keine Treffermeldung, keine Trefferhilfe, im Fokus die Farbe der Geiseln.
                dummy.friendly = true;
                dummy.focusColor = new Color(0.35f, 1.9f, 1.7f);
            }
            if (Time.time < kneelAt) Face(Mission.Eye);
            else
            {
                body.OnKnees = true;
                body.AimPoint = Mission.Eye + Vector3.down * (Arrested ? 0.9f : 0f);
            }
        }

        /// <summary>Der Spieler musste zurück zum Zwischenstand: Wer noch kämpft, steht wieder ruhig auf seinem Posten.</summary>
        public void Settle()
        {
            if (!Alive || Surrendered || !isActiveAndEnabled) return;
            LetGo();
            Sees = Searching = hidden = advancing = pressed = false;
            shotsLeft = 0;
            Leave();
            awareness = Fear = pointed = 0f;
            hurtAt = surprisedAt = dazedAt = calledAt = -100f;
            // Auch was schon unterwegs war, gilt nicht mehr: Zurufe, Flucht und der nächste Satz.
            toldAt = fleeAt = float.PositiveInfinity;
            fleeUntil = 0f;
            voice.Hush();
            cover = null;
            Mood = Mood.Ruhig;
            Stop();
            dummy.Recover();
            body.Aiming = 0f;
            body.Kneeling = body.Hiding = false;
            // Nicht direkt neben den Spieler, dann lieber dort, wo er gerade steht.
            if (Vector3.Distance(post, Mission.player.transform.position) > 7f) Post(post, baseYaw);
        }

        /// <summary>Gefesselt. Zählt ab jetzt als ausgeschaltet.</summary>
        public void Arrest()
        {
            if (!Alive || !Surrendered || Arrested) return;
            Arrested = true;
            kneelAt = 0f;
            body.Bind();
        }

        // --- Zielperson -------------------------------------------------------------

        /// <summary>Kämpft nicht, sondern läuft aus dem Blickfeld und duckt sich.</summary>
        void Evade()
        {
            body.Aiming = 0f;
            body.Kneeling = false;
            if (Walking)
            {
                body.Hiding = false;
                Face(Ahead());
                return;
            }
            Face(lastSeen);
            if (Sees && Time.time > Mathf.Max(nextMove, readyAt - 0.4f))
            {
                nextMove = Time.time + 3f;
                if (Refuge(out var spot))
                {
                    voice.Say(Sounds.voiceMove, 0.4f);
                    Walk(spot, 2.7f);
                    return;
                }
            }
            body.Hiding = !Sees || Time.time > readyAt;
            if (Time.time < seenAt + 25f) return;
            Mood = Mood.Aufmerksam;
            heardAt = lastSeen;
            calmAt = Time.time + 25f;
            listenUntil = nextSearch = sweepUntil = 0f;
            awareness = 0.3f;
        }

        /// <summary>Ein Platz außer Sicht, auf dem Weg dorthin läuft er dem Spieler nicht entgegen.</summary>
        bool Refuge(out Vector3 best)
        {
            best = default;
            if (!agent.isOnNavMesh) return false;
            float top = 0f;
            path ??= new NavMeshPath();
            var eye = Mission.Eye;
            for (int i = 0; i < 16 + covers.Length; i++)
            {
                var wish = i < covers.Length ? covers[i].position : transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(2.5f, 9f);
                if (!NavMesh.SamplePosition(wish, out var spot, 0.8f, agent.areaMask) || !agent.CalculatePath(spot.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0f, nearest = 100f;
                var corners = path.corners;
                for (int c = 1; c < corners.Length; c++)
                {
                    length += Vector3.Distance(corners[c - 1], corners[c]);
                    nearest = Mathf.Min(nearest, Vector3.Distance(corners[c] + Vector3.up * 1.5f, eye));
                }
                if (length < 1f || length > 14f || nearest < 1.8f) continue;
                float value = (Sight.Clear(spot.position + Vector3.up * 0.75f, eye) ? 0f : 3f) + 0.25f * Vector3.Distance(spot.position, eye) - 0.12f * length;
                if (value <= top) continue;
                top = value;
                best = spot.position;
            }
            return top > 0f;
        }
    }
}
