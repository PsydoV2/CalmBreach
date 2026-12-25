using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Pause mit Wegen in alle anderen Menüs und der Tastenübersicht.</summary>
    public sealed class PauseMenu : VisualElement
    {
        static readonly (string group, (Act[] acts, string what)[] lines)[] Left =
        {
            ("Bewegen", new[]
            {
                (new[] { Act.Vorwärts, Act.Links, Act.Rückwärts, Act.Rechts }, "Laufen"), (new[] { Act.Sprinten }, "Sprinten"), (new[] { Act.Schleichen }, "Schleichen"), (new[] { Act.Ducken }, "Ducken"),
                (new[] { Act.Hinlegen }, "Hinlegen"), (new[] { Act.LehnenLinks, Act.LehnenRechts }, "Lehnen"), (new[] { Act.Springen }, "Springen")
            }),
            ("Allgemein", new[]
            {
                (new[] { Act.Einsätze }, "Einsätze (Schießstand)"), (new[] { Act.Ausrüstung }, "Ausrüstung"), (new[] { Act.Übersicht }, "Übersicht"), (new[] { Act.Neustart }, "Neu starten"), (new[] { Act.Pause }, "Pause")
            })
        };

        static readonly (string group, (Act[] acts, string what)[] lines)[] Right =
        {
            ("Kämpfen", new[]
            {
                (new[] { Act.Schießen }, "Schießen, zustoßen"), (new[] { Act.Zielen }, "Zielen"), (new[] { Act.Kippen }, "Waffe kippen, Laser"), (new[] { Act.Nachladen }, "Nachladen"), (new[] { Act.Licht }, "Licht und Laser"), (new[] { Act.Nachtsicht }, "Nachtsicht"), (new[] { Act.Gasmaske }, "Gasmaske"), (new[] { Act.Fokus }, "Fokus")
            }),
            ("Türen und Menschen", new[] { (new[] { Act.Benutzen }, "Tür öffnen, Tafel lesen"), (new[] { Act.Benutzen }, "Halten: eintreten, befreien"), (new[] { Act.Türkamera }, "Halten: Türkamera") }),
            ("Ausrüstung", new[]
            {
                (new[] { Act.Primärwaffe, Act.Zweitwaffe, Act.Spezialgerät }, "Waffe wählen"), (new[] { Act.Spezialgerät }, "Noch einmal: Granatensorte"), (new[] { Act.NächsteWaffe }, "Waffe wechseln"), (new[] { Act.Splitter }, "Splittergranate werfen"), (new[] { Act.Blend }, "Blendgranate werfen"), (new[] { Act.Rauch }, "Rauchgranate werfen")
            })
        };

        /// <summary>items: Name, Beschriftung, Aktion und Ton der Einträge über "Beenden".</summary>
        public PauseMenu(Action quit, params (string id, string text, Action action, Func<SoundBank, AudioClip> sound)[] items)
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
            foreach (var (id, text, action, sound) in items) Item(id, text, action, sound);
            menu.Add(Ui.Still("grow"));
            Item("beenden", "Beenden", quit);
            menu.Add(Ui.Text("Version " + Application.version, "text small soft pause__version"));
            Add(menu);

            var columns = Ui.Still("controls__columns");
            Add(Ui.Still("controls").Holding(Ui.Text("Steuerung", "heading"), columns));
            void Refresh()
            {
                columns.Clear();
                columns.Holding(Column(Left), Column(Right));
            }
            RegisterCallback<AttachToPanelEvent>(_ => { Keys.Changed += Refresh; Refresh(); });
            RegisterCallback<DetachFromPanelEvent>(_ => Keys.Changed -= Refresh);
        }

        static VisualElement Column((string group, (Act[] acts, string what)[] lines)[] groups)
        {
            var column = Ui.Still("controls__column");
            foreach (var (group, lines) in groups)
            {
                column.Add(Ui.Text(group, "controls__group"));
                foreach (var (acts, what) in lines)
                {
                    // Am Gamepad liegt manches auf demselben Stick oder Knopf.
                    var caps = Ui.Still("controls__keys");
                    foreach (var key in acts.Select(Keys.Name).Distinct()) caps.Add(Ui.Key(key));
                    // Teilen sich zwei Dinge einen Knopf, gilt dieses fürs Halten.
                    bool held = acts[0] == Act.Hinlegen && Keys.Name(Act.Hinlegen) == Keys.Name(Act.Ducken) || acts[0] == Act.Kippen && Keys.Name(Act.Kippen) == Keys.Name(Act.Licht) || acts[0] == Act.Übersicht && Keys.Name(Act.Übersicht) == Keys.Name(Act.Nachtsicht);
                    column.Add(Ui.Still("controls__line").Holding(caps, Ui.Text(held ? "Halten: " + (acts[0] == Act.Hinlegen ? "hinlegen" : what) : what, "text")));
                }
            }
            return column;
        }
    }
}
