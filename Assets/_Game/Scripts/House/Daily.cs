using System;
using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    public enum Rule { NurZweitwaffe, OhneAlarm, OhneGranaten, OhneFokus, Stromausfall, RuhigeHand, Unversehrt }

    /// <summary>Täglicher Einsatz: Karte, Tageszeit, Wetter und eine besondere Regel. Am selben Tag bekommt jeder dasselbe.</summary>
    public sealed class Daily
    {
        public readonly string Day;
        public readonly MissionInfo Mission;
        public readonly Daytime Time;
        public readonly Weather Weather;
        public readonly Rule Rule;

        public Daily(string day, MissionInfo mission, Daytime time, Weather weather, Rule rule)
        {
            Day = day;
            Mission = mission;
            Rule = rule;
            // Ohne Strom soll es auch wirklich dunkel sein.
            Time = rule == Rule.Stromausfall ? Daytime.Mitternacht : time;
            Weather = weather;
        }

        /// <summary>Läuft gerade, auch nach einem Neustart. null = gewöhnlicher Einsatz.</summary>
        public static Daily Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Active = null;

        public static bool Ruled(Rule rule) => Active != null && Active.Rule == rule;

        public static Daily Of(DateTime date, MissionInfo[] missions)
        {
            // Eigener Würfel, damit derselbe Tag auf jedem Rechner dasselbe ergibt.
            uint state = (uint)(date.Year * 10000 + date.Month * 100 + date.Day) * 2654435761u;
            int Roll(int sides)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (int)(state % (uint)sides);
            }
            for (int i = 0; i < 4; i++) Roll(2);
            // Zwei Tage hintereinander nie dieselbe Regel und nie dieselbe Karte
            int day = (int)(date.Date - new DateTime(2026, 1, 1)).TotalDays, rules = Enum.GetValues(typeof(Rule)).Length;
            int map = ((day * 2 + day / missions.Length) % missions.Length + missions.Length) % missions.Length, rule = (day * 3 % rules + rules) % rules;
            return new Daily(date.ToString("yyyy-MM-dd"), missions[map], (Daytime)Roll(Enum.GetValues(typeof(Daytime)).Length), (Weather)Roll(Enum.GetValues(typeof(Weather)).Length), (Rule)rule);
        }

        public static string NameOf(Rule rule) => rule switch
        {
            Rule.NurZweitwaffe => "Nur die Zweitwaffe",
            Rule.OhneAlarm => "Ohne Alarm",
            Rule.OhneGranaten => "Ohne Granaten",
            Rule.OhneFokus => "Ohne Fokus",
            Rule.Stromausfall => "Stromausfall",
            Rule.RuhigeHand => "Ruhige Hand",
            _ => "Unversehrt"
        };

        public static string Describe(Rule rule) => rule switch
        {
            Rule.NurZweitwaffe => "Die Primärwaffe bleibt am Heli. Zweitwaffe, Granaten und Spezialgerät hast du dabei.",
            Rule.OhneAlarm => $"Wer dich entdeckt, darf nicht länger als {DailyRule.AlarmTime:0} Sekunden davon berichten können.",
            Rule.OhneGranaten => "Die Taschen bleiben leer, auch der Granatwerfer hat nichts geladen.",
            Rule.OhneFokus => "Keine Zeitlupe, nur deine eigene Ruhe.",
            Rule.Stromausfall => "Im ganzen Haus ist der Strom weg und kommt nicht wieder. Nimm die Nachtsicht mit.",
            Rule.RuhigeHand => $"Mindestens {DailyRule.Calm * 100f:0} % deiner Schüsse müssen sitzen.",
            _ => $"Du darfst höchstens {DailyRule.Scratches} Treffer einstecken."
        };
    }

    /// <summary>Hält im Einsatz fest, ob die Regel des Tages noch gilt. Gebrochen kostet sie den Zuschlag und den besten Rang, sonst nichts.</summary>
    public sealed class DailyRule : Objective
    {
        public const float AlarmTime = 4f, Calm = 0.6f;
        public const int Scratches = 3;

        Mission mission;
        readonly List<(Enemy enemy, float at)> callers = new List<(Enemy, float)>();
        bool broken;

        void Start() => mission = Game.I.mission;

        public override string Label => Daily.NameOf(Daily.Active.Rule);
        public override string Status => Failed ? "–" : "OK";
        public override string Task => Label;
        public override int Remaining => Failed ? 1 : 0;
        public override string Detail => Failed ? "nicht mehr zu schaffen" : "";
        public override bool Done => !Failed;
        public override bool Failed => broken || mission != null && mission.Outcome == Outcome.Geschafft && Daily.Ruled(Rule.RuhigeHand) && mission.Shots > 0 && mission.Accuracy < Calm;

        /// <summary>Jemand ruft Alarm. Wer ihn schnell genug zum Schweigen bringt, hat die Regel noch gehalten.</summary>
        public void Called(Enemy enemy)
        {
            if (Daily.Ruled(Rule.OhneAlarm) && !callers.Exists(c => c.enemy == enemy)) callers.Add((enemy, Time.time));
        }

        void Update()
        {
            if (broken || mission == null || mission.Outcome != Outcome.Offen) return;
            callers.RemoveAll(c => !c.enemy.Alive || c.enemy.Surrendered);
            if (callers.Exists(c => Time.time > c.at + AlarmTime)) broken = true;
            if (Daily.Ruled(Rule.Unversehrt) && mission.TimesHit > Scratches) broken = true;
        }
    }
}
