using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Übersicht im Einsatz: was noch offen ist und wie viel davon. Erscheint auf Tastendruck, solange die Taste gehalten wird,
    /// nach kurzem Antippen ein paar Sekunden. Das Spiel läuft dabei weiter.
    /// </summary>
    public sealed class Overview : VisualElement
    {
        const string Finished = "erledigt";
        const float TapTime = 3f, HoldTime = 0.1f;

        sealed class Line
        {
            public VisualElement Box;
            public Label Count, What, Detail;

            public void Set(int left, string what, string detail)
            {
                // Text nur bei Änderung setzen, sonst baut die Oberfläche ihn jedes Bild neu auf.
                string count = left.ToString();
                if (Count.text != count) Count.text = count;
                if (What.text != what) What.text = what;
                if (Detail.text != detail) Detail.text = detail;
                Box.EnableInClassList("overview__line--done", left == 0);
            }
        }

        readonly Mission mission;
        readonly Line enemies, hostages;
        readonly Label home = Ui.Text("", "text overview__home");
        readonly Line[] objectives;
        readonly Label clock = Ui.Text("", "text soft");
        string homeText;
        readonly Fader fader;
        readonly Texture2D shade;

        public float Alpha => fader.Alpha;

        public Overview(Mission mission)
        {
            this.mission = mission;
            name = "uebersicht";
            pickingMode = PickingMode.Ignore;
            var behind = Ui.Still("overview__shade");
            behind.style.backgroundImage = shade = Shade();
            this.With("overview").Holding(behind, Ui.Still("overview__head").Holding(Ui.Text(mission.info.displayName, "heading"), clock));
            hostages = AddLine();
            enemies = AddLine();
            objectives = mission.Objectives.Select(_ => AddLine()).ToArray();
            Add(home);
            fader = new Fader(this, 0.05f, 0.15f);
        }

        /// <summary>Weicher dunkler Schein aus der Ecke, damit die Schrift auch vor hellen Wänden zu lesen ist. Kein Kasten.</summary>
        internal static Texture2D Shade()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float across = (x + 0.5f) / size, down = 1f - (y + 0.5f) / size;
                    float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.35f, 1f, across)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.55f, 1f, down));
                    texture.SetPixel(x, y, new Color(0.075f, 0.098f, 0.12f, 0.8f * fade));
                }
            texture.Apply();
            return texture;
        }

        /// <summary>Gibt das Bild hinter der Schrift frei.</summary>
        public void Release() => Object.Destroy(shade);

        Line AddLine()
        {
            var line = new Line { Count = Ui.Text("", "overview__count"), What = Ui.Text("", "overview__what"), Detail = Ui.Text("", "text soft") };
            Add(line.Box = Ui.Still("overview__line").Holding(line.Count, line.What, line.Detail));
            return line;
        }

        /// <summary>pressed: Die Taste ging gerade herunter. Danach jedes Bild aufrufen, solange sie gehalten wird.</summary>
        public void Show(bool pressed) => fader.Show(pressed ? TapTime : HoldTime);

        public void Refresh(float dt)
        {
            fader.Update(dt);
            if (fader.Alpha <= 0f) return;

            int seconds = (int)mission.Seconds;
            string time = $"{seconds / 60}:{seconds % 60:00}";
            if (clock.text != time) clock.text = time;

            home.style.display = mission.Homeward ? DisplayStyle.Flex : DisplayStyle.None;
            if (mission.Homeward)
            {
                string way = $"Zurück zum Fahrzeug, {Mathf.RoundToInt(mission.WayHome)} m. {{Neustart}} halten schließt gleich ab.";
                if (homeText != way) home.text = Keys.Fill(homeText = way);
            }

            int bound = mission.hostages.Count(h => h.dummy.Alive && !h.Free), walking = mission.hostages.Count(h => h.dummy.Alive && h.Free && !h.escort.Safe);
            hostages.Set(bound, bound == 1 ? "Geisel befreien" : "Geiseln befreien",
                Join(Of(bound, mission.hostages.Length), walking > 0 ? $"{walking} auf dem Weg nach draußen" : "", mission.HostagesLost > 0 ? $"{mission.HostagesLost} verloren" : ""));

            int kneeling = mission.enemies.Count(e => e.Alive && e.Surrendered && !e.Arrested);
            enemies.Set(mission.EnemiesLeft, "Gegner", Join(Of(mission.EnemiesLeft, mission.enemies.Length), kneeling > 0 ? $"{kneeling} festzunehmen" : ""));

            for (int i = 0; i < objectives.Length; i++)
            {
                var goal = mission.Objectives[i];
                objectives[i].Set(goal.Remaining, goal.Task, goal.Done ? Finished : goal.Detail);
            }
        }

        static string Of(int left, int all) => left > 0 ? $"von {all}" : Finished;
        static string Join(params string[] parts) => string.Join(", ", parts.Where(p => p != ""));
    }
}
