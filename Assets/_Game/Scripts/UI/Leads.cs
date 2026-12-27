using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Wegweiser zu Geiseln, Beweisen und Bombe: eine kleine Raute am Ort, daneben Name, Entfernung und Etage. Außerhalb des Bildes
    /// wandert sie an den Rand. Sie kommen mit der Übersicht. Ist das Haus gesichert, erscheinen sie ab und zu auch von selbst,
    /// damit niemand lange suchen muss.
    /// </summary>
    public sealed class Leads : VisualElement
    {
        const float FirstShow = 8f, AgainShow = 5f;
        const float Storey = 2f, Arrived = 1.3f; // ab hier andere Etage, ab hier überflüssig
        const float Diamond = 7f, Row = 26f, Wide = 170f;
        const float RimX = 0.37f, RimY = 0.34f; // Anteil des Bildes von der Mitte aus

        sealed class Mark
        {
            public Label Text;
            public Vector2 At, Speed;
            public Vector3 Where;
            public bool Used;
        }

        readonly Mission mission;
        readonly Color color;
        readonly Fader fader;
        readonly List<Mark> marks = new List<Mark>();
        float untilNext;
        int open = -1;
        bool told;

        public float Alpha => fader.Alpha;
        /// <summary>So viele zeigt es gerade.</summary>
        public int Count => marks.Count(m => m.Used);
        public IEnumerable<string> Texts => marks.Where(m => m.Used).Select(m => m.Text.text);

        public Leads(Mission mission, Color color)
        {
            this.mission = mission;
            this.color = color;
            name = "wegweiser";
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
            fader = new Fader(this, 0.12f, 0.3f);
        }

        public void Show(float seconds) => fader.Show(seconds);

        public void Refresh(Camera eye, float dt)
        {
            Remind(dt);
            fader.Update(dt);
            if (fader.Alpha <= 0f) return;

            int used = 0;
            foreach (var (what, where) in mission.Leads())
            {
                float away = Vector3.Distance(eye.transform.position, where);
                if (away < Arrived) continue;
                if (used == marks.Count) marks.Add(Fresh());
                var mark = marks[used++];
                bool jump = !mark.Used || mark.Where != where;
                mark.Used = true;
                mark.Where = where;
                float up = where.y - eye.transform.position.y;
                string text = $"{what}, {Mathf.RoundToInt(away)} m" + (up > Storey ? ", oben" : up < -Storey - 1f ? ", unten" : "");
                if (mark.Text.text != text) mark.Text.text = text;
                var goal = Project(eye, where);
                // Liegen zwei dicht beieinander, rücken die Schriften untereinander.
                for (int i = 0; i < used - 1; i++)
                    if (Mathf.Abs(marks[i].At.x - goal.x) < Wide && Mathf.Abs(marks[i].At.y - goal.y) < Row) goal.y = marks[i].At.y + Row;
                mark.At = jump ? goal : Vector2.SmoothDamp(mark.At, goal, ref mark.Speed, 0.03f, Mathf.Infinity, dt + 1e-5f);
                mark.Text.style.display = DisplayStyle.Flex;
                mark.Text.style.translate = new Translate(mark.At.x + 14f, mark.At.y - 12f);
            }
            for (int i = used; i < marks.Count; i++)
            {
                marks[i].Used = false;
                marks[i].Text.style.display = DisplayStyle.None;
            }
            MarkDirtyRepaint();
        }

        /// <summary>Ohne Gegner im Haus bleibt nur noch das Suchen, und das soll nicht lange dauern.</summary>
        void Remind(float dt)
        {
            if (!mission.Cleared || mission.Homeward || mission.Outcome != Outcome.Offen) return;
            int left = mission.Leads().Count();
            if (left == 0) return;
            if (!told)
            {
                told = true;
                Game.I.hud.Tell(Keys.Fill("Kein Widerstand mehr. {Übersicht} zeigt, wo noch etwas offen ist."), 6f);
                fader.Show(FirstShow);
            }
            else if (left != open) fader.Show(AgainShow);
            if (left != open || fader.Alpha > 0f) untilNext = Game.I.feel.leadPause;
            open = left;
            if (Game.I.feel.leadPause <= 0f || (untilNext -= dt) > 0f) return;
            fader.Show(AgainShow);
        }

        Mark Fresh()
        {
            var mark = new Mark { Text = Ui.Text("", "text leads__text") };
            Add(mark.Text);
            return mark;
        }

        /// <summary>Ort im Bild. Was hinter dem Spieler oder am Rand vorbei liegt, landet auf einem Oval um die Mitte.</summary>
        Vector2 Project(Camera eye, Vector3 where)
        {
            var size = contentRect.size;
            var seen = eye.WorldToViewportPoint(where);
            var off = new Vector2(seen.x - 0.5f, 0.5f - seen.y);
            if (seen.z < 0f) off = new Vector2(-off.x, Mathf.Abs(off.y)).normalized;
            float far = new Vector2(off.x / RimX, off.y / RimY).magnitude;
            if (seen.z < 0f || far > 1f) off /= Mathf.Max(far, 0.001f);
            return new Vector2((off.x + 0.5f) * size.x, (off.y + 0.5f) * size.y);
        }

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.fillColor = color;
            foreach (var mark in marks)
            {
                if (!mark.Used) continue;
                painter.BeginPath();
                painter.MoveTo(mark.At + Vector2.up * Diamond);
                painter.LineTo(mark.At + Vector2.right * Diamond);
                painter.LineTo(mark.At + Vector2.down * Diamond);
                painter.LineTo(mark.At + Vector2.left * Diamond);
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
