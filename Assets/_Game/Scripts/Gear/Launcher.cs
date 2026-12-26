using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Granatwerfer mit Trommel: sechs Kammern, je zwei mit Splitter, Blend und Tränengas. Dieselbe Taste noch einmal dreht zur nächsten
    /// Art. Leere Kammern werden einzeln nachgeladen, ein Druck auf den Abzug bricht das ab.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class Launcher : HeldItem
    {
        public const int Chambers = 6;
        /// <summary>So viele Patronen je Art stecken noch am Gürtel.</summary>
        public const int Spare = 2;
        /// <summary>In dieser Reihenfolge liegen sie in der Trommel, eine Kammer weiter ist also immer die nächste Art.</summary>
        public static readonly GrenadeKind[] Kinds = { GrenadeKind.Splitter, GrenadeKind.Blend, GrenadeKind.Gas };
        static readonly string[] Names = { "Splitter", "Blend", "Tränengas" };

        const float ShotGap = 0.42f, KickFrequency = 4.2f;
        const float OpenTime = 0.32f, LoadTime = 0.78f, CloseTime = 0.36f, PushedAt = 0.55f;
        const float Farthest = 70f;

        // Weg der Patrone in der linken Hand: vom Gürtel hinter die linke Kammer, hinein, zurück zum Gürtel
        static readonly Curve Fetch = new Curve((0f, new Vector3(-0.13f, -0.36f, 0.02f)), (0.27f, new Vector3(-0.085f, -0.01f, -0.07f)), (0.4f, new Vector3(-0.042f, 0.01f, -0.03f)), (PushedAt, new Vector3(-0.042f, 0.01f, 0.07f)),
            (0.62f, new Vector3(-0.06f, 0f, 0f)), (LoadTime, new Vector3(-0.13f, -0.36f, 0.02f)));

        public Transform eye;
        public HandMotion motion;
        [Tooltip("Dreht sich um ihre Längsachse, Kammer 0 liegt oben")] public Transform drum;
        public Transform muzzle;
        [Tooltip("Je Kammer: volle Patrone, leere Hülse, Farbfenster außen")] public GameObject[] shells, cases, windows;
        [Tooltip("Patrone in der linken Hand, je Art eine")] public GameObject[] loose;
        [Tooltip("Geschosse in der Reihenfolge der Arten")] public Grenade[] rounds;
        public Hand left, right;
        public Vector3 hipPosition = new Vector3(0.15f, -0.185f, 0.36f), aimPosition = new Vector3(0f, -0.131f, 0.3f);

        readonly bool[] loaded = new bool[Chambers], spent = new bool[Chambers];
        readonly int[] reserve = new int[3];
        int kind, at;
        float turn, turnSpeed;
        float aim, aimSpeed;
        bool aiming, held;
        float clock = 10f, buffer;
        Spring kickBack, kickTurn;
        float open, openSpeed; // so weit ist die Waffe zum Laden gekippt
        float loadClock = -1f;
        int filling = -1;
        bool stop;
        Vector3 leftRest;
        bool known;

        public GrenadeKind Kind => Kinds[kind];
        public string KindName => Names[kind];
        public int Loaded(GrenadeKind which)
        {
            int count = 0;
            for (int i = 0; i < Chambers; i++) if (loaded[i] && Kinds[i % 3] == which) count++;
            return count;
        }
        public int Reserve(GrenadeKind which) => reserve[System.Array.IndexOf(Kinds, which)];
        public bool Reloading => loadClock >= 0f;
        /// <summary>Anteil der vollen Kammern, solange geladen wird.</summary>
        public float ReloadProgress { get; private set; }
        /// <summary>Drehung der Trommel in Grad.</summary>
        public float Turn => turn;
        public override float AimBlend => aim;
        public override float Zoom => 0.9f;
        public override float SpeedFactor => 0.93f;
        public override Vector3 Tip => new Vector3(0f, 0.052f, 0.42f);

        /// <summary>Was gerade fehlt, sonst null.</summary>
        public string Prompt => !Ready || Reloading || Loaded(Kind) > 0 ? null : CanLoad(kind) ? "Nachladen" : AnyLeft ? "Andere Munition" : null;
        /// <summary>Die Taste, die hilft.</summary>
        public Act PromptKey => CanLoad(kind) ? Act.Nachladen : Act.Spezialgerät;

        bool AnyLeft
        {
            get
            {
                for (int i = 0; i < 3; i++) if (reserve[i] > 0 || Loaded(Kinds[i]) > 0) return true;
                return false;
            }
        }

        bool CanLoad(int which) => reserve[which] > 0 && Loaded(Kinds[which]) < Chambers / 3;

        public void Refill(bool empty = false)
        {
            for (int i = 0; i < Chambers; i++)
            {
                loaded[i] = !empty;
                spent[i] = false;
            }
            for (int i = 0; i < 3; i++) reserve[i] = empty ? 0 : Spare;
            kind = at = 0;
            turn = turnSpeed = 0f;
            Rest();
            ShowRounds();
        }

        void OnDisable()
        {
            Rest();
            aim = aimSpeed = 0f;
            aiming = held = false;
            kickBack = kickTurn = default;
        }

        void Rest()
        {
            loadClock = -1f;
            filling = -1;
            stop = false;
            open = openSpeed = buffer = 0f;
            foreach (var round in loose) round.SetActive(false);
        }

        void ShowRounds()
        {
            for (int i = 0; i < Chambers; i++)
            {
                shells[i].SetActive(loaded[i]);
                windows[i].SetActive(loaded[i]);
                cases[i].SetActive(spent[i]);
            }
        }

        // --- Munitionsart ------------------------------------------------------------------

        /// <summary>Dreht zur nächsten oder vorigen Art. false: Ohne wrap ist hier Schluss.</summary>
        public bool Choose(int step, bool wrap)
        {
            int next = kind + step;
            if (!wrap && (next < 0 || next > 2)) return false;
            if (Reloading)
            {
                stop = true;
                return true;
            }
            kind = (next + 3) % 3;
            at = Chamber(kind, at);
            Click();
            return true;
        }

        void Click() => Game.I.sound.Play(Game.I.sounds.launcherTurn, Game.I.feel.volumeMechanics * 0.8f, 0.05f, null, 0.2f);

        /// <summary>Eine volle Kammer dieser Art, von from aus die nächste. Gibt es keine volle, dann die nächste leere.</summary>
        int Chamber(int which, int from)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Chambers; i++)
                {
                    int c = (from + i) % Chambers;
                    if (c % 3 == which && (loaded[c] || pass == 1)) return c;
                }
            return which;
        }

        public override void SetAim(bool wanted) => aiming = wanted;

        public override void SetTrigger(bool down, bool pressed)
        {
            held = down;
            if (!pressed) return;
            buffer = 0.25f;
            stop |= Reloading;
        }

        // --- Schießen -------------------------------------------------------------------------

        void Update()
        {
            float dt = Game.I.clock.PlayerDelta;
            clock += dt;
            buffer -= dt;
            kickBack.Step(KickFrequency, 0.62f, dt);
            kickTurn.Step(KickFrequency, 0.62f, dt);
            if (dt > 0f)
            {
                aim = Mathf.SmoothDamp(aim, aiming && Ready && !Reloading ? 1f : 0f, ref aimSpeed, Game.I.feel.aimTime * 0.55f, Mathf.Infinity, dt);
                if (aim < 0.001f) aim = 0f;
                open = Mathf.SmoothDamp(open, Reloading && loadClock < Closing ? 1f : 0f, ref openSpeed, 0.1f, Mathf.Infinity, dt);
                float goal = filling >= 0 ? 90f - 60f * filling : -60f * at;
                turn = Mathf.SmoothDamp(turn, turn + Mathf.DeltaAngle(turn, goal), ref turnSpeed, 0.055f, Mathf.Infinity, dt);
            }
            if (Reloading)
            {
                Load(dt);
                return;
            }
            if (clock > 0.16f && !loaded[at] && Loaded(Kind) > 0)
            {
                at = Chamber(kind, at);
                Click();
            }
            if (!Ready || buffer <= 0f || clock < ShotGap || Mathf.Abs(Mathf.DeltaAngle(turn, -60f * at)) > 7f) return;
            buffer = 0f;
            if (loaded[at]) Fire();
            else Game.I.sound.Play(Game.I.sounds.switchClick, Game.I.feel.volumeMechanics, 0.03f, null, 0f);
        }

        void Fire()
        {
            var game = Game.I;
            clock = 0f;
            loaded[at] = false;
            if (game.mission != null) game.mission.SetOut();
            spent[at] = true;
            ShowRounds();

            // Nicht in oder hinter einer nahen Wand starten.
            var way = eye.forward;
            float reach = Physics.SphereCast(eye.position, 0.04f, way, out var near, 0.55f, Layers.ShotMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, near.distance - 0.03f) : 0.55f;
            var from = eye.position + way * reach;
            Instantiate(rounds[kind], from, Quaternion.LookRotation(way)).Shoot(Throw(from, Target(way), way));

            game.sound.Shot(game.sounds.launcherShot, game.sounds.launcherTail, game.feel.volumeShot * 0.8f, game.feel.volumeShot * game.feel.volumeTail * 0.45f);
            game.Noise(eye.position, 18f);
            game.fx.Dust(muzzle.position + way * 0.12f, way, 3);

            float force = motion.motor.RecoilFactor * game.feel.launcherKick * Mathf.Lerp(1.15f, 1f, aim);
            game.look.Kick(2.7f * force, Random.Range(0.1f, 0.55f) * force, 0.22f, 0.8f);
            game.look.Shake(0.1f * force);
            kickBack.Push(new Vector3(0f, 0.012f, -0.085f) * force, KickFrequency);
            kickTurn.Push(new Vector3(-8.5f, 1.6f, -3.5f) * force, KickFrequency);
            Rumble.Pulse(0.55f, 0.25f, 0.16f);
        }

        /// <summary>Wohin gezielt wird. Der Bogen führt genau dorthin.</summary>
        Vector3 Target(Vector3 way) => Physics.Raycast(eye.position, way, out var hit, Farthest, Layers.ShotMask, QueryTriggerInteraction.Ignore) ? hit.point : eye.position + way * Farthest;

        /// <summary>Flacher Bogen von from nach to. Zu weit weg geht es geradeaus.</summary>
        static Vector3 Throw(Vector3 from, Vector3 to, Vector3 way)
        {
            float speed = Game.I.feel.launcherSpeed, g = -Physics.gravity.y;
            var flat = to - from;
            float up = flat.y;
            flat.y = 0f;
            float far = flat.magnitude, square = speed * speed, root = square * square - g * (g * far * far + 2f * up * square);
            if (far < 0.5f || root < 0f) return way * speed;
            float tan = (square - Mathf.Sqrt(root)) / (g * far);
            float cos = 1f / Mathf.Sqrt(1f + tan * tan);
            return (flat / far + Vector3.up * tan) * (cos * speed);
        }

        // --- Laden ---------------------------------------------------------------------------------

        float Closing => ends;
        float ends; // ab hier wird wieder zugeklappt
        float began; // Beginn des laufenden Griffs
        bool pushed;

        public override void Reload()
        {
            if (!Ready || Reloading || Next() < 0) return;
            loadClock = 0f;
            began = OpenTime;
            ends = float.PositiveInfinity;
            stop = pushed = false;
            filling = Next();
            ReloadProgress = Full;
            Game.I.sound.Play(Game.I.sounds.launcherOpen, Game.I.feel.volumeMechanics, 0.03f, null, 0.3f);
        }

        float Full
        {
            get
            {
                int count = 0;
                foreach (bool full in loaded) if (full) count++;
                return count / (float)Chambers;
            }
        }

        /// <summary>Die nächste leere Kammer, für die noch eine Patrone da ist. Die gewählte Art zuerst.</summary>
        int Next()
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Chambers; i++)
                    if (!loaded[i] && reserve[i % 3] > 0 && (pass == 1 || i % 3 == kind)) return i;
            return -1;
        }

        void Load(float dt)
        {
            loadClock += dt;
            if (loadClock >= ends)
            {
                if (loadClock < ends + CloseTime) return;
                loadClock = -1f;
                clock = Mathf.Max(clock, ShotGap);
                return;
            }
            if (loadClock < OpenTime) return;
            for (int i = 0; i < Chambers; i++)
                if (spent[i]) Eject(i);
            float t = loadClock - began;
            var sounds = Game.I.sounds;
            if (!pushed && t >= PushedAt)
            {
                pushed = true;
                loaded[filling] = true;
                reserve[filling % 3]--;
                ShowRounds();
                ReloadProgress = Full;
                Game.I.sound.Play(sounds.launcherLoad, Game.I.feel.volumeMechanics, 0.05f, null, 0.3f);
                motion.Nudge(new Vector3(0f, 0.002f, 0.008f), new Vector3(1.2f, 0f, 0.8f));
            }
            if (t < LoadTime && !(stop && (pushed || t < 0.2f))) return;
            int next = stop ? -1 : Next();
            pushed = false;
            if (next >= 0)
            {
                filling = next;
                began = loadClock;
                Click();
                return;
            }
            filling = -1;
            ends = loadClock;
            at = Chamber(kind, at);
            Game.I.sound.Play(sounds.launcherClose, Game.I.feel.volumeMechanics, 0.03f, null, 0.3f);
        }

        /// <summary>Die leere Hülse rutscht heraus und fällt zu Boden.</summary>
        void Eject(int chamber)
        {
            spent[chamber] = false;
            var old = cases[chamber].transform;
            var copy = Instantiate(cases[chamber], old.position - transform.forward * 0.09f, old.rotation);
            copy.transform.localScale = old.lossyScale;
            foreach (var part in copy.GetComponentsInChildren<Transform>()) part.gameObject.layer = Layers.Debris;
            var shape = copy.AddComponent<CapsuleCollider>();
            shape.radius = 0.02f;
            shape.height = 0.07f;
            shape.direction = 2;
            var loosened = copy.AddComponent<Rigidbody>();
            loosened.mass = 0.08f;
            loosened.linearVelocity = -transform.forward * Random.Range(0.5f, 0.9f) - transform.right * Random.Range(0.1f, 0.5f) + motion.motor.Velocity;
            loosened.angularVelocity = Random.insideUnitSphere * 9f;
            Destroy(copy, 12f);
            ShowRounds();
        }

        // --- Haltung -----------------------------------------------------------------------------

        void LateUpdate()
        {
            if (!known)
            {
                known = true;
                leftRest = left.transform.localPosition;
            }
            drum.localRotation = Quaternion.Euler(0f, 0f, turn);

            float a = Mathf.SmoothStep(0f, 1f, aim), steady = 1f - 0.75f * a, run = motion.Run * (1f - a) * (1f - open);
            var position = Vector3.Lerp(hipPosition, aimPosition, a) + new Vector3(-0.035f, 0.035f, 0.02f) * open + new Vector3(-0.03f, -0.035f, -0.02f) * run + motion.Bob * steady + kickBack.Value;
            var euler = Vector3.Lerp(new Vector3(-1f, -2.5f, 0f), Vector3.zero, a) + new Vector3(-13f, 20f, -24f) * open + new Vector3(16f, -26f, 6f) * run + motion.Sway * steady + kickTurn.Value;
            motion.Place(this, position, Quaternion.Euler(euler));

            foreach (var round in loose) round.SetActive(false);
            var grip = leftRest;
            left.Open = 0f;
            if (Reloading)
            {
                var belt = Fetch.At(0f);
                var spot = belt;
                if (loadClock < OpenTime) grip = Vector3.Lerp(leftRest, belt, Curve.Step(0.04f, OpenTime, loadClock));
                else if (loadClock >= ends) grip = Vector3.Lerp(belt, leftRest, Curve.Step(0f, CloseTime, loadClock - ends));
                else
                {
                    float t = loadClock - began;
                    spot = Fetch.At(t);
                    grip = spot + new Vector3(-0.004f, -0.034f, 0f);
                    var round = loose[filling % 3];
                    round.SetActive(!pushed && t < PushedAt);
                    round.transform.localPosition = spot;
                    left.Open = 0.7f * Curve.Window(PushedAt - 0.03f, PushedAt + 0.05f, 0.7f, LoadTime, t);
                }
            }
            left.transform.localPosition = grip;
            if (!Reloading) motion.Reach(left.transform, left);
            right.OnTrigger = held || aim > 0.3f ? 1f : 0f;
            right.Squeeze = clock < 0.1f ? 1f : 0f;
        }
    }
}
