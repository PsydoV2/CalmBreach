using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CalmBreach
{
    public enum Outcome { Offen, Geschafft, Abgebrochen }

    /// <summary>Ablauf eines Einsatzes: Haus räumen, Geiseln befreien, Auswertung. Verteilt außerdem Geräusche und Angriffe unter den Gegnern.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Mission : MonoBehaviour
    {
        const float EndDelay = 1.6f;
        const float AttackGap = 0.3f;
        const int WallMask = Layers.ShotMask & ~(1 << Layers.Target);

        /// <summary>Die nächste Karte öffnet zuerst das Ausrüstungsmenü.</summary>
        public static bool OpenLoadout;
        /// <summary>Der nächste Einsatz beginnt mit dem Abseilen vom Heli.</summary>
        public static bool Arrive;

        public MissionInfo info;
        public Enemy[] enemies;
        public Hostage[] hostages;
        public PlayerController player;
        public PlayerHealth health;
        public Sky sky;
        public Insertion insertion;
        [Tooltip("Nur im Übungshaus")] public Tutorial tutorial;
        [Tooltip("Mehr Plätze als Geiseln: Jeder Anlauf verteilt sie neu")] public Transform[] hostageSpots;

        [Tooltip("Weite Halle: So viel länger dauert das Bemerken an der Grenze der Sichtweite. 0 = kein Unterschied")] public float farEase;

        [Tooltip("Ladung für verdrahtete Türen")] public DoorTrap trap;

        [Tooltip("So viel mehr Gegner tragen hier eine Gasmaske, als Anteil")] [Range(0f, 1f)] public float masks;

        const float TakeOverTime = 9f;

        float endAt = float.PositiveInfinity, calmSince = float.PositiveInfinity;
        float nextAttack;
        bool started;
        DailyRule rule;
        QuietGoal quiet;

        public Outcome Outcome { get; private set; }
        /// <summary>Der Spieler ist noch in der Luft.</summary>
        public bool Arriving => insertion != null && insertion.Active;
        /// <summary>Einweisung: ohne Auswertung und ohne Scheitern.</summary>
        public bool Training => tutorial != null;
        /// <summary>Gegner halten still: vor Beginn, in Menüs und nach dem Ende.</summary>
        public bool Quiet => !started || Outcome != Outcome.Offen || Game.I.hud.MenuOpen || Passage.Busy;
        public Difficulty Level => player.arsenal.Loadout.difficulty;
        public Challenge Challenge => Challenge.Of(Level);
        public float NoticeTime => Game.I.feel.enemyNoticeTime * Challenge.Notice;
        public float ReactionTime => Game.I.feel.enemyReactionTime * Challenge.Reaction;
        public float HitChance => Mathf.Clamp01(Game.I.feel.enemyAccuracy * Challenge.Accuracy);
        public float Damage => Game.I.feel.enemyDamage * Challenge.Damage;
        public Vector3 Eye => player.look.cam.transform.position;
        /// <summary>Der Spieler leuchtet mit seiner Waffe und ist deshalb auch im Dunkeln gut zu sehen.</summary>
        public bool Shining => player.arsenal.Current.Gun is Weapon gun && gun.view.Shining;
        /// <summary>Faktor auf die Zeit bis zum Bemerken. Geduckt, schleichend, im Dunkeln und im Nebel fällt man später auf.</summary>
        public float Hidden(float distance) => sky.Concealment(distance, Shining) * (player.motor.Stance == Stance.Stehend ? 1f : player.motor.Stance == Stance.Geduckt ? 1.35f : 1.8f) * (player.motor.Sneaking ? 1.25f : 1f) * (1f + farEase * Mathf.Clamp01((distance - 7f) / 15f));

        /// <summary>0 = der Spieler steht im Hellen oder leuchtet selbst, 1 = er steht im Stockdunkeln.</summary>
        public float Gloom => Shining ? 0f : sky.Gloom;

        /// <summary>Jemand hat den Strom ab- oder angeschaltet. Drinnen steht jeder erst einmal im Dunkeln und ruft.</summary>
        public void Switch(bool power)
        {
            if (sky.Power == power) return;
            sky.Switch(power);
            foreach (var enemy in enemies)
                if (enemy.isActiveAndEnabled) enemy.Blackout(!power);
            if (power || Quiet) return;
            var near = enemies.Where(e => e.Alive && !e.Surrendered && e.isActiveAndEnabled && e.Mood != Mood.Kampf).OrderBy(e => Vector3.Distance(e.Head, Eye)).Take(2).ToArray();
            for (int i = 0; i < near.Length; i++) near[i].Voice.SayLater(i == 0 ? Game.I.sounds.voiceHold : Game.I.sounds.voiceAlert, 0.9f + 1.7f * i);
        }

        public int EnemiesLeft => enemies.Count(e => e.Alive && !e.Arrested);
        /// <summary>Wer noch kämpfen könnte. Aufgegebene zählen nicht mehr dazu.</summary>
        public int Fighting => enemies.Count(e => e.Alive && !e.Surrendered);
        public int Arrests => enemies.Count(e => e.Alive && e.Arrested);
        /// <summary>Erschossen, nachdem sie aufgegeben hatten.</summary>
        public int ShotYielded { get; private set; }
        /// <summary>Lebende, die draußen sind. Nach dem Einsatz auch alle, die dann in Ruhe hinausgehen.</summary>
        public int HostagesSafe => hostages.Count(h => h.Free && h.dummy.Alive && (h.escort.Safe || Outcome == Outcome.Geschafft));
        /// <summary>Startplatz am Fahrzeug, hierhin kommen die Geiseln.</summary>
        public Vector3 Exit { get; private set; }
        /// <summary>Hier hat der Spieler begonnen, am Fahrzeug oder an einem anderen Platz ums Haus.</summary>
        public Vector3 Entry { get; private set; }
        /// <summary>Er kommt zu Fuß von einer anderen Seite, dorthin fliegt kein Heli.</summary>
        public bool OnFoot { get; private set; }
        public int HostagesFree => hostages.Count(h => h.Free);
        public Order Order { get; private set; }
        /// <summary>Alle Geiseln sind draußen, und niemand hat etwas gemerkt. Dann darf im Haus stehen, wer will.</summary>
        public bool Unnoticed => quiet != null && quiet.Done;
        public string RecordKey => Orders.Key(info.scene, Order);
        /// <summary>Weitere Ziele, in jedem Einsatz andere.</summary>
        public Objective[] Objectives { get; private set; } = new Objective[0];
        public int HostagesLost => hostages.Count(h => !h.dummy.Alive);

        public float Seconds { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Headshots { get; private set; }
        public int TimesHit { get; private set; }
        public float Accuracy => Shots == 0 ? 0f : (float)Hits / Shots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => OpenLoadout = Arrive = false;

        public readonly struct Doorway
        {
            public readonly Door Door;
            /// <summary>Mitte der Öffnung auf Brusthöhe, unabhängig davon, wie der Flügel steht.</summary>
            public readonly Vector3 Center;

            public Doorway(Door door)
            {
                Door = door;
                Center = door.leaf.GetComponentInChildren<Renderer>().bounds.center;
            }
        }

        readonly List<Enemy> down = new List<Enemy>();

        public Doorway[] Doorways { get; private set; }
        public IReadOnlyList<Enemy> Down => down;

        void Awake()
        {
            Exit = Entry = player.transform.position;
            var chosen = LoadoutStore.Load();
            if (!Training) StepOff(info.StartOf(chosen.start));
            Order = Training || Daily.Active != null || hostages.Length == 0 ? Order.Zugriff : chosen.order;
            if (Order == Order.Evakuierung)
            {
                // Hier zählen nur die Geiseln, Zusatzziele der Karte entfallen.
                foreach (var other in FindObjectsByType<Objective>()) other.gameObject.SetActive(false);
                quiet = gameObject.AddComponent<QuietGoal>();
            }
            else if (Order == Order.Stellung) gameObject.AddComponent<HoldGoal>();
            ThreatDice = Random.value;
            if (Daily.Active != null && !Training) rule = gameObject.AddComponent<DailyRule>();
            Objectives = FindObjectsByType<Objective>().OrderBy(o => o.Label).ToArray();
            Doorways = FindObjectsByType<Door>().Select(d => new Doorway(d)).ToArray();
            if (hostageSpots == null || hostageSpots.Length < hostages.Length) return;
            var free = hostageSpots.ToList();
            foreach (var hostage in hostages)
            {
                var spot = free[Random.Range(0, free.Count)];
                free.Remove(spot);
                hostage.transform.SetPositionAndRotation(spot.position, spot.rotation);
            }
        }

        void StepOff(StartPoint start)
        {
            if (start == null || start == info.starts[0]) return;
            OnFoot = true;
            Entry = start.position;
            player.transform.SetPositionAndRotation(start.position, Quaternion.Euler(0f, start.yaw, 0f));
            Physics.SyncTransforms();
        }

        /// <summary>Abstand zum Fahrzeug oder zum Startplatz, je nachdem, was näher liegt.</summary>
        float FromStart(Vector3 point) => Mathf.Min(Vector3.Distance(point, Exit), Vector3.Distance(point, Entry));

        // --- Verstärkung ----------------------------------------------------------------

        /// <summary>Für Prüfungen: false lässt nur die Gegner der Karte zu.</summary>
        public static bool Backup = true;
        const float MostExtra = 0.4f;

        /// <summary>Für Prüfungen: false lässt alle Türen harmlos.</summary>
        public static bool Wired = true;
        const float TrapAway = 7f, HostageAway = 5f;

        readonly List<DoorTrap> traps = new List<DoorTrap>();
        public IReadOnlyList<DoorTrap> Traps => traps;
        public int TrapsDisarmed => traps.Count(t => t.Disarmed);

        /// <summary>Verdrahtet einige Türen, bei jedem Anlauf andere. Die Ladung steht auf der Seite, von der man nicht kommt.</summary>
        void WireDoors()
        {
            if (trap == null || !Wired || Training) return;
            int wanted = 1 + 2 * (int)Level + (Doorways.Length > 16 ? 1 : 0);
            var path = new UnityEngine.AI.NavMeshPath();
            // Meist dort, wo man auf dem Weg zu Geiseln und Gegnern wirklich durchkommt, sonst fände sie nie jemand.
            var used = Doorways.ToDictionary(d => d.Door, _ => 0);
            foreach (var goal in hostages.Select(h => h.transform.position).Concat(enemies.Select(e => e.transform.position)))
            {
                if (Length(Entry, goal, path) < 0f) continue;
                var corners = path.corners;
                foreach (var doorway in Doorways)
                    for (int c = 1; c < corners.Length; c++)
                        if (Beside(corners[c - 1], corners[c], doorway.Door.transform.parent.position))
                        {
                            used[doorway.Door]++;
                            break;
                        }
            }
            foreach (var doorway in Doorways.OrderByDescending(d => Mathf.Min(3, used[d.Door]) * 0.35f + Random.value))
            {
                if (traps.Count >= wanted) break;
                if (Wire(doorway, path, out int side)) SetTrap(doorway.Door, side);
            }
        }

        public DoorTrap SetTrap(Door door, int side)
        {
            var set = Instantiate(trap);
            set.Arm(door, side);
            traps.Add(set);
            return set;
        }

        bool Wire(Doorway doorway, UnityEngine.AI.NavMeshPath path, out int side)
        {
            side = 0;
            var door = doorway.Door;
            if (door.Open || FromStart(doorway.Center) < TrapAway || traps.Any(t => Vector3.Distance(t.transform.position, doorway.Center) < 6f)) return false;
            if (hostages.Any(h => Vector3.Distance(h.transform.position, doorway.Center) < HostageAway)) return false;
            var frame = door.transform.parent;
            float near = Length(Entry, frame.position + frame.forward * 0.95f, path), far = Length(Entry, frame.position - frame.forward * 0.95f, path);
            if (near < 0f || far < 0f || Mathf.Abs(near - far) < 1f) return false;
            side = near > far ? 1 : -1;
            // Dort muss Platz sein, und niemand darf auf seiner Runde darüberlaufen.
            var spot = DoorTrap.Spot(door, side);
            if (Physics.CheckBox(spot + Vector3.up * 0.2f, new Vector3(0.26f, 0.12f, 0.2f), frame.rotation, WallMask, QueryTriggerInteraction.Ignore)) return false;
            foreach (var enemy in enemies)
                for (int i = 1; i < enemy.patrol.Length; i++)
                {
                    if (Length(enemy.patrol[i - 1].position, enemy.patrol[i].position, path) < 0f) continue;
                    var corners = path.corners;
                    for (int c = 1; c < corners.Length; c++)
                        if (Beside(corners[c - 1], corners[c], frame.position)) return false;
                }
            return true;
        }

        static bool Beside(Vector3 a, Vector3 b, Vector3 point)
        {
            var way = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, way) / Mathf.Max(0.001f, way.sqrMagnitude));
            return Vector3.Distance(a + way * t, point) < 0.7f;
        }

        /// <summary>Länge des Fußwegs, -1 ohne Weg.</summary>
        static float Length(Vector3 from, Vector3 to, UnityEngine.AI.NavMeshPath path)
        {
            const int all = UnityEngine.AI.NavMesh.AllAreas;
            if (!UnityEngine.AI.NavMesh.SamplePosition(from, out var a, 1.2f, all) || !UnityEngine.AI.NavMesh.SamplePosition(to, out var b, 0.3f, all)) return -1f;
            if (!UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, all, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) return -1f;
            float length = 0f;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        readonly List<Enemy> reserve = new List<Enemy>();
        bool reinforced;

        /// <summary>Stellt die Verstärkung bereit, solange alle noch in ihrer Grundhaltung stehen. Aktiv wird sie erst, wenn die Stufe feststeht.</summary>
        void Start()
        {
            if (Training || !Backup) return;
            var models = enemies.Where(e => !e.evasive && e.role == Role.Wache).OrderBy(_ => Random.value).ToArray();
            for (int i = 0; i < Mathf.RoundToInt(enemies.Length * MostExtra) && models.Length > 0; i++)
            {
                var extra = Instantiate(models[i % models.Length], models[i % models.Length].transform.parent);
                extra.name += " (Verstärkung)";
                extra.gameObject.SetActive(false);
                reserve.Add(extra);
            }
        }

        /// <summary>Auf höheren Stufen stehen mehr Gegner im Haus, auf Plätzen, die sonst leer blieben.</summary>
        void Reinforce()
        {
            reinforced = true;
            WireDoors();
            float masked = Challenge.Masks + masks;
            foreach (var enemy in enemies.Concat(reserve)) enemy.PutOnMask(!enemy.evasive && Random.value < masked);
            int wanted = Mathf.Min(reserve.Count, Challenge.Extra(enemies.Length));
            if (wanted <= 0) return;
            var taken = enemies.Select(e => e.transform.position).ToList();
            var free = new List<(Transform place, Enemy owner)>();
            foreach (var enemy in enemies)
                if (!enemy.evasive) foreach (var place in enemy.places) free.Add((place, enemy));
            var all = enemies.ToList();
            foreach (var (place, owner) in free.OrderBy(_ => Random.value))
            {
                if (all.Count >= enemies.Length + wanted) break;
                if (taken.Any(t => Vector3.Distance(t, place.position) < 1.6f) || FromStart(place.position) < 9f) continue;
                var extra = reserve[all.Count - enemies.Length];
                extra.places = new[] { place };
                extra.patrol = new Transform[0];
                extra.covers = owner.covers;
                extra.gameObject.SetActive(true);
                sky.Equip(extra);
                taken.Add(place.position);
                all.Add(extra);
            }
            enemies = all.ToArray();
        }

        /// <summary>Jemand kommt mitten im Einsatz dazu. Platz und Runde müssen schon feststehen.</summary>
        public void Join(Enemy extra)
        {
            extra.PutOnMask(Random.value < Challenge.Masks + masks);
            extra.gameObject.SetActive(true);
            sky.Equip(extra);
            enemies = enemies.Append(extra).ToArray();
        }

        void OnEnable() => health.Hurt += OnHurt;
        void OnDisable() => health.Hurt -= OnHurt;

        void OnHurt(Vector3 _)
        {
            TimesHit++;
            lastHurt = Time.time;
        }

        void Update()
        {
            if (Outcome != Outcome.Offen) return;
            if (!reinforced && !Game.I.hud.MenuOpen) Reinforce();
            if (!started)
            {
                // Hinter dem Ausrüstungsmenü steht die Zeit still.
                started = !Game.I.hud.MenuOpen && !Arriving;
                return;
            }
            if (Passage.Busy) return;
            if (!Game.I.hud.MenuOpen && !Homeward) Seconds += Time.unscaledDeltaTime;
            if (!Underway && Vector3.Distance(player.transform.position, Entry) > SetOutRadius) SetOut();
            if (Training) return;
            KeepCheckpoint();

            if (Objectives.Any(o => o.Failed && o.Critical)) End(Outcome.Abgebrochen);
            else if (health.Down)
            {
                if (HasCheckpoint) Passage.Blink(Return);
                else End(Outcome.Abgebrochen);
            }
            else if (Homeward)
            {
                if (Time.time > calmSince + EndDelay && AtVehicle) Finish();
            }
            else if (AllSettled && Homecoming)
            {
                Homeward = true;
                calmSince = Time.time;
                Game.I.hud.Tell(AtVehicle ? "Alles erledigt." : "Alles erledigt. Zurück zum Fahrzeug.", 5f);
            }
            else if (AllSettled)
            {
                // Wer nur noch kniet und wartet, den übernehmen nach einer ruhigen Weile die Kollegen.
                if (float.IsPositiveInfinity(calmSince)) calmSince = Time.time;
                if (EnemiesLeft > 0 && !Unnoticed)
                {
                    if (Time.time < calmSince + TakeOverTime) return;
                    foreach (var enemy in enemies)
                        if (enemy.Surrendered && !enemy.Arrested) enemy.Arrest();
                }
                if (float.IsPositiveInfinity(endAt)) endAt = Time.unscaledTime + EndDelay;
                if (Time.unscaledTime >= endAt) End(Outcome.Geschafft);
            }
        }

        // --- Wegweiser -------------------------------------------------------------------

        /// <summary>Kein Gegner kämpft mehr. Ab jetzt weiß man überall, wo noch etwas offen ist, vorher nur in der Nähe.</summary>
        public bool Cleared => started && !Training && Fighting == 0;

        /// <summary>Wo noch eine Geisel sitzt, ein Beweis liegt oder die Bombe tickt.</summary>
        public IEnumerable<(string what, Vector3 where)> Leads()
        {
            float reach = Cleared ? float.PositiveInfinity : Game.I.feel.leadReach;
            var eye = Eye;
            foreach (var hostage in hostages)
                if (!hostage.Free && hostage.dummy.Alive && Vector3.Distance(eye, hostage.UsePoint) < reach) yield return ("Geisel", hostage.UsePoint);
            foreach (var goal in Objectives)
                foreach (var place in goal.Places)
                    if (Vector3.Distance(eye, place) < reach) yield return (goal.Thing, place);
        }

        // --- Abschluss am Fahrzeug --------------------------------------------------------

        /// <summary>Für Prüfungen: false endet kurz nach dem letzten Ziel, wo auch immer der Spieler steht.</summary>
        public static bool Homecoming = true;
        const float VehicleRadius = 6f;

        /// <summary>Alles ist erledigt, es geht zurück zum Fahrzeug. Die Uhr steht.</summary>
        public bool Homeward { get; private set; }

        /// <summary>Meter bis zum Fahrzeug.</summary>
        public float WayHome => Vector3.Distance(player.transform.position, Exit);
        bool AtVehicle => WayHome < VehicleRadius;

        /// <summary>Am Fahrzeug, oder der Spieler kürzt den Rückweg ab. Um alle, die noch knien, kümmern sich die Kollegen.</summary>
        public void Finish()
        {
            if (!Homeward || Outcome != Outcome.Offen) return;
            foreach (var enemy in enemies)
                if (enemy.Surrendered && !enemy.Arrested) enemy.Arrest();
            End(Outcome.Geschafft);
        }

        // --- Zwischenstand ----------------------------------------------------------------

        const int LargeMap = 20; // Räume
        const float CalmBefore = 4f;
        const int StepsBetween = 5;

        Vector3 savedAt, savedView;
        int savedSteps;
        float saveCheck, lastHurt = -100f;

        /// <summary>Nur auf der ruhigsten Stufe und nur dort, wo ein neuer Anlauf viel Weg kostet.</summary>
        public bool KeepsCheckpoints => Level == Difficulty.Gelassen && info.rooms >= LargeMap && !Training;
        public bool HasCheckpoint { get; private set; }
        /// <summary>Wie oft der Spieler dorthin zurückmusste.</summary>
        public int Returns { get; private set; }

        int Steps => enemies.Length - EnemiesLeft + 3 * (HostagesFree + Objectives.Count(o => o.Done));

        /// <summary>Merkt sich die Stelle, sobald genug geschafft und gerade Ruhe ist.</summary>
        void KeepCheckpoint()
        {
            if (Time.time < saveCheck) return;
            saveCheck = Time.time + 0.5f;
            if (!KeepsCheckpoints || Homeward || Steps < savedSteps + StepsBetween || Time.time < lastHurt + CalmBefore) return;
            if (player.motor.Held || player.motor.Climbing || enemies.Any(e => e.Alive && !e.Surrendered && e.isActiveAndEnabled && e.Mood == Mood.Kampf)) return;
            if (!UnityEngine.AI.NavMesh.SamplePosition(player.transform.position, out var ground, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) return;
            savedAt = ground.position + Vector3.up * 0.05f;
            savedView = Eye + Vector3.ProjectOnPlane(player.look.cam.transform.forward, Vector3.up).normalized * 5f - ground.position;
            savedSteps = Steps;
            HasCheckpoint = true;
            Game.I.hud.Tell("Zwischenstand gespeichert.");
        }

        /// <summary>Statt eines Abbruchs: zurück an die gemerkte Stelle. Was geschafft ist, bleibt geschafft.</summary>
        void Return()
        {
            Returns++;
            player.transform.position = savedAt;
            Physics.SyncTransforms();
            player.look.LookAt(savedAt + savedView);
            health.Restore();
            player.arsenal.Refill();
            SmokeCloud.ClearAll();
            Game.I.clock.EndFocus();
            foreach (var enemy in enemies) enemy.Settle();
            saveCheck = Time.time + 2f;
            Game.I.hud.Tell("Zurück am Zwischenstand. Durchatmen.");
        }

        /// <summary>Niemand kämpft mehr, alle Lebenden sind frei und damit auf dem Weg nach draußen, jedes Ziel ist entschieden.</summary>
        bool AllSettled => (Fighting == 0 || Unnoticed) && hostages.All(h => h.Free || !h.dummy.Alive)
            && Objectives.All(o => o.Done || o.Failed || o is ArrestTarget { person: { Surrendered: true } });

        void End(Outcome outcome)
        {
            Outcome = outcome;
            Game.I.clock.EndFocus();
            if (Homecoming && outcome == Outcome.Geschafft) Passage.Blink(() => Game.I.hud.ShowResult(this));
            else Game.I.hud.ShowResult(this);
        }

        public void CountShot(HitResult result)
        {
            Shots++;
            SetOut();
            if (result == HitResult.None)
            {
                foreach (var enemy in enemies) enemy.Startle();
                return;
            }
            Hits++;
            if (result == HitResult.Head || result == HitResult.HeadKill) Headshots++;
        }

        /// <summary>Wände schlucken einen Teil der Reichweite.</summary>
        public void Noise(Vector3 point, float radius)
        {
            if (Quiet) return;
            radius *= Game.I.feel.enemyHearing;
            // Regen übertönt Schritte, aber keine Schüsse.
            if (radius < 12f && sky.Weather == Weather.Regen) radius *= 0.65f;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive || !enemy.isActiveAndEnabled) continue;
                float distance = Vector3.Distance(enemy.Head, point);
                if (distance > radius) continue;
                if (distance > radius * 0.6f && Physics.Linecast(point + Vector3.up * 0.1f, enemy.Head, WallMask, QueryTriggerInteraction.Ignore)) continue;
                enemy.Hear(point, radius > 10f);
            }
            if (radius < 20f) return;
            foreach (var hostage in hostages)
                if (Vector3.Distance(hostage.transform.position, point) < radius) hostage.escort.Duck();
        }

        /// <summary>Wer in Sichtweite steht, weiß sofort Bescheid. Nebenan hört man den Ruf und sieht nach.</summary>
        public void Alarm(Enemy source)
        {
            if (rule != null) rule.Called(source);
            if (quiet != null) quiet.Called(source);
            foreach (var enemy in enemies)
            {
                if (enemy == source || !enemy.Alive || !enemy.isActiveAndEnabled) continue;
                float distance = Vector3.Distance(enemy.Head, source.Head);
                if (Challenge.Skilled)
                {
                    // Ein Zuruf braucht einen Moment, bis er ankommt und verstanden ist.
                    bool sees = distance < 12f && Sight.Clear(enemy.Head, source.Head);
                    if (sees || distance < 7f * Challenge.Reach && Mathf.Abs(enemy.Head.y - source.Head.y) < 2f) enemy.Tell(Eye, 0.3f + distance * 0.09f + UnityEngine.Random.Range(0f, 0.7f));
                    continue;
                }
                if (distance < 12f && Sight.Clear(enemy.Head, source.Head)) enemy.Hear(Eye, true);
                else if (distance < 7f) enemy.Hear(source.Head, true, true);
            }
        }

        /// <summary>Ab dann darf wieder ein Gegner rufen.</summary>
        public float VoicesFreeAt { get; set; }
        /// <summary>Wann welcher Ruf zuletzt zu hören war, von wem auch immer.</summary>
        public Dictionary<string, float> Heard { get; } = new Dictionary<string, float>();

        /// <summary>Wer es sieht, ist gewarnt. Der Nächste ruft nach Hilfe.</summary>
        public void Fallen(Enemy fallen)
        {
            if (fallen.Surrendered) ShotYielded++;
            down.Add(fallen);
            foreach (var enemy in enemies)
                if (enemy != fallen && enemy.Alive && enemy.isActiveAndEnabled && Vector3.Distance(enemy.Head, fallen.Head) < 11f && Sight.Clear(enemy.Head, fallen.Head)) enemy.Hear(fallen.Head, true, true);
            var witness = Witness(fallen.Head, 11f, fallen);
            if (witness != null) witness.Voice.SayLater(Game.I.sounds.voiceDown, 0.8f);
        }

        /// <summary>Eine Granate ist gelandet.</summary>
        public void Warn(Vector3 point)
        {
            if (Quiet) return;
            foreach (var enemy in enemies)
                if (enemy.isActiveAndEnabled && Vector3.Distance(enemy.transform.position, point) < 5.5f && Sight.Open(enemy.Head, point + Vector3.up * 0.25f)) enemy.Dread(point);
            var witness = Witness(point + Vector3.up * 0.3f, 8f, null);
            if (witness != null) witness.Voice.Say(Game.I.sounds.voiceGrenade);
        }

        Enemy Witness(Vector3 point, float reach, Enemy except) => enemies
            .Where(e => e != except && e.Alive && !e.Surrendered && e.isActiveAndEnabled && !e.dummy.Stunned && Vector3.Distance(e.Head, point) < reach && Sight.Clear(e.Head, point))
            .OrderBy(e => Vector3.Distance(e.Head, point)).FirstOrDefault();

        /// <summary>Nur wenige schießen gleichzeitig, und nie zwei im selben Moment los.</summary>
        public bool MayAttack()
        {
            if (Time.time < nextAttack || enemies.Count(e => e.Attacking) >= Mathf.RoundToInt(Game.I.feel.enemyAttackers) + Challenge.ExtraShooters) return false;
            nextAttack = Time.time + AttackGap * Challenge.Pause;
            return true;
        }

        /// <summary>Nie rennen alle auf einmal los. Auf höheren Stufen sind es mehr.</summary>
        public bool MaySearch(Enemy asking) => enemies.Count(e => e != asking && e.Alive && e.isActiveAndEnabled && e.Searching) <= Challenge.Searchers;

        /// <summary>Nur einzelne stoßen vor, die anderen halten ihre Winkel.</summary>
        public bool MayAdvance(Enemy asking) => enemies.Count(e => e != asking && e.Alive && e.isActiveAndEnabled && e.Advancing) < Challenge.Rushers;

        const float ThrowGap = 11f;
        float nextThrow;
        int thrown;
        /// <summary>Granaten sind knapp und fliegen nie kurz hintereinander.</summary>
        public bool MayThrow => Time.time > nextThrow && thrown < Challenge.Grenades;
        public void Thrown()
        {
            thrown++;
            nextThrow = Time.time + ThrowGap;
        }

        /// <summary>Höchstens einer je Einsatz bedroht eine Geisel, und meistens keiner.</summary>
        public bool MayThreaten => ThreatDice < Challenge.Threat;
        /// <summary>0 bis 1, zu Beginn gewürfelt. Danach 2: kein weiteres Mal.</summary>
        public float ThreatDice { get; set; }

        /// <summary>Geschlossene Tür direkt vor jemandem, der in diese Richtung geht.</summary>
        public Door ShutAhead(Vector3 at, Vector3 way)
        {
            foreach (var doorway in Doorways)
            {
                if (doorway.Door.Open) continue;
                var to = doorway.Center - at;
                if (Mathf.Abs(to.y - 1f) > 1.2f) continue;
                to.y = 0f;
                if (to.magnitude < 1.15f && Vector3.Dot(way, to.normalized) > 0.3f) return doorway.Door;
            }
            return null;
        }

        /// <summary>Abstand zum nächsten Kameraden oder dessen Deckung.</summary>
        public float Crowd(Vector3 at, Enemy asking)
        {
            float nearest = 100f;
            foreach (var enemy in enemies)
            {
                if (enemy == asking || !enemy.Alive || !enemy.isActiveAndEnabled) continue;
                nearest = Mathf.Min(nearest, Vector3.Distance(at, enemy.Spot != null ? enemy.Spot.Position : enemy.transform.position));
            }
            return nearest;
        }

        /// <summary>Hält noch jemand die Stellung? Nur dann darf einer vorstoßen, außer er ist der Letzte.</summary>
        public bool Holding(Enemy asking) => Fighting < 2 || enemies.Any(e => e != asking && e.Alive && !e.Surrendered && e.isActiveAndEnabled && e.InCover && Vector3.Distance(e.transform.position, asking.transform.position) < 14f);

        public bool Taken(Transform place, Enemy asking) => enemies.Any(e => e != asking && e.Alive && e.Cover == place);

        /// <summary>Start aus der Auswahl, mit Anflug.</summary>
        public static void Begin(MissionInfo info)
        {
            Daily.Active = null;
            Load(info);
        }

        /// <summary>Täglicher Einsatz: Karte, Tageszeit, Wetter und Regel stehen fest.</summary>
        public static void Begin(Daily daily)
        {
            Daily.Active = daily;
            Load(daily.Mission);
        }

        static void Load(MissionInfo info)
        {
            Arrive = true;
            Passage.To(info.scene, info);
        }

        /// <summary>Neustart ohne Umweg, der Spieler steht sofort vor der Tür.</summary>
        public static void Restart(bool withLoadout = false)
        {
            OpenLoadout = withLoadout;
            Arrive = false;
            Passage.To(SceneManager.GetActiveScene().name, null, true);
        }

        // --- Vorzeitig gehen --------------------------------------------------------------

        /// <summary>Was ein Abbruch jetzt noch einbrächte.</summary>
        public int WorthNow => left ? 0 : Career.Worth(this, Rank.Solide, false);
        bool left;

        /// <summary>Der Spieler bricht selbst ab. Was er bis hierhin geschafft hat, zählt trotzdem.</summary>
        public void GiveUp()
        {
            if (Training || left || Outcome != Outcome.Offen) return;
            if (WorthNow > 0) Career.Credit(this, Rank.Solide, false);
            Tally.Note(this);
            left = true;
        }

        // --- Aufbruch ---------------------------------------------------------------------

        const float SetOutRadius = 5f;

        /// <summary>Der Spieler hat das Fahrzeug verlassen, geschossen oder geworfen. Ab dann bleibt es bei dem, was er dabeihat.</summary>
        public bool Underway { get; private set; }

        public void SetOut() => Underway = true;
    }
}
