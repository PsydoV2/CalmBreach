using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Weg einer befreiten Geisel: Sie folgt der Spur des Spielers mit Abstand, macht Platz, duckt sich bei Schüssen und wartet dann hinter ihm.
    /// Kämpft niemand mehr, geht sie von allein zum Fahrzeug hinaus.
    /// </summary>
    [DefaultExecutionOrder(4)]
    public sealed class Escort : MonoBehaviour
    {
        const float Gap = 2f, Spacing = 0.9f; // Abstand zum Spieler, jede weitere Geisel dahinter
        const float Crumb = 0.3f;
        const float ExitRadius = 4.5f;

        public Hostage hostage;
        public NavMeshAgent agent;

        readonly List<Vector3> trail = new List<Vector3>();
        Vector3 goal;
        float thinkAt, doorCheck, pauseUntil;
        float duckUntil;
        float asideUntil;
        float nextAnswer;
        AudioSource voice;
        float speed, speedChange;
        float yawSpeed;
        float stuckFor, freeUntil;
        bool sheltered;
        Vector3 lastPosition;

        /// <summary>Soll hier warten.</summary>
        public bool Waiting { get; private set; }
        /// <summary>Auf dem Weg nach draußen.</summary>
        public bool Leaving { get; private set; }
        /// <summary>Draußen am Fahrzeug.</summary>
        public bool Safe { get; private set; }
        /// <summary>Lässt sich noch etwas sagen.</summary>
        public bool Listens => !Leaving && !Safe;
        public bool Ducking => hostage.Up && Time.time < duckUntil && !Safe;
        /// <summary>0 = steht, 1 = geht zügig.</summary>
        public float Pace { get; private set; }
        /// <summary>Laufrichtung in eigenen Koordinaten, x rechts, z vorn.</summary>
        public Vector3 Heading { get; private set; } = Vector3.forward;
        /// <summary>Schrittphase, ein Schritt je Pi.</summary>
        public float Phase { get; private set; }
        public Vector3 LookAt { get; private set; }

        static Mission Mission => Game.I.mission;

        /// <summary>Zuletzt gesagt.</summary>
        public AudioClip Last { get; private set; }

        /// <summary>Jede Geisel hat ihre eigene Stimme, in jedem Satz steht sie an derselben Stelle.</summary>
        void Say(AudioClip[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            Hush();
            int person = Mathf.Max(0, System.Array.IndexOf(Mission.hostages, hostage));
            Last = lines[person % lines.Length];
            // Sind es mehr Geiseln als Stimmen, klingt die nächste etwas tiefer.
            voice = Game.I.sound.Say(Last, Game.I.feel.volumeVoices * 0.8f, person < lines.Length ? 1f : 0.92f, hostage.dummy.head.position);
            nextAnswer = Time.time + Last.length + 1.5f;
        }

        void Hush()
        {
            if (voice != null && voice.isPlaying && voice.clip == Last) voice.Stop();
        }

        /// <summary>"Warte hier" oder "Komm mit".</summary>
        public void Toggle()
        {
            Waiting = !Waiting;
            asideUntil = thinkAt = 0f;
            // Wer hin und her schickt, bekommt nicht jedes Mal eine Antwort.
            if (Time.time > nextAnswer) Say(Waiting ? Game.I.sounds.voiceStay : Game.I.sounds.voiceFollow);
        }

        /// <summary>Es knallt: Kopf runter und dort bleiben, wo es sicher ist.</summary>
        public void Duck()
        {
            if (!hostage.Up || !hostage.dummy.Alive) return;
            if (Time.time > duckUntil) sheltered = false;
            duckUntil = Time.time + Random.Range(2.4f, 3.2f);
            thinkAt = Mathf.Min(thinkAt, Time.time + 0.15f);
        }

        void Start() => lastPosition = transform.position;

        void Update()
        {
            if (Mission == null) return;
            if (!hostage.dummy.Alive)
            {
                if (agent.enabled) Hush();
                agent.enabled = false;
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f || !hostage.Up) return;
            if (!agent.enabled) Begin();
            Remember();
            Walked(dt);
            if (!agent.isOnNavMesh) return;
            if (hostage.dummy.Stunned)
            {
                agent.isStopped = true;
                return;
            }

            if (!Leaving && Mission.Fighting == 0)
            {
                Leaving = true;
                Waiting = false;
                thinkAt = asideUntil = 0f;
            }
            var out_ = Mission.Exit - transform.position;
            if (!Safe && Mathf.Abs(out_.y) < 1f && Flat(out_).magnitude < ExitRadius)
            {
                Safe = true;
                thinkAt = 0f;
            }
            if (Time.time > thinkAt)
            {
                thinkAt = Time.time + 0.12f;
                Think();
            }
            OpenDoors();
            Move(dt);
        }

        void Begin()
        {
            agent.enabled = true;
            agent.updateRotation = false;
            agent.speed = 0f;
            int index = System.Array.IndexOf(Mission.hostages, hostage);
            agent.avoidancePriority = 40 + index * 5;
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var near, 1.2f, NavMesh.AllAreas)) agent.Warp(near.position);
            goal = transform.position;
            trail.Clear();
            // Die Spur beginnt bei der Geisel selbst, so führt auch der erste Meter nicht durch eine Wand.
            trail.Add(transform.position);
            Say(Game.I.sounds.voiceHostage);
        }

        void Remember()
        {
            var at = Mission.player.transform.position;
            if (trail.Count > 0 && (trail[trail.Count - 1] - at).sqrMagnitude < Crumb * Crumb) return;
            trail.Add(at);
            if (trail.Count > 400) trail.RemoveRange(0, 100);
        }

        /// <summary>Der Punkt auf der Spur des Spielers, so weit hinter ihm.</summary>
        Vector3 OnTrail(float behind)
        {
            var from = Mission.player.transform.position;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                float part = Vector3.Distance(from, trail[i]);
                if (part >= behind) return Vector3.Lerp(from, trail[i], behind / part);
                behind -= part;
                from = trail[i];
            }
            return from;
        }

        void Think()
        {
            var player = Mission.player.transform.position;
            float distance = Vector3.Distance(player, transform.position);
            if (Safe || Leaving)
            {
                Go(ExitSpot(), 0.3f);
                return;
            }
            if (InTheWay(player, out var aside))
            {
                asideUntil = Time.time + 0.9f;
                Go(aside, 0.1f);
                return;
            }
            if (Time.time < asideUntil || Waiting) return;

            if (Ducking && distance < 7f)
            {
                if (sheltered) return;
                sheltered = true;
                if (Shelter(out var spot)) Go(spot, 0.2f);
                else if (agent.hasPath) agent.ResetPath();
                return;
            }
            int before = 0;
            foreach (var other in Mission.hostages)
            {
                if (other == hostage) break;
                if (other.Up && other.dummy.Alive && other.escort.Listens && !other.escort.Waiting) before++;
            }
            float gap = Gap + Spacing * before;
            var place = OnTrail(gap);
            // Kleine Schritte des Spielers macht niemand mit.
            if (distance < gap + 1.1f && (place - transform.position).magnitude < 1.3f) return;
            Go(place, 0.35f);
        }

        void Go(Vector3 to, float slack)
        {
            if (!NavMesh.SamplePosition(to, out var spot, 0.7f, NavMesh.AllAreas) && !NavMesh.SamplePosition(to, out spot, 2.5f, NavMesh.AllAreas)) return;
            if ((spot.position - goal).sqrMagnitude < slack * slack && (agent.hasPath || agent.pathPending || (transform.position - goal).sqrMagnitude < 0.2f)) return;
            goal = spot.position;
            agent.SetDestination(goal);
        }

        Vector3 ExitSpot()
        {
            int index = System.Array.IndexOf(Mission.hostages, hostage);
            return Mission.Exit + new Vector3((index - (Mission.hostages.Length - 1) * 0.5f) * 1.1f, 0f, -1.3f);
        }

        /// <summary>Kommt der Spieler auf sie zu oder steht er zu dicht, macht sie einen Schritt aus seiner Bahn.</summary>
        bool InTheWay(Vector3 player, out Vector3 aside)
        {
            aside = default;
            var to = transform.position - player;
            if (Mathf.Abs(to.y) > 1f) return false;
            to = Flat(to);
            var move = Flat(Mission.player.motor.Velocity);
            bool coming = move.magnitude > 0.5f && to.magnitude < 2.7f && Vector3.Dot(move.normalized, to.normalized) > 0.45f;
            if (!coming && to.magnitude > 0.75f) return false;
            var line = coming ? move.normalized : to.sqrMagnitude > 0.001f ? to.normalized : transform.forward;
            float best = float.MinValue;
            for (int i = 0; i < 12; i++)
            {
                var way = Quaternion.Euler(0f, i * 30f, 0f) * line;
                var spot = transform.position + way * 1.15f;
                float reach = NavMesh.Raycast(transform.position, spot, out var edge, NavMesh.AllAreas) ? edge.distance : 1.15f;
                if (reach < 0.3f) continue;
                spot = transform.position + way * (reach - 0.05f);
                var off = Flat(spot - player);
                float value = Mathf.Min(1.2f, Vector3.Cross(line, off).magnitude) + 0.35f * Mathf.Min(2.5f, off.magnitude);
                if (value <= best) continue;
                best = value;
                aside = spot;
            }
            return best > float.MinValue;
        }

        /// <summary>Ein Platz in der Nähe, den der nächste Gegner nicht einsieht.</summary>
        bool Shelter(out Vector3 best)
        {
            best = default;
            var danger = Mission.enemies.Where(e => e.Alive && !e.Surrendered && e.isActiveAndEnabled && e.Mood == Mood.Kampf).OrderBy(e => (e.Head - transform.position).sqrMagnitude).FirstOrDefault();
            if (danger == null || !Sight.Clear(danger.Head, transform.position + Vector3.up)) return false;
            float top = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                var wish = transform.position + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (i < 8 ? 1.2f : 2.6f);
                if (NavMesh.Raycast(transform.position, wish, out _, NavMesh.AllAreas) || Sight.Clear(danger.Head, wish + Vector3.up)) continue;
                float value = -Vector3.Distance(wish, transform.position) - 0.5f * Vector3.Distance(wish, Mission.player.transform.position);
                if (value <= top) continue;
                top = value;
                best = wish;
            }
            return top > float.MinValue;
        }

        void OpenDoors()
        {
            if (Time.time < doorCheck || !agent.hasPath) return;
            doorCheck = Time.time + 0.08f;
            var way = Flat(agent.steeringTarget - transform.position).normalized;
            var door = Mission.ShutAhead(transform.position, way);
            if (door == null) return;
            // Wer dem Spieler folgt, soll nichts auslösen und nichts wieder scharf machen.
            Mission.Traps.FirstOrDefault(t => t.Door == door && t.Armed)?.Disarm();
            door.Use(way, true);
            pauseUntil = Time.time + 0.45f;
        }

        void Move(float dt)
        {
            bool moving = agent.pathPending || agent.hasPath && agent.remainingDistance > 0.12f;
            float left = agent.pathPending || float.IsInfinity(agent.remainingDistance) ? 3f : agent.remainingDistance;
            float wanted = !moving || Time.time < pauseUntil ? 0f : Leaving || Safe ? 2.3f : Time.time < asideUntil ? 2.4f : Ducking ? 1.6f : Mathf.Lerp(1.5f, 4.3f, Mathf.InverseLerp(0.8f, 5.5f, left));
            speed = Mathf.SmoothDamp(speed, wanted, ref speedChange, 0.2f, Mathf.Infinity, dt);
            agent.isStopped = Time.time < pauseUntil;
            agent.speed = Mathf.Max(0.05f, speed);

            // Hängt sie an jemandem fest, geht sie kurz ohne Rücksicht weiter. Das Wegenetz selbst ist überall frei.
            stuckFor = moving && Time.time > pauseUntil && agent.velocity.magnitude < 0.2f ? stuckFor + dt : 0f;
            if (stuckFor > 1.1f)
            {
                stuckFor = 0f;
                freeUntil = Time.time + 2.5f;
                agent.SetDestination(goal);
            }
            agent.obstacleAvoidanceType = Time.time < freeUntil ? ObstacleAvoidanceType.NoObstacleAvoidance : ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            // Führt der Weg nicht ganz hinaus, ist das Ende des Weges draußen genug.
            if (Leaving && !Safe && !agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathPartial && agent.remainingDistance < 0.3f) Safe = true;

            var velocity = Flat(agent.velocity);
            var toPlayer = Flat(Mission.player.transform.position - transform.position);
            float yaw = transform.eulerAngles.y, turn = yaw;
            LookAt = Vector3.zero;
            if (velocity.magnitude > 0.35f) turn = Quaternion.LookRotation(velocity).eulerAngles.y;
            else if (toPlayer.magnitude > 0.3f)
            {
                LookAt = Mission.Eye;
                float to = Quaternion.LookRotation(toPlayer).eulerAngles.y;
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, to)) > 55f || Mathf.Abs(yawSpeed) > 8f) turn = to;
            }
            transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(yaw, turn, ref yawSpeed, 0.17f, 420f, dt), 0f);
        }

        void Walked(float dt)
        {
            var moved = Flat(transform.position - lastPosition);
            lastPosition = transform.position;
            Pace = Mathf.Lerp(Pace, Mathf.Clamp01(moved.magnitude / dt / 2.4f), 1f - Mathf.Exp(-9f * dt));
            if (moved.magnitude > 0.2f * dt) Heading = Vector3.Lerp(Heading, transform.InverseTransformDirection(moved.normalized), 1f - Mathf.Exp(-10f * dt));
            float before = Phase;
            Phase += Mathf.Min(moved.magnitude, 0.3f) * 4.2f;
            if (Mathf.FloorToInt(Phase / Mathf.PI) != Mathf.FloorToInt(before / Mathf.PI) && Pace > 0.1f)
                Game.I.sound.Play(PlayerMotor.StepSound(transform.position), Game.I.feel.volumeMechanics * Mathf.Lerp(0.14f, 0.32f, Pace), 0.06f, transform.position, 0.7f);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
