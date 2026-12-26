using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Auswertung nach dem Einsatz. Lobt, was gut lief, und bietet sofort den nächsten Versuch an.</summary>
    public sealed class ResultScreen : VisualElement
    {
        readonly Label title = Ui.Text("", "title result__title"), rank = Ui.Text("", "result__rank"), remark = Ui.Text("", "text soft result__remark");
        readonly VisualElement lines = Ui.Still("result__lines");
        readonly ScrollView list = new ScrollView(ScrollViewMode.Vertical).With("result__list");

        public string RankText => rank.text;

        public ResultScreen(Action again, Action loadout, Action range, Action quit)
        {
            name = "auswertung";
            this.With("screen fade pause");
            var menu = Ui.Box("result").Holding(title, rank, remark, list, Ui.Still("grow"));
            var main = Ui.Button("Nochmal", "button button--main result__button", again, s => s.uiConfirm);
            main.name = "nochmal";
            menu.Holding(main);
            void Item(string id, string text, Action action)
            {
                var button = Ui.Button(text, "button result__button", action, s => s.uiTab);
                button.name = id;
                menu.Add(button);
            }
            Item("andere-ausruestung", "Andere Ausrüstung", loadout);
            Item("zum-schiessstand", "Zum Schießstand", range);
            Item("ende", "Beenden", quit);
            list.Add(lines);
            Add(menu);
        }

        public void Fill(Mission mission)
        {
            bool done = mission.Outcome == Outcome.Geschafft;
            int all = mission.hostages.Length, free = mission.HostagesFree - CountLostAfterwards(mission), arrests = mission.Arrests;
            title.text = done ? "Einsatz geschafft" : "Zurückgezogen";
            // In größeren Häusern darf man öfter getroffen werden.
            bool untouched = mission.TimesHit <= mission.enemies.Length / 3;
            int good = (free == all ? 1 : 0) + (mission.Accuracy >= 0.6f || mission.Unnoticed && mission.Shots == 0 ? 1 : 0) + (untouched ? 1 : 0);
            // Wer die Hände hebt, soll sie auch behalten: Das kostet nur den besten Rang, ebenso ein verfehltes Zusatzziel.
            if (mission.ShotYielded > 0 || mission.Objectives.Any(o => o.Failed)) good = Mathf.Min(good, 2);
            if (mission.Returns > 0) good = Mathf.Min(good, 1);
            var earned = good == 3 ? Rank.Meisterhaft : good == 2 ? Rank.Souverän : Rank.Solide;
            var gain = done ? Records.Note(mission.RecordKey, mission.Level, earned, mission.Seconds, mission.Shots == 0 ? -1f : mission.Accuracy) : default;
            int grade = Career.GradeAt(Career.Now.earned);
            var (worth, bonus) = Career.Credit(mission, earned, gain.First);
            Tally.Note(mission);
            rank.text = !done ? "Durchatmen" : gain.Rank ? $"{earned}, dein bester Rang bisher" : earned.ToString();
            remark.text = !done ? "Nichts verloren. Der nächste Versuch beginnt sofort."
                : all == 0 ? good == 3 ? "Ruhig vorgegangen, sauber geschossen." : "Alles gesichert. Mit dem Fokus wird es noch ruhiger."
                : mission.Unnoticed ? "Alle frei, und drinnen hat es niemand gemerkt."
                : good == 3 ? "Alle frei, sauber geschossen, kaum getroffen worden."
                : free < all ? "Beim nächsten Mal kommen alle mit nach Hause."
                : mission.ShotYielded > 0 ? "Alle frei. Wer die Hände hebt, kommt beim nächsten Mal mit hinaus."
                : !untouched ? "Alle frei. Mit dem Fokus wird es noch ruhiger."
                : mission.Accuracy >= 0.6f ? "Alle frei und ruhig geschossen."
                : "Alle frei. Ein Atemzug mehr vor dem Schuss, und es sitzt.";

            lines.Clear();
            Line("Einsatz", mission.info.displayName);
            if (mission.Order != Order.Zugriff) Line("Auftrag", mission.Order.ToString());
            Line("Schwierigkeit", mission.Level.ToString());
            if (all > 0)
            {
                Line("Geiseln befreit", $"{free} von {all}");
                Line("In Sicherheit", $"{mission.HostagesSafe} von {all}");
            }
            Line("Gegner ausgeschaltet", $"{mission.enemies.Length - mission.EnemiesLeft} von {mission.enemies.Length}");
            Line("Festgenommen", arrests.ToString());
            foreach (var goal in mission.Objectives) Line(goal.Label, goal.Done ? "geschafft" : goal.Failed ? "verfehlt" : goal.Status);
            if (mission.Traps.Count > 0) Line("Verdrahtete Türen", mission.TrapsDisarmed == 0 ? "keine entschärft" : $"{mission.TrapsDisarmed} entschärft");
            Line("Trefferquote", mission.Shots == 0 ? "keine Schüsse" : $"{Records.Percent(mission.Accuracy)} %", gain.Accuracy ? $"Neuer Bestwert, bisher {Records.Percent(gain.OldAccuracy)} %" : "");
            Line("Kopftreffer", mission.Headshots.ToString());
            Line("Eingesteckt", mission.TimesHit == 0 ? "nichts" : mission.TimesHit == 1 ? "1 Treffer" : $"{mission.TimesHit} Treffer");
            if (mission.Returns > 0) Line("Zurück zum Zwischenstand", mission.Returns == 1 ? "einmal" : $"{mission.Returns}-mal");
            Line("Dauer", Records.Clock(mission.Seconds), gain.Time ? $"Neue Bestzeit, bisher {Records.Clock(gain.OldSeconds)}" : "");
            if (bonus > 0) Line("Täglicher Einsatz", $"+{bonus}", "Regel gehalten");
            Line("Punkte", $"+{worth}", Career.Reachable is string next ? $"Reicht für: {next}" : "");
            int now = Career.GradeAt(Career.Now.earned);
            if (now > grade) Line("Neuer Dienstgrad", Career.Grades[now].name);
            Line("Zum Ausgeben", Career.Write(Career.Now.points));
            var feats = Feats.Check(mission, earned);
            if (feats.Count == 1) Line("Neuer Erfolg", feats[0].Name);
            else if (feats.Count > 1) Line("Neue Erfolge", feats.Count.ToString(), string.Join(", ", feats.Select(f => f.Name)));
            if (done) Line("Abschlüsse auf dieser Stufe", gain.Count.ToString(), gain.First ? "Zum ersten Mal geschafft" : "");
            // Nach langen Einsätzen rücken die Zeilen zusammen, damit sie nicht unter die Knöpfe laufen.
            EnableInClassList("result--dense", lines.childCount > 13);
            list.scrollOffset = Vector2.zero;
        }

        static int CountLostAfterwards(Mission mission)
        {
            int lost = 0;
            foreach (var hostage in mission.hostages)
                if (hostage.Free && !hostage.dummy.Alive) lost++;
            return lost;
        }

        /// <summary>news steht warm und leise neben dem Wert, wenn es etwas zu loben gibt.</summary>
        void Line(string what, string value, string news = "") => lines.Add(Ui.Still("result__line").Holding(Ui.Text(what, "text soft grow"), Ui.Text(news, "result__news"), Ui.Text(value, "result__value")));
    }
}
