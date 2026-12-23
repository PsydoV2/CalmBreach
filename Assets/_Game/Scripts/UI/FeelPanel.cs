using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Regler für jeden Wert der GameFeelConfig. Änderungen wirken sofort.</summary>
    public sealed class FeelPanel : VisualElement
    {
        readonly GameFeelConfig config;
        readonly List<(Slider slider, FieldInfo field)> rows = new List<(Slider, FieldInfo)>();
        readonly Label status;

        public FeelPanel(GameFeelConfig config, Color background, Color accent)
        {
            this.config = config;
            name = "regler";
            style.position = Position.Absolute;
            style.left = style.top = 20f;
            style.bottom = 70f;
            style.width = 500f;
            style.backgroundColor = background;
            style.paddingLeft = style.paddingRight = 18f;
            style.paddingTop = style.paddingBottom = 14f;
            Round(this, 10f);

            var title = new Label("Spielgefühl");
            title.style.fontSize = 24f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            Add(title);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1f;
            scroll.style.marginTop = scroll.style.marginBottom = 8f;
            Add(scroll);

            foreach (var (field, feel, header) in GameFeelConfig.Entries())
            {
                if (header != null)
                {
                    var section = new Label(header);
                    section.style.color = accent;
                    section.style.fontSize = 16f;
                    section.style.marginTop = 12f;
                    section.style.marginBottom = 2f;
                    scroll.Add(section);
                }
                scroll.Add(MakeSlider(field, feel));
            }

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.flexShrink = 0f;
            buttons.Add(MakeButton("Speichern", Save, 150f));
            buttons.Add(MakeButton("Standardwerte", ResetValues, 170f));
            Add(buttons);

            status = new Label("Tab schließt das Panel");
            status.style.opacity = 0.7f;
            status.style.flexShrink = 0f;
            status.style.marginTop = 6f;
            Add(status);
        }

        Slider MakeSlider(FieldInfo field, FeelAttribute feel)
        {
            var slider = new Slider(feel.Label, feel.Min, feel.Max) { showInputField = true, name = field.Name, tooltip = feel.Tip };
            slider.style.marginTop = slider.style.marginBottom = 2f;
            slider.labelElement.style.minWidth = 205f;
            slider.labelElement.style.color = Color.white;
            var number = slider.Q<TextField>();
            if (number != null)
            {
                number.style.width = 62f;
                var box = number.Q(className: TextField.inputUssClassName);
                box.style.backgroundColor = new Color(1f, 1f, 1f, 0.1f);
                box.style.color = Color.white;
                box.style.borderTopWidth = box.style.borderBottomWidth = box.style.borderLeftWidth = box.style.borderRightWidth = 0f;
            }
            slider.SetValueWithoutNotify((float)field.GetValue(config));
            slider.RegisterValueChangedCallback(change =>
            {
                float rounded = (float)Math.Round(change.newValue, 3);
                field.SetValue(config, rounded);
                slider.SetValueWithoutNotify(rounded);
                status.text = "Geändert, noch nicht gespeichert";
            });
            rows.Add((slider, field));
            return slider;
        }

        void Save()
        {
            config.Save();
            status.text = "Gespeichert";
        }

        void ResetValues()
        {
            config.ResetToDefaults();
            foreach (var (slider, field) in rows) slider.SetValueWithoutNotify((float)field.GetValue(config));
            status.text = "Standardwerte geladen, noch nicht gespeichert";
        }

        public static Button MakeButton(string text, Action action, float width)
        {
            var button = new Button(action) { text = text, focusable = false };
            button.style.width = width;
            button.style.height = 38f;
            button.style.fontSize = 16f;
            button.style.color = new Color(0.1f, 0.12f, 0.15f);
            button.style.backgroundColor = new Color(0.96f, 0.72f, 0.23f);
            button.style.marginRight = 10f;
            button.style.marginBottom = 8f;
            Round(button, 6f);
            return button;
        }

        public static void Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0f;
        }

        public static void Round(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }
    }
}
