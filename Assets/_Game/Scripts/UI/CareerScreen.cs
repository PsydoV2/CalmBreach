using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Laufbahn: Dienstgrad und Statistik, Erfolge und die Einrichtung des Schießstands.</summary>
    public sealed class CareerScreen : VisualElement
    {
        readonly Button[] tabs;
        readonly ScrollView list = new ScrollView(ScrollViewMode.Vertical).With("about__list");
        readonly Label heading = Ui.Text("", "heading career__heading"), grade = Ui.Text("", "text soft"), points = Ui.Text("", "text soft");
        int shown;
        string offered;

        public CareerScreen(Action close)
        {
            name = "laufbahn-seite";
            this.With("screen fade pause");
            var menu = Ui.Box("pause__menu").Holding(Ui.Text("Laufbahn", "title about__title"), grade, points, Ui.Still("career__gap"));
            tabs = new[] { ("statistik", "Statistik"), ("erfolge", "Erfolge"), ("einrichtung", "Einrichtung") }.Select((t, i) =>
            {
                var button = Ui.Button(t.Item2, "pause__item", () => Show(i), s => s.uiTab);
                button.name = "laufbahn-" + t.Item1;
                menu.Add(button);
                return button;
            }).ToArray();
            var back = Ui.Button("Zurück", "pause__item", close, s => s.uiBack);
            back.name = "laufbahn-zurueck";
            Add(menu.Holding(Ui.Still("grow"), back));
            Add(Ui.Box("settings about").Holding(heading, list));
        }

        public void Open() => Show(0);

        void Show(int page)
        {
            shown = page;
            offered = null;
            list.scrollOffset = Vector2.zero;
            Fill();
        }

        void Fill()
        {
            var career = Career.Now;
            grade.text = Career.Grades[Career.GradeAt(career.earned)].name;
            points.text = $"{Career.Write(career.points)} Punkte zum Ausgeben";
            for (int i = 0; i < tabs.Length; i++) tabs[i].EnableInClassList("pause__item--on", i == shown);
            list.Clear();
            if (shown == 0) Numbers(career);
            else if (shown == 1) Achieved();
            else Furnish(career);
        }

        void Numbers(Career career)
        {
            int now = Career.GradeAt(career.earned);
            bool top = now + 1 >= Career.Grades.Length;
            heading.text = Career.Grades[now].name;
            float from = Career.Grades[now].from, to = top ? from : Career.Grades[now + 1].from;
            var fill = Ui.Still("career__fill");
            fill.style.width = Length.Percent(top ? 100f : 100f * (career.earned - from) / (to - from));
            list.Add(Ui.Still("career__bar").Holding(fill));
            list.Add(Ui.Text(top ? "Weiter geht es nicht hinauf. Danke fürs Bleiben." : $"Noch {Career.Write((int)to - career.earned)} Punkte bis {Career.Grades[now + 1].name}", "text soft career__next"));

            var tally = Tally.File.Load();
            Line("Einsätze geschafft", tally.done.ToString());
            Line("Einsätze abgebrochen", tally.left.ToString());
            Line("Zeit im Einsatz", tally.seconds < 3600f ? $"{(int)tally.seconds / 60} min" : $"{(int)tally.seconds / 3600} h {(int)tally.seconds % 3600 / 60} min");
            Line("Geiseln in Sicherheit", tally.saved.ToString());
            Line("Gegner festgenommen", tally.arrests.ToString());
            Line("Gegner ausgeschaltet", tally.stopped.ToString());
            Line("Zusatzziele erreicht", tally.goals.ToString());
            Line("Bomben entschärft", tally.bombs.ToString());
            Line("Türen entschärft", tally.traps.ToString());
            Line("Durch Fenster und über Tresen", tally.climbs.ToString());
            Line("Zum Aufgeben aufgefordert", tally.calls.ToString());
            Line("Schüsse", tally.shots.ToString());
            Line("Trefferquote", tally.shots == 0 ? "keine Schüsse" : $"{Records.Percent(tally.Accuracy)} %");
            Line("Kopftreffer", tally.heads.ToString());
            Line("Selbst getroffen worden", tally.hurt.ToString());
            Line("Tägliche Einsätze", career.dailies.ToString());
            Line("Parcours", tally.course > 0f ? Course.Write(tally.course) : "noch offen");
            Line("Punkte insgesamt", Career.Write(career.earned));
        }

        void Achieved()
        {
            var earned = Feats.Now.earned;
            heading.text = $"{Feats.All.Count(f => earned.Contains(f.Id))} von {Feats.All.Length} Erfolgen";
            foreach (var feat in Feats.All.OrderByDescending(f => earned.Contains(f.Id)))
            {
                bool has = earned.Contains(feat.Id);
                var row = Ui.Still("career__row").Holding(Ui.Still("career__mark"), Ui.Still("grow").Holding(Ui.Text(feat.Name, "text career__name"), Ui.Text(feat.What, "text small soft")));
                row.EnableInClassList("career__row--on", has);
                list.Add(row);
            }
        }

        void Furnish(Career career)
        {
            heading.text = "Einrichtung des Schießstands";
            foreach (var (item, what, price) in Career.Comforts)
            {
                bool owned = Career.Owns(item);
                string text = owned ? "Steht" : offered == item ? $"Wirklich für {price}?" : career.points < price ? $"{price} Punkte" : $"Aufstellen für {price}";
                var button = Ui.Button(text, "button career__buy", () => Take(item), s => s.uiTab);
                button.name = "einrichtung-" + item;
                button.SetEnabled(!owned && career.points >= price);
                var row = Ui.Box("career__row").Holding(Ui.Still("career__mark"), Ui.Still("grow").Holding(Ui.Text(item, "text career__name"), Ui.Text(what, "text small soft")), button);
                row.EnableInClassList("career__row--on", owned);
                list.Add(row);
            }
        }

        /// <summary>Wie bei der Ausrüstung: Der erste Klick fragt, der zweite kauft.</summary>
        void Take(string item)
        {
            if (offered != item) offered = item;
            else
            {
                offered = null;
                if (Career.Buy(item))
                {
                    Game.I.sound.Play(Game.I.sounds.uiConfirm, Game.I.feel.volumeFeedback, 0f);
                    if (Career.Comforts.All(c => Career.Owns(c.name))) Feats.Grant("COMFORT");
                }
            }
            Fill();
        }

        void Line(string what, string value) => list.Add(Ui.Still("result__line").Holding(Ui.Text(what, "text soft grow"), Ui.Text(value, "result__value")));
    }
}
