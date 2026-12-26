using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace CalmBreach
{
    /// <summary>Alles, was sich belegen lässt. Die Reihenfolge ist die der Liste im Menü.</summary>
    public enum Act
    {
        Vorwärts, Rückwärts, Links, Rechts, Sprinten, Schleichen, Ducken, Hinlegen, LehnenLinks, LehnenRechts, Springen,
        Schießen, Zielen, Kippen, Nachladen, Benutzen, Türkamera, Rufen, Licht, Nachtsicht, Gasmaske, Fokus,
        Primärwaffe, Zweitwaffe, Spezialgerät, NächsteWaffe, VorigeWaffe, Splitter, Blend, Rauch,
        Einsätze, Ausrüstung, Übersicht, Neustart, Pause
    }

    /// <summary>
    /// Aktuelle Belegung aller Aktionen und ihre Namen für die Anzeige. GameInput baut daraus die Eingaben, Änderungen speichert Settings.
    /// Je Aktion gibt es zwei Plätze für Tastatur und Maus und einen fürs Gamepad.
    /// </summary>
    public static class Keys
    {
        public const int PadSlot = 2, SlotCount = 3;

        public sealed class Entry
        {
            public readonly Act Act;
            public readonly string Name, Group;
            public readonly string[] Standard, Now;

            public Entry(Act act, string group, string name, string key, string second, string pad)
            {
                Act = act;
                Group = group;
                Name = name;
                Standard = new[] { Full(key), Full(second), pad == "" ? "" : "<Gamepad>/" + pad };
                Now = (string[])Standard.Clone();
            }

            static string Full(string key) => key == "" ? "" : key.StartsWith("Maus/") ? "<Mouse>/" + key.Substring(5) : "<Keyboard>/" + key;
        }

        static readonly Entry[] all =
        {
            new Entry(Act.Vorwärts, "Bewegen", "Vorwärts", "w", "", ""),
            new Entry(Act.Rückwärts, "Bewegen", "Rückwärts", "s", "", ""),
            new Entry(Act.Links, "Bewegen", "Links", "a", "", ""),
            new Entry(Act.Rechts, "Bewegen", "Rechts", "d", "", ""),
            new Entry(Act.Sprinten, "Bewegen", "Sprinten", "leftShift", "", "leftStickPress"),
            new Entry(Act.Schleichen, "Bewegen", "Schleichen", "leftAlt", "", ""),
            new Entry(Act.Ducken, "Bewegen", "Ducken", "c", "leftCtrl", "buttonEast"),
            new Entry(Act.Hinlegen, "Bewegen", "Hinlegen", "x", "", "buttonEast"),
            new Entry(Act.LehnenLinks, "Bewegen", "Nach links lehnen", "q", "", "leftShoulder"),
            new Entry(Act.LehnenRechts, "Bewegen", "Nach rechts lehnen", "e", "", "rightShoulder"),
            new Entry(Act.Springen, "Bewegen", "Springen", "space", "", "buttonSouth"),
            new Entry(Act.Schießen, "Kämpfen", "Schießen, zustoßen", "Maus/leftButton", "", "rightTrigger"),
            new Entry(Act.Zielen, "Kämpfen", "Zielen", "Maus/rightButton", "", "leftTrigger"),
            new Entry(Act.Kippen, "Kämpfen", "Waffe 45° kippen", "4", "Maus/backButton", "dpad/down"),
            new Entry(Act.Nachladen, "Kämpfen", "Nachladen", "r", "", "buttonWest"),
            new Entry(Act.Benutzen, "Kämpfen", "Türen, befreien, benutzen", "f", "", "buttonWest"),
            new Entry(Act.Türkamera, "Kämpfen", "Türkamera", "z", "", "buttonSouth"), // Y auf deutschen Tastaturen
            new Entry(Act.Rufen, "Kämpfen", "Zum Aufgeben auffordern", "5", "Maus/forwardButton", "buttonNorth"),
            new Entry(Act.Licht, "Kämpfen", "Licht und Laser", "l", "", "dpad/down"),
            new Entry(Act.Nachtsicht, "Kämpfen", "Nachtsicht", "n", "", "select"),
            new Entry(Act.Gasmaske, "Kämpfen", "Gasmaske", "j", "", ""),
            new Entry(Act.Fokus, "Kämpfen", "Fokus", "Maus/middleButton", "capsLock", "rightStickPress"),
            new Entry(Act.Primärwaffe, "Ausrüstung", "Primärwaffe", "1", "", ""),
            new Entry(Act.Zweitwaffe, "Ausrüstung", "Zweitwaffe", "2", "", ""),
            new Entry(Act.Spezialgerät, "Ausrüstung", "Spezialgerät", "3", "", ""),
            new Entry(Act.NächsteWaffe, "Ausrüstung", "Nächste Waffe", "Maus/scroll/down", "", "buttonNorth"),
            new Entry(Act.VorigeWaffe, "Ausrüstung", "Vorige Waffe", "Maus/scroll/up", "", ""),
            new Entry(Act.Splitter, "Ausrüstung", "Splittergranate", "g", "", "dpad/up"),
            new Entry(Act.Blend, "Ausrüstung", "Blendgranate", "v", "", "dpad/left"),
            new Entry(Act.Rauch, "Ausrüstung", "Rauchgranate", "h", "", "dpad/right"),
            new Entry(Act.Einsätze, "Allgemein", "Einsätze (Schießstand)", "m", "", ""),
            new Entry(Act.Ausrüstung, "Allgemein", "Ausrüstung", "b", "", ""),
            new Entry(Act.Übersicht, "Allgemein", "Einsatzübersicht", "tab", "", "select"),
            new Entry(Act.Neustart, "Allgemein", "Neu starten", "t", "", ""),
            new Entry(Act.Pause, "Allgemein", "Pause", "escape", "", "start")
        };

        // Am Gamepad teilen sich diese Paare einen Knopf: antippen oder halten, oder je nachdem, was vor dem Spieler ist.
        static readonly (Act, Act)[] Couples = { (Act.Ducken, Act.Hinlegen), (Act.Nachladen, Act.Benutzen), (Act.Springen, Act.Türkamera), (Act.Nachtsicht, Act.Übersicht), (Act.Licht, Act.Kippen), (Act.NächsteWaffe, Act.Rufen) };

        public static IReadOnlyList<Entry> All => all;
        public static Entry Of(Act act) => all[(int)act];

        /// <summary>Belegung oder zuletzt benutztes Gerät haben gewechselt, Anzeigen lesen neu.</summary>
        public static event Action Changed;
        /// <summary>Steigt mit jeder neuen Belegung.</summary>
        public static int Version { get; private set; }

        static bool padUsed;
        /// <summary>Zuletzt kam die Eingabe vom Gamepad.</summary>
        public static bool PadUsed
        {
            get => padUsed;
            set
            {
                if (padUsed == value) return;
                padUsed = value;
                Changed?.Invoke();
            }
        }

        static bool listening;
        static float quietUntil;
        /// <summary>Das Menü wartet auf eine neue Taste. Kurz danach ist noch Ruhe, damit sie nicht gleich etwas auslöst.</summary>
        public static bool Listening
        {
            get => listening || Time.unscaledTime < quietUntil;
            set
            {
                if (listening && !value) quietUntil = Time.unscaledTime + 0.25f;
                listening = value;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Changed = null;
            padUsed = listening = false;
            quietUntil = 0f;
            foreach (var entry in all) entry.Standard.CopyTo(entry.Now, 0);
        }

        // --- Ändern ------------------------------------------------------------------

        public static void Load(List<SettingsData.Binding> saved)
        {
            foreach (var entry in all) entry.Standard.CopyTo(entry.Now, 0);
            foreach (var binding in saved)
                if (Enum.TryParse(binding.act, out Act act) && binding.slot >= 0 && binding.slot < SlotCount) Of(act).Now[binding.slot] = binding.path ?? "";
            Refresh();
        }

        public static void Set(Act act, int slot, string path)
        {
            var now = Of(act).Now;
            // Dieselbe Taste zweimal an einer Aktion bringt nichts.
            for (int i = 0; i < PadSlot; i++)
                if (slot < PadSlot && i != slot && Same(now[i], path)) now[i] = "";
            now[slot] = path;
            Keep();
        }

        public static void Swap(Act a, int slotA, Act b, int slotB)
        {
            (Of(a).Now[slotA], Of(b).Now[slotB]) = (Of(b).Now[slotB], Of(a).Now[slotA]);
            Keep();
        }

        public static void Reset(Act act)
        {
            Of(act).Standard.CopyTo(Of(act).Now, 0);
            Keep();
        }

        public static void ResetAll()
        {
            foreach (var entry in all) entry.Standard.CopyTo(entry.Now, 0);
            Keep();
        }

        public static bool IsStandard(Act act) => Of(act).Now.SequenceEqual(Of(act).Standard);

        /// <summary>Wer diese Taste schon hat. Gewollte Paare am Gamepad zählen nicht.</summary>
        public static bool Taken(Act by, int slot, string path, out Act other, out int otherSlot)
        {
            foreach (var entry in all)
                for (int i = 0; i < SlotCount; i++)
                {
                    if (entry.Act == by || (i == PadSlot) != (slot == PadSlot) || !Same(entry.Now[i], path)) continue;
                    if (slot == PadSlot && Couples.Any(c => c == (by, entry.Act) || c == (entry.Act, by))) continue;
                    other = entry.Act;
                    otherSlot = i;
                    return true;
                }
            other = by;
            otherSlot = 0;
            return false;
        }

        static bool Same(string a, string b) => !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        static void Keep()
        {
            var saved = Settings.Now.keys;
            saved.Clear();
            foreach (var entry in all)
                for (int i = 0; i < SlotCount; i++)
                    if (entry.Now[i] != entry.Standard[i]) saved.Add(new SettingsData.Binding { act = entry.Act.ToString(), slot = i, path = entry.Now[i] });
            Settings.Save();
            Refresh();
        }

        static void Refresh()
        {
            Version++;
            Changed?.Invoke();
        }

        // --- Namen -------------------------------------------------------------------

        /// <summary>Kurzer Name der Taste, die gerade gilt, passend zum zuletzt benutzten Gerät.</summary>
        public static string Name(Act act)
        {
            var now = Of(act).Now;
            if (!padUsed) return NameOf(now[0] != "" ? now[0] : now[1]);
            if (now[PadSlot] != "") return NameOf(now[PadSlot]);
            return act switch
            {
                Act.Vorwärts or Act.Rückwärts or Act.Links or Act.Rechts => "Linker Stick",
                Act.Schleichen => "Stick sachte",
                Act.Primärwaffe or Act.Zweitwaffe or Act.Spezialgerät or Act.VorigeWaffe => NameOf(Of(Act.NächsteWaffe).Now[PadSlot]),
                // Alles Übrige ist vom Pausenmenü aus zu erreichen.
                _ => NameOf(Of(Act.Pause).Now[PadSlot])
            };
        }

        /// <summary>Ersetzt {Nachladen} und Ähnliches durch die aktuelle Taste.</summary>
        public static string Fill(string text) => Language.Keep(Regex.Replace(Language.Of(text), @"\{(\w+)\}", m => Enum.TryParse(m.Groups[1].Value, out Act act) ? Name(act) : m.Value));

        static readonly Dictionary<string, string> German = new Dictionary<string, string>
        {
            ["space"] = "Leertaste", ["leftShift"] = "Shift", ["rightShift"] = "Shift rechts", ["leftAlt"] = "Alt", ["rightAlt"] = "Alt Gr", ["leftCtrl"] = "Strg", ["rightCtrl"] = "Strg rechts",
            ["escape"] = "Esc", ["tab"] = "Tab", ["capsLock"] = "Feststelltaste", ["enter"] = "Eingabe", ["backspace"] = "Rücktaste", ["delete"] = "Entf", ["insert"] = "Einfg",
            ["home"] = "Pos1", ["end"] = "Ende", ["pageUp"] = "Bild auf", ["pageDown"] = "Bild ab", ["upArrow"] = "Pfeil hoch", ["downArrow"] = "Pfeil runter", ["leftArrow"] = "Pfeil links", ["rightArrow"] = "Pfeil rechts",
            ["leftMeta"] = "Windows", ["rightMeta"] = "Windows rechts", ["contextMenu"] = "Menütaste", ["numLock"] = "Num", ["scrollLock"] = "Rollen", ["pause"] = "Pause", ["numpadEnter"] = "Num Eingabe",
            ["numpadPlus"] = "Num +", ["numpadMinus"] = "Num -", ["numpadMultiply"] = "Num *", ["numpadDivide"] = "Num /", ["numpadPeriod"] = "Num ,",
            ["leftButton"] = "Maus L", ["rightButton"] = "Maus R", ["middleButton"] = "Rad drücken", ["forwardButton"] = "Maus vor", ["backButton"] = "Maus zurück", ["scroll/up"] = "Rad hoch", ["scroll/down"] = "Rad runter",
            ["dpad/up"] = "Steuerkreuz hoch", ["dpad/down"] = "Steuerkreuz runter", ["dpad/left"] = "Steuerkreuz links", ["dpad/right"] = "Steuerkreuz rechts"
        };

        static readonly Dictionary<string, (string xbox, string playstation)> Pads = new Dictionary<string, (string, string)>
        {
            ["buttonSouth"] = ("A", "Kreuz"), ["buttonEast"] = ("B", "Kreis"), ["buttonWest"] = ("X", "Quadrat"), ["buttonNorth"] = ("Y", "Dreieck"),
            ["leftShoulder"] = ("LB", "L1"), ["rightShoulder"] = ("RB", "R1"), ["leftTrigger"] = ("LT", "L2"), ["rightTrigger"] = ("RT", "R2"),
            ["leftStickPress"] = ("L3", "L3"), ["rightStickPress"] = ("R3", "R3"), ["start"] = ("Menü", "Options"), ["select"] = ("Ansicht", "Create")
        };

        public static string NameOf(string path) => Language.Keep(Language.Of(PlainName(path)));

        static string PlainName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "–";
            string key = path.Substring(path.IndexOf('/') + 1);
            if (path.StartsWith("<Gamepad>") && Pads.TryGetValue(key, out var names)) return Gamepad.current is DualShockGamepad ? names.playstation : names.xbox;
            if (German.TryGetValue(key, out string name)) return name;
            if (key.StartsWith("numpad")) return "Num " + key.Substring(6);
            // Buchstaben und Zeichen stehen so da, wie sie auf der angeschlossenen Tastatur aufgedruckt sind.
            var control = Keyboard.current != null && path.StartsWith("<Keyboard>") ? InputControlPath.TryFindControl(Keyboard.current, path) : null;
            name = control != null ? control.displayName : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            return name.Length <= 3 ? name.ToUpper() : name;
        }
    }
}
