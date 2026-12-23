using System;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Einsatzauswahl im Schießstand: links die Einsätze, rechts Bild, Lage, Schwierigkeit und Start.</summary>
    public sealed class MissionMenu : VisualElement
    {
        static readonly Difficulty[] Levels = (Difficulty[])Enum.GetValues(typeof(Difficulty));

        readonly MissionInfo[] missions;
        readonly Arsenal arsenal;
        readonly Button[] cards, levels;
        readonly VisualElement picture = Ui.Still("mission__picture"), facts = Ui.Still("mission__facts");
        readonly Label title = Ui.Text("", "title mission__title"), briefing = Ui.Text("", "text soft mission__briefing"), effect = Ui.Text("", "text soft mission__effect");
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

            var pick = Ui.Box("mission__levels");
            levels = new Button[Levels.Length];
            for (int i = 0; i < Levels.Length; i++)
            {
                var level = Levels[i];
                levels[i] = Ui.Button(level.ToString(), "button mission__level", () => SetLevel(level));
                levels[i].name = "stufe-" + i;
                pick.Add(levels[i]);
            }
            var go = Ui.Button("Einsatz starten", "button button--main mission__start", () => start(Chosen), s => s.uiConfirm);
            go.name = "starten";
            var gear = Ui.Button("Ausrüstung", "button mission__gear", loadout, s => s.uiTab);
            gear.name = "ausruestung";

            Add(rail);
            Add(Ui.Box("mission").Holding(picture, Ui.Box("mission__body").Holding(
                Ui.Box("mission__text").Holding(title, briefing, facts),
                Ui.Box("mission__side").Holding(Ui.Text("Schwierigkeit", "heading"), pick, effect, Ui.Still("grow"), Ui.Box("row").Holding(gear, go)))));
        }

        /// <summary>Beim Öffnen steht, was zuletzt gewählt war.</summary>
        public void Refresh()
        {
            chosen = Math.Max(0, Array.FindIndex(missions, m => m.scene == arsenal.Loadout.mission));
            var mission = Chosen;
            for (int i = 0; i < cards.Length; i++) cards[i].EnableInClassList("pick--on", i == chosen);
            picture.style.backgroundImage = mission.picture;
            title.text = mission.displayName;
            briefing.text = mission.briefing;
            facts.Clear();
            Fact(mission.rooms, "Räume");
            Fact(mission.floors, mission.floors == 1 ? "Etage" : "Etagen");
            Fact(mission.enemies, "Gegner");
            Fact(mission.hostages, "Geiseln");
            for (int i = 0; i < levels.Length; i++) levels[i].EnableInClassList("mission__level--on", Levels[i] == arsenal.Loadout.difficulty);
            effect.text = Challenge.Describe(arsenal.Loadout.difficulty);
        }

        void Fact(int count, string what) => facts.Add(Ui.Still("mission__fact").Holding(Ui.Text(count.ToString(), "mission__count"), Ui.Text(what, "text soft")));

        void Choose(int index)
        {
            arsenal.Loadout.mission = missions[index].scene;
            Keep();
        }

        void SetLevel(Difficulty level)
        {
            arsenal.Loadout.difficulty = level;
            Keep();
        }

        void Keep()
        {
            LoadoutStore.Save(arsenal.Loadout);
            Refresh();
        }
    }
}
