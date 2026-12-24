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

        public string Rank => rank.text;

        public ResultScreen(Action again, Action loadout, Action range, Action quit)
        {
            name = "auswertung";
            this.With("screen fade pause");
            var menu = Ui.Box("result").Holding(title, rank, remark, lines, Ui.Still("grow"));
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
            Add(menu);
        }

        public void Fill(Mission mission)
        {
            bool done = mission.Outcome == Outcome.Geschafft;
            int all = mission.hostages.Length, free = mission.HostagesFree - CountLostAfterwards(mission), arrests = mission.Arrests;
            title.text = done ? "Einsatz geschafft" : "Zurückgezogen";
            // In größeren Häusern darf man öfter getroffen werden.
            bool untouched = mission.TimesHit <= mission.enemies.Length / 3;
            int good = (free == all ? 1 : 0) + (mission.Accuracy >= 0.6f ? 1 : 0) + (untouched ? 1 : 0);
            // Wer die Hände hebt, soll sie auch behalten: Das kostet nur den besten Rang.
            bool spared = mission.ShotYielded == 0 && !mission.Objectives.Any(o => o.Failed);
            if (!spared) good = Mathf.Min(good, 2);
            rank.text = !done ? "Durchatmen" : good == 3 ? "Meisterhaft" : good == 2 ? "Souverän" : "Solide";
            remark.text = !done ? "Nichts verloren. Der nächste Versuch beginnt sofort."
                : good == 3 ? "Alle frei, sauber geschossen, kaum getroffen worden."
                : free < all ? "Beim nächsten Mal kommen alle mit nach Hause."
                : mission.ShotYielded > 0 ? "Alle frei. Wer die Hände hebt, kommt beim nächsten Mal mit hinaus."
                : !untouched ? "Alle frei. Mit dem Fokus wird es noch ruhiger."
                : "Alle frei. Ein Atemzug mehr vor dem Schuss, und es sitzt.";

            lines.Clear();
            Line("Einsatz", mission.info.displayName);
            Line("Schwierigkeit", mission.Level.ToString());
            Line("Geiseln befreit", $"{free} von {all}");
            Line("In Sicherheit", $"{mission.HostagesSafe} von {all}");
            Line("Gegner ausgeschaltet", $"{mission.enemies.Length - mission.EnemiesLeft} von {mission.enemies.Length}");
            Line("Festgenommen", arrests.ToString());
            foreach (var goal in mission.Objectives) Line(goal.Label, goal.Done ? "geschafft" : goal.Failed ? "verfehlt" : goal.Status);
            Line("Trefferquote", mission.Shots == 0 ? "keine Schüsse" : $"{Mathf.RoundToInt(mission.Accuracy * 100f)} %");
            Line("Kopftreffer", mission.Headshots.ToString());
            Line("Eingesteckt", mission.TimesHit == 0 ? "nichts" : mission.TimesHit == 1 ? "1 Treffer" : $"{mission.TimesHit} Treffer");
            Line("Dauer", $"{(int)mission.Seconds / 60}:{(int)mission.Seconds % 60:00}");
        }

        static int CountLostAfterwards(Mission mission)
        {
            int lost = 0;
            foreach (var hostage in mission.hostages)
                if (hostage.Free && !hostage.dummy.Alive) lost++;
            return lost;
        }

        void Line(string what, string value) => lines.Add(Ui.Still("result__line").Holding(Ui.Text(what, "text soft"), Ui.Text(value, "result__value")));
    }
}
