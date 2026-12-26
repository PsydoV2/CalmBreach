using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Ausrüstungswahl. Links die Plätze, in der Mitte das echte Modell mit Linien zu seinen Anbauplätzen,
    /// unten die Auswahl, rechts die Werte. Jede Änderung gilt sofort und wird gespeichert.
    /// </summary>
    public sealed class LoadoutMenu : VisualElement
    {
        static readonly (GrenadeKit kit, string title, string text)[] Kits =
        {
            (GrenadeKit.Gemischt, "Gemischt", "5 Splitter und 3 Blend. Für alles etwas dabei."),
            (GrenadeKit.Splitter, "Splittergranaten", "8 Stück. Treibt Gegner aus der Deckung."),
            (GrenadeKit.Blend, "Blendgranaten", "8 Stück. Wer hinsieht, taumelt ein paar Sekunden."),
            (GrenadeKit.Rauch, "Rauch und Blend", "4 Rauch und 4 Blend. Im Rauch verliert dich jeder."),
            (GrenadeKit.Vielseitig, "Von jedem etwas", "3 Splitter, 3 Blend und 2 Rauch.")
        };

        static readonly (SpecialKind kind, string text)[] Specials =
        {
            (SpecialKind.Türschrotflinte, "Ein Schuss aufs Schloss aus der Nähe öffnet jede Tür."),
            (SpecialKind.Ramme, "Öffnet Türen, bricht durch Trockenbau, wirft Gegner um."),
            (SpecialKind.Schild, "Links der Schild, rechts die Pistole. {Benutzen} stößt zu."),
            (SpecialKind.Sprengladung, "3 Stück. Reißt Türen auf und ein Loch in Trockenbau."),
            (SpecialKind.Granatwerfer, "Verschießt Splitter, Blend und Tränengas. {Spezialgerät} wechselt die Sorte.")
        };

        static readonly (Vest kind, string title, string text)[] Vests =
        {
            (Vest.Leicht, "Leichte Weste", "Du läufst schneller, aber Treffer schmerzen mehr."),
            (Vest.Standard, "Standardweste", "Ausgewogen zwischen Tempo und Schutz."),
            (Vest.Schwer, "Schwere Weste", "Hält ein Drittel ab, macht dich etwas langsamer.")
        };

        static readonly (Helmet kind, string title, string text)[] Helmets =
        {
            (Helmet.Nachtsicht, "Nachtsichthelm", "{Nachtsicht} klappt das Gerät vor die Augen."),
            (Helmet.Visier, "Visierhelm", "Weniger Schaden, Blendgranaten stören kaum."),
            (Helmet.Gehörschutz, "Horchhelm", "Schritte und Stimmen klingen deutlich näher.")
        };

        const int PresetTab = 5;

        readonly Arsenal arsenal;
        readonly Button[] picks = new Button[6];
        readonly VisualElement stage = Ui.Box("loadout__stage");
        readonly VisualElement places = Ui.Still("screen");
        readonly VisualElement options = Ui.Box("options");
        readonly VisualElement side = Ui.Box("loadout__side");
        readonly Callouts callouts;
        readonly StatRow[] stats;
        readonly Label note = Ui.Text("", "text small soft sound-note");

        int tab;
        AttachmentSlot place = AttachmentSlot.Visier;
        int worn = 2; // Helm, Maske, Weste
        readonly Label points = Ui.Text("", "points__count");
        string offered; // angeklickt, aber noch nicht freigeschaltet
        Label info;

        public LoadoutMenu(Arsenal arsenal, Action done)
        {
            this.arsenal = arsenal;
            name = "ausruestung";
            this.With("screen fade loadout");
            Ui.Slim(this);

            callouts = new Callouts(this);
            Add(callouts);

            var rail = Ui.Box("loadout__rail").Holding(Ui.Text("Ausrüstung", "title"), Ui.Still("points").Holding(points, Ui.Text("Punkte zum Freischalten", "text small soft")));
            for (int i = 0; i < picks.Length; i++)
            {
                int index = i;
                picks[i] = Ui.Button("", "pick", () => Show(index), s => s.uiTab);
                picks[i].name = "reiter-" + i;
                rail.Add(picks[i]);
            }
            var ready = Ui.Button("Einsatzbereit", "button button--main", done, s => s.uiConfirm);
            ready.name = "fertig";
            Add(rail.Holding(Ui.Still("grow"), ready, Ui.Still("loadout__close").Holding(new KeyCap(Act.Ausrüstung), Ui.Text("öffnet und schließt die Ausrüstung", "text small soft"))));

            Add(stage.Holding(places, options));
            Add(side);
            stats = new[]
            {
                new StatRow("Wirkung", s => s.damage / 110f, s => $"{s.damage:0} je Schuss"),
                new StatRow("Feuerrate", s => s.rate / 950f, s => $"{s.rate:0} pro Minute"),
                new StatRow("Rückstoß", s => 0.9f / (s.recoil + s.recoilSide + 0.4f), s => $"{s.recoil * 100f:0} % hoch, {s.recoilSide * 100f:0} % seitlich"),
                new StatRow("Aus der Hüfte", s => 0.3f / (s.hipSpread + s.pelletSpread * 0.25f), s => $"{s.hipSpread + s.pelletSpread:0.0}° Streuung"),
                new StatRow("Anlegen", s => 0.5f / s.aimTime, s => $"{s.aimTime * Game.I.feel.aimTime:0.00} s"),
                new StatRow("Nachladen", s => 0.7f / s.reloadTime, s => $"{s.reloadTime:0.00} s"),
                new StatRow("Magazin", s => s.magazineSize / 60f, s => $"{s.magazineSize} Schuss")
            };

            // Ziehen dreht das Modell.
            stage.RegisterCallback<PointerDownEvent>(e => stage.CapturePointer(e.pointerId));
            stage.RegisterCallback<PointerUpEvent>(e => stage.ReleasePointer(e.pointerId));
            stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (stage.HasPointerCapture(e.pointerId)) arsenal.hands.InspectSpin -= e.deltaPosition.x * 0.35f;
            });
        }

        /// <summary>Ein Namensfeld hat die Tastatur.</summary>
        public bool Typing => panel != null && panel.focusController.focusedElement is VisualElement at && (at is TextField || at.GetFirstAncestorOfType<TextField>() != null);

        public void Open()
        {
            offered = null;
            Show(tab);
        }

        public void Close()
        {
            if (Typing) panel.focusController.focusedElement.Blur();
            callouts.Disconnect();
            arsenal.Inspect(null);
        }

        // --- Aufbau ----------------------------------------------------------------

        void Show(int index)
        {
            if (index != tab) arsenal.hands.InspectSpin = 0f;
            if (index != tab) offered = null;
            tab = index;
            RefreshPicks();
            places.Clear();
            options.Clear();
            side.Clear();
            callouts.Disconnect();

            points.text = Career.Write(Career.Now.points);
            var loadout = arsenal.Loadout;
            if (tab == 0) ShowWeapon(arsenal.primary, loadout.PartsOf(arsenal.primary.data));
            else if (tab == 1) ShowWeapon(arsenal.secondary, loadout.PartsOf(arsenal.secondary.data));
            else if (tab == 2)
            {
                var hand = arsenal.grenades;
                arsenal.Inspect(hand);
                hand.Display(loadout.grenades);
                ShowCards("Granaten", "{Splitter} hält die Splittergranate bereit, {Blend} die Blendgranate, {Rauch} die Rauchgranate. Loslassen wirft.", Kits.Select(k =>
                    (k.title, k.text, k.kit == loadout.grenades, KitIcons(k.kit), (Action)(() => loadout.grenades = k.kit))).ToArray());
            }
            else if (tab == 4) ShowOutfit(loadout);
            else if (tab == PresetTab) ShowPresets(loadout);
            else
            {
                var item = arsenal.ItemIn(2);
                arsenal.Inspect(item);
                ShowCards("Spezialgerät", "Liegt auf {Spezialgerät}.", Specials.Select(s =>
                    (s.kind.ToString(), s.text, s.kind == loadout.special, new[] { arsenal.Special(s.kind).icon }, (Action)(() => loadout.special = s.kind))).ToArray());
            }
        }

        Texture2D[] KitIcons(GrenadeKit kit)
        {
            var hand = arsenal.grenades;
            var icons = new[] { hand.fragIcon, hand.flashIcon, hand.smokeIcon };
            return icons.Where((_, i) => Gear.Count(kit, (GrenadeKind)i) > 0).ToArray();
        }

        void RefreshPicks()
        {
            var loadout = arsenal.Loadout;
            var special = arsenal.ItemIn(2);
            var entries = new[]
            {
                ("Primärwaffe", arsenal.primary.label, new[] { arsenal.primary.icon }),
                ("Zweitwaffe", arsenal.secondary.label, new[] { arsenal.secondary.icon }),
                ("Granaten", Kits.First(k => k.kit == loadout.grenades).title, KitIcons(loadout.grenades)),
                ("Spezialgerät", special.label, new[] { special.icon }),
                ("Schutz", $"{loadout.helmet}, {loadout.vest}{(loadout.mask ? ", Maske" : "")}", new[] { arsenal.outfit.helmetIcons[(int)loadout.helmet], arsenal.outfit.vestIcons[(int)loadout.vest] }),
                ("Speicherplätze", "Sichern und laden", new Texture2D[0])
            };
            for (int i = 0; i < picks.Length; i++)
            {
                var (kind, title, images) = entries[i];
                picks[i].Clear();
                picks[i].EnableInClassList("pick--on", i == tab);
                picks[i].EnableInClassList("pick--flat", images.Length == 0);
                var icons = Ui.Still("pick__icons");
                foreach (var image in images) icons.Add(Ui.Icon(image, images.Length > 1 ? "pick__icon pick__icon--nade" : "pick__icon"));
                picks[i].Holding(Ui.Text(kind, "pick__kind"), Ui.Text(title, "pick__name"), icons);
            }
        }

        void ShowWeapon(Weapon weapon, List<string> names)
        {
            arsenal.Inspect(weapon);
            var data = weapon.data;
            var chosen = Loadout.Resolve(data, names);
            if (chosen.All(p => p.slot != place)) place = chosen[0].slot;

            foreach (var part in chosen)
            {
                var slot = part.slot;
                var button = Ui.Button("", "place place--" + slot.ToString().ToLowerInvariant(), () => { place = slot; Show(tab); });
                button.name = "platz-" + slot;
                button.EnableInClassList("place--on", slot == place);
                // Beim Röhrenmagazin liegt der Griff hinter dem Magazin, sonst kreuzten sich die Linien.
                if (data.shellTime > 0f && (slot == AttachmentSlot.Magazin || slot == AttachmentSlot.Griff))
                {
                    button.EnableInClassList("place--magazin", slot == AttachmentSlot.Griff);
                    button.EnableInClassList("place--griff", slot == AttachmentSlot.Magazin);
                }
                button.Holding(Ui.Text(slot.ToString(), "place__slot"), Ui.Text(part.displayName, "place__part"));
                places.Add(button);
                callouts.Connect(button, weapon.transform, weapon.view.AnchorOf(slot), slot == place);
            }

            var current = chosen.First(p => p.slot == place);
            info = Ui.Text(current.description, "text soft options__info");
            var row = Ui.Box("options__row");
            foreach (var option in data.attachments.Where(a => a.slot == place))
            {
                var button = Ui.Button("", "option", () => Take(Standard(data, option) ? "" : option.name, () => Loadout.Choose(data, names, option)), s => s.uiEquip);
                button.name = "teil-" + option.name;
                button.EnableInClassList("option--on", option == current);
                button.Holding(option.icon != null ? Ui.Icon(option.icon, "option__icon") : Ui.Text("–", "option__none"), Ui.Text(option.displayName, "option__name"));
                if (!Standard(data, option)) Lock(button, option.name);
                button.RegisterCallback<PointerEnterEvent>(_ => Preview(option.description, WeaponStats.From(data, chosen.Select(p => p.slot == option.slot ? option : p))));
                button.RegisterCallback<PointerLeaveEvent>(_ => Preview(current.description, weapon.Stats));
                row.Add(button);
            }
            // Bei vielen Tarnungen rücken die Kacheln zusammen, damit die Namen nicht mitten im Wort umbrechen.
            foreach (var tile in row.Children()) tile.EnableInClassList("option--small", row.childCount > 8);
            options.Holding(Ui.Text(place.ToString(), "heading"), info, row);

            AddWeaponChoice(weapon);
            foreach (var stat in stats)
            {
                stat.Base = weapon.Stats;
                side.Add(stat);
            }
            side.Add(note);
            if (offered == null) Preview(current.description, weapon.Stats);
            else if (data.attachments.FirstOrDefault(a => a.name == offered) is AttachmentData wish) Preview(Question(offered), WeaponStats.From(data, chosen.Select(p => p.slot == wish.slot ? wish : p)));
            else if (Guns(weapon).FirstOrDefault(g => g.data.name == offered) is Weapon gun) Preview(Question(offered), StatsOf(gun));
        }

        // --- Freischalten ------------------------------------------------------------

        /// <summary>Gehört einem das Teil, wird es angelegt. Sonst fragt der erste Klick nach, der zweite schaltet frei.</summary>
        void Take(string item, Action choose)
        {
            bool asked = offered == item;
            offered = null;
            if (Career.Owns(item)) Change(choose);
            else if (asked && Career.Buy(item))
            {
                Ui.Sound(s => s.uiConfirm);
                Change(choose);
            }
            else
            {
                offered = item;
                Show(tab);
            }
        }

        /// <summary>Womit die Waffe geliefert wird, gehört immer dazu.</summary>
        static bool Standard(WeaponData data, AttachmentData part) => data.attachments.First(a => a.slot == part.slot) == part;

        static string Question(string item)
        {
            int lacking = Career.PriceOf(item) - Career.Now.points;
            return lacking > 0 ? $"Dafür fehlen noch {Career.Write(lacking)} Punkte. Jeder Einsatz bringt welche." : $"Für {Career.Write(Career.PriceOf(item))} Punkte freischalten? Noch einmal klicken.";
        }

        void Lock(VisualElement button, string item)
        {
            if (Career.Owns(item)) return;
            button.AddToClassList("option--locked");
            button.EnableInClassList("option--offered", offered == item);
            button.Add(Ui.Text(Career.Write(Career.PriceOf(item)), "option__price"));
        }

        Weapon[] Guns(Weapon weapon) => System.Array.IndexOf(arsenal.primaries, weapon) >= 0 ? arsenal.primaries : arsenal.secondaries;

        WeaponStats StatsOf(Weapon gun) => WeaponStats.From(gun.data, Loadout.Resolve(gun.data, arsenal.Loadout.PartsOf(gun.data)));

        /// <summary>Oben rechts stehen die Waffen dieses Platzes zur Wahl. Beim Überfahren zeigen die Balken den Unterschied.</summary>
        void AddWeaponChoice(Weapon current)
        {
            bool main = tab == 0;
            side.Add(Ui.Text(main ? "Primärwaffe" : "Zweitwaffe", "heading gun__title"));
            foreach (var gun in Guns(current))
            {
                var button = Ui.Button("", "gun", () => Take(gun.data.name, () =>
                {
                    if (main) arsenal.Loadout.primary = gun.data.name;
                    else arsenal.Loadout.secondary = gun.data.name;
                }), s => s.uiEquip);
                button.name = "waffe-" + gun.data.name;
                button.EnableInClassList("option--on", gun == current);
                button.Holding(Ui.Text(gun.label, "gun__name"), Ui.Icon(gun.icon, "gun__icon"));
                Lock(button, gun.data.name);
                var candidate = StatsOf(gun);
                string before = null;
                button.RegisterCallback<PointerEnterEvent>(_ => { before = info.text; Preview(before, candidate); });
                button.RegisterCallback<PointerLeaveEvent>(_ => Preview(before, current.Stats));
                side.Add(button);
            }
        }

        static string VestName(Vest vest) => Vests[(int)vest].title;

        static readonly (bool on, string title, string text)[] Masks =
        {
            (true, "Mit Gasmaske", "{Gasmaske} setzt sie auf. Tränengas macht dir dann nichts aus."),
            (false, "Ohne Gasmaske", "Etwas leichter. Im Tränengas hustest du und siehst kaum etwas.")
        };

        /// <summary>Helm, Maske und Weste an der eigenen Figur.</summary>
        void ShowOutfit(Loadout loadout)
        {
            var outfit = arsenal.outfit;
            arsenal.Inspect(outfit);
            var spots = new[]
            {
                ("Helm", Helmets[(int)loadout.helmet].title, new Vector3(0f, 1.8f, 0f)),
                ("Maske", Masks[loadout.mask ? 0 : 1].title, Outfit.MaskAt),
                ("Weste", VestName(loadout.vest), new Vector3(0f, 1.3f, -0.15f))
            };
            for (int i = 0; i < spots.Length; i++)
            {
                int at = i;
                var (slot, part, point) = spots[i];
                var button = Ui.Button("", "place place--" + slot.ToLowerInvariant(), () => { worn = at; Show(tab); });
                button.name = "platz-" + slot;
                button.EnableInClassList("place--on", at == worn);
                button.Holding(Ui.Text(slot, "place__slot"), Ui.Text(part, "place__part"));
                places.Add(button);
                callouts.Connect(button, outfit.transform, point, at == worn);
            }
            if (worn == 1) ShowCards("Schutz", "", Masks.Select(m =>
                (m.title, m.text, m.on == loadout.mask, m.on ? new[] { outfit.maskIcon } : new Texture2D[0], (Action)(() => loadout.mask = m.on))).ToArray());
            else if (worn == 0) ShowCards("Schutz", "", Helmets.Select(h =>
                (h.title, h.text, h.kind == loadout.helmet, new[] { outfit.helmetIcons[(int)h.kind] }, (Action)(() => loadout.helmet = h.kind))).ToArray());
            else ShowCards("Schutz", "", Vests.Select(v =>
                (v.title, v.text, v.kind == loadout.vest, new[] { outfit.vestIcons[(int)v.kind] }, (Action)(() => loadout.vest = v.kind))).ToArray());
            side.RemoveAt(1);
            foreach (var (title, value, factor) in new[] { ("Lauftempo", loadout.Speed, 0.8f), ("Schaden durch Treffer", loadout.Hurt, 0.8f), ("Blendung", loadout.Dazzle, 0.8f) })
            {
                var bar = Ui.Still("stat__bar");
                bar.style.width = Length.Percent(value * factor * 100f);
                side.Add(Ui.Still("stat").Holding(Ui.Still("stat__line").Holding(Ui.Text(title, "text"), Ui.Text($"{value * 100f:0} %", "stat__change")), Ui.Still("stat__track").Holding(bar)));
            }
        }

        /// <summary>Vier benannte Plätze für ganze Ausrüstungen.</summary>
        void ShowPresets(Loadout loadout)
        {
            arsenal.Inspect(arsenal.primary);
            var row = Ui.Box("options__row");
            for (int i = 0; i < Loadout.PresetCount; i++)
            {
                var preset = loadout.PresetAt(i);
                var title = new TextField { name = "name-" + i, value = preset.name == $"Platz {i + 1}" ? Language.Of(preset.name) : preset.name, maxLength = 16, selectAllOnFocus = true }.With("preset__name");
                title.RegisterValueChangedCallback(e =>
                {
                    preset.name = e.newValue;
                    LoadoutStore.Save(loadout);
                });
                var gun = arsenal.primaries.FirstOrDefault(w => w.data.name == preset.gear.primary) ?? arsenal.primaries[0];
                var load = Ui.Button("Laden", "button button--main preset__button", () => Change(() => loadout.Take(preset.gear)), s => s.uiEquip);
                load.name = "laden-" + i;
                load.SetEnabled(preset.used);
                var save = Ui.Button(preset.used ? "Ersetzen" : "Speichern", "button preset__button", () => Change(() =>
                {
                    preset.gear.Take(loadout);
                    preset.used = true;
                }), s => s.uiConfirm);
                save.name = "sichern-" + i;
                var card = Ui.Box("option option--wide preset").Holding(title,
                    preset.used ? Ui.Icon(gun.icon, "option__icon") : Ui.Text("Leer", "option__none"),
                    Ui.Text(preset.used ? $"{gun.label}, {preset.gear.special}\n{Helmets[(int)preset.gear.helmet].title}, {VestName(preset.gear.vest)}" : "Sichert, was du gerade trägst.", "option__text"),
                    Ui.Box("preset__buttons").Holding(load, save));
                card.EnableInClassList("option--last", i == Loadout.PresetCount - 1);
                row.Add(card);
            }
            options.Add(row);
            side.Holding(Ui.Text("Speicherplätze", "heading"), Ui.Text("Ein Klick auf den Namen ändert ihn. Gesichert werden Waffen mit Anbauteilen, Granaten, Spezialgerät, Helm, Maske und Weste.", "text soft stat"));
        }

        void Preview(string description, WeaponStats candidate)
        {
            info.text = description;
            foreach (var stat in stats) stat.Show(candidate);
            note.text = candidate.suppressed ? "Schallgedämpft: leise und ohne Mündungsfeuer." : "Ungedämpft: weit zu hören.";
        }

        void ShowCards(string title, string text, (string title, string text, bool chosen, Texture2D[] icons, Action choose)[] cards)
        {
            var row = Ui.Box("options__row");
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var button = Ui.Button("", "option option--wide", () => Change(card.choose), s => s.uiEquip);
                button.name = "karte-" + card.title;
                button.EnableInClassList("option--on", card.chosen);
                button.EnableInClassList("option--last", i == cards.Length - 1);
                button.EnableInClassList("option--tight", cards.Length > 4);
                var icons = Ui.Still("row grow");
                icons.style.alignItems = Align.Stretch;
                foreach (var image in card.icons) icons.Add(Ui.Icon(image, card.icons.Length > 1 ? "option__icon pick__icon--nade" : "option__icon"));
                row.Add(button.Holding(icons, Ui.Text(card.title, "option__name"), Ui.Text(Keys.Fill(card.text), "option__text")));
            }
            options.Add(row);
            side.Holding(Ui.Text(title, "heading"), Ui.Text(Keys.Fill(text), "text soft stat"));
        }

        void Change(Action choose)
        {
            choose();
            LoadoutStore.Save(arsenal.Loadout);
            arsenal.Apply(arsenal.Loadout);
            Show(tab);
        }

        // --- Bausteine -----------------------------------------------------------

        /// <summary>Ein Wert mit Balken. Beim Überfahren eines Teils zeigt er, was sich ändern würde.</summary>
        sealed class StatRow : VisualElement
        {
            readonly Func<WeaponStats, float> level;
            readonly Func<WeaponStats, string> text;
            readonly Label value = Ui.Text("", "stat__change");
            readonly VisualElement change = Ui.Still("stat__bar"), bar = Ui.Still("stat__bar");

            public WeaponStats Base;

            public StatRow(string title, Func<WeaponStats, float> level, Func<WeaponStats, string> text)
            {
                this.level = level;
                this.text = text;
                pickingMode = PickingMode.Ignore;
                this.With("stat").Holding(Ui.Still("stat__line").Holding(Ui.Text(title, "text"), value), Ui.Still("stat__track").Holding(change, bar));
            }

            public void Show(WeaponStats candidate)
            {
                float now = Mathf.Clamp01(level(Base)), then = Mathf.Clamp01(level(candidate));
                bool better = then > now + 0.002f, worse = then < now - 0.002f;
                value.text = text(candidate);
                value.EnableInClassList("stat__change--better", better);
                value.EnableInClassList("stat__change--worse", worse);
                change.EnableInClassList("stat__bar--better", better);
                change.EnableInClassList("stat__bar--worse", worse);
                bar.style.width = Length.Percent(Mathf.Min(now, then) * 100f);
                change.style.width = Length.Percent(Mathf.Max(now, then) * 100f);
            }
        }

        /// <summary>Linien von den Schildern zu den Stellen am Modell. Sie folgen der Drehung.</summary>
        sealed class Callouts : VisualElement
        {
            readonly List<(VisualElement label, Transform item, Vector3 local, bool active)> links = new List<(VisualElement, Transform, Vector3, bool)>();
            readonly VisualElement owner;

            public Callouts(VisualElement owner)
            {
                this.owner = owner;
                pickingMode = PickingMode.Ignore;
                AddToClassList("screen");
                generateVisualContent += Draw;
                schedule.Execute(MarkDirtyRepaint).Every(0);
            }

            public void Disconnect() => links.Clear();

            public void Connect(VisualElement label, Transform item, Vector3 local, bool active) => links.Add((label, item, local, active));

            void Draw(MeshGenerationContext context)
            {
                var camera = Game.I != null ? Game.I.look.cam : null;
                if (camera == null || !Ui.IsOpen(owner)) return;
                var painter = context.painter2D;
                painter.lineCap = LineCap.Round;
                foreach (var (label, item, local, active) in links)
                {
                    var view = camera.WorldToViewportPoint(item.TransformPoint(local));
                    var end = new Vector2(view.x * contentRect.width, (1f - view.y) * contentRect.height);
                    var box = this.WorldToLocal(label.worldBound);
                    if (float.IsNaN(box.width) || box.width < 1f) continue;
                    var start = new Vector2(Mathf.Clamp(end.x, box.xMin + 18f, box.xMax - 18f), end.y > box.center.y ? box.yMax : box.yMin);
                    var color = active ? new Color(0.96f, 0.72f, 0.23f) : new Color(0.96f, 0.9f, 0.78f, 0.75f);
                    foreach (var (width, tint) in new[] { (4f, new Color(0f, 0f, 0f, 0.3f)), (1.8f, color) })
                    {
                        painter.strokeColor = tint;
                        painter.lineWidth = width;
                        painter.BeginPath();
                        painter.MoveTo(start);
                        painter.LineTo(end);
                        painter.Stroke();
                    }
                    painter.fillColor = color;
                    painter.BeginPath();
                    painter.Arc(end, 5f, 0f, 360f);
                    painter.Fill();
                }
            }
        }
    }
}
