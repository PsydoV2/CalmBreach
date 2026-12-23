using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Einsatzauswahl im Schießstand: links die Einsätze, rechts Bild, Lage, Schwierigkeit und Start.</summary>
    public sealed class MissionMenu : VisualElement
    {
        readonly MissionInfo[] missions;
        readonly Arsenal arsenal;
        readonly Button[] cards;
        readonly List<(Button button, Func<Loadout, bool> on)> choices = new List<(Button, Func<Loadout, bool>)>();
        readonly VisualElement picture = Ui.Still("mission__picture"), facts = Ui.Still("mission__facts");
        readonly Label title = Ui.Text("", "title mission__title"), briefing = Ui.Text("", "text soft mission__briefing"), effect = Ui.Text("", "text soft small mission__effect"), air = Ui.Text("", "text soft small mission__effect");
        int chosen;

        public MissionInfo Chosen => missions[chosen];

        public MissionMenu(MissionInfo[] missions, Arsenal arsenal, Action<MissionInfo> start, Action loadout, Action close)
        {
            this.missions = missions;
            this.arsenal = arsenal;
            name = "einsaetze";
            this.With("screen fade pause");

            var rail = Ui.Box("mission__rail").Holding(Ui.Text("Einsätze", "title"));
            cards = new Button[missions.Length];
            for (int i = 0; i < missions.Length; i++)
            {
                int index = i;
                var mission = missions[i];
                var card = Ui.Button("", "pick mission__card", () => Choose(index), s => s.uiTab);
                card.name = "einsatz-" + i;
                card.Holding(Ui.Icon(mission.picture, "mission__thumb"), Ui.Text(mission.displayName, "pick__name"), Ui.Text($"{mission.rooms} Räume, {mission.enemies} Gegner, {mission.hostages} Geiseln", "pick__kind"));
                rail.Add(cards[i] = card);
            }
            rail.Add(Ui.Still("grow"));
            var back = Ui.Button("Zurück zum Schießstand", "button", close, s => s.uiBack);
            back.name = "zurueck";
            rail.Add(back);

            var level = Row<Difficulty>("Stufe", "stufe-", l => l.difficulty, (l, v) => l.difficulty = v);
            var time = Row<Daytime>("Tageszeit", "zeit-", l => l.time, (l, v) => l.time = v);
            var weather = Row<Weather>("Wetter", "wetter-", l => l.weather, (l, v) => l.weather = v);
            var go = Ui.Button("Einsatz starten", "button button--main mission__start", () => start(Chosen), s => s.uiConfirm);
            go.name = "starten";
            var gear = Ui.Button("Ausrüstung", "button mission__gear", loadout, s => s.uiTab);
            gear.name = "ausruestung";

            Add(rail);
            Add(Ui.Box("mission").Holding(picture, Ui.Box("mission__body").Holding(
                Ui.Box("mission__text").Holding(title, briefing, facts),
                Ui.Box("mission__side").Holding(level, time, weather, effect, air, Ui.Still("grow"), Ui.Box("row").Holding(gear, go)))));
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
                choices.Add((button, l => now(l).Equals(value)));
                row.Add(button);
            }
            return row;
        }

        /// <summary>Beim Öffnen steht, was zuletzt gewählt war.</summary>
        public void Refresh()
        {
            chosen = Math.Max(0, Array.FindIndex(missions, m => m.scene == arsenal.Loadout.mission));
            var mission = Chosen;
            for (int i = 0; i < cards.Length; i++) cards[i].EnableInClassList("pick--on", i == chosen);
            var loadout = arsenal.Loadout;
            picture.style.backgroundImage = mission.PictureOf(loadout.time, loadout.weather);
            title.text = mission.displayName;
            briefing.text = mission.briefing;
            facts.Clear();
            Fact(mission.rooms, "Räume");
            Fact(mission.floors, mission.floors == 1 ? "Etage" : "Etagen");
            Fact(mission.enemies, "Gegner");
            Fact(mission.hostages, "Geiseln");
            foreach (var (button, on) in choices) button.EnableInClassList("mission__level--on", on(loadout));
            effect.text = Challenge.Describe(loadout.difficulty);
            air.text = Sky.Describe(loadout.time, loadout.weather) + (loadout.time == Daytime.Nacht && loadout.helmet != Helmet.Nachtsicht ? " Dein Helm hat keine Nachtsicht." : "");
        }

        void Fact(int count, string what) => facts.Add(Ui.Still("mission__fact").Holding(Ui.Text(count.ToString(), "mission__count"), Ui.Text(what, "text soft")));

        void Choose(int index)
        {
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
