using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Ausrüstungswahl: links die Auswahl, rechts dreht sich der gewählte Gegenstand. Jede Änderung gilt sofort und wird gespeichert.</summary>
    public sealed class LoadoutMenu : VisualElement
    {
        static readonly string[] TabNames = { "Primärwaffe", "Zweitwaffe", "Granaten", "Spezial" };

        static readonly (GrenadeKit kit, string title, string text)[] Kits =
        {
            (GrenadeKit.Gemischt, "Gemischt", "2 Splitter, 1 Blend. Für alles etwas dabei."),
            (GrenadeKit.Splitter, "Splittergranaten", "3 Stück. Wirft um, reißt Türen und Trockenbau auf."),
            (GrenadeKit.Blend, "Blendgranaten", "3 Stück. Wer hinsieht, taumelt für ein paar Sekunden.")
        };

        static readonly (SpecialKind kind, string title, string text)[] Specials =
        {
            (SpecialKind.Türschrotflinte, "Türschrotflinte", "Ein Schuss aufs Schloss aus der Nähe öffnet jede Tür."),
            (SpecialKind.Ramme, "Ramme", "Ein Stoß öffnet Türen, bricht durch Trockenbau und wirft Gegner um."),
            (SpecialKind.Schild, "Schild", "Links der Schild, rechts die Pistole. F stößt mit dem Schild zu.")
        };

        readonly Arsenal arsenal;
        readonly Color accent;
        readonly Color text;
        readonly VisualElement content;
        readonly List<Button> tabs = new List<Button>();
        int tab;

        public LoadoutMenu(Arsenal arsenal, Color background, Color accent, Color text, Action done)
        {
            this.arsenal = arsenal;
            this.accent = accent;
            this.text = text;
            name = "ausruestung";
            FeelPanel.Fill(this);

            var panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = panel.style.top = panel.style.bottom = 40f;
            panel.style.width = 800f;
            panel.style.backgroundColor = background;
            panel.style.paddingLeft = panel.style.paddingRight = 32f;
            panel.style.paddingTop = panel.style.paddingBottom = 26f;
            FeelPanel.Round(panel, 12f);
            Add(panel);

            var title = Text("Ausrüstung", 34f);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 14f;
            panel.Add(title);

            var bar = Row();
            for (int i = 0; i < TabNames.Length; i++)
            {
                int index = i;
                var button = FeelPanel.MakeButton(TabNames[i], () => { Click(); Show(index); }, 172f);
                button.name = "reiter-" + i;
                tabs.Add(button);
                bar.Add(button);
            }
            panel.Add(bar);

            content = new VisualElement();
            content.style.flexGrow = 1f;
            content.style.marginTop = 10f;
            panel.Add(content);

            var foot = Row();
            foot.style.alignItems = Align.Center;
            foot.style.marginTop = 10f;
            var go = FeelPanel.MakeButton("Einsatzbereit", () => { Click(); done(); }, 220f);
            go.name = "fertig";
            go.style.height = 48f;
            go.style.fontSize = 19f;
            foot.Add(go);
            var hint = Text("Mit B jederzeit wieder öffnen", 15f);
            hint.style.opacity = 0.7f;
            hint.style.marginLeft = 10f;
            foot.Add(hint);
            panel.Add(foot);
        }

        public void Open() => Show(tab);

        public void Close() => arsenal.Inspect(null);

        void Show(int index)
        {
            tab = index;
            for (int i = 0; i < tabs.Count; i++) Mark(tabs[i], i == tab);
            content.Clear();

            var loadout = arsenal.Loadout;
            if (tab == 0) ShowWeapon(arsenal.primary, loadout.primaryParts);
            else if (tab == 1) ShowWeapon(arsenal.secondary, loadout.secondaryParts);
            else if (tab == 2)
            {
                arsenal.Inspect(arsenal.grenades);
                arsenal.grenades.Display(loadout.grenades);
                foreach (var (kit, title, info) in Kits)
                    content.Add(Card(title, info, kit == loadout.grenades, () => loadout.grenades = kit));
            }
            else
            {
                arsenal.Inspect(arsenal.ItemIn(2));
                foreach (var (kind, title, info) in Specials)
                    content.Add(Card(title, info, kind == loadout.special, () => loadout.special = kind));
            }
        }

        void ShowWeapon(Weapon weapon, List<string> names)
        {
            arsenal.Inspect(weapon);
            var data = weapon.data;
            var heading = Text(data.displayName, 24f);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            content.Add(heading);

            var chosen = Loadout.Resolve(data, names);
            foreach (var part in chosen)
            {
                var label = Text(part.slot.ToString(), 15f);
                label.style.color = accent;
                label.style.marginTop = 7f;
                content.Add(label);

                var row = Row();
                row.style.marginTop = 2f;
                foreach (var option in data.attachments.Where(a => a.slot == part.slot))
                {
                    var button = FeelPanel.MakeButton(option.displayName, () => Change(() => Loadout.Choose(data, names, option)), 172f);
                    button.name = "teil-" + option.name;
                    button.style.fontSize = 15f;
                    button.style.marginBottom = 2f;
                    Mark(button, option == part);
                    row.Add(button);
                }
                content.Add(row);
                var info = Text(part.description, 14f);
                info.style.opacity = 0.7f;
                content.Add(info);
            }

            var stats = weapon.Stats;
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            content.Add(spacer);
            content.Add(Bar("Kontrolle", 0.5f / stats.recoil, $"{stats.recoil * 100f:0} % Rückstoß"));
            content.Add(Bar("Aus der Hüfte", 0.3f / stats.hipSpread, $"{stats.hipSpread:0.0}° Streuung"));
            content.Add(Bar("Anlegen", 0.5f / stats.aimTime, $"{stats.aimTime * Game.I.feel.aimTime:0.00} s"));
            content.Add(Bar("Nachladen", 0.7f / stats.reloadTime, $"{stats.reloadTime:0.00} s"));
            content.Add(Bar("Magazin", stats.magazineSize / 50f, $"{stats.magazineSize} Schuss"));
        }

        void Change(Action choose)
        {
            Click();
            choose();
            LoadoutStore.Save(arsenal.Loadout);
            arsenal.Apply(arsenal.Loadout);
            Show(tab);
        }

        // --- Bausteine -----------------------------------------------------------

        static void Click() => Game.I.sound.Play(Game.I.sounds.menuClick, Game.I.feel.volumeMechanics, 0.02f);

        Label Text(string value, float size)
        {
            var label = new Label(value);
            label.style.fontSize = size;
            label.style.color = text;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexShrink = 0f;
            return row;
        }

        void Mark(Button button, bool chosen)
        {
            button.style.backgroundColor = chosen ? accent : new Color(1f, 1f, 1f, 0.12f);
            button.style.color = chosen ? new Color(0.06f, 0.07f, 0.09f) : text;
            button.style.unityFontStyleAndWeight = chosen ? FontStyle.Bold : FontStyle.Normal;
        }

        Button Card(string title, string info, bool chosen, Action choose)
        {
            var card = FeelPanel.MakeButton("", () => Change(choose), 730f);
            card.name = "karte-" + title;
            card.style.height = 104f;
            card.style.marginTop = 10f;
            card.style.paddingLeft = 20f;
            card.style.alignItems = Align.FlexStart;
            card.style.justifyContent = Justify.Center;
            Mark(card, chosen);
            var ink = chosen ? new Color(0.1f, 0.12f, 0.15f) : text;
            foreach (var (value, size) in new[] { (title, 22f), (info, 16f) })
            {
                var label = Text(value, size);
                label.style.color = ink;
                label.pickingMode = PickingMode.Ignore;
                card.Add(label);
            }
            return card;
        }

        VisualElement Bar(string title, float fill, string value)
        {
            var row = Row();
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 4f;
            var label = Text(title, 15f);
            label.style.width = 140f;
            row.Add(label);

            var track = new VisualElement();
            track.style.width = 380f;
            track.style.height = 8f;
            track.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f);
            FeelPanel.Round(track, 4f);
            var level = new VisualElement();
            level.style.height = 8f;
            level.style.width = Length.Percent(Mathf.Clamp01(fill) * 100f);
            level.style.backgroundColor = accent;
            FeelPanel.Round(level, 4f);
            track.Add(level);
            row.Add(track);

            var number = Text(value, 15f);
            number.style.marginLeft = 16f;
            row.Add(number);
            return row;
        }
    }
}
