using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Erfolge. Sie gelten auch ohne Steam und werden nachgereicht, sobald es verbunden ist. Id ist der "API Name" im Entwicklerkonto und darf sich nach der Veröffentlichung nicht mehr ändern.
    /// </summary>
    [Serializable]
    public sealed class Feats
    {
        public sealed class Feat
        {
            public string Id, Name, What;
            /// <summary>null = wird anderswo verliehen.</summary>
            public Func<Mission, Rank, bool> Earned;
        }

        static readonly string[] Maps = { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene };

        /// <summary>Geprüft wird nur nach einem geschafften Einsatz.</summary>
        public static readonly Feat[] All =
        {
            new Feat { Id = "TUTORIAL", Name = "Eingewiesen", What = "Beende das Tutorial." },
            new Feat { Id = "FIRST_MISSION", Name = "Erster Einsatz", What = "Schaffe einen Einsatz.", Earned = (m, r) => true },
            new Feat { Id = "ALL_MAPS", Name = "Überall gewesen", What = "Schaffe alle fünf Einsätze.", Earned = (m, r) => Records.File.Load() is var records && Maps.All(map => records.TopRank(map) != null) },
            new Feat { Id = "EVERYONE_HOME", Name = "Alle nach Hause", What = "Bringe in einem Einsatz mindestens drei Geiseln in Sicherheit, ohne eine zu verlieren.", Earned = (m, r) => m.hostages.Length >= 3 && m.HostagesSafe == m.hostages.Length },
            new Feat { Id = "TOP_RANK", Name = "Meisterhaft", What = "Erreiche den Rang Meisterhaft.", Earned = (m, r) => r == Rank.Meisterhaft },
            new Feat { Id = "TOP_LEVEL", Name = "Mit ruhiger Hand", What = "Schaffe einen Einsatz auf der Stufe Meisterlich.", Earned = (m, r) => m.Level == Difficulty.Meisterlich },
            new Feat { Id = "UNTOUCHED", Name = "Unberührt", What = "Schaffe einen Einsatz, ohne getroffen zu werden.", Earned = (m, r) => m.TimesHit == 0 },
            new Feat { Id = "SHARP", Name = "Auf den Punkt", What = "Schaffe einen Einsatz mit mindestens 80 % Trefferquote und zehn Schüssen.", Earned = (m, r) => m.Shots >= 10 && m.Accuracy >= 0.8f },
            new Feat { Id = "ARRESTS", Name = "Hände hoch", What = "Nimm in einem Einsatz drei Gegner fest.", Earned = (m, r) => m.Arrests >= 3 },
            new Feat { Id = "WIRE", Name = "Erst schauen", What = "Entschärfe eine verdrahtete Tür und schaffe den Einsatz.", Earned = (m, r) => m.TrapsDisarmed > 0 },
            new Feat { Id = "BOMB", Name = "Kein Knall", What = "Entschärfe eine Bombe und schaffe den Einsatz.", Earned = (m, r) => m.Objectives.Any(o => o is Bomb { Done: true }) },
            new Feat { Id = "MIDNIGHT", Name = "Nachtmensch", What = "Schaffe einen Einsatz um Mitternacht.", Earned = (m, r) => m.sky.Time == Daytime.Mitternacht },
            new Feat { Id = "INSTITUTE_TOP", Name = "Die Ruhe selbst", What = "Schaffe das Institut am Nordhang auf der Stufe Meisterlich.", Earned = (m, r) => m.info.scene == Game.InstituteScene && m.Level == Difficulty.Meisterlich },
            new Feat { Id = "DAILY", Name = "Jeden Tag anders", What = "Schaffe einen täglichen Einsatz und halte seine Regel ein.", Earned = (m, r) => Career.Now.dailies >= 1 },
            new Feat { Id = "DAILY_7", Name = "Eine ganze Woche", What = "Schaffe sieben tägliche Einsätze.", Earned = (m, r) => Career.Now.dailies >= 7 },
            new Feat { Id = "WINDOW", Name = "Quereinstieg", What = "Klettere durch ein Fenster und schaffe den Einsatz.", Earned = (m, r) => m.player.motor.WindowClimbs > 0 },
            new Feat { Id = "WORDS", Name = "Nur Worte", What = "Schaffe einen Einsatz mit mindestens fünf Festnahmen und höchstens fünf Schüssen.", Earned = (m, r) => m.Arrests >= 5 && m.Shots <= 5 },
            new Feat { Id = "GHOST", Name = "Wie nie dagewesen", What = "Schaffe eine Evakuierung, ohne aufzufallen.", Earned = (m, r) => m.Unnoticed },
            new Feat { Id = "HOLD", Name = "Standhaft", What = "Halte eine Stellung, bis die Ablösung kommt.", Earned = (m, r) => m.Order == Order.Stellung },
            new Feat { Id = "COURSE", Name = "Eingespielt", What = "Schaffe den Parcours auf dem Schießstand in weniger als 40 Sekunden." },
            new Feat { Id = "COMFORT", Name = "Wie zu Hause", What = "Richte den Schießstand vollständig ein." },
            new Feat { Id = "GRADE", Name = "Den Laden im Griff", What = "Erreiche den Dienstgrad Einsatzleitung.", Earned = (m, r) => Career.Now.earned >= 18000 }
        };

        public static readonly JsonFile<Feats> File = new JsonFile<Feats>("erfolge.json");

        public List<string> earned = new List<string>();

        static Feats now;
        static string readFrom;

        public static Feats Now
        {
            get
            {
                if (now != null && readFrom == File.Name) return now;
                readFrom = File.Name;
                return now = File.Load();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => now = null;

        /// <summary>Nach einem geschafften Einsatz, wenn Bestwerte und Laufbahn schon geschrieben sind. Gibt zurück, was neu ist.</summary>
        public static List<Feat> Check(Mission mission, Rank rank)
        {
            if (mission.Outcome != Outcome.Geschafft || mission.Training) return new List<Feat>();
            return All.Where(f => f.Earned != null && f.Earned(mission, rank) && Grant(f.Id)).ToList();
        }

        /// <summary>false, wenn es ihn schon gab.</summary>
        public static bool Grant(string id)
        {
            if (Now.earned.Contains(id)) return false;
            Now.earned.Add(id);
            File.Save(Now);
            SteamLink.Unlock(id);
            return true;
        }
    }
}
