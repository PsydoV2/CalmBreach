using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Untertitel zu allem, was gesprochen wird. Sie zeigen nur, was man auch hören kann, und verraten deshalb niemanden.</summary>
    public sealed class Captions : VisualElement
    {
        const int Most = 3;
        const float Shortest = 1.9f, After = 0.9f;

        /// <summary>Erst der ganze Name der Aufnahme, sonst das Wort ohne die Nummer des Sprechers. Schmerzlaute stehen nicht hier.</summary>
        static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            ["voice_ziel"] = "Gegner: Ziel erfasst!", ["voice_achtung"] = "Gegner: Achtung!", ["voice_halt"] = "Gegner: Halt!", ["voice_verstaerkung"] = "Gegner: Verstärkung!",
            ["voice_deckung"] = "Gegner: Gib mir Deckung!", ["voice_los"] = "Gegner: Los, los, los!", ["voice_feuer"] = "Gegner: Sperrfeuer!", ["voice_nachladen"] = "Gegner: Ich lade nach!",
            ["voice_sanitaeter"] = "Gegner: Sanitäter!", ["voice_runter"] = "Gegner: Runter!", ["voice_ruecken"] = "Gegner: Halt mir den Rücken frei!", ["voice_beeilung"] = "Gegner: Beeilung!",
            ["voice_bereit"] = "Gegner: Bereit!", ["voice_vor"] = "Gegner: Vor!",
            ["voice_okay"] = "Gegner: Okay.", ["voice_gnade"] = "Gegner: Gnade!", ["voice_schongut_0"] = "Gegner: Okay.", ["voice_schongut_1"] = "Gegner: Schon gut.", ["voice_schongut_2"] = "Gegner: Okay.", ["voice_schongut_3"] = "Gegner: Schon gut.",
            ["voice_ruf_0"] = "Du: Auf den Boden!", ["voice_ruf_1"] = "Du: Halt!",
            ["voice_hilfe"] = "Geisel: Hilfe! (gedämpft)",
            ["voice_danke_0"] = "Geisel: Vielen Dank.", ["voice_danke_1"] = "Geisel: Danke.", ["voice_danke_2"] = "Geisel: Endlich. Danke.", ["voice_danke_3"] = "Geisel: Tausend Dank.",
            ["voice_mitkommen_0"] = "Geisel: Gehen wir.", ["voice_mitkommen"] = "Geisel: Okay.", ["voice_warten_0"] = "Geisel: Schon gut.", ["voice_warten"] = "Geisel: Okay."
        };

        sealed class Line
        {
            public Label Label;
            public Fader Fader;
            public string Text;
            public float Left;
        }

        readonly List<Line> lines = new List<Line>();
        readonly Texture2D shade = Shade();

        public Captions()
        {
            name = "untertitel";
            pickingMode = PickingMode.Ignore;
            this.With("captions");
        }

        /// <summary>Was gerade zu lesen ist, das Neueste zuletzt.</summary>
        public IEnumerable<string> Shown
        {
            get { foreach (var line in lines) if (line.Left > 0f) yield return line.Label.text; }
        }

        /// <summary>null, wenn die Aufnahme keine Worte enthält.</summary>
        public static string Of(AudioClip clip) => Texts.TryGetValue(clip.name, out string own) || Texts.TryGetValue(clip.name.Substring(0, Mathf.Max(0, clip.name.LastIndexOf('_'))), out own) ? own : null;

        public void Say(AudioClip clip)
        {
            string text = Settings.Now.captions > 0 ? Of(clip) : null;
            if (text == null) return;
            // Derselbe Satz noch einmal bleibt einfach länger stehen.
            var line = lines.Find(l => l.Text == text);
            if (line == null)
            {
                if (lines.Count == Most) Drop(lines[0]);
                line = new Line { Text = text, Label = Ui.Text(text, "text captions__line") };
                line.Label.style.backgroundImage = shade;
                line.Fader = new Fader(line.Label, 0.03f, 0.12f);
                Add(line.Label);
                lines.Add(line);
            }
            line.Left = Mathf.Max(clip.length + After, Shortest);
        }

        public void Refresh(float dt)
        {
            EnableInClassList("captions--big", Settings.Now.captions == 2);
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var line = lines[i];
                line.Left -= dt;
                if (line.Left > 0f) line.Fader.Show(dt * 2f);
                line.Fader.Update(dt);
                if (line.Left < -0.8f || Settings.Now.captions == 0) Drop(line);
            }
        }

        /// <summary>Gibt das Bild hinter der Schrift frei.</summary>
        public void Release() => Object.Destroy(shade);

        /// <summary>Weicher Schatten, damit die Schrift auch auf hellem Boden zu lesen ist.</summary>
        static Texture2D Shade()
        {
            const int width = 128, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float across = Mathf.Abs((x + 0.5f) / width * 2f - 1f), up = Mathf.Abs((y + 0.5f) / height * 2f - 1f);
                    float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.3f, 1f, across)) * Mathf.SmoothStep(1f, 0.25f, Mathf.InverseLerp(0.5f, 1f, up));
                    texture.SetPixel(x, y, new Color(0.075f, 0.098f, 0.12f, 0.62f * fade));
                }
            texture.Apply();
            return texture;
        }

        void Drop(Line line)
        {
            line.Label.RemoveFromHierarchy();
            lines.Remove(line);
        }
    }
}
