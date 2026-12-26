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
                (new[] { Act.Hinlegen }, "Hinlegen"), (new[] { Act.LehnenLinks, Act.LehnenRechts }, "Lehnen"), (new[] { Act.Springen }, "Springen, klettern")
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
            ("Türen und Menschen", new[] { (new[] { Act.Benutzen }, "Tür öffnen, Tafel, Werkbank"), (new[] { Act.Benutzen }, "Halten: eintreten, befreien"), (new[] { Act.Türkamera }, "Halten: Türkamera"), (new[] { Act.Benutzen, Act.Rufen }, "Zum Aufgeben auffordern") }),
            ("Ausrüstung", new[]
            {
                (new[] { Act.Primärwaffe, Act.Zweitwaffe, Act.Spezialgerät }, "Waffe wählen"), (new[] { Act.Spezialgerät }, "Noch einmal: Granatensorte"), (new[] { Act.NächsteWaffe }, "Waffe wechseln"), (new[] { Act.Splitter }, "Splittergranate werfen"), (new[] { Act.Blend }, "Blendgranate werfen"), (new[] { Act.Rauch }, "Rauchgranate werfen")
            })
        };

        /// <summary>Ein Eintrag. Ask: Rückfrage davor, null = keine.</summary>
        public sealed class Entry
        {
            public readonly string Id, Text;
            public readonly Action Action;
            public readonly Func<SoundBank, AudioClip> Sound;
            public Func<string> Ask;
            /// <summary>Geht gerade. null = immer.</summary>
            public Func<bool> Possible;

            public Entry(string id, string text, Action action, Func<SoundBank, AudioClip> sound = null)
            {
                Id = id;
                Text = text;
                Action = action;
                Sound = sound;
            }
        }

        readonly VisualElement controls, question = Ui.Box("controls question");
        readonly Label questionTitle = Ui.Text("", "heading"), questionText = Ui.Text("", "text soft question__text");
        readonly Button yes, no;
        readonly System.Collections.Generic.List<(Button button, Func<bool> possible)> sometimes = new System.Collections.Generic.List<(Button, Func<bool>)>();
        Action agreed;

        /// <summary>Eine Rückfrage ist offen.</summary>
        public bool Asking => question.style.display == DisplayStyle.Flex;

        public PauseMenu(params Entry[] items)
        {
            name = "pause";
            this.With("screen fade pause");

            var menu = Ui.Box("pause__menu").Holding(Ui.Text("Pause", "title"));
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var button = Ui.Button(item.Text, "pause__item", () => Pick(item), item.Sound);
                button.name = item.Id;
                if (item.Possible != null) sometimes.Add((button, item.Possible));
                if (i == items.Length - 1) menu.Add(Ui.Still("grow")); // Beenden steht für sich
                menu.Add(button);
            }
            menu.Add(Ui.Text("Version " + Application.version, "text small soft pause__version"));
            Add(menu);

            var columns = Ui.Still("controls__columns");
            Add(controls = Ui.Still("controls").Holding(Ui.Text("Steuerung", "heading"), columns));
            yes = Ui.Button("", "button button--main question__button", () => { var act = agreed; Dismiss(); act(); }, s => s.uiConfirm);
            yes.name = "ja";
            no = Ui.Button("Weiterspielen", "button question__button", () => Dismiss(), s => s.uiBack);
            no.name = "nein";
            Add(question.Holding(questionTitle, questionText, Ui.Box("row").Holding(no, yes)));
            Dismiss();
            void Relist()
            {
                columns.Clear();
                columns.Holding(Column(Left), Column(Right));
            }
            RegisterCallback<AttachToPanelEvent>(_ => { Keys.Changed += Relist; Relist(); });
            RegisterCallback<DetachFromPanelEvent>(_ => Keys.Changed -= Relist);
        }

        /// <summary>Beim Öffnen: keine alte Rückfrage, und grau, was gerade nicht geht.</summary>
        public void Refresh()
        {
            Dismiss();
            foreach (var (button, possible) in sometimes) button.SetEnabled(possible());
        }

        void Pick(Entry item)
        {
            string text = item.Ask?.Invoke();
            if (text == null)
            {
                Dismiss();
                item.Action();
                return;
            }
            agreed = item.Action;
            questionTitle.text = item.Text + "?";
            questionText.text = text;
            yes.text = item.Text;
            no.AddToClassList("focus-first");
            controls.style.display = DisplayStyle.None;
            question.style.display = DisplayStyle.Flex;
        }

        /// <summary>false, wenn es nichts zu verneinen gab.</summary>
        public bool Dismiss()
        {
            bool asked = Asking;
            no.RemoveFromClassList("focus-first");
            question.style.display = DisplayStyle.None;
            controls.style.display = DisplayStyle.Flex;
            return asked;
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
                    // Am Gamepad fordert nur der eigene Knopf auf, X lädt dort auch nach.
                    var shown = Keys.PadUsed && acts.Contains(Act.Rufen) ? new[] { Act.Rufen } : acts;
                    foreach (var key in shown.Select(Keys.Name).Distinct()) caps.Add(Ui.Key(key));
                    // Teilen sich zwei Dinge einen Knopf, gilt dieses fürs Halten.
                    bool held = acts[0] == Act.Hinlegen && Keys.Name(Act.Hinlegen) == Keys.Name(Act.Ducken) || acts[0] == Act.Kippen && Keys.Name(Act.Kippen) == Keys.Name(Act.Licht) || acts[0] == Act.Übersicht && Keys.Name(Act.Übersicht) == Keys.Name(Act.Nachtsicht);
                    column.Add(Ui.Still("controls__line").Holding(caps, Ui.Text(held ? "Halten: " + (acts[0] == Act.Hinlegen ? "hinlegen" : what) : what, "text")));
                }
            }
            return column;
        }
    }
}
