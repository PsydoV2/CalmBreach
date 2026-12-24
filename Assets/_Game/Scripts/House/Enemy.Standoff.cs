using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Geiselnahme, höchstens einmal je Einsatz: Er kniet sich hinter eine Geisel und hält die Pistole auf sie, schießt aber nie auf sie.
    /// Auswege: gezielter Schuss, Blendgranate oder ruhig im Visier behalten, bis er aufgibt. Wer stürmt oder danebenschießt, bringt ihn dazu,
    /// die Geisel wegzustoßen und normal weiterzukämpfen.
    /// </summary>
    public sealed partial class Enemy
    {
        const float Behind = 0.42f, Beside = 0.22f;

        Hostage captive;
        bool gripping;
        Vector3 gripSpot;
        float gripYaw, gripTurn, grippedAt;
        float threatCheck;
        float patience;

        /// <summary>Ist auf dem Weg zu einer Geisel oder hält sie fest.</summary>
        public bool Threatening => captive != null;
        public bool Gripping => gripping;
        public Hostage Captive => captive;
        /// <summary>So lange muss man ihn ruhig im Visier behalten.</summary>
        public float Patience => 6f + 13f * Mission.Challenge.Grit;

        bool TryThreaten()
        {
            if (!Mission.MayThreaten || !body.oneHanded || evasive || shotsLeft > 0 || Time.time < threatCheck) return false;
            threatCheck = Time.time + 0.3f;
            if (!agent.isOnNavMesh) return false;
            foreach (var hostage in Mission.hostages)
            {
                var at = hostage.transform.position;
                float distance = Vector3.Distance(at, transform.position);
                if (hostage.Free || !hostage.dummy.Alive || !hostage.isActiveAndEnabled || distance > 6f || Mathf.Abs(at.y - transform.position.y) > 1f) continue;
                var toPlayer = Vector3.ProjectOnPlane(Mission.Eye - at, Vector3.up);
                // Nur wenn er vor dem Spieler dort ist
                if (toPlayer.magnitude < Mathf.Max(3f, distance * 0.8f) || !Sight.Clear(Head, hostage.dummy.head.position + Vector3.up * 0.1f)) continue;
                if (!PlaceBehind(at, Quaternion.LookRotation(toPlayer).eulerAngles.y)) continue;
                Mission.ThreatDice = 2f;
                captive = hostage;
                hostage.Captor = this;
                patience = 0f;
                cover = null;
                Leave();
                Walk(gripSpot, 2.3f);
                grippedAt = Time.time + 6f; // bis dahin muss er da sein
                return true;
            }
            return false;
        }

        static Vector3 GripPlace(Vector3 hostage, float yaw) => hostage + Quaternion.Euler(0f, yaw, 0f) * new Vector3(Beside, 0f, -Behind);

        /// <summary>Freier Platz hinter der Geisel, möglichst genau gegenüber vom Spieler.</summary>
        bool PlaceBehind(Vector3 hostage, float yaw)
        {
            path ??= new NavMeshPath();
            foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f })
            {
                if (!NavMesh.SamplePosition(GripPlace(hostage, yaw + turn), out var spot, 0.15f, agent.areaMask)) continue;
                if (!agent.CalculatePath(spot.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                gripYaw = yaw + turn;
                gripSpot = spot.position;
                return true;
            }
            return false;
        }

        void Threaten()
        {
            body.Hiding = false;
            if (captive.Free || !captive.dummy.Alive)
            {
                LetGo();
                return;
            }
            if (!gripping)
            {
                body.Aiming = 0.5f;
                body.Kneeling = false;
                Face(Walking ? Ahead() : captive.dummy.head.position);
                if (Walking && Time.time < grippedAt) return;
                if (Vector3.Distance(transform.position, gripSpot) > 0.5f)
                {
                    BreakStandoff();
                    return;
                }
                Stop();
                gripping = true;
                gripTurn = 0f;
                grippedAt = Time.time;
                body.Kneeling = true;
                body.Captive = captive.dummy;
                voice.Insist(Sounds.voiceThreaten);
            }

            // Beide drehen sich langsam mit, sobald der Spieler deutlich herumgeht.
            float dt = Time.deltaTime;
            var way = Vector3.ProjectOnPlane(Mission.Eye - captive.transform.position, Vector3.up);
            float wanted = way.sqrMagnitude > 0.01f && Sees ? Quaternion.LookRotation(way).eulerAngles.y : gripYaw;
            if (Mathf.Abs(Mathf.DeltaAngle(gripYaw, wanted)) < 18f) wanted = gripYaw;
            if (dt > 0f) gripYaw = Mathf.SmoothDampAngle(gripYaw, wanted, ref gripTurn, 0.7f, 70f, dt);
            captive.Turn(gripYaw);
            var step = GripPlace(captive.transform.position, gripYaw) - transform.position;
            step.y = 0f;
            agent.Move(Vector3.ClampMagnitude(step * (1f - Mathf.Exp(-6f * dt)), 0.8f * dt));
            body.AimPoint = lastSeen;
            float yaw = transform.eulerAngles.y;
            if (dt > 0f) transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(yaw, gripYaw, ref turnSpeed, 0.2f, 380f, dt), 0f);

            patience += dt * (AtGunpoint(16f) ? 1f : Sees ? 0.35f : 0f);
            if (patience >= Patience)
            {
                Surrender();
                return;
            }
            var pace = Mission.player.motor.Velocity;
            pace.y = 0f;
            if (Time.time > grippedAt + 0.6f && Mathf.Abs(Mission.Eye.y - Head.y) < 2f && (way.magnitude < 1.1f || way.magnitude < 2.7f && pace.magnitude > 2f)) BreakStandoff();
            else if (Time.time > Mathf.Max(seenAt, grippedAt) + 20f)
            {
                // Der Spieler ist lange weg: Er lässt los und sieht nach.
                LetGo();
                body.Kneeling = false;
            }
        }

        /// <summary>Ein Schuss ging daneben. Kam er in seine Richtung, ist es mit der Ruhe vorbei.</summary>
        public void Startle()
        {
            if (!gripping) return;
            var eye = Mission.player.look.cam.transform;
            if (Vector3.Angle(eye.forward, Head - eye.position) < 15f && Vector3.Distance(eye.position, Head) < 20f) BreakStandoff();
        }

        /// <summary>Stößt die Geisel weg und kämpft normal weiter, mit der üblichen Reaktionszeit.</summary>
        void BreakStandoff()
        {
            if (!Threatening) return;
            if (gripping) captive.Shove(transform.forward);
            LetGo();
            body.Kneeling = false;
            lastSeen = Mission.Eye;
            seenAt = Time.time;
            readyAt = Time.time + Mission.ReactionTime;
            advancing = false;
        }

        void LetGo()
        {
            if (!Threatening) return;
            // Geblendet und die Geisel verloren: Viel Mut bleibt da nicht.
            if (dummy.Stunned) Nerve -= 0.4f;
            captive.Captor = null;
            captive = null;
            body.Captive = null;
            gripping = false;
        }
    }
}
