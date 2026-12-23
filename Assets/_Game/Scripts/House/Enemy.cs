using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    public enum Mood { Ruhig, Aufmerksam, Kampf }

    /// <summary>
    /// Gegner, der in seinem Zimmer bleibt. Er geht auf und ab, horcht auf Geräusche, bemerkt den Spieler mit Verzögerung,
    /// kündigt sich an und schießt frühestens nach der eingestellten Reaktionszeit. Zwischen den Salven geht er in Deckung.
    /// </summary>
    public sealed class Enemy : MonoBehaviour
    {
        const float ViewRange = 24f;
        const float TurnSpeed = 260f;

        public TargetDummy dummy;
        public EnemyBody body;
        public EnemyGun gun;
        public NavMeshAgent agent;
        [Tooltip("Einer dieser Plätze wird zu Beginn gewählt")] public Transform[] places;
        [Tooltip("Mehr als einer: läuft zwischen ihnen hin und her")] public Transform[] patrol;
        public Transform[] covers;

        float awareness;
        Vector3 lastSeen;
        Vector3 aimAt;
        float seenAt = -100f;
        float readyAt;
        float calmAt;
        float waitUntil;
        float baseYaw;
        int patrolStep;
        Vector3 heardAt;
        Transform cover;
        bool hidden;
        float hideUntil;
        int shotsLeft;
        float nextShot;
        bool pressed;
        float nextMove;
        EnemyVoice voice;

        public Mood Mood { get; private set; }
        public bool Alive => dummy.Alive;
        /// <summary>0 = ahnungslos, 1 = hat den Spieler bemerkt.</summary>
        public float Awareness => awareness;
        public bool Attacking => Alive && shotsLeft > 0;
        public bool Sees { get; private set; }
        public Transform Cover => cover;
        public EnemyVoice Voice => voice;
        public int ShotsFired { get; private set; }
        public Vector3 Head => dummy.head.position + Vector3.up * 0.15f;

        static Mission Mission => Game.I.mission;
        static SoundBank Sounds => Game.I.sounds;

        void Awake() => voice = new EnemyVoice(this);

        void OnEnable()
        {
            dummy.Died += OnDied;
            dummy.Hurt += OnHurt;
        }

        void OnDisable()
        {
            dummy.Died -= OnDied;
            dummy.Hurt -= OnHurt;
        }

        void Start()
        {
            // Erst hier: Beim Laden steht das Wegenetz noch nicht bereit.
            var place = places[Random.Range(0, places.Length)];
            transform.SetPositionAndRotation(place.position, place.rotation);
            agent.enabled = true;
            agent.updateRotation = false;
            Post(place.position, place.eulerAngles.y);
            waitUntil = Time.time + Random.Range(1f, 4f);
        }

        /// <summary>Stellt den Gegner auf einen Platz, von dem aus er in diese Richtung wacht.</summary>
        public void Post(Vector3 position, float yaw)
        {
            agent.Warp(position);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            baseYaw = yaw;
        }

        void OnDied(TargetDummy _)
        {
            Sees = false;
            shotsLeft = 0;
            agent.enabled = false;
            voice.Cry(Sounds.voiceDeath);
            Mission.Fallen(this);
            gun.Drop(dummy.chestBone.body.linearVelocity * 0.6f + Vector3.up * 1.2f);
        }

        void OnHurt(TargetDummy _)
        {
            voice.Cry(Sounds.voiceHurt);
            if (Mood != Mood.Kampf) Engage(Mission.Eye);
            shotsLeft = 0;
            readyAt = Mathf.Max(readyAt, Time.time + 0.5f);
        }

        /// <summary>Ein Geräusch drang bis hierher. Laut heißt: Gefahr, nicht nur Schritte.</summary>
        public void Hear(Vector3 point, bool loud)
        {
            if (!Alive) return;
            if (Mood == Mood.Kampf)
            {
                // Im Gefecht verrät der Schütze, wo er inzwischen steht.
                if (loud && !Sees && Mission.Challenge.Pressure > 0f) lastSeen = point + Vector3.up * 1.2f;
                return;
            }
            if (Mood == Mood.Ruhig) voice.Say(loud ? Sounds.voiceAlert : Sounds.voiceHold, 0.7f);
            if (Mood == Mood.Ruhig || loud) heardAt = point;
            Mood = Mood.Aufmerksam;
            calmAt = Time.time + (loud ? 25f : 7f);
            if (loud && Time.time > nextMove && Random.value < Mission.Challenge.Pressure) Relocate();
            else if (Time.time > nextMove) Stop();
        }

        void Update()
        {
            if (!Alive) return;
            if (Mission.Quiet)
            {
                Stop();
                Sees = false;
                return;
            }
            if (dummy.Stunned)
            {
                Stop();
                Sees = false;
                shotsLeft = 0;
                hidden = false;
                cover = null;
                awareness = Mathf.Min(awareness, 0.4f);
                readyAt = Time.time + Mission.ReactionTime;
                return;
            }

            voice.Update();
            Look();
            if (Mood == Mood.Kampf) Fight();
            else Watch();
        }

        // --- Wahrnehmen --------------------------------------------------------

        void Look()
        {
            Sees = false;
            var eye = Mission.Eye;
            var way = eye - Head;
            float distance = way.magnitude;
            float view = Mood == Mood.Kampf ? 100f : Mood == Mood.Aufmerksam ? 75f : 58f;
            if (distance < ViewRange * Mission.sky.Reach && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(way, Vector3.up)) < view)
            {
                var chest = eye + Vector3.down * 0.35f;
                if (Sight.Clear(Head, chest)) { Sees = true; aimAt = chest; }
                else if (Sight.Clear(Head, eye)) { Sees = true; aimAt = eye; }
            }

            if (Sees)
            {
                pressed = false;
                if (Mood == Mood.Kampf && Time.time > seenAt + 1f)
                {
                    // Wieder aufgetaucht: Auch dann bleibt dem Spieler die volle Reaktionszeit.
                    readyAt = Mathf.Max(readyAt, Time.time + Mission.ReactionTime);
                    gun.Announce();
                    voice.Say(Sounds.voiceNotice, 0.5f);
                }
                seenAt = Time.time;
                lastSeen = aimAt;
                float notice = Mathf.Max(0.02f, Mission.NoticeTime) * Mathf.Lerp(0.7f, 2f, distance / 14f) * Mission.Hidden(distance) * (Mood == Mood.Aufmerksam ? 0.7f : 1f);
                awareness = Mathf.Min(1f, awareness + Time.deltaTime / notice);
                if (awareness >= 1f && Mood != Mood.Kampf) Engage(aimAt);
            }
            else if (Mood != Mood.Kampf) awareness = Mathf.MoveTowards(awareness, 0f, Time.deltaTime * 0.35f);
        }

        void Engage(Vector3 at)
        {
            Mood = Mood.Kampf;
            awareness = 1f;
            lastSeen = at;
            seenAt = Time.time;
            readyAt = Time.time + Mission.ReactionTime;
            pressed = false;
            body.Kneeling = Random.value < 0.35f;
            Stop();
            gun.Announce();
            voice.Say(Sounds.voiceNotice);
            Mission.Alarm(this);
        }

        // --- Ruhe ----------------------------------------------------------------

        void Watch()
        {
            bool wary = Mood == Mood.Aufmerksam;
            if (wary && Time.time > calmAt)
            {
                Mood = Mood.Ruhig;
                waitUntil = Time.time + 1f;
                baseYaw = transform.eulerAngles.y;
            }
            body.Aiming = wary ? 0.55f : 0f;
            body.Hiding = body.Kneeling = false;

            if (Sees && awareness > 0.4f)
            {
                Stop();
                Face(lastSeen);
                return;
            }
            if (wary)
            {
                Face(heardAt);
                return;
            }

            if (patrol.Length > 1 && agent.isOnNavMesh)
            {
                if (agent.hasPath && !Arrived)
                {
                    var step = agent.desiredVelocity;
                    if (step.sqrMagnitude > 0.01f) Face(transform.position + step);
                    waitUntil = Time.time + Random.Range(2f, 4f);
                    return;
                }
                if (Time.time > waitUntil)
                {
                    patrolStep = (patrolStep + 1) % patrol.Length;
                    Walk(patrol[patrolStep].position, 1.3f);
                    waitUntil = Time.time + 1f;
                    return;
                }
                body.AimPoint = Vector3.zero;
                return;
            }
            // Auf seinem Platz schaut er sich ruhig um.
            float glance = Mathf.Sin(Time.time * 0.45f + transform.position.x * 3f) * 24f;
            Face(transform.position + Quaternion.Euler(0f, baseYaw + glance, 0f) * Vector3.forward * 3f);
        }

        // --- Kampf -----------------------------------------------------------------

        void Fight()
        {
            body.Aiming = 1f;
            Face(lastSeen);

            if (cover != null)
            {
                TakeCover();
                return;
            }
            body.Hiding = false;
            if (shotsLeft > 0)
            {
                Shoot();
                return;
            }
            if (Sees && Time.time >= readyAt && body.AimBlend > 0.95f && Mission.MayAttack())
            {
                Open();
                return;
            }
            if (!Sees && !pressed && Time.time > Mathf.Max(readyAt, seenAt + 0.9f))
            {
                // Der Spieler ist verschwunden: durch die Wand halten oder einen anderen Winkel suchen.
                pressed = true;
                if (Random.value < Mission.Challenge.Pressure)
                {
                    if (Random.value < 0.5f && Vector3.Distance(Head, lastSeen) < 12f && Mathf.Abs(Head.y - lastSeen.y) < 1.8f && Mission.MayAttack()) Open();
                    else Relocate();
                }
            }
            // Lange nichts gesehen: wieder horchen, die Waffe bleibt oben.
            if (Time.time > seenAt + 9f)
            {
                Mood = Mood.Aufmerksam;
                heardAt = lastSeen;
                calmAt = Time.time + 20f;
                awareness = 0.3f;
            }
        }

        void Open()
        {
            Stop();
            if (!Sees) voice.Say(Sounds.voiceFire, 0.7f);
            shotsLeft = gun.burst;
            nextShot = Time.time;
        }

        /// <summary>Wechselt auf einen anderen Platz in seinem Zimmer.</summary>
        void Relocate()
        {
            nextMove = Time.time + 5f;
            var spots = Random.value < 0.6f && covers.Length > 0 ? covers : places;
            if (spots.Length == 0) return;
            var spot = spots[Random.Range(0, spots.Length)];
            if (Mission.Taken(spot, this)) return;
            voice.Say(Sounds.voiceMove, 0.7f);
            Walk(spot.position, 2.4f);
        }

        void Shoot()
        {
            if (Time.time < nextShot) return;
            nextShot = Time.time + gun.interval;
            var target = lastSeen;
            if (Random.value > Mission.HitChance)
            {
                // Vorbei heißt knapp vorbei, seitlich oder über den Kopf.
                float side = Random.value < 0.5f ? -1f : 1f;
                target += transform.right * (side * Random.Range(0.5f, 1.1f)) + Vector3.up * Random.Range(-0.1f, 0.6f);
            }
            gun.Fire(target);
            body.Recoil();
            ShotsFired++;
            if (--shotsLeft > 0) return;
            readyAt = Time.time + Random.Range(1.1f, 1.9f);
            if (Random.value < 0.6f) cover = FindCover();
            if (cover == null) return;
            hidden = false;
            hideUntil = Time.time + 3.5f;
            voice.Say(Sounds.voiceCover, 0.6f);
            Walk(cover.position, 2.6f);
        }

        void TakeCover()
        {
            if (!hidden)
            {
                if (!Arrived && Time.time < hideUntil) return;
                hidden = true;
                Stop();
                hideUntil = Time.time + Random.Range(1f, 2f);
            }
            body.Hiding = true;
            // Hinter der Deckung entdeckt: gleich wieder hoch statt starr hocken zu bleiben
            if (Sees) hideUntil = Mathf.Min(hideUntil, Time.time + 0.5f);
            if (Time.time < hideUntil) return;
            body.Hiding = false;
            cover = null;
            readyAt = Time.time + 0.6f;
        }

        /// <summary>Der nächste Platz, der gehockt vor dem Spieler schützt.</summary>
        Transform FindCover()
        {
            Transform best = null;
            float nearest = 6f;
            foreach (var place in covers)
            {
                float distance = Vector3.Distance(transform.position, place.position);
                if (distance > nearest || Mission.Taken(place, this) || Sight.Clear(place.position + Vector3.up * 0.75f, Mission.Eye)) continue;
                nearest = distance;
                best = place;
            }
            return best;
        }

        // --- Bewegen -----------------------------------------------------------------

        bool Arrived => !agent.isOnNavMesh || !agent.pathPending && agent.remainingDistance < 0.15f;

        void Walk(Vector3 to, float speed)
        {
            if (!agent.isOnNavMesh) return;
            agent.speed = speed;
            agent.isStopped = false;
            agent.SetDestination(to);
        }

        void Stop()
        {
            if (agent.isOnNavMesh && agent.hasPath) agent.ResetPath();
        }

        void Face(Vector3 point)
        {
            body.AimPoint = Mood == Mood.Ruhig ? Vector3.zero : point;
            var way = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (way.sqrMagnitude < 0.01f) return;
            float speed = Mood == Mood.Ruhig ? 120f : TurnSpeed;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), speed * Time.deltaTime);
        }
    }
}
