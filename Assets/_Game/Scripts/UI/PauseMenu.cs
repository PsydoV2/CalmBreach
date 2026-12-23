using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Pause mit Wegen in alle anderen Menüs und der Tastenübersicht.</summary>
    public sealed class PauseMenu : VisualElement
    {
        static readonly (string group, (string keys, string what)[] lines)[] Left =
        {
            ("Bewegen", new[]
            {
                ("W A S D", "Laufen"), ("Shift", "Sprinten"), ("Alt", "Halten zum Schleichen"), ("C", "Ducken"), ("X", "Hinlegen"), ("Q E", "Lehnen"), ("Leertaste", "Springen")
            }),
            ("Allgemein", new[] { ("M", "Einsätze (Schießstand)"), ("B", "Ausrüstung"), ("Tab", "Spielgefühl"), ("T", "Neu starten"), ("Esc", "Pause") })
        };

        static readonly (string group, (string keys, string what)[] lines)[] Right =
        {
            ("Kämpfen", new[] { ("Maus L", "Schießen, zustoßen"), ("Maus R", "Zielen"), ("R", "Nachladen"), ("L", "Licht und Laser"), ("N", "Nachtsicht"), ("Mausrad", "Drücken für Fokus") }),
            ("Taste F", new[] { ("F", "Tür öffnen, Schildstoß"), ("F", "Halten: eintreten, befreien"), ("F", "Einsatztafel lesen") }),
            ("Ausrüstung", new[] { ("1 2 3", "Waffe wählen"), ("Mausrad", "Waffe wechseln"), ("G", "Splittergranate werfen"), ("V", "Blendgranate werfen") })
        };

        public PauseMenu(Action resume, Action loadout, Action feel, Action reset, Action leave, Action quit, bool onMission)
        {
            name = "pause";
            this.With("screen fade pause");

            var menu = Ui.Box("pause__menu").Holding(Ui.Text("Pause", "title"));
            void Item(string id, string text, Action action, Func<SoundBank, AudioClip> sound = null)
            {
                var button = Ui.Button(text, "pause__item", action, sound);
                button.name = id;
                menu.Add(button);
            }
            Item("weiter", "Weiter", resume, s => s.uiBack);
            Item("zur-ausruestung", "Ausrüstung", loadout, s => s.uiTab);
            Item("zum-spielgefuehl", "Spielgefühl", feel, s => s.uiTab);
            Item("zuruecksetzen", onMission ? "Einsatz neu starten" : "Schießstand zurücksetzen", reset, s => s.uiConfirm);
            Item("andere-karte", onMission ? "Zum Schießstand" : "Einsätze", leave, s => s.uiTab);
            menu.Add(Ui.Still("grow"));
            Item("beenden", "Beenden", quit);
            Add(menu);

            Add(Ui.Still("controls").Holding(Ui.Text("Steuerung", "heading"), Ui.Still("controls__columns").Holding(Column(Left), Column(Right))));
        }

        static VisualElement Column((string group, (string keys, string what)[] lines)[] groups)
        {
            var column = Ui.Still("controls__column");
            foreach (var (group, lines) in groups)
            {
                column.Add(Ui.Text(group, "controls__group"));
                foreach (var (keys, what) in lines)
                {
                    var caps = Ui.Still("controls__keys");
                    foreach (var key in keys.StartsWith("Maus") ? new[] { keys } : keys.Split(' ')) caps.Add(Ui.Key(key));
                    column.Add(Ui.Still("controls__line").Holding(caps, Ui.Text(what, "text")));
                }
            }
            return column;
        }
    }
}
