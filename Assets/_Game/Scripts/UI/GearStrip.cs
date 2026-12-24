using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Unten rechts: nur die Patronenzahl, und auch die nur beim Schießen, Nachladen und Wechseln oder wenn es knapp wird.
    /// Waffen und Granaten erscheinen kurz beim Wechseln und Werfen.
    /// </summary>
    public sealed class GearStrip : VisualElement
    {
        const float AmmoTime = 2.5f, SlotTime = 1.8f;

        readonly Arsenal arsenal;
        readonly Label ammo = Ui.Text("", "gear__ammo");
        readonly Label size = Ui.Text("", "gear__size");
        readonly VisualElement[] icons = new VisualElement[Arsenal.SlotCount];
        readonly Label frags = Ui.Text("", "nade__count"), flashes = Ui.Text("", "nade__count"), smokes = Ui.Text("", "nade__count");
        readonly VisualElement fragBox, flashBox, smokeBox;
        readonly Fader number, slots;

        HeldItem shownItem, shownPrimary, shownSpecial;
        string shownKind;
        int shownAmmo = -1, shownSize = -1, shownFrags = -1, shownFlashes = -1, shownSmokes = -1;

        public bool AmmoVisible => number.Alpha > 0.5f;
        public bool SlotsVisible => slots.Alpha > 0.5f;

        public GearStrip(Arsenal arsenal)
        {
            this.arsenal = arsenal;
            pickingMode = PickingMode.Ignore;
            AddToClassList("gear");

            var row = Ui.Still("gear__slots");
            for (int i = 0; i < icons.Length; i++)
            {
                row.Add(icons[i] = Ui.Still("slot"));
                if (Arsenal.Barred(i)) icons[i].style.display = DisplayStyle.None;
            }
            fragBox = Ui.Still("nade").Holding(Ui.Icon(arsenal.grenades.fragHudIcon, "nade__icon"), frags);
            flashBox = Ui.Still("nade").Holding(Ui.Icon(arsenal.grenades.flashHudIcon, "nade__icon"), flashes);
            smokeBox = Ui.Still("nade").Holding(Ui.Icon(arsenal.grenades.smokeHudIcon, "nade__icon"), smokes);
            row.Holding(fragBox, flashBox, smokeBox);
            var count = Ui.Still("gear__count").Holding(ammo, size);
            this.Holding(row, count);
            number = new Fader(count);
            slots = new Fader(row);
        }

        /// <summary>Munition und Granaten zeigen, auch wenn sich nichts geändert hat.</summary>
        public void Show(float seconds)
        {
            number.Show(seconds);
            slots.Show(seconds);
        }

        public void Refresh(float dt)
        {
            var item = arsenal.Current;
            var gun = item.Gun;
            var special = arsenal.ItemIn(2);
            if (item != shownItem || special != shownSpecial || arsenal.primary != shownPrimary)
            {
                shownPrimary = arsenal.primary;
                shownItem = item;
                shownSpecial = special;
                shownAmmo = -1;
                for (int i = 0; i < icons.Length; i++)
                {
                    icons[i].EnableInClassList("slot--on", i == arsenal.Slot);
                    icons[i].style.backgroundImage = arsenal.ItemIn(i).hudIcon;
                }
                slots.Show(SlotTime);
            }

            // Sprengladungen zählen wie Patronen.
            // Der Werfer nennt statt der Kapazität die Art, die als Nächstes fliegt.
            var launcher = item as Launcher;
            bool counted = gun != null || item is Charge || launcher != null;
            string kind = launcher != null ? launcher.KindName : null;
            int left = gun != null ? gun.Ammo : item is Charge charge ? charge.Count : launcher != null ? launcher.Loaded(launcher.Kind) + launcher.Reserve(launcher.Kind) : 0, capacity = gun != null ? gun.Stats.magazineSize : counted ? Charge.Stock : 0;
            bool low = gun != null && left <= capacity / 5;
            if (left != shownAmmo || capacity != shownSize || kind != shownKind)
            {
                shownKind = kind;
                shownAmmo = left;
                shownSize = capacity;
                ammo.text = counted ? left.ToString() : "";
                size.text = kind ?? (counted ? "/ " + capacity : "");
                ammo.EnableInClassList("gear__ammo--low", low);
                number.Show(AmmoTime);
            }
            if (low || gun != null && gun.Reloading || launcher != null && launcher.Reloading) number.Show(AmmoTime);

            Count(frags, fragBox, arsenal.grenades.Frags, ref shownFrags);
            Count(flashes, flashBox, arsenal.grenades.Flashes, ref shownFlashes);
            Count(smokes, smokeBox, arsenal.grenades.Smokes, ref shownSmokes);
            number.Update(dt);
            slots.Update(dt);
        }

        void Count(Label label, VisualElement box, int left, ref int shown)
        {
            if (left == shown) return;
            shown = left;
            label.text = left.ToString();
            box.EnableInClassList("nade--empty", left == 0);
            slots.Show(SlotTime);
        }
    }
}
