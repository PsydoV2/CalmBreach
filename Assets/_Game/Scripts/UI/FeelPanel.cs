using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Regler für jeden Wert der GameFeelConfig, nach Themen sortiert. Änderungen wirken sofort.</summary>
    public sealed class FeelPanel : VisualElement
    {
        readonly GameFeelConfig config;
        readonly List<(Slider slider, FieldInfo field)> rows = new List<(Slider, FieldInfo)>();
        readonly List<(Button tab, VisualElement page)> pages = new List<(Button, VisualElement)>();
        readonly ScrollView list = new ScrollView(ScrollViewMode.Vertical);
        readonly Label status = Ui.Text("Änderungen wirken sofort", "text small soft");

        public FeelPanel(GameFeelConfig config, Action close)
        {
            this.config = config;
            name = "regler";
            this.With("feel fade");

            var closeButton = Ui.Button("Schließen", "button", close, s => s.uiBack);
            Add(Ui.Box("row").Holding(Ui.Text("Spielgefühl", "heading grow"), closeButton));
            var tabs = Ui.Box("feel__tabs");
            Add(tabs);
            Add(list.With("feel__list"));

            VisualElement page = null;
            foreach (var (field, feel, header) in GameFeelConfig.Entries())
            {
                if (header != null)
                {
                    page = new VisualElement();
                    var shown = page;
                    // Der Zusatz in Klammern steht für den Inspector, auf dem Reiter wäre er zu lang.
                    int bracket = header.IndexOf(" (", StringComparison.Ordinal);
                    var tab = Ui.Button(bracket < 0 ? header : header.Substring(0, bracket), "button feel__tab tab", () => Show(shown), s => s.uiTab);
                    pages.Add((tab, page));
                    tabs.Add(tab);
                    list.Add(page);
                }
                page.Add(MakeSlider(field, feel));
                if (!string.IsNullOrEmpty(feel.Tip)) page.Add(Ui.Text(feel.Tip, "feel__tip"));
            }

            Add(Ui.Box("feel__foot").Holding(
                Ui.Button("Speichern", "button button--main", Save, s => s.uiConfirm),
                Ui.Button("Standardwerte", "button", ResetValues), status));
            Show(pages[0].page);
        }

        /// <summary>Holt Werte, die inzwischen das Einstellungsmenü geändert hat.</summary>
        public void Refresh()
        {
            foreach (var (slider, field) in rows) slider.SetValueWithoutNotify((float)field.GetValue(config));
        }

        void Show(VisualElement wanted)
        {
            foreach (var (tab, page) in pages)
            {
                page.style.display = page == wanted ? DisplayStyle.Flex : DisplayStyle.None;
                tab.EnableInClassList("feel__tab--on", page == wanted);
            }
            list.scrollOffset = Vector2.zero;
        }

        Slider MakeSlider(FieldInfo field, FeelAttribute feel)
        {
            var slider = new Slider(feel.Label, feel.Min, feel.Max) { showInputField = true, fill = true, name = field.Name };
            slider.SetValueWithoutNotify((float)field.GetValue(config));
            slider.RegisterValueChangedCallback(change =>
            {
                float rounded = (float)Math.Round(change.newValue, 3);
                field.SetValue(config, rounded);
                slider.SetValueWithoutNotify(rounded);
                status.text = "Noch nicht gespeichert";
            });
            rows.Add((slider, field));
            return slider;
        }

        void Save()
        {
            config.Save();
            Settings.Adopt(config);
            status.text = "Gespeichert";
        }

        void ResetValues()
        {
            config.ResetToDefaults();
            Refresh();
            status.text = "Standardwerte geladen, noch nicht gespeichert";
        }
    }
}
