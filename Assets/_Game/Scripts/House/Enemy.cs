using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    public enum Mood { Ruhig, Aufmerksam, Kampf }

    /// <summary>
    /// Gegner mit eigenem Posten. In Ruhe behält er Türen und offene Seiten im Auge, statt eine Wand anzustarren. Geräusche verfolgt er
    /// mit dem Blick, geht nachsehen und öffnet dabei Türen. Er kündigt sich an und schießt frühestens nach der eingestellten
    /// Reaktionszeit. Zwischen den Salven geht er in Deckung, und wen er verliert, den sucht er. Aufgeben steht in Enemy.Surrender.cs,
    /// die Geiselnahme in Enemy.Standoff.cs.
    /// </summary>
    public sealed partial class Enemy : MonoBehaviour
    {
        const float ViewRange = 24f;
        const float CalmView = 72f, WaryView = 92f, FightView = 110f;
        const float Corner = 24f; // so viel weiter reicht der Augenwinkel in der Nähe
        const float GlassRange = 9f; // Ahnungslos sieht man von drinnen durch spiegelnde Fenster nur, was nah davor steht. Für Glaswände im Haus gilt das nicht
        const float HeadTurn = 38f; // bis dahin dreht sich in Ruhe nur der Kopf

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
        Vector3 post;
        float turnSpeed;
        Vector3 glance;
        float glanceAt;
        float listenUntil;
        float sweepUntil;
        float searchUntil, nextSearch;
        float giveUp = 4f;
        float pauseUntil, doorCheck, bodyCheck;
        NavMeshPath path;
        readonly HashSet<Enemy> found = new HashSet<Enemy>();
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
        /// <summary>Hat die Waffe weggelegt und wartet auf die Festnahme.</summary>
        public bool Surrendered { get; private set; }
        /// <summary>Gefesselt, zählt als ausgeschaltet.</summary>
        public bool Arrested { get; private set; }
        /// <summary>Ist unterwegs, um einem Geräusch nachzugehen.</summary>
        public bool Searching { get; private set; }
        /// <summary>Blickrichtung des Kopfes. Er schaut schon hin, bevor der Körper folgt.</summary>
        public Vector3 Gaze => body.Gaze == Vector3.zero ? transform.forward : body.Gaze;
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
            RollNerve();
        }

        /// <summary>Stellt den Gegner auf einen Platz, von dem aus er in diese Richtung wacht.</summary>
        public void Post(Vector3 position, float yaw)
        {
            agent.Warp(position);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            baseYaw = yaw;
            post = position;
            turnSpeed = 0f;
            glance = Head + transform.forward * 4f;
            glanceAt = Time.time + 2f;
        }

        void OnDied(TargetDummy _)
        {
            DropShield();
            Sees = Searching = false;
            shotsLeft = 0;
            agent.enabled = false;
            voice.Cry(Sounds.voiceDeath);
            LetGo();
            Mission.Fallen(this);
            if (Surrendered) return;
            gun.Drop(dummy.chestBone.body.linearVelocity * 0.6f + Vector3.up * 1.2f);
        }

        void OnHurt(TargetDummy _)
        {
            voice.Cry(Sounds.voiceHurt);
            if (Surrendered) return;
            hurtAt = Time.time;
            BreakStandoff();
            if (Mood != Mood.Kampf) Engage(Mission.Eye);
            else
            {
                // Wer getroffen wird, weiß, woher es kam, und bleibt nicht hocken.
                lastSeen = Mission.Eye;
                seenAt = Time.time;
                if (hidden) hideUntil = Mathf.Min(hideUntil, Time.time + 0.4f);
                // Getroffen: weg vom Fenster
                if (duty == Duty.Heraus) Hide(Random.Range(0.8f, 1.6f));
            }
            shotsLeft = 0;
            float pause = 0.5f * Mission.Challenge.Reaction;
            readyAt = Mathf.Max(readyAt, Time.time + pause);
            body.Suffer(pause + 0.45f);
        }

        /// <summary>
        /// Ein Geräusch drang bis hierher. Laut heißt: Gefahr, nicht nur Schritte. Jedes neue Geräusch zählt, der Blick folgt also dem,
        /// der sich bewegt. silent: ohne Ausruf.
        /// </summary>
        public void Hear(Vector3 point, bool loud, bool silent = false)
        {
            if (!Alive || Surrendered) return;
            if (Smart && loud && Vector3.Distance(point, Head) < LocateRange && Mathf.Abs(Mission.Eye.y - Head.y) < 2.2f && (point - Mission.Eye).sqrMagnitude < 9f && !shy)
            {
                Locate(point);
                return;
            }
            if (Mood == Mood.Kampf)
            {
                // Im Gefecht zählt nur der Spieler, nicht der Lärm der eigenen Leute.
                if (Sees || (point - Mission.Eye).sqrMagnitude >= 4f) return;
                lastSeen = point + Vector3.up * Mathf.Max(0f, Mission.Eye.y - 0.35f - point.y);
                // Erfahrene schießen auf Schritte hinter der dünnen Wand.
                if (Mission.Challenge.Skilled && Time.time > pressAgain) pressed = false;
                return;
            }
            bool fresh = Mood == Mood.Ruhig, elsewhere = (point - heardAt).sqrMagnitude > 2f;
            if (fresh && !silent) voice.Say(loud ? Sounds.voiceAlert : Sounds.voiceHold, 0.6f);
            Mood = Mood.Aufmerksam;
            heardAt = point;
            calmAt = Mathf.Max(calmAt, Time.time + (loud ? 25f : 10f));
            if (Smart && loud)
            {
                // Lärm der eigenen Leute: wachsam bleiben, aber nicht hinrennen
                if (!Searching) Stop();
                danger = point;
                holdUntil = Mathf.Max(holdUntil, Time.time + Random.Range(5f, 9f));
                return;
            }
            if (loud && Time.time > nextMove && Random.value < Mission.Challenge.Pressure)
            {
                Relocate();
                return;
            }
            if (fresh || elsewhere && !Searching)
            {
                // Erst hinsehen und lauschen, dann hingehen
                if (Time.time > nextMove) Stop();
                listenUntil = Time.time + (fresh ? Random.Range(1.2f, 2.2f) : 0.8f);
                sweepUntil = 0f;
            }
            else if (Searching && elsewhere) nextSearch = Mathf.Min(nextSearch, Time.time + 0.6f);
        }

        void Update()
        {
            if (!Alive) return;
            if (Surrendered)
            {
                Yielding();
                return;
            }
            if (Mission.Quiet)
            {
                Stop();
                Sees = Searching = false;
                return;
            }
            Breathe();
            AdjustToDark();
            Bear();
            if (LosesNerve())
            {
                Surrender();
                return;
            }
            if (dummy.Stunned)
            {
                Stop();
                LetGo();
                Sees = Searching = false;
                shotsLeft = 0;
                hidden = advancing = false;
                fleeUntil = 0f;
                fleeAt = float.PositiveInfinity;
                Leave();
                cover = null;
                awareness = Mathf.Min(awareness, 0.4f);
                readyAt = Time.time + Mission.ReactionTime;
                return;
            }

            voice.Update();
            HearTold();
            Look();
            LookForFallen();
            OpenDoors();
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
            float view = Mood == Mood.Kampf ? FightView : Mood == Mood.Aufmerksam ? WaryView : CalmView;
            float off = OffGaze(way);
            if (distance < Seeing && off < view + (distance < 6f ? Corner : 0f))
            {
                var chest = eye + Vector3.down * 0.35f;
                bool glass = Mood != Mood.Ruhig || distance < GlassRange;
                if (Sight.Clear(Head, chest, glass)) { Sees = true; aimAt = chest; }
                else if (Sight.Clear(Head, eye, glass)) { Sees = true; aimAt = eye; }
            }

            if (Sees)
            {
                pressed = false;
                if (Time.time > seenAt + 0.3f) sightBegan = Time.time;
                if (Mood == Mood.Kampf && Time.time > seenAt + 1f)
                {
                    // Wieder aufgetaucht: Auf der ruhigsten Stufe bleibt die volle Reaktionszeit. Wer den Winkel hält, ist schneller.
                    readyAt = Mathf.Max(readyAt, Time.time + Mathf.Max(0.22f, Mission.ReactionTime * Mission.Challenge.Recall));
                    gun.Announce();
                    voice.Say(Sounds.voiceNotice, 0.35f);
                }
                seenAt = Time.time;
                lastSeen = aimAt;
                float notice = Mathf.Max(0.02f, Mission.NoticeTime) * Mathf.Lerp(0.7f, 2f, distance / 14f) * Mission.Hidden(distance) * (Mood == Mood.Aufmerksam ? 0.7f : 1f) * (off > view * 0.75f ? 1.8f : 1f);
                awareness = Mathf.Min(1f, awareness + Time.deltaTime / notice);
                if (awareness >= 1f && Mood != Mood.Kampf) Engage(aimAt);
            }
            else if (Mood == Mood.Kampf && SmokeCloud.Blocks(Head, eye))
            {
                // Im Rauch verloren: nicht blind hineinhalten, sondern vorsichtig abwarten.
                pressed = true;
                giveUp = Mathf.Min(giveUp, 1.4f);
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
            if (Sees && Vector3.Distance(at, Head) < 7f) surprisedAt = Time.time;
            pressed = false;
            Searching = advancing = false;
            sightBegan = Time.time;
            pressAgain = Time.time + 1f;
            giveUp = Random.Range(2.5f, 5f);
            body.Kneeling = !(Smart && Sees) && Random.value < 0.35f; // kniend stünde ihm womöglich ein Möbel im Weg
            Stop();
            Leave();
            danger = at;
            // Steht der Spieler direkt vor ihm, schießt er erst und geht dann in Deckung.
            if (Smart && Sees) nextSearchAt = readyAt + 0.7f;
            gun.Announce();
            voice.Say(Sounds.voiceNotice);
            Mission.Alarm(this);
        }

        // --- Ruhe ----------------------------------------------------------------

        void Watch()
        {
            bool wary = Mood == Mood.Aufmerksam;
            if (wary && !Searching && Time.time > calmAt)
            {
                wary = false;
                Mood = Mood.Ruhig;
                waitUntil = Time.time + 1f;
                glanceAt = 0f;
            }
            body.Aiming = Searching ? 0.85f : wary ? 0.55f : 0f;
            body.Hiding = body.Kneeling = false;

            // Wer schon horcht, dem genügt eine Bewegung im Augenwinkel.
            if (Sees && (wary || awareness > 0.35f))
            {
                Stop();
                Searching = false;
                listenUntil = Time.time + 1.5f;
                heardAt = lastSeen;
                Face(lastSeen);
                return;
            }
            if (wary) Listen();
            else if (Walking) Face(Ahead());
            else if (patrol.Length > 1 && agent.isOnNavMesh && Time.time > waitUntil)
            {
                patrolStep = (patrolStep + 1) % patrol.Length;
                Walk(patrol[patrolStep].position, 1.3f);
                waitUntil = Time.time + Random.Range(5f, 8f);
            }
            // Nach der Suche zurück auf den Posten
            else if (patrol.Length < 2 && Time.time > waitUntil && (post - transform.position).sqrMagnitude > 0.5f) Walk(post, 1.3f);
            else LookAround(false);
        }

        /// <summary>Etwas war zu hören: hinsehen, hingehen, sich umsehen.</summary>
        void Listen()
        {
            if (Hold()) return;
            if (Time.time < listenUntil)
            {
                Face(heardAt);
                return;
            }
            if (Searching)
            {
                var spot = heardAt;
                bool inSight = (spot - Head).sqrMagnitude < 9f && Sight.Clear(Head, spot);
                if (!Walking || inSight || Time.time > searchUntil)
                {
                    Stop();
                    Searching = false;
                    sweepUntil = Time.time + Random.Range(3.5f, 5.5f);
                    calmAt = Mathf.Max(calmAt, sweepUntil);
                    nextSearch = sweepUntil + 2f;
                    glanceAt = 0f;
                    return;
                }
                if (Time.time > nextSearch) Search();
                // Unterwegs dorthin schauen, wo das Geräusch war, sobald nichts mehr dazwischen ist
                Face(Sight.Clear(Head, spot) ? spot : Ahead());
                return;
            }
            if (Walking) Face(heardAt);
            else if (Time.time < sweepUntil || Time.time < nextSearch || !Search()) LookAround(true);
        }

        /// <summary>Macht sich auf den Weg zum letzten Geräusch, wenn nicht schon genug andere unterwegs sind.</summary>
        bool Search()
        {
            nextSearch = Time.time + 1.5f;
            if (shy || role == Role.Scharfschütze) return false;
            if (SmokeCloud.At(heardAt) > 0.3f || SmokeCloud.Blocks(Head, heardAt)) return false; // geht nicht in den Rauch
            if (!agent.isOnNavMesh || !Mission.MaySearch(this)) return false;
            if (!NavMesh.SamplePosition(heardAt + Vector3.down, out var spot, 1.8f, agent.areaMask)) return false;
            path ??= new NavMeshPath();
            if (!agent.CalculatePath(spot.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            float length = 0f;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            if (length < 1f || length > 18f * Mathf.Min(1.6f, Mission.Challenge.Reach)) return false;
            if (!Searching) voice.Say(Sounds.voiceMove, 0.35f);
            Searching = true;
            searchUntil = Time.time + 15f;
            agent.speed = (role == Role.Schildträger ? ShieldPace * 1.15f : Mission.Challenge.Pace) * body.Stride;
            agent.isStopped = false;
            agent.SetPath(path);
            return true;
        }

        /// <summary>Lässt den Blick wandern. Erst dreht der Kopf, der Körper folgt nur bei großen Winkeln.</summary>
        void LookAround(bool wide)
        {
            if (Time.time > glanceAt)
            {
                glance = PickGlance(wide);
                glanceAt = Time.time + (wide ? Random.Range(0.8f, 1.6f) : Random.Range(1.6f, 3.6f));
            }
            Face(glance, true);
        }

        /// <summary>Lohnende Blickziele sind Türen und die Seiten, zu denen der Raum offen ist. Eine nahe Wand ist keins.</summary>
        Vector3 PickGlance(bool wide)
        {
            var best = Head + transform.forward * 4f;
            float top = float.MinValue;
            void Rate(Vector3 point, float value)
            {
                // Nicht zweimal dasselbe
                if (Vector3.Angle(point - Head, glance - Head) < 28f) value -= 0.7f;
                value += Random.value * 0.8f;
                if (value <= top) return;
                top = value;
                best = point;
            }

            foreach (var doorway in Mission.Doorways)
            {
                var way = doorway.Center - Head;
                way.y = 0f;
                float distance = way.magnitude;
                if (distance < 0.8f || distance > 10f || Mathf.Abs(doorway.Center.y - Head.y) > 1.4f) continue;
                var point = Head + way;
                if (Sight.Clear(Head, point - way * (0.35f / distance))) Rate(point, 1.15f);
            }
            float around = wide ? 180f : 95f, middle = wide ? transform.eulerAngles.y : baseYaw;
            for (int i = 0; i < 6; i++)
            {
                var way = Quaternion.Euler(0f, middle + Random.Range(-around, around), 0f) * Vector3.forward;
                float open = Sight.Reach(Head, way, 8f);
                Rate(Head + way * Mathf.Max(open, 1f), open < 1.6f ? -1f : open / 8f);
            }
            return best;
        }

        float OffGaze(Vector3 way)
        {
            way.y = 0f;
            return Mathf.Min(Vector3.Angle(transform.forward, way), Vector3.Angle(Gaze, way));
        }

        /// <summary>Ein gefallener Kamerad im Blickfeld heißt Gefahr.</summary>
        void LookForFallen()
        {
            if (Time.time < bodyCheck) return;
            bodyCheck = Time.time + Random.Range(0.3f, 0.6f);
            foreach (var friend in Mission.Down)
            {
                if (found.Contains(friend)) continue;
                var at = friend.dummy.chest.position + Vector3.up * 0.25f;
                // Wer ihm direkt vor die Füße fällt, den bemerkt er auch ohne hinzusehen.
                bool beside = Vector3.ProjectOnPlane(at - Head, Vector3.up).magnitude < 1.6f;
                if (Vector3.Distance(at, Head) > 11f || !beside && OffGaze(at - Head) > CalmView) continue;
                // Beine oder Kopf, die hinter einem Möbel hervorschauen, genügen.
                if (!Sight.Clear(Head, at) && !Sight.Clear(Head, friend.dummy.pelvis.position + Vector3.up * 0.25f) && !Sight.Clear(Head, friend.dummy.head.position + Vector3.up * 0.2f)) continue;
                found.Add(friend);
                if (Mood == Mood.Kampf) continue;
                if (Mood == Mood.Ruhig) voice.Say(Sounds.voiceDown);
                Hear(at, true, true);
            }
        }

        /// <summary>Auf dem Weg liegende Türen macht er auf, statt durch sie hindurchzugehen.</summary>
        void OpenDoors()
        {
            if (!agent.isOnNavMesh) return;
            agent.isStopped = Time.time < pauseUntil;
            if (Time.time < doorCheck || !Walking) return;
            doorCheck = Time.time + 0.08f;
            var way = Vector3.ProjectOnPlane(agent.steeringTarget - transform.position, Vector3.up).normalized;
            var door = Mission.ShutAhead(transform.position, way);
            if (door == null) return;
            door.Use(way, true);
            pauseUntil = Time.time + 0.55f;
            agent.isStopped = true;
        }

        // --- Kampf -----------------------------------------------------------------

        void Fight()
        {
            if (role != Role.Wache)
            {
                PlayRole();
                return;
            }
            if (Threatening || TryThreaten())
            {
                Threaten();
                return;
            }
            if (shy)
            {
                Evade();
                return;
            }
            if (Smart && (!advancing || Time.time > fleeAt))
            {
                Defend();
                return;
            }
            body.Aiming = 1f;
            if (advancing)
            {
                KeepAdvancing();
                return;
            }
            Face(lastSeen);
            if (body.Throwing) return;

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
                PressOn();
                if (advancing || body.Throwing) return;
            }
            if (Time.time > Mathf.Max(seenAt + giveUp, readyAt + 1.2f)) LoseTrack();
        }

        const int Magazine = 4; // Feuerstöße, bis er nachladen muss
        int burstsLeft = Magazine;

        void Open(bool stand = true)
        {
            if (stand) Stop();
            if (!Sees) voice.Say(Sounds.voiceFire, 0.5f);
            shotsLeft = gun.burst + Mission.Challenge.LongerBursts;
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
            voice.Say(Sounds.voiceMove, 0.5f);
            Walk(spot.position, 2.4f);
        }

        void Shoot()
        {
            if (Time.time < nextShot) return;
            nextShot = Time.time + gun.interval;
            var target = lastSeen;
            if (Random.value > Aim)
            {
                // Vorbei heißt knapp vorbei, seitlich oder über den Kopf.
                float side = Random.value < 0.5f ? -1f : 1f;
                target += transform.right * (side * Random.Range(0.5f, 1.1f)) + Vector3.up * Random.Range(-0.1f, 0.6f);
            }
            // Um die Ecke gelehnt steckt der Lauf manchmal noch im Rahmen, obwohl er freie Sicht hat.
            bool caught = Smart && !Sight.Open(gun.muzzle.position - gun.muzzle.forward * 0.2f, lastSeen) && Sight.Open(Head, lastSeen);
            gun.Fire(target, caught ? Head + (target - Head).normalized * 0.25f : (Vector3?)null);
            body.Recoil();
            ShotsFired++;
            if (--shotsLeft > 0) return;
            if (role != Role.Wache)
            {
                RoleBurstDone();
                return;
            }
            if (Smart)
            {
                BurstDone();
                return;
            }
            var skill = Mission.Challenge;
            readyAt = Time.time + Random.Range(1.1f, 1.9f) * skill.Pause;
            if (--burstsLeft <= 0)
            {
                burstsLeft = Magazine;
                body.Reload();
                readyAt = Mathf.Max(readyAt, Time.time + EnemyBody.ReloadTime + 0.25f);
            }
            if (Random.value < skill.Caution) cover = FindCover();
            if (cover == null)
            {
                if (Random.value < skill.Push) Sidestep();
                return;
            }
            hidden = false;
            hideUntil = Time.time + 3.5f;
            voice.Say(Sounds.voiceCover, 0.35f);
            Walk(cover.position, 2.6f);
        }

        void TakeCover()
        {
            if (!hidden)
            {
                if (!Arrived && Time.time < hideUntil) return;
                hidden = true;
                Stop();
                hideUntil = Time.time + Random.Range(1f, 2f) * Mission.Challenge.Pause;
            }
            body.Hiding = true;
            // Hinter der Deckung entdeckt: gleich wieder hoch statt starr hocken zu bleiben
            if (Sees) hideUntil = Mathf.Min(hideUntil, Time.time + 0.5f);
            // Der Spieler lädt nach: Das nutzt er aus.
            if (Mission.Challenge.Skilled && Mission.player.arsenal.Current.Gun is Weapon { Reloading: true }) hideUntil = Mathf.Min(hideUntil, Time.time + 0.2f);
            if (Time.time < hideUntil) return;
            body.Hiding = false;
            cover = null;
            readyAt = Time.time + 0.6f * Mathf.Lerp(1f, Mission.Challenge.Pause, 0.7f);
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
            agent.speed = speed * body.Stride;
            agent.isStopped = false;
            agent.SetDestination(to);
        }

        void Stop()
        {
            if (agent.isOnNavMesh && agent.hasPath) agent.ResetPath();
        }

        bool Walking => agent.isOnNavMesh && (agent.pathPending || agent.hasPath && !Arrived);

        Vector3 Ahead()
        {
            var way = Vector3.ProjectOnPlane(agent.steeringTarget - transform.position, Vector3.up);
            return Head + (way.sqrMagnitude > 0.01f ? way.normalized : transform.forward) * 4f;
        }

        /// <summary>Kopf und Körper wenden sich weich einem Punkt zu. relaxed: Kleine Winkel macht allein der Kopf.</summary>
        void Face(Vector3 point, bool relaxed = false)
        {
            body.AimPoint = point;
            float dt = Time.deltaTime;
            var way = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (way.sqrMagnitude < 0.01f || dt <= 0f) return;
            float yaw = transform.eulerAngles.y, wanted = Quaternion.LookRotation(way).eulerAngles.y;
            if (relaxed && Mathf.Abs(Mathf.DeltaAngle(yaw, wanted)) < HeadTurn) wanted = yaw;
            bool calm = Mood == Mood.Ruhig;
            yaw = Mathf.SmoothDampAngle(yaw, wanted, ref turnSpeed, calm ? 0.32f : shield != null ? 0.24f : 0.16f, calm ? 160f : shield != null ? ShieldTurn : 380f, dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
