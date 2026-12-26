using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Grundriss eines Einsatzorts: jede Etage, darauf Eingänge, Stromkasten und die Startplätze zum Anklicken.</summary>
    public sealed class PlanView : VisualElement
    {
        const float Between = 36f, Caption = 34f;

        readonly VisualElement floors = new VisualElement().With("plan__floors");
        readonly Action<StartPoint> choose;
        MissionInfo mission;
        string chosen;
        Vector2 drawn;

        public PlanView(Action<StartPoint> choose)
        {
            this.choose = choose;
            this.With("plan");
            Add(floors);
            Add(Ui.Still("plan__legend").Holding(Sign("entrance", "Eingang"), Sign("fuse", "Stromkasten"), Sign("start", "Startplatz")));
            floors.RegisterCallback<GeometryChangedEvent>(_ => Draw());
        }

        static VisualElement Sign(string kind, string what) => Ui.Still("plan__key").Holding(Ui.Still("plan__sign plan__sign--" + kind), Ui.Text(what, "text soft small"));

        public void Show(MissionInfo mission, string chosen)
        {
            this.mission = mission;
            this.chosen = mission.StartOf(chosen)?.name;
            drawn = Vector2.zero;
            Draw();
        }

        void Draw()
        {
            var room = floors.contentRect.size;
            if (mission == null || float.IsNaN(room.x) || room.x < 10f || room.y < 10f || room == drawn) return;
            drawn = room;
            floors.Clear();
            int count = mission.plans.Length;
            if (count == 0) return;
            float wide = mission.grounds.width + mission.house.width * (count - 1), deep = mission.grounds.height;
            float scale = Mathf.Min((room.x - Between * (count - 1)) / wide, (room.y - Caption) / deep);
            for (int i = 0; i < count; i++)
            {
                var area = i == 0 ? mission.grounds : mission.house;
                var sheet = Ui.Still("plan__sheet");
                sheet.style.backgroundImage = mission.plans[i];
                sheet.style.width = area.width * scale;
                sheet.style.height = area.height * scale;
                if (i == 0) Mark(sheet, area, scale);
                var floor = new VisualElement().With("plan__floor").Holding(sheet, Ui.Text(NameOf(i), "text soft small plan__name"));
                if (i > 0) floor.style.marginLeft = Between;
                floors.Add(floor);
            }
        }

        void Mark(VisualElement sheet, Rect area, float scale)
        {
            void Put(VisualElement sign, Vector2 at)
            {
                sign.style.left = (at.x - area.xMin) * scale;
                sign.style.top = (area.yMax - at.y) * scale;
                sheet.Add(sign);
            }
            foreach (var door in mission.entrances) Put(Ui.Still("plan__sign plan__sign--entrance plan__mark"), door);
            Put(Ui.Still("plan__sign plan__sign--fuse plan__mark"), mission.fuseBox);
            for (int i = 0; i < mission.starts.Length; i++)
            {
                var start = mission.starts[i];
                var button = Ui.Button("", "plan__start plan__mark", () => choose(start), s => s.uiTab);
                button.name = "plan-start-" + i;
                button.EnableInClassList("plan__start--on", start.name == chosen);
                Put(button, new Vector2(start.position.x, start.position.z));
            }
        }

        static string NameOf(int floor) => floor switch { 0 => "Erdgeschoss", 1 => "Erster Stock", _ => "Zweiter Stock" };
    }
}
