using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Laufbahn: Jeder Einsatz bringt Punkte, mit ihnen schaltet man Waffen, Anbauteile und Tarnfarben frei. Verlieren kann man nichts.
    /// Wer schon vor der Laufbahn gespielt hat, behält alles, was es damals gab, und bekommt seine geschafften Einsätze gutgeschrieben.
    /// </summary>
    [Serializable]
    public sealed class Career
    {
        public static readonly JsonFile<Career> File = new JsonFile<Career>("laufbahn.json");

        /// <summary>Für Prüfungen: alles ist frei.</summary>
        public static bool Everything;

        /// <summary>Gab es schon vor der Laufbahn. Alles andere, was hier und unter Fresh nicht steht, hat jeder von Anfang an.</summary>
        static readonly Dictionary<string, int> Early = new Dictionary<string, int>
        {
            ["Maschinenpistole"] = 300, ["Schrotflinte"] = 400, ["Präzisionsgewehr"] = 500,
            ["Rotpunkt"] = 80, ["Großes Zielfernrohr"] = 150, ["Schalldämpfer"] = 200, ["Kompensator"] = 100, ["Choke"] = 100, ["Senkrechter Griff"] = 120, ["Winkelgriff"] = 120,
            ["Zweibein"] = 120, ["Pistolenmagazin 21"] = 80, ["Magazin 20"] = 120, ["Rohr 9"] = 120, ["Magazin 45"] = 150, ["Trommel 60"] = 180, ["Laser"] = 120
        };

        static readonly Dictionary<string, int> Fresh = new Dictionary<string, int>
        {
            ["Revolver"] = 500, ["Scharfschützengewehr"] = 900, ["Leichtes MG"] = 1000, ["Gurtkasten 150"] = 250, ["Magazin 8"] = 150,
            ["Tarnung Wald"] = 150, ["Tarnung Wüste"] = 150, ["Tarnung Winter"] = 200, ["Tarnung Stadt"] = 200, ["Tarnung Nachtblau"] = 250, ["Tarnung Abendrot"] = 400
        };

        const int PerEnemy = 6, PerArrest = 12, PerHostage = 25, PerGoal = 40, PerTrap = 15, ForFinish = 60, ForFirst = 100, DailyBonus = 250;
        const int CreditPerMission = 120, MostCredit = 2000;

        [Tooltip("Zum Ausgeben")] public int points;
        [Tooltip("Alle je verdienten")] public int earned;
        public bool begun, veteran;
        public List<string> owned = new List<string>();
        [Tooltip("Tag des letzten geschafften täglichen Einsatzes")] public string lastDaily = "";
        public int dailies;

        static Career now;
        static string readFrom;

        public static Career Now
        {
            get
            {
                if (now == null || readFrom != File.Name)
                {
                    now = File.Load();
                    readFrom = File.Name;
                    if (!now.begun) now.Begin();
                }
                return now;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => now = null;

        void Begin()
        {
            begun = true;
            var records = Records.File.Load();
            veteran = LoadoutStore.Exists || records.list.Count > 0;
            foreach (var best in records.list)
                if (Enum.TryParse(best.level, out Difficulty level)) points += Mathf.RoundToInt(best.count * CreditPerMission * Weight(level));
            earned = points = Mathf.Min(points, MostCredit);
            File.Save(this);
        }

        /// <summary>0 = braucht niemand freizuschalten.</summary>
        public static int PriceOf(string item) => Early.TryGetValue(item, out int early) ? early : Fresh.TryGetValue(item, out int fresh) ? fresh : 0;

        public static IEnumerable<string> Priced => Early.Keys.Concat(Fresh.Keys);

        public static bool Owns(string item) => Everything || PriceOf(item) == 0 || Now.owned.Contains(item) || Now.veteran && Early.ContainsKey(item);

        /// <summary>Schaltet frei, wenn die Punkte reichen.</summary>
        public static bool Buy(string item)
        {
            int price = PriceOf(item);
            if (Owns(item) || Now.points < price) return false;
            Now.points -= price;
            Now.owned.Add(item);
            File.Save(Now);
            return true;
        }

        /// <summary>Das Teuerste, was sich gerade freischalten ließe, sonst null.</summary>
        public static string Reachable => Priced.Where(i => !Owns(i) && PriceOf(i) <= Now.points).OrderByDescending(PriceOf).FirstOrDefault();

        static float Weight(Difficulty level) => level == Difficulty.Meisterlich ? 1.8f : level == Difficulty.Fordernd ? 1.4f : 1f;

        /// <summary>Punkte für einen Einsatz. Auch ein abgebrochener bringt etwas.</summary>
        public static int Worth(Mission mission, Rank rank, bool first)
        {
            float sum = (mission.enemies.Length - mission.EnemiesLeft) * PerEnemy + mission.Arrests * PerArrest + mission.Objectives.Count(o => o.Done && !(o is DailyRule)) * PerGoal + mission.TrapsDisarmed * PerTrap;
            if (mission.Outcome == Outcome.Geschafft)
            {
                sum += ForFinish + mission.HostagesSafe * PerHostage;
                sum *= rank == Rank.Meisterhaft ? 1.5f : rank == Rank.Souverän ? 1.2f : 1f;
            }
            return Mathf.RoundToInt((sum * Weight(mission.Level) + (first ? ForFirst : 0)) / 5f) * 5;
        }

        public static int BonusOf(Difficulty level) => Mathf.RoundToInt(DailyBonus * Weight(level) / 10f) * 10;

        /// <summary>Heute ist der tägliche Einsatz schon geschafft.</summary>
        public static bool DailyDone(Daily daily) => Now.lastDaily == daily.Day;

        /// <summary>Schreibt die Punkte gut. Den Zuschlag des täglichen Einsatzes gibt es einmal am Tag und nur, wenn die Regel gehalten hat.</summary>
        public static (int points, int bonus) Credit(Mission mission, Rank rank, bool first)
        {
            int worth = Worth(mission, rank, first), bonus = 0;
            if (Daily.Active != null && mission.Outcome == Outcome.Geschafft && !DailyDone(Daily.Active) && !mission.Objectives.Any(o => o is DailyRule { Failed: true }))
            {
                bonus = BonusOf(mission.Level);
                Now.lastDaily = Daily.Active.Day;
                Now.dailies++;
            }
            Now.points += worth + bonus;
            Now.earned += worth + bonus;
            File.Save(Now);
            return (worth, bonus);
        }

        /// <summary>1240 wird zu "1 240".</summary>
        public static string Write(int points) => points < 1000 ? points.ToString() : $"{points / 1000} {points % 1000:000}";
    }
}
