using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Unten rechts: Waffe in der Hand mit Munition, darunter die drei Plätze und die Granaten.</summary>
    public sealed class GearStrip : VisualElement
    {
        readonly Arsenal arsenal;
        readonly Color text, accent;
        readonly Label itemName = Ui.Text("", "gear__name");
        readonly Label mode = Ui.Text("", "gear__mode");
        readonly Label ammo = Ui.Text("", "gear__ammo");
        readonly Label size = Ui.Text("", "gear__size");
        readonly RoundsGauge rounds = new RoundsGauge();
        readonly VisualElement[] slots = new VisualElement[Arsenal.SlotCount];
        readonly VisualElement[] icons = new VisualElement[Arsenal.SlotCount];
        readonly Nade frag, flash;

        HeldItem shownItem, shownPrimary, shownSpecial;
        int shownAmmo = -1, shownSize = -1;

        sealed class Nade
        {
            public readonly VisualElement Root;
            readonly Label count = Ui.Text("", "nade__count");
            int shown = -1;

            public Nade(Texture2D icon, string key) =>
                Root = Ui.Still("nade").Holding(Ui.Icon(icon, "nade__icon"), count, Ui.Text(key, "nade__key"));

            public void Set(int left)
            {
                if (left == shown) return;
                shown = left;
                count.text = left.ToString();
                Root.EnableInClassList("nade--empty", left == 0);
            }
        }

        public GearStrip(Arsenal arsenal, Color text, Color accent)
        {
            this.arsenal = arsenal;
            this.text = text;
            this.accent = accent;
            pickingMode = PickingMode.Ignore;
            AddToClassList("gear");

            var number = Ui.Still("row").Holding(ammo, size);
            number.style.alignItems = Align.FlexEnd;
            Add(Ui.Still("gear__top").Holding(Ui.Still("").Holding(itemName, mode), number));
            Add(rounds);

            var row = Ui.Still("gear__slots");
            for (int i = 0; i < slots.Length; i++)
            {
                icons[i] = Ui.Still("slot__icon");
                slots[i] = Ui.Still("slot").Holding(icons[i], Ui.Text((i + 1).ToString(), "slot__key"));
                row.Add(slots[i]);
            }
            frag = new Nade(arsenal.grenades.fragHudIcon, "G");
            flash = new Nade(arsenal.grenades.flashHudIcon, "V");
            Add(row.Holding(frag.Root, flash.Root));
        }

        public void Refresh()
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
                itemName.text = item.label;
                mode.text = item.hint;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i].EnableInClassList("slot--on", i == arsenal.Slot);
                    icons[i].style.backgroundImage = arsenal.ItemIn(i).hudIcon;
                }
            }

            int left = gun != null ? gun.Ammo : 0, capacity = gun != null ? gun.Stats.magazineSize : 0;
            if (left != shownAmmo || capacity != shownSize)
            {
                shownAmmo = left;
                shownSize = capacity;
                bool low = left <= capacity / 5;
                ammo.text = gun != null ? left.ToString() : "";
                size.text = gun != null ? "/ " + capacity : "";
                ammo.EnableInClassList("gear__ammo--low", low);
                rounds.Set(left, capacity, low ? accent : text);
            }
            frag.Set(arsenal.grenades.Frags);
            flash.Set(arsenal.grenades.Flashes);
        }
    }
}
