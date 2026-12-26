using System;
using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    public enum Rank { Solide, Souverän, Meisterhaft }

    /// <summary>Bestwerte je Einsatz und Schwierigkeit. Nur geschaffte Einsätze zählen.</summary>
    [Serializable]
    public sealed class Records
    {
        [Serializable]
        public sealed class Best
        {
            public string mission, level;
            public Rank rank;
            public float seconds;
            /// <summary>0 bis 1, kleiner als 0 heißt: noch kein Schuss abgegeben.</summary>
            public float accuracy = -1f;
            public int count;
        }

        /// <summary>Was an einem Abschluss neu war und was vorher galt.</summary>
        public readonly struct Gain
        {
            public readonly bool First, Rank, Time, Accuracy;
            public readonly float OldSeconds, OldAccuracy;
            public readonly int Count;

            public Gain(bool first, bool rank, bool time, bool accuracy, float oldSeconds, float oldAccuracy, int count)
            {
                First = first;
                Rank = rank;
                Time = time;
                Accuracy = accuracy;
                OldSeconds = oldSeconds;
                OldAccuracy = oldAccuracy;
                Count = count;
            }
        }

        public static readonly JsonFile<Records> File = new JsonFile<Records>("bestwerte.json");

        public List<Best> list = new List<Best>();

        /// <summary>null, solange der Einsatz auf dieser Stufe noch nicht geschafft ist.</summary>
        public Best Of(string mission, Difficulty level) => list.Find(b => b.mission == mission && b.level == level.ToString());

        /// <summary>Der beste Rang über alle Stufen und Aufträge, bei Gleichstand der auf der schwereren.</summary>
        public (Rank rank, Difficulty level)? TopRank(string mission)
        {
            (Rank rank, Difficulty level)? top = null;
            foreach (Difficulty level in Enum.GetValues(typeof(Difficulty)))
                foreach (Order order in Enum.GetValues(typeof(Order)))
                    if (Of(Orders.Key(mission, order), level) is Best best && (top == null || best.rank >= top.Value.rank)) top = (best.rank, level);
            return top;
        }

        /// <summary>Trägt einen geschafften Einsatz ein und speichert.</summary>
        public static Gain Note(string mission, Difficulty level, Rank rank, float seconds, float accuracy)
        {
            var records = File.Load();
            var best = records.Of(mission, level);
            bool first = best == null;
            if (first) records.list.Add(best = new Best { mission = mission, level = level.ToString(), rank = rank, seconds = seconds, accuracy = accuracy });
            // Angezeigt werden ganze Sekunden und Prozent, also zählt auch nur ein Unterschied, den man sieht.
            var gain = new Gain(first, !first && rank > best.rank, !first && (int)seconds < (int)best.seconds,
                !first && best.accuracy >= 0f && Percent(accuracy) > Percent(best.accuracy), best.seconds, best.accuracy, best.count + 1);
            best.rank = (Rank)Mathf.Max((int)best.rank, (int)rank);
            best.seconds = Mathf.Min(best.seconds, seconds);
            best.accuracy = Mathf.Max(best.accuracy, accuracy);
            best.count++;
            File.Save(records);
            return gain;
        }

        public static int Percent(float part) => Mathf.RoundToInt(part * 100f);
        public static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    }
}
