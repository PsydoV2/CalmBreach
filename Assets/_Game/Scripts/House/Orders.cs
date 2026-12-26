using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>Worum es im Einsatz geht. Jede Karte lässt sich mit jedem Auftrag spielen.</summary>
    public enum Order { Zugriff, Evakuierung, Stellung }

    public static class Orders
    {
        public static string Describe(Order order) => order switch
        {
            Order.Evakuierung => "Bring alle Geiseln unbemerkt zum Fahrzeug, alles andere darf bleiben. Schlägt jemand Alarm, wird daraus ein gewöhnlicher Zugriff.",
            Order.Stellung => "Sind alle draußen, kommen die anderen zurück. Halte das Haus, bis die Ablösung da ist.",
            _ => ""
        };

        /// <summary>Unter diesem Namen stehen die Bestwerte. Der gewöhnliche Zugriff behält den Namen der Karte.</summary>
        public static string Key(string scene, Order order) => order == Order.Zugriff ? scene : $"{scene}/{order}";
    }

    /// <summary>Evakuierung: Nur die Geiseln zählen, und niemand darf länger als einen Augenblick Alarm schlagen.</summary>
    public sealed class QuietGoal : Objective
    {
        readonly List<(Enemy enemy, float at)> callers = new List<(Enemy, float)>();
        Mission mission;
        bool broken;

        void Start() => mission = Game.I.mission;

        public override string Label => "Unbemerkt";
        public override string Status => Failed ? "–" : "OK";
        public override string Task => "Geiseln unbemerkt hinausbringen";
        public override int Remaining => Failed || mission == null ? 0 : mission.hostages.Count(h => !h.escort.Safe);
        public override string Detail => Failed ? "aufgefallen, jetzt gilt der Zugriff" : callers.Count > 0 ? "jemand schlägt Alarm" : "";
        public override bool Done => !broken && mission != null && mission.hostages.All(h => h.dummy.Alive && h.Free && h.escort.Safe);
        public override bool Failed => broken;

        /// <summary>Wer ihn schnell genug zum Schweigen bringt, ist noch unbemerkt.</summary>
        public void Called(Enemy enemy)
        {
            if (!callers.Exists(c => c.enemy == enemy)) callers.Add((enemy, Time.time));
        }

        void Update()
        {
            if (broken || Done || mission == null || mission.Outcome != Outcome.Offen || mission.Homeward) return;
            callers.RemoveAll(c => !c.enemy.Alive || c.enemy.Surrendered);
            if (!callers.Exists(c => Time.time > c.at + DailyRule.AlarmTime) && mission.HostagesLost == 0) return;
            broken = true;
            Game.I.hud.Tell("Aufgefallen. Jetzt hilft nur noch der Zugriff.", 5f);
        }
    }

    /// <summary>
    /// Stellung halten: Sind alle Geiseln am Fahrzeug, kommen in drei Schüben weitere Gegner ins Haus und suchen es ab.
    /// Die Uhr läuft nur, solange der Spieler im Haus ist. Am Ende gibt auf, wer noch steht.
    /// </summary>
    public sealed class HoldGoal : Objective
    {
        const float Breather = 20f, Between = 35f, Away = 9f, HintGap = 8f;
        const int Waves = 3, Most = 5;
        /// <summary>Für Prüfungen: So viel schneller läuft die Uhr. Alles andere bleibt, wie es ist.</summary>
        public static float Rush = 1f;
        public const float Length = Breather + Waves * Between;

        readonly List<Enemy> ready = new List<Enemy>(), back = new List<Enemy>();
        Transform[] posts;
        NavMeshPath way;
        Mission mission;
        Transform target;
        float clock = -1f, hintAt;
        int sent;
        bool over;

        /// <summary>Alle Geiseln sind draußen, die Uhr läuft.</summary>
        public bool Running => clock >= 0f && !over;
        public float Left => Mathf.Max(0f, Length - clock);
        /// <summary>Wer bisher zurückgekommen ist.</summary>
        public IReadOnlyList<Enemy> Back => back;

        public override string Label => "Stellung";
        public override string Status => over ? "1/1" : Running ? Records.Clock(Left) : "0/1";
        public override string Task => "Stellung halten";
        public override int Remaining => over ? 0 : 1;
        public override string Detail => Running ? $"noch {Records.Clock(Left)}" : "sobald alle draußen sind";
        public override bool Done => over;

        void Start()
        {
            mission = Game.I.mission;
            target = new GameObject("Suchziel").transform;
            way = new NavMeshPath();
            var models = mission.enemies.Where(e => !e.evasive && e.role == Role.Wache).OrderBy(_ => Random.value).ToArray();
            posts = mission.enemies.Where(e => !e.evasive).SelectMany(e => e.places).ToArray();
            for (int i = 0; i < Waves * Most && models.Length > 0; i++)
            {
                var model = models[i % models.Length];
                var one = Instantiate(model, model.transform.parent);
                one.name = $"Gegner Rückkehrer {i + 1}";
                one.gameObject.SetActive(false);
                ready.Add(one);
            }
        }

        void Update()
        {
            if (over || mission.Outcome != Outcome.Offen || Passage.Busy || Game.I.hud.MenuOpen) return;
            if (clock < 0f)
            {
                if (mission.Fighting > 0 || mission.hostages.Any(h => h.dummy.Alive && !(h.Free && h.escort.Safe))) return;
                clock = 0f;
                mission.player.arsenal.Refill();
                Game.I.hud.Tell("Alle sind draußen. Gleich kommen die anderen zurück: Halte das Haus.", 6f);
                return;
            }
            if (!Inside)
            {
                if (Time.time > hintAt) Game.I.hud.Tell("Zurück ins Haus, sonst hält es niemand.", 3f);
                hintAt = Time.time > hintAt ? Time.time + HintGap : hintAt;
                return;
            }
            clock += Time.deltaTime * Rush;
            if (sent < Waves && clock >= Breather + sent * Between) Send();
            // Kommt niemand mehr nach, muss auch niemand mehr warten.
            if (clock >= Length || sent == Waves && back.Count > 0 && back.All(e => !e.Alive || e.Surrendered)) Relieve();
        }

        bool Inside
        {
            get
            {
                var house = mission.info.house;
                var at = mission.player.transform.position;
                return house.width <= 0f || house.Contains(new Vector2(at.x, at.z));
            }
        }

        void Send()
        {
            sent++;
            int wanted = Mathf.Min(Most, 2 + (int)mission.Level + (mission.info.rooms >= 20 ? 1 : 0));
            var eye = mission.Eye;
            // Aus dem Rücken taucht niemand auf: nur Plätze, die weit weg und nicht einzusehen sind.
            var places = posts.Where(p => Vector3.Distance(eye, p.position) > Away && !Sight.Clear(eye, p.position + Vector3.up * 1.5f))
                .OrderBy(p => Vector3.Distance(eye, p.position) + Mathf.Abs(eye.y - 1.6f - p.position.y) * 4f + Random.Range(0f, 8f)).ToList();
            var taken = new List<Vector3>();
            foreach (var place in places)
            {
                if (taken.Count >= wanted || ready.Count == 0) break;
                if (taken.Any(t => Vector3.Distance(t, place.position) < 1.6f) || mission.enemies.Any(e => e.Alive && e.isActiveAndEnabled && Vector3.Distance(e.transform.position, place.position) < 1.6f)) continue;
                taken.Add(place.position);
                var one = ready[0];
                ready.RemoveAt(0);
                var goal = new GameObject("Suchziel " + one.name).transform;
                goal.SetParent(target, false);
                goal.position = SearchPoint(place.position, 137f * back.Count, one.agent.areaMask);
                one.places = new[] { place };
                one.patrol = new[] { place, goal };
                mission.Join(one);
                back.Add(one);
            }
            Game.I.hud.Tell(sent == Waves ? "Die Letzten kommen." : "Sie kommen zurück.", 3f);
        }

        /// <summary>Eine Stelle nahe beim Spieler, zu der es wirklich einen Weg gibt. Neben Möbeln liegen oft Flecken ohne Zugang.</summary>
        Vector3 SearchPoint(Vector3 from, float turn, int areas)
        {
            var at = mission.player.transform.position;
            for (int i = 0; i < 8; i++)
            {
                var near = at + Quaternion.Euler(0f, turn + 45f * i, 0f) * Vector3.forward * (i % 2 == 0 ? 1.5f : 2.5f);
                if (NavMesh.SamplePosition(near, out var ground, 1.5f, areas) && Reachable(from, ground.position, areas)) return ground.position;
            }
            foreach (var post in posts.OrderBy(p => Vector3.Distance(at, p.position)))
                if (Reachable(from, post.position, areas)) return post.position;
            return from;
        }

        bool Reachable(Vector3 from, Vector3 to, int areas) => NavMesh.CalculatePath(from, to, areas, way) && way.status == NavMeshPathStatus.PathComplete;

        void Relieve()
        {
            over = true;
            foreach (var enemy in back) enemy.Surrender();
            Game.I.hud.Tell("Die Ablösung ist da. Gut gehalten.", 5f);
        }
    }
}
