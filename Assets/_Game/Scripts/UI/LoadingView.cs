using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Das erste Bild des Spiels: ein Einsatzort im Halbdunkel, der Name, ein Hinweis und ein schmaler Balken.</summary>
    public sealed class LoadingView : VisualElement
    {
        /// <summary>Was gezeigt wird. Der Vorhang der ersten Szene übernimmt es und blendet es weich aus.</summary>
        public sealed class Content
        {
            public Texture2D Picture;
            public string Tip;
            public float Time;
        }

        public static readonly string[] Tips =
        {
            "Wer ruhig zielt und zum Aufgeben auffordert, muss oft gar nicht schießen.",
            "Draht an der Klinke? Dahinter steht eine Ladung. Geh dicht heran und trenn ihn durch.",
            "Hör hin: Geiseln rufen gedämpft um Hilfe, wenn du in der Nähe bist.",
            "Die Türkamera zeigt dir, was hinter einer Tür wartet.",
            "Am Stromkasten draußen wird es im ganzen Haus dunkel. Mit Nachtsicht bist du dann im Vorteil.",
            "Langsam ist leise. Beim Schleichen hört man dich nur aus der Nähe.",
            "An der Werkbank im Schießstand stellst du deine Ausrüstung zusammen."
        };

        const float Drift = 0.006f; // so ruhig wächst das Bild je Sekunde

        static Texture2D shade;

        readonly Content content;
        readonly VisualElement picture = Ui.Still("loading__picture"), fill = Ui.Still("loading__fill");

        public LoadingView(Content content)
        {
            this.content = content;
            name = "ladebild";
            pickingMode = PickingMode.Ignore;
            this.With("screen loading");
            picture.style.backgroundImage = content.Picture;
            var dark = Ui.Still("loading__shade");
            dark.style.backgroundImage = Shade();
            this.Holding(picture, dark, Ui.Still("loading__text").Holding(Ui.Text("CalmBreach", "title loading__title"), Ui.Text(content.Tip, "text soft loading__tip")), Ui.Still("loading__bar").Holding(fill));
            Refresh(0f, 0f);
        }

        /// <summary>Wird nach unten weich dunkler, damit der Text überall lesbar ist.</summary>
        static Texture2D Shade()
        {
            if (shade != null) return shade;
            const int steps = 128;
            shade = new Texture2D(1, steps, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < steps; i++)
            {
                float t = 1f - i / (steps - 1f);
                shade.SetPixel(0, i, new Color(0.047f, 0.063f, 0.078f, 0.85f * t * t * (3f - 2f * t)));
            }
            shade.Apply();
            return shade;
        }

        /// <summary>done: 0 bis 1.</summary>
        public void Refresh(float done, float seconds)
        {
            content.Time += seconds;
            picture.style.scale = new Scale(Vector2.one * (1f + Drift * content.Time));
            fill.style.width = Length.Percent(100f * Mathf.Clamp01(done));
        }
    }
}
