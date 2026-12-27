using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Einstellungen in Reitern: Ton, Bild, Steuerung, Gamepad und Tasten. Alles wirkt sofort und wird kurz darauf gespeichert.
    /// Lautstärken und Empfindlichkeiten sind dieselben Werte wie im Reglerfenster (GameFeelConfig).
    /// </summary>
    public sealed class SettingsMenu : VisualElement
    {
        static readonly int[] FrameRates = { 60, 75, 90, 120, 144, 165, 240, -1 };

        sealed class Page
        {
            public string Title;
            public Button Tab;
            public VisualElement Rows = new VisualElement();
            public Action Refresh = () => { }, Reset = () => { };
        }

        readonly GameFeelConfig feel, fresh;
        readonly List<Page> pages = new List<Page>();
        readonly VisualElement rail = Ui.Box("pause__menu");
        readonly Label heading = Ui.Text("", "heading");
        readonly ScrollView list = new ScrollView(ScrollViewMode.Vertical);
        readonly Label status = Ui.Text("", "text small soft");
        readonly KeyTable keys = new KeyTable();
        readonly IVisualElementScheduledItem saving, window;
        List<Vector2Int> sizes;
        Page page;

        static SettingsData Now => Settings.Now;

        public SettingsMenu(GameFeelConfig feel, Action close)
        {
            this.feel = feel;
            fresh = ScriptableObject.CreateInstance<GameFeelConfig>();
            fresh.hideFlags = HideFlags.HideAndDontSave;
            RegisterCallback<DetachFromPanelEvent>(_ => UnityEngine.Object.DestroyImmediate(fresh));
            name = "einstellungen-menue";
            this.With("screen fade pause");
            saving = schedule.Execute(Save);
            saving.Pause();
            window = schedule.Execute(() => Screenwork.ApplyWindow(Now));
            window.Pause();

            rail.Add(Ui.Text("Einstellungen", "title"));
            BuildSound(Begin("ton", "Ton"));
            BuildPicture(Begin("bild", "Bild"));
            BuildControls(Begin("steuerung", "Steuerung"));
            BuildPad(Begin("gamepad", "Gamepad"));
            var table = Begin("tasten", "Tasten");
            table.Rows.Add(keys);
            table.Refresh += keys.Refresh;
            table.Reset += keys.ResetAll;
            var back = Ui.Button("Zurück", "pause__item", close, s => s.uiBack);
            back.name = "einstellungen-zurueck";
            rail.Holding(Ui.Still("grow"), back);

            var standard = Ui.Button("Standard wiederherstellen", "button", ResetPage, s => s.uiConfirm);
            standard.name = "standard";
            Add(rail);
            Add(Ui.Box("settings").Holding(heading, list.With("settings__list"), keys.Message, Ui.Box("settings__foot").Holding(standard, status)));
            foreach (var p in pages) list.Add(p.Rows);
            Show(pages[0]);
        }

        // --- Seiten --------------------------------------------------------------------

        void BuildSound(Page p)
        {
            Tuned(p, nameof(GameFeelConfig.volumeMaster), "Gesamt", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeMusic), "Musik", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeShot), "Schüsse", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeSteps), "Schritte", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeMechanics), "Mechanik", Percent, "Nachladen, Türen, Ausrüstung, Einschläge und Menüs");
            Tuned(p, nameof(GameFeelConfig.volumeFeedback), "Treffertöne", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeVoices), "Stimmen", Percent);
            Tuned(p, nameof(GameFeelConfig.volumeAmbience), "Umgebung", Percent, "Vögel, Grillen, Wind, Regen und Gebälk");
            Choice(p, "untertitel", "Untertitel", () => Now.captions, i => Now.captions = i, 1, "Aus", "Normal", "Groß");
            Note(p, () => "Zeigt, was Gegner und Geiseln rufen, solange man sie hören kann.");
        }

        void BuildPicture(Page p)
        {
            Choice(p, "sprache", "Sprache / Language", () => (int)Language.Now, i => { if (i >= 0) Settings.Speak((Tongue)i); }, -1, "Deutsch", "English");
            Choice(p, "fenster", "Anzeige", () => Now.fullscreen ? 0 : 1, i => { Now.fullscreen = i == 0; ChangeWindow(); }, 0, "Vollbild", "Fenster");
            sizes = Screenwork.Sizes();
            Stepper(p, "aufloesung", "Auflösung", () => sizes.Count,
                () => Mathf.Max(0, sizes.IndexOf(new Vector2Int(Now.width, Now.height))),
                i => { Now.width = sizes[i].x; Now.height = sizes[i].y; ChangeWindow(); }, () => 0,
                i => i > 0 ? $"{sizes[i].x} × {sizes[i].y}" : Now.fullscreen ? "Wie der Monitor" : "Automatisch");
            Choice(p, "qualitaet", "Qualität", () => (int)Now.quality, i => { Now.quality = (Quality)i; Screenwork.Apply(Now); }, (int)Quality.Hoch, Enum.GetNames(typeof(Quality)));
            Note(p, () => Screenwork.Describe(Now.quality));
            Choice(p, "abgleich", "Bildabgleich", () => Now.vSync ? 0 : 1, i => { Now.vSync = i == 0; Screenwork.Apply(Now); }, 0, "An", "Aus");
            var rate = Stepper(p, "bildrate", "Höchste Bildrate", () => FrameRates.Length, () => Mathf.Max(0, Array.IndexOf(FrameRates, Now.frameRate)),
                i => { Now.frameRate = FrameRates[i]; Screenwork.Apply(Now); }, () => Array.IndexOf(FrameRates, 240), i => FrameRates[i] < 0 ? "Unbegrenzt" : $"{FrameRates[i]} Bilder/s");
            p.Refresh += () => rate.SetEnabled(!Now.vSync);
            Note(p, () => Now.vSync ? "Jedes Bild kommt im Takt des Monitors, das läuft am ruhigsten." : "Ohne Abgleich reagiert die Maus etwas direkter, dafür kann das Bild reißen.");
            Tuned(p, nameof(GameFeelConfig.fovHip), "Sichtfeld", v => $"{v:0}°", "", 1f);
            Number(p, "wackeln", "Kamerawackeln", 0f, 1.5f, () => Now.shake, v => Now.shake = v, 1f, OffOrPercent, 0.05f, "Bei Schüssen und Druckwellen");
            Number(p, "kopfbewegung", "Kopfbewegung", 0f, 1.5f, () => Now.headMotion, v => Now.headMotion = v, 1f, OffOrPercent, 0.05f, "Beim Gehen und Landen. Aus hilft, wenn dir beim Spielen schwindlig wird");
            Number(p, "unschaerfe", "Bewegungsunschärfe", 0f, 1f, () => Now.motionBlur, v => { Now.motionBlur = v; Screenwork.Apply(Now); }, 0.35f, OffOrPercent, 0.05f, "Schnelle Drehungen wirken weicher. Aus zeigt jedes Bild ganz scharf");
            Choice(p, "fadenkreuz", "Fadenkreuz", () => (int)Now.crosshair, i => Now.crosshair = (Crosshair)i, (int)Crosshair.Punkt, Enum.GetNames(typeof(Crosshair)));
            Number(p, "anzeigen", "Größe der Anzeigen", 0.8f, 1.5f, () => Now.hudSize, v => Now.hudSize = v, 1f, Percent, 0.05f);
            Tuned(p, nameof(GameFeelConfig.bloodAmount), "Blut", v => v < 0.001f ? "aus" : Percent(v), "", 0.25f);
            Number(p, "helligkeit", "Helligkeit", -1f, 1f, () => Now.brightness, v => { Now.brightness = v; Screenwork.Apply(Now); }, 0f, v => v == 0f ? "normal" : $"{v * 100f:+0;-0} %", 0.05f);
        }

        void BuildControls(Page p)
        {
            Tuned(p, nameof(GameFeelConfig.mouseSensitivity), "Mausempfindlichkeit", v => $"{v:0.00}");
            Tuned(p, nameof(GameFeelConfig.aimSensitivity), "Beim Zielen", Percent, "Anteil der normalen Empfindlichkeit, gilt auch am Gamepad");
            Tuned(p, nameof(GameFeelConfig.lookSmoothing), "Blick glätten", v => v < 0.001f ? "aus" : $"{v * 1000f:0} ms", "Größer dreht weicher, aus folgt der Maus sofort", 0.005f);
            Choice(p, "umkehren", "Hoch und runter", () => Now.invertY ? 1 : 0, i => Now.invertY = i == 1, 0, "Normal", "Umgekehrt");
            Hold(p, "zielen", "Zielen", () => Now.aimToggle, v => Now.aimToggle = v, false);
            Hold(p, "ducken", "Ducken", () => !Now.crouchHold, v => Now.crouchHold = !v, true);
            Hold(p, "schleichen", "Schleichen", () => Now.sneakToggle, v => Now.sneakToggle = v, false);
            Hold(p, "sprinten", "Sprinten", () => Now.sprintToggle, v => Now.sprintToggle = v, false);
            Hold(p, "lehnen", "Lehnen", () => Now.leanToggle, v => Now.leanToggle = v, false);
        }

        void BuildPad(Page p)
        {
            Number(p, "stick", "Empfindlichkeit", 0.3f, 2.5f, () => Now.padSensitivity, v => Now.padSensitivity = v, 1f, Percent, 0.05f);
            Number(p, "totzone", "Totzone der Sticks", 0.02f, 0.35f, () => Now.padDeadzone, v => { Now.padDeadzone = v; Screenwork.Apply(Now); }, 0.12f, Percent, 0.01f, "Größer stellen, wenn sich der Blick von allein bewegt");
            Choice(p, "zielhilfe", "Zielhilfe", () => Now.aimHelp ? 0 : 1, i => Now.aimHelp = i == 0, 0, "An", "Aus");
            Note(p, () => "Über Gegnern dreht der Blick etwas langsamer. Er wird nie von selbst gezogen.");
            Choice(p, "vibration", "Vibration", () => Now.rumble ? 0 : 1, i =>
            {
                Now.rumble = i == 0;
                Rumble.Pulse(0.2f, 0.2f, 0.12f);
            }, 0, "An", "Aus");
            Note(p, () => "Leicht bei Schüssen und Treffern.");
            Note(p, () => "Den linken Stick sachte drücken schleicht. Hoch und runter umkehren steht unter Steuerung, die Knöpfe stehen unter Tasten.");
        }

        // --- Bausteine -----------------------------------------------------------------

        Page Begin(string id, string title)
        {
            var p = new Page { Title = title };
            p.Tab = Ui.Button(title, "pause__item tab", () => Show(p), s => s.uiTab);
            p.Tab.name = "einstellung-" + id;
            rail.Add(p.Tab);
            pages.Add(p);
            return p;
        }

        static string Percent(float value) => $"{value * 100f:0} %";
        static string OffOrPercent(float value) => value < 0.001f ? "aus" : Percent(value);

        static VisualElement Row(Page p, string title, string tip = "")
        {
            var row = Ui.Box("setting").Holding(Ui.Text(title, "text setting__name"));
            p.Rows.Add(row);
            if (tip != "") p.Rows.Add(Ui.Text(tip, "text small soft setting__tip"));
            return row;
        }

        static void Note(Page p, Func<string> text)
        {
            var label = Ui.Text("", "text small soft setting__tip");
            p.Rows.Add(label);
            p.Refresh += () => label.text = text();
        }

        /// <summary>Ein Wert der GameFeelConfig mit dem Bereich, der dort am Feld steht.</summary>
        void Tuned(Page p, string field, string title, Func<float, string> text, string tip = "", float step = 0.01f)
        {
            var info = typeof(GameFeelConfig).GetField(field);
            var range = info.GetCustomAttribute<FeelAttribute>();
            Number(p, field, title, range.Min, range.Max, () => (float)info.GetValue(feel), v => Settings.Tune(info, v), (float)info.GetValue(fresh), text, step, tip);
        }

        void Number(Page p, string id, string title, float min, float max, Func<float> get, Action<float> set, float standard, Func<float, string> text, float step = 0.01f, string tip = "")
        {
            // Ohne Beschriftung am Regler selbst: Die steht links in der Zeile. Ohne Fokus, damit die Pfeiltasten nur MenuFocus gehören.
            var slider = new Slider(min, max) { name = "regler-" + id, fill = true, focusable = false };
            var value = Ui.Text("", "setting__value");
            slider.RegisterValueChangedCallback(change =>
            {
                float rounded = Mathf.Clamp((float)Math.Round(Math.Round(change.newValue / step) * step, 4), min, max);
                set(rounded);
                slider.SetValueWithoutNotify(rounded);
                value.text = text(rounded);
                Keep();
            });
            p.Refresh += () =>
            {
                slider.SetValueWithoutNotify(get());
                value.text = text(get());
            };
            p.Reset += () => set(standard);
            Row(p, title, tip).Holding(slider.With("setting__slider"), value);
        }

        void Choice(Page p, string id, string title, Func<int> get, Action<int> set, int standard, params string[] options)
        {
            var row = Row(p, title);
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                buttons[i] = Ui.Button(options[i], "button setting__option", () => { set(index); Keep(); p.Refresh(); });
                buttons[i].name = $"wahl-{id}-{i}";
                row.Add(buttons[i]);
            }
            p.Refresh += () => { for (int i = 0; i < buttons.Length; i++) buttons[i].EnableInClassList("setting__option--on", i == get()); };
            p.Reset += () => set(standard);
        }

        void Hold(Page p, string id, string title, Func<bool> toggles, Action<bool> set, bool standard) =>
            Choice(p, id, title, () => toggles() ? 1 : 0, i => set(i == 1), standard ? 1 : 0, "Halten", "Umschalten");

        VisualElement Stepper(Page p, string id, string title, Func<int> count, Func<int> get, Action<int> set, Func<int> standard, Func<int, string> text)
        {
            var row = Row(p, title);
            var value = Ui.Text("", "text setting__step-value");
            Button Arrow(string sign, int step)
            {
                var button = Ui.Button(sign, "button setting__step", () =>
                {
                    set(Mathf.Clamp(get() + step, 0, count() - 1));
                    Keep();
                    p.Refresh();
                });
                button.name = $"wahl-{id}{(step < 0 ? "-weniger" : "-mehr")}";
                return button;
            }
            row.Holding(Arrow("‹", -1), value, Arrow("›", 1));
            p.Refresh += () => value.text = text(get());
            p.Reset += () => set(standard());
            return row;
        }

        // --- Ablauf --------------------------------------------------------------------

        /// <summary>Beim Öffnen stehen hier auch Werte, die inzwischen das Reglerfenster geändert hat.</summary>
        public void Open()
        {
            sizes = Screenwork.Sizes();
            status.text = "";
            Show(page);
        }

        public void Close()
        {
            keys.Cancel();
            if (saving.isActive) Save();
        }

        void Show(Page wanted)
        {
            keys.Cancel();
            page = wanted;
            heading.text = wanted.Title;
            foreach (var p in pages)
            {
                p.Rows.style.display = p == wanted ? DisplayStyle.Flex : DisplayStyle.None;
                p.Tab.EnableInClassList("pause__item--on", p == wanted);
            }
            list.scrollOffset = Vector2.zero;
            wanted.Refresh();
        }

        void ResetPage()
        {
            page.Reset();
            Screenwork.Apply(Now);
            page.Refresh();
            Keep();
            status.text = "Standard gilt wieder";
        }

        /// <summary>Erst wenn die Auswahl kurz steht, sonst schaltet der Monitor bei jedem Schritt um.</summary>
        void ChangeWindow() => window.ExecuteLater(600);

        /// <summary>Beim Ziehen eines Reglers wird nicht jedes Bild geschrieben.</summary>
        void Keep()
        {
            status.text = "";
            saving.ExecuteLater(250);
        }

        void Save()
        {
            saving.Pause();
            Settings.Save();
        }
    }
}
