using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Setzt die gewählte Ausrüstung zusammen und wechselt zwischen Gewehr, Pistole und Spezialgerät.</summary>
    [DefaultExecutionOrder(-85)]
    public sealed class Arsenal : MonoBehaviour
    {
        public const int SlotCount = 3;

        public Weapon primary;
        public Weapon secondary;
        public Weapon shotgun;
        public Ram ram;
        public Shield shield;
        public GrenadeHand grenades;
        public HandMotion hands;

        int slot;
        HeldItem shown;
        HeldItem inspected;

        public Loadout Loadout { get; private set; }
        public int Slot => slot;
        /// <summary>Der gewählte Gegenstand. Während des Wechsels ist er noch nicht in der Hand.</summary>
        public HeldItem Current => ItemIn(slot);
        public bool Switching => shown != Current;
        /// <summary>Aus welcher Höhe gezielt wird, liest PlayerLook hier ab.</summary>
        public float AimBlend => shown != null ? shown.AimBlend : 0f;
        public float Zoom => shown != null ? shown.Zoom : 1f;
        public float SpeedFactor => Current.SpeedFactor;

        void Start()
        {
            foreach (var item in new HeldItem[] { primary, secondary, shotgun, ram, shield, grenades }) item.Show(false);
            Apply(LoadoutStore.Load());
        }

        public HeldItem ItemIn(int index) => index switch
        {
            0 => primary,
            1 => secondary,
            _ => Special(Loadout.special)
        };

        public HeldItem Special(SpecialKind kind) => kind switch { SpecialKind.Ramme => ram, SpecialKind.Schild => shield, _ => shotgun };

        /// <summary>Übernimmt eine Auswahl. Magazine und Granaten sind danach voll.</summary>
        public void Apply(Loadout loadout)
        {
            Loadout = loadout;
            primary.Configure(Loadout.Resolve(primary.data, loadout.primaryParts));
            secondary.Configure(Loadout.Resolve(secondary.data, loadout.secondaryParts));
            shotgun.Configure(new List<AttachmentData>());
            Refill();
            if (inspected == null) Swap();
        }

        public void Refill()
        {
            primary.Refill();
            secondary.Refill();
            shotgun.Refill();
            grenades.Refill(Loadout.Frags, Loadout.Flashes);
        }

        public void Select(int index)
        {
            if (index == slot || grenades.Busy) return;
            if (!Switching) Game.I.sound.Play(Game.I.sounds.gearSwitch, Game.I.feel.volumeMechanics * 0.7f, 0.06f);
            slot = index;
        }

        public void Cycle(int step) => Select((slot + step + SlotCount) % SlotCount);

        /// <summary>Zeigt einen Gegenstand groß im Menü. null beendet die Ansicht.</summary>
        public void Inspect(HeldItem item)
        {
            if (inspected != null) inspected.Show(false);
            if (shown != null) shown.Show(false);
            shown = null;
            inspected = item;
            hands.Inspecting = item != null;
            if (item == null)
            {
                hands.Drop = 1f;
                Swap();
                return;
            }
            item.Ready = false;
            item.Show(true);
        }

        void Swap()
        {
            if (shown != null) shown.Show(false);
            shown = Current;
            shown.Ready = false;
            shown.Show(true);
        }

        void Update()
        {
            if (inspected != null) return;

            bool down = Switching || grenades.Busy;
            float half = Mathf.Max(0.02f, Game.I.feel.swapTime * 0.5f);
            hands.Drop = Mathf.MoveTowards(hands.Drop, down ? 1f : 0f, Game.I.clock.PlayerDelta / half);
            if (Switching && hands.Drop >= 1f) Swap();
            // Schon kurz vor dem Ende bereit, damit der erste Schuss nicht hängt.
            shown.Ready = !Switching && !grenades.Busy && hands.Drop < 0.3f;
        }
    }
}
