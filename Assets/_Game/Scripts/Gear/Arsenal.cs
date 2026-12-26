using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Setzt die gewählte Ausrüstung zusammen und wechselt zwischen Gewehr, Pistole und Spezialgerät.</summary>
    [DefaultExecutionOrder(-85)]
    public sealed class Arsenal : MonoBehaviour
    {
        public const int SlotCount = 3;

        [Tooltip("Zur Wahl stehende Primärwaffen, die erste ist Standard")] public Weapon[] primaries;
        [Tooltip("Zweitwaffen, die erste ist Standard und gehört auch zum Schild")] public Weapon[] secondaries;
        public Weapon shotgun;
        public Ram ram;
        public Shield shield;
        public Charge charge;
        public Launcher launcher;
        public GrenadeHand grenades;
        public Outfit outfit;
        public HandMotion hands;

        /// <summary>Die Ausrüstung wurde gerade übernommen.</summary>
        public static event System.Action<Arsenal> Changed;

        Weapon picked, pickedSecond;
        int slot;
        HeldItem shown;
        HeldItem inspected;

        public Loadout Loadout { get; private set; }
        public Weapon primary => picked != null ? picked : primaries[0];
        public Weapon secondary => pickedSecond != null ? pickedSecond : secondaries[0];
        public int Slot => slot;
        /// <summary>Der gewählte Gegenstand. Während des Wechsels ist er noch nicht in der Hand.</summary>
        public HeldItem Current => ItemIn(slot);
        public bool Switching => shown != Current;
        /// <summary>Beide Hände sind belegt, nichts ist zu sehen.</summary>
        public bool Stowed { get; set; }
        /// <summary>Wie Stowed, aber die Waffe senkt sich weich.</summary>
        public bool Lowered { get; set; }
        /// <summary>Aus welcher Höhe gezielt wird, liest PlayerLook hier ab.</summary>
        public float AimBlend => shown != null ? shown.AimBlend : 0f;
        public float Zoom => shown != null ? shown.Zoom : 1f;
        public float SpeedFactor => Current.SpeedFactor * Loadout.Speed * Game.I.gasMask.Pace;

        void Start()
        {
            if (Barred(0)) slot = 1;
            foreach (var gun in primaries.Concat(secondaries)) gun.Show(false);
            foreach (var item in new HeldItem[] { shotgun, ram, shield, charge, launcher, grenades, outfit }) item.Show(false);
            var mission = Game.I.mission;
            Apply(mission != null && mission.Training ? Tutorial.Kit() : LoadoutStore.Load());
        }

        public HeldItem ItemIn(int index) => index switch
        {
            0 => primary,
            1 => secondary,
            _ => Special(Loadout.special)
        };

        public HeldItem Special(SpecialKind kind) => kind switch { SpecialKind.Ramme => ram, SpecialKind.Schild => shield, SpecialKind.Sprengladung => charge, SpecialKind.Granatwerfer => launcher, _ => shotgun };

        /// <summary>Übernimmt eine Auswahl. Magazine und Granaten sind danach voll.</summary>
        public void Apply(Loadout loadout)
        {
            Loadout = loadout;
            picked = System.Array.Find(primaries, w => w.data.name == loadout.primary);
            primary.Configure(Loadout.Resolve(primary.data, loadout.PartsOf(primary.data)));
            pickedSecond = System.Array.Find(secondaries, w => w.data.name == loadout.secondary);
            secondary.Configure(Loadout.Resolve(secondary.data, loadout.PartsOf(secondary.data)));
            // Am Schild steckt immer die Pistole, der Revolver bräuchte zum Laden beide Hände.
            if (secondary != secondaries[0]) secondaries[0].Configure(Loadout.Resolve(secondaries[0].data, loadout.PartsOf(secondaries[0].data)));
            shotgun.Configure(new List<AttachmentData>());
            outfit.Wear(loadout.vest, loadout.helmet, loadout.mask);
            Game.I.sound.KeenEars = loadout.helmet == Helmet.Gehörschutz;
            Refill();
            if (inspected == null) Swap();
            Changed?.Invoke(this);
        }

        public void Refill()
        {
            primary.Refill();
            foreach (var gun in secondaries) gun.Refill();
            shotgun.Refill();
            charge.Refill();
            launcher.Refill(Daily.Ruled(Rule.OhneGranaten));
            if (Daily.Ruled(Rule.OhneGranaten)) grenades.Refill(0, 0, 0);
            else grenades.Refill(Loadout.Frags, Loadout.Flashes, Loadout.Smokes);
        }

        /// <summary>Die Regel des Tages lässt diesen Platz nicht zu.</summary>
        public static bool Barred(int index) => index == 0 && Daily.Ruled(Rule.NurZweitwaffe);

        public void Select(int index)
        {
            if (grenades.Busy || Barred(index)) return;
            if (index == slot)
            {
                // Noch einmal dieselbe Taste wechselt beim Werfer die Munition.
                if (Current == launcher && !Switching) launcher.Choose(1, true);
                return;
            }
            if (!Switching) Game.I.sound.Play(Game.I.sounds.gearSwitch, Game.I.feel.volumeMechanics * 0.7f, 0.06f);
            slot = index;
        }

        /// <summary>Weiter zur nächsten Waffe. Beim Werfer kommen zuerst seine Munitionsarten an die Reihe.</summary>
        public void Cycle(int step)
        {
            if (Current == launcher && !Switching && !grenades.Busy && launcher.Choose(step, false)) return;
            int next = (slot + step + SlotCount) % SlotCount;
            Select(Barred(next) ? (next + step + SlotCount) % SlotCount : next);
        }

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

            bool down = Switching || grenades.Busy || Stowed || Lowered;
            if (Stowed) hands.Drop = 1f;
            float half = Mathf.Max(0.02f, Game.I.feel.swapTime * 0.5f);
            hands.Drop = Mathf.MoveTowards(hands.Drop, down ? 1f : 0f, Game.I.clock.PlayerDelta / half);
            if (Switching && hands.Drop >= 1f) Swap();
            bool wasReady = shown.Ready;
            // Schon kurz vor dem Ende bereit, damit der erste Schuss nicht hängt.
            shown.Ready = !Switching && !grenades.Busy && !Lowered && hands.Drop < 0.3f;
            if (shown.Ready && !wasReady) hands.Nudge(new Vector3(0f, 0.014f, 0.006f), new Vector3(-2.2f, 0.8f, -1.6f)); // rastet in der Hand ein
            bool away = Stowed || Lowered && hands.Drop >= 1f;
            if (shown.gameObject.activeSelf == away) shown.Show(!away);
        }
    }
}
