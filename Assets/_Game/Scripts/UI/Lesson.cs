using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Der aktuelle Schritt der Einweisung unten links: worum es geht und welche Tasten dazugehören. Erledigtes wird abgehakt.</summary>
    public sealed class Lesson : VisualElement
    {
        readonly Tutorial tutorial;
        readonly Label title = Ui.Text("", "heading"), count = Ui.Text("", "text soft"), note = Ui.Text("", "text lesson__note");
        readonly VisualElement rows = Ui.Still("lesson__rows");
        readonly List<(VisualElement row, Label text, Tutorial.Line line)> lines = new List<(VisualElement, Label, Tutorial.Line)>();
        readonly Texture2D shade;
        Tutorial.Step shown;
        bool arrived, stale;
        float alpha, speed;

        public float Alpha => alpha;

        public Lesson(Tutorial tutorial)
        {
            this.tutorial = tutorial;
            name = "lektion";
            pickingMode = PickingMode.Ignore;
            var behind = Ui.Still("lesson__shade");
            behind.style.backgroundImage = shade = Overview.Shade();
            this.With("lesson").Holding(behind, Ui.Still("overview__head").Holding(title, count), note, rows);
            style.opacity = 0f;
            RegisterCallback<AttachToPanelEvent>(_ => Keys.Changed += Renew);
            RegisterCallback<DetachFromPanelEvent>(_ => Keys.Changed -= Renew);
        }

        void Renew() => stale = true;

        /// <summary>Gibt das Bild hinter der Schrift frei.</summary>
        public void Release() => Object.Destroy(shade);

        public void Refresh(float dt)
        {
            bool same = shown == tutorial.Current && arrived == tutorial.Arrived;
            alpha = Mathf.SmoothDamp(alpha, same ? 1f : 0f, ref speed, same ? 0.12f : 0.07f, Mathf.Infinity, dt + 1e-6f);
            if (!same && alpha < 0.03f || same && stale) Fill();
            style.opacity = alpha;
            if (shown == null || !same) return;

            Write(note, arrived ? tutorial.Note : shown.Way);
            note.EnableInClassList("lesson__note--warn", tutorial.Warning);
            foreach (var (row, text, line) in lines)
            {
                Write(text, line.Text());
                row.EnableInClassList("lesson__line--done", line.Done);
            }
        }

        // Text nur bei Änderung setzen, sonst baut die Oberfläche ihn jedes Bild neu auf.
        static void Write(Label label, string text)
        {
            if (label.text != text) label.text = text;
        }

        void Fill()
        {
            stale = false;
            shown = tutorial.Current;
            arrived = tutorial.Arrived;
            title.text = shown.Title;
            count.text = $"{tutorial.Number} von {tutorial.Count}";
            rows.Clear();
            lines.Clear();
            if (!arrived) return;
            foreach (var line in shown.Lines)
            {
                var caps = Ui.Still("lesson__keys");
                // Am Gamepad liegt manches auf demselben Stick oder Knopf.
                foreach (var key in line.Keys.Select(Keys.Name).Distinct()) caps.Add(Ui.Key(key));
                var text = Ui.Text(line.Text(), "text lesson__text");
                var row = Ui.Still("lesson__line").Holding(caps, text, new Tick());
                rows.Add(row);
                lines.Add((row, text, line));
            }
        }

        /// <summary>Kleiner Haken hinter Erledigtem.</summary>
        sealed class Tick : VisualElement
        {
            public Tick()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("lesson__tick");
                generateVisualContent += context =>
                {
                    var brush = context.painter2D;
                    var size = contentRect.size;
                    brush.strokeColor = resolvedStyle.color;
                    brush.lineWidth = 2.5f;
                    brush.lineCap = LineCap.Round;
                    brush.BeginPath();
                    brush.MoveTo(new Vector2(size.x * 0.12f, size.y * 0.55f));
                    brush.LineTo(new Vector2(size.x * 0.4f, size.y * 0.82f));
                    brush.LineTo(new Vector2(size.x * 0.9f, size.y * 0.2f));
                    brush.Stroke();
                };
            }
        }
    }
}
