using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Kurze Bausteine für die Oberflächen. Aussehen steht in UI/Oberflaeche.uss.</summary>
    public static class Ui
    {
        static FontAsset font;

        /// <summary>Auf schmaleren Bildschirmen als 16:9 bekommt ein Menü die Klasse slim und rückt zusammen.</summary>
        public static void Slim(VisualElement screen) => screen.RegisterCallback<GeometryChangedEvent>(e => screen.EnableInClassList("slim", e.newRect.width < 1800f));

        /// <summary>
        /// Barlow liegt dem Spiel bei (Resources/Schrift), damit es auf jedem PC gleich aussieht. Fett ist der eigene Schnitt SemiBold.
        /// Alle Szenen teilen sich ein Schriftobjekt.
        /// Der klassische Textgenerator ist Absicht: Der neue von Unity 6.7 zeichnete in 11 von 40 Programmstarts riesige oder verzerrte Buchstaben.
        /// </summary>
        public static void ApplyFont(VisualElement root)
        {
            root.style.unityTextGenerator = TextGeneratorType.Standard;
            if (font == null)
            {
                font = Cut("Regular");
                font.fontWeightTable[7].regularTypeface = Cut("SemiBold"); // 7 = fett
            }
            root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        static FontAsset Cut(string style)
        {
            var cut = FontAsset.CreateFontAsset(Resources.Load<Font>("Schrift/Barlow-" + style), 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            cut.hideFlags = cut.material.hideFlags = HideFlags.HideAndDontSave;
            foreach (var atlas in cut.atlasTextures) if (atlas != null) atlas.hideFlags = HideFlags.HideAndDontSave;
            return cut;
        }

        public static T With<T>(this T element, string classes) where T : VisualElement
        {
            foreach (var part in classes.Split(' ')) element.AddToClassList(part);
            return element;
        }

        /// <summary>Hängt Kinder an und gibt das Element zurück.</summary>
        public static T Holding<T>(this T element, params VisualElement[] children) where T : VisualElement
        {
            foreach (var child in children) element.Add(child);
            return element;
        }

        public static VisualElement Box(string classes) => new VisualElement().With(classes);

        /// <summary>Nur zum Ansehen, fängt keine Mausklicks ab.</summary>
        public static VisualElement Still(string classes)
        {
            var box = Box(classes);
            box.pickingMode = PickingMode.Ignore;
            return box;
        }

        public static Label Text(string value, string classes)
        {
            var label = new Phrase { text = value, pickingMode = PickingMode.Ignore };
            return label.With(classes);
        }

        /// <summary>Schrift, die ihren deutschen Text behält und in der gewählten Sprache zeigt. Wechselt die Sprache, während sie nirgends hängt, holt sie es beim Einhängen nach.</summary>
        interface ITold { void Retell(); }

        sealed class Phrase : Label, ITold
        {
            string source;

            public Phrase() => RegisterCallback<AttachToPanelEvent>(_ => Retell());

            public override string text
            {
                get => base.text;
                set
                {
                    if (source == value) return;
                    source = value;
                    base.text = Language.Of(value);
                }
            }

            public void Retell()
            {
                string now = Language.Of(source);
                if (base.text != now) base.text = now;
            }
        }

        sealed class Press : Button, ITold
        {
            string source;

            public Press() => RegisterCallback<AttachToPanelEvent>(_ => Retell());

            public override string text
            {
                get => base.text;
                set
                {
                    if (source == value) return;
                    source = value;
                    base.text = Language.Of(value);
                }
            }

            public void Retell()
            {
                string now = Language.Of(source);
                if (base.text != now) base.text = now;
            }
        }

        /// <summary>Nach einem Wechsel der Sprache alles neu schreiben.</summary>
        public static void Retell(VisualElement root)
        {
            if (root is ITold told) told.Retell();
            for (int i = 0; i < root.hierarchy.childCount; i++) Retell(root.hierarchy[i]);
        }

        public static VisualElement Icon(Texture2D image, string classes)
        {
            var icon = Still(classes);
            icon.style.backgroundImage = image;
            return icon;
        }

        public static Label Key(string value) => Text(value, "key");

        public static Button Button(string text, string classes, Action action, Func<SoundBank, AudioClip> sound = null)
        {
            // Ohne Fokus, damit die Leertaste im Spiel keinen Knopf auslöst.
            var button = new Press { text = text, focusable = false };
            button.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
            button.clicked += () =>
            {
                Sound(sound ?? (s => s.uiClick));
                action();
            };
            button.RegisterCallback<PointerEnterEvent>(_ => Sound(s => s.uiHover));
            return button.With(classes);
        }

        public static void Sound(Func<SoundBank, AudioClip> pick) =>
            Game.I.sound.Play(pick(Game.I.sounds), Game.I.feel.volumeMechanics * 0.8f, 0.02f, null, 0f);

        /// <summary>Blendet einen Bildschirm ein oder nimmt ihn sofort weg.</summary>
        public static void Open(VisualElement screen, bool open)
        {
            screen.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) screen.schedule.Execute(() => screen.EnableInClassList("fade--in", IsOpen(screen)));
            else screen.RemoveFromClassList("fade--in");
        }

        public static bool IsOpen(VisualElement screen) => screen.style.display == DisplayStyle.Flex;
    }
}
