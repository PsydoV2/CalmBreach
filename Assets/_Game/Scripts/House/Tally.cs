using System;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Statistik über alle Einsätze, auch die abgebrochenen. Zählt nur mit, ändert nichts am Spiel.</summary>
    [Serializable]
    public sealed class Tally
    {
        public static readonly JsonFile<Tally> File = new JsonFile<Tally>("statistik.json");

        public int done, left, stopped, arrests, saved, traps, bombs, goals, shots, hits, heads, hurt, climbs, calls, courses;
        public float seconds;
        [Tooltip("Bestzeit im Parcours mit Zuschlägen, 0 = noch nie geschafft")] public float course;

        public float Accuracy => shots == 0 ? 0f : (float)hits / shots;

        /// <summary>Am Ende jedes Einsatzes, geschafft oder nicht.</summary>
        public static void Note(Mission mission)
        {
            if (mission.Training) return;
            var tally = File.Load();
            if (mission.Outcome == Outcome.Geschafft) tally.done++;
            else tally.left++;
            tally.seconds += mission.Seconds;
            tally.stopped += mission.enemies.Length - mission.EnemiesLeft - mission.Arrests;
            tally.arrests += mission.Arrests;
            tally.saved += mission.HostagesSafe;
            tally.traps += mission.TrapsDisarmed;
            tally.bombs += mission.Objectives.Count(o => o is Bomb { Done: true });
            tally.goals += mission.Objectives.Count(o => o.Done && !(o is DailyRule));
            tally.shots += mission.Shots;
            tally.hits += mission.Hits;
            tally.heads += mission.Headshots;
            tally.hurt += mission.TimesHit;
            tally.climbs += mission.player.motor.Climbs;
            tally.calls += mission.player.Callout.Count;
            File.Save(tally);
        }

        /// <summary>true, wenn es die neue Bestzeit ist.</summary>
        public static bool NoteCourse(float time)
        {
            var tally = File.Load();
            tally.courses++;
            bool best = tally.course <= 0f || time < tally.course;
            if (best) tally.course = time;
            File.Save(tally);
            return best;
        }
    }
}
