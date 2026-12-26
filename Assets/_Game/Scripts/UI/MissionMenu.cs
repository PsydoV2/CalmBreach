using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Einsatzauswahl im Schießstand: links die Einsätze, rechts Bild, Lage, Schwierigkeit und Start.</summary>
    public sealed class MissionMenu : VisualElement
    {
        readonly MissionInfo[] missions;
        readonly Arsenal arsenal;
        readonly Button[] cards;
        readonly List<Button> fixedByDay = new List<Button>();
        readonly List<(Button button, Func<Loadout, bool> on)> choices = new List<(Button, Func<Loadout, bool>)>();
        readonly VisualElement picture = Ui.Still("mission__picture"), facts = Ui.Still("mission__facts"), goals = Ui.Still("mission__goals"), bests = Ui.Still("mission__bests");
        readonly Label[] ranks, kinds;
        readonly Label title = Ui.Text("", "title mission__title"), briefing = Ui.Text("", "text soft mission__briefing"), effect = Ui.Text("", "text soft small mission__effect"), task = Ui.Text("", "text small mission__task"), air = Ui.Text("", "text soft small mission__effect");
        readonly Button dailyCard;
        readonly Label dailyKind = Ui.Text("", "pick__kind"), dailyMark = Ui.Text("", "mission__rank");
        readonly PlanView plan;
        readonly Button planButton;
        readonly VisualElement starts = Ui.Box("mission__levels");
        bool planOpen;
        readonly VisualElement dailyThumb = Ui.Still("mission__thumb");
        Daily daily;
        bool dailyChosen;
        int chosen;

        public MissionInfo Chosen => dailyChosen ? daily.Mission : missions[chosen];
        /// <summary>Der Einsatz des heutigen Tages.</summary>
        public Daily Today => daily;

        public MissionMenu(MissionInfo[] missions, Arsenal arsenal, Action<MissionInfo> start, Action<Daily> startDaily, Action loadout, Action close)
        {
            this.missions = missions;
            this.arsenal = arsenal;
            name = "einsaetze";
            this.With("screen fade pause");
            Ui.Slim(this);

            var list = new ScrollView(ScrollViewMode.Vertical).With("mission__list");
            var rail = Ui.Box("mission__rail").Holding(Ui.Text("Einsätze", "title"), list);
            dailyCard = Ui.Button("", "pick mission__card", () => { dailyChosen = true; Refresh(); }, s => s.uiTab);
            dailyCard.name = "einsatz-taeglich";
            list.Add(dailyCard.Holding(dailyThumb, Ui.Still("mission__words").Holding(Ui.Text("Täglicher Einsatz", "pick__name"), dailyKind, dailyMark)));
            cards = new Button[missions.Length];
            ranks = new Label[missions.Length];
            kinds = new Label[missions.Length];
            for (int i = 0; i < missions.Length; i++)
            {
                int index = i;
                var mission = missions[i];
                var card = Ui.Button("", "pick mission__card", () => Choose(index), s => s.uiTab);
                card.name = "einsatz-" + i;
                card.Holding(Ui.Icon(mission.picture, "mission__thumb"), Ui.Still("mission__words").Holding(Ui.Text(mission.displayName, "pick__name"), kinds[i] = Ui.Text("", "pick__kind"), ranks[i] = Ui.Text("", "mission__rank")));
                list.Add(cards[i] = card);
            }
            var back = Ui.Button("Zurück zum Schießstand", "button", close, s => s.uiBack);
            back.name = "zurueck";
            rail.Add(back);

            var order = Row<Order>("Auftrag", "auftrag-", l => l.order, (l, v) => l.order = v);
            var level = Row<Difficulty>("Stufe", "stufe-", l => l.difficulty, (l, v) => l.difficulty = v);
            var time = Row<Daytime>("Tageszeit", "zeit-", l => l.time, (l, v) => l.time = v);
            var weather = Row<Weather>("Wetter", "wetter-", l => l.weather, (l, v) => l.weather = v);
            var go = Ui.Button("Einsatz starten", "button button--main mission__start", () =>
            {
                if (dailyChosen) startDaily(daily);
                else start(Chosen);
            }, s => s.uiConfirm);
            go.name = "starten";
            var gear = Ui.Button("Ausrüstung", "button mission__gear", loadout, s => s.uiTab);
            gear.name = "ausruestung";

            plan = new PlanView(StartAt);
            planButton = Ui.Button("Grundriss", "button mission__plan", () => { planOpen = !planOpen; Refresh(); }, s => s.uiTab);
            planButton.name = "grundriss";
            picture.pickingMode = PickingMode.Position;
            picture.Holding(plan, planButton);

            Add(rail);
            Add(Ui.Box("mission").Holding(picture, Ui.Box("mission__body").Holding(
                Ui.Box("mission__text").Holding(title, briefing, task, goals, Ui.Still("grow"), bests, facts),
                Ui.Box("mission__side").Holding(order, starts, level, time, weather, effect, air, Ui.Still("grow"), Ui.Box("row").Holding(gear, go)))));
        }

        /// <summary>Eine Zeile mit Knöpfen, einer je Wert.</summary>
        VisualElement Row<T>(string title, string id, Func<Loadout, T> now, Action<Loadout, T> set) where T : Enum
        {
            var row = Ui.Box("mission__levels").Holding(Ui.Text(title, "text mission__label"));
            foreach (T value in Enum.GetValues(typeof(T)))
            {
                var button = Ui.Button(value.ToString(), "button mission__level", () =>
                {
                    set(arsenal.Loadout, value);
                    Keep();
                });
                button.name = id + Convert.ToInt32(value);
                if (id != "stufe-") fixedByDay.Add(button);
                choices.Add((button, l => now(l).Equals(value)));
                row.Add(button);
            }
            return row;
        }

        /// <summary>Beim Öffnen steht, was zuletzt gewählt war.</summary>
        public void Refresh()
        {
            chosen = Math.Max(0, Array.FindIndex(missions, m => m.scene == arsenal.Loadout.mission));
            if (daily == null || daily.Day != DateTime.Now.ToString("yyyy-MM-dd")) daily = Daily.Of(DateTime.Now, missions);
            var mission = Chosen;
            for (int i = 0; i < cards.Length; i++) cards[i].EnableInClassList("pick--on", !dailyChosen && i == chosen);
            dailyCard.EnableInClassList("pick--on", dailyChosen);
            var loadout = arsenal.Loadout;
            var time = dailyChosen ? daily.Time : loadout.time;
            var weather = dailyChosen ? daily.Weather : loadout.weather;
            foreach (var button in fixedByDay) button.SetEnabled(!dailyChosen);
            dailyThumb.style.backgroundImage = daily.Mission.PictureOf(daily.Time, daily.Weather);
            dailyKind.text = $"{daily.Mission.displayName}, {Daily.NameOf(daily.Rule)}";
            dailyMark.text = Career.DailyDone(daily) ? "Heute geschafft" : $"+{Career.BonusOf(loadout.difficulty)} Punkte";
            picture.style.backgroundImage = mission.PictureOf(time, weather);
            title.text = mission.displayName;
            briefing.text = dailyChosen ? $"{Daily.NameOf(daily.Rule)}: {Daily.Describe(daily.Rule)}" : mission.briefing;
            var records = Records.File.Load();
            for (int i = 0; i < cards.Length; i++)
            {
                var top = records.TopRank(missions[i].scene);
                kinds[i].text = Outline(missions[i], loadout.difficulty);
                ranks[i].text = top.HasValue ? $"{top.Value.rank}, {top.Value.level}" : "";
                ranks[i].style.display = top.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            }
            plan.style.display = planOpen ? DisplayStyle.Flex : DisplayStyle.None;
            planButton.text = planOpen ? "Bild" : "Grundriss";
            planButton.style.display = mission.plans.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (planOpen) plan.Show(mission, loadout.start);
            ListStarts(mission, mission.StartOf(loadout.start));
            var order = dailyChosen ? Order.Zugriff : loadout.order;
            task.text = Orders.Describe(order);
            task.style.display = order == Order.Zugriff ? DisplayStyle.None : DisplayStyle.Flex;
            goals.Clear();
            foreach (string goal in order == Order.Evakuierung ? new string[0] : mission.goals ?? new string[0]) goals.Add(Ui.Text(goal, "mission__goal"));
            goals.style.display = goals.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            bests.Clear();
            if (records.Of(Orders.Key(mission.scene, order), arsenal.Loadout.difficulty) is Records.Best best)
            {
                Best("Bester Rang", best.rank.ToString());
                Best("Bestzeit", Records.Clock(best.seconds));
                if (best.accuracy >= 0f) Best("Trefferquote", $"{Records.Percent(best.accuracy)} %");
                Best("Geschafft", best.count == 1 ? "einmal" : $"{best.count}-mal");
            }
            else Best(loadout.difficulty.ToString(), "auf dieser Stufe noch offen");
            facts.Clear();
            Fact(mission.rooms, mission.rooms == 1 ? "Raum" : "Räume");
            Fact(mission.floors, mission.floors == 1 ? "Etage" : "Etagen");
            Fact(mission.EnemiesAt(arsenal.Loadout.difficulty), "Gegner");
            if (mission.hostages > 0) Fact(mission.hostages, mission.hostages == 1 ? "Geisel" : "Geiseln");
            var shown = dailyChosen ? new Loadout { difficulty = loadout.difficulty, time = time, weather = weather } : loadout;
            foreach (var (button, on) in choices) button.EnableInClassList("mission__level--on", on(shown));
            effect.text = Challenge.Describe(loadout.difficulty);
            air.text = Sky.Describe(time, weather) + (Sky.AtNight(time) && loadout.helmet != Helmet.Nachtsicht ? " Dein Helm hat keine Nachtsicht." : "");
        }

        void ListStarts(MissionInfo mission, StartPoint now)
        {
            starts.Clear();
            starts.style.display = mission.starts.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            starts.Add(Ui.Text("Start", "text mission__label"));
            for (int i = 0; i < mission.starts.Length; i++)
            {
                var start = mission.starts[i];
                var button = Ui.Button(start.name, "button mission__level", () => StartAt(start));
                button.name = "start-" + i;
                button.EnableInClassList("mission__level--on", start == now);
                starts.Add(button);
            }
        }

        void StartAt(StartPoint start)
        {
            arsenal.Loadout.start = start.name;
            Keep();
        }

        /// <summary>Eckdaten in einer Zeile. Ohne Geiseln steht dort, worum es stattdessen geht.</summary>
        static string Outline(MissionInfo mission, Difficulty level)
        {
            string people = mission.hostages > 0 ? mission.hostages == 1 ? "1 Geisel" : $"{mission.hostages} Geiseln" : mission.goals?.FirstOrDefault();
            return $"{mission.rooms} {(mission.rooms == 1 ? "Raum" : "Räume")}, {mission.EnemiesAt(level)} Gegner{(string.IsNullOrEmpty(people) ? "" : ", " + people)}";
        }

        void Best(string what, string value) => bests.Add(Ui.Still("mission__best").Holding(Ui.Text(what, "text soft small"), Ui.Text(value, "mission__best-value")));

        void Fact(int count, string what) => facts.Add(Ui.Still("mission__fact").Holding(Ui.Text(count.ToString(), "mission__count"), Ui.Text(what, "text soft")));

        void Choose(int index)
        {
            dailyChosen = false;
            if (arsenal.Loadout.mission != missions[index].scene) arsenal.Loadout.start = "";
            arsenal.Loadout.mission = missions[index].scene;
            Keep();
        }

        void Keep()
        {
            LoadoutStore.Save(arsenal.Loadout);
            Refresh();
        }
    }
}
