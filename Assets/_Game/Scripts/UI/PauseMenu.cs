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
                (new[] { Act.Einsätze }, "Einsätze (Schießstand)"), (new[] { Act.Ausrüstung }, "Ausrüstung"), (new[] { Act.Übersicht }, "Übersicht im Einsatz"), (new[] { Act.Neustart }, "Neu starten"), (new[] { Act.Pause }, "Pause")
            })
        };

        static readonly (string group, (Act[] acts, string what)[] lines)[] Right =
        {
            ("Kämpfen", new[]
            {
                (new[] { Act.Schießen }, "Schießen, zustoßen"), (new[] { Act.Zielen }, "Zielen"), (new[] { Act.Nachladen }, "Nachladen"), (new[] { Act.Licht }, "Licht und Laser"), (new[] { Act.Nachtsicht }, "Nachtsicht"), (new[] { Act.Fokus }, "Fokus")
            }),
            ("Türen und Menschen", new[] { (new[] { Act.Benutzen }, "Tür öffnen, Tafel lesen"), (new[] { Act.Benutzen }, "Halten: eintreten, befreien"), (new[] { Act.Türkamera }, "Halten: Türkamera") }),
            ("Ausrüstung", new[]
            {
                (new[] { Act.Primärwaffe, Act.Zweitwaffe, Act.Spezialgerät }, "Waffe wählen"), (new[] { Act.NächsteWaffe }, "Waffe wechseln"), (new[] { Act.Splitter }, "Splittergranate werfen"), (new[] { Act.Blend }, "Blendgranate werfen"), (new[] { Act.Rauch }, "Rauchgranate werfen")
            })
        };

        public PauseMenu(Action resume, Action loadout, Action settings, Action reset, Action leave, Action quit, bool onMission)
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
            Item("einstellungen", "Einstellungen", settings, s => s.uiTab);
            Item("zuruecksetzen", onMission ? "Einsatz neu starten" : "Schießstand zurücksetzen", reset, s => s.uiConfirm);
            Item("andere-karte", onMission ? "Zum Schießstand" : "Einsätze", leave, s => s.uiTab);
            menu.Add(Ui.Still("grow"));
            Item("beenden", "Beenden", quit);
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
                    bool held = acts[0] == Act.Hinlegen && Keys.Name(Act.Hinlegen) == Keys.Name(Act.Ducken) || acts[0] == Act.Übersicht && Keys.Name(Act.Übersicht) == Keys.Name(Act.Nachtsicht);
                    column.Add(Ui.Still("controls__line").Holding(caps, Ui.Text(held ? "Halten: " + (acts[0] == Act.Hinlegen ? "hinlegen" : what) : what, "text")));
                }
            }
            return column;
        }
    }
}
