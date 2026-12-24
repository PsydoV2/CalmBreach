using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Tastenliste zum Umbelegen. Ein Klick auf einen Platz wartet auf die neue Taste, Doppelbelegungen werden freundlich geklärt.</summary>
    public sealed class KeyTable : VisualElement
    {
        const string Erase = "<Keyboard>/backspace";

        readonly List<(Act act, int slot, Button button)> places = new List<(Act, int, Button)>();
        readonly List<(Act act, Button button)> resets = new List<(Act, Button)>();
        readonly Label text = Ui.Text("", "text grow");
        readonly VisualElement answers = Ui.Box("row");
        InputActionRebindingExtensions.RebindingOperation waiting;
        InputAction probe;

        /// <summary>Hinweis und Rückfrage, stehen fest unter der Liste.</summary>
        public VisualElement Message { get; } = Ui.Box("keys__message");

        public KeyTable()
        {
            Message.name = "tasten-hinweis";
            Message.Holding(text, answers);
            Add(Ui.Text("Am Gamepad teilen sich manche Aktionen einen Knopf: Ducken antippen, zum Hinlegen halten. Nachladen wird zum Benutzen, sobald etwas in Reichweite ist, und Springen an einer Tür zur Türkamera.", "text small soft keys__note"));
            string group = null;
            foreach (var entry in Keys.All)
            {
                if (entry.Group != group)
                {
                    group = entry.Group;
                    Add(Ui.Still("setting keys__head").Holding(Ui.Text(group, "controls__group setting__name"),
                        Ui.Text("Taste", "text small soft keys__place"), Ui.Text("Zweite Taste", "text small soft keys__place"), Ui.Text("Gamepad", "text small soft keys__place"), Ui.Still("keys__reset")));
                }
                var row = Ui.Box("setting").Holding(Ui.Text(entry.Name, "text setting__name"));
                var act = entry.Act;
                for (int slot = 0; slot < Keys.SlotCount; slot++)
                {
                    int at = slot;
                    var button = Ui.Button("", "button keys__place", () => Listen(act, at));
                    button.name = $"taste-{act}-{at}";
                    // Gelaufen wird am Gamepad immer mit dem Stick.
                    if (slot == Keys.PadSlot && act <= Act.Rechts) button.SetEnabled(false);
                    places.Add((act, at, button));
                    row.Add(button);
                }
                var reset = Ui.Button("Standard", "button keys__reset", () => { Keys.Reset(act); Say($"„{Keys.Of(act).Name}“ liegt wieder wie am Anfang."); }, s => s.uiConfirm);
                reset.name = "taste-standard-" + act;
                resets.Add((act, reset));
                row.Add(reset);
                Add(row);
            }
            RegisterCallback<AttachToPanelEvent>(_ => Keys.Changed += Refresh);
            RegisterCallback<DetachFromPanelEvent>(_ => { Keys.Changed -= Refresh; Cancel(); });
            Say("");
            Refresh();
        }

        public void Refresh()
        {
            foreach (var (act, slot, button) in places)
                button.text = slot == Keys.PadSlot && act <= Act.Rechts ? "Linker Stick" : Keys.NameOf(Keys.Of(act).Now[slot]);
            foreach (var (act, button) in resets) button.visible = !Keys.IsStandard(act);
        }

        public void ResetAll()
        {
            Cancel();
            Keys.ResetAll();
        }

        void Say(string message, params (string label, Action action)[] choices)
        {
            text.text = message;
            Message.style.display = message == "" ? DisplayStyle.None : DisplayStyle.Flex;
            answers.Clear();
            foreach (var (label, action) in choices)
            {
                var button = Ui.Button(label, "button keys__answer", action, s => s.uiConfirm);
                button.name = "antwort-" + label;
                button.AddToClassList("focus-first");
                answers.Add(button);
            }
        }

        void Listen(Act act, int slot)
        {
            Cancel();
            bool pad = slot == Keys.PadSlot;
            Say(pad ? $"Knopf am Gamepad für „{Keys.Of(act).Name}“ drücken. Esc bricht ab."
                : act == Act.Pause ? $"Neue Taste für „{Keys.Of(act).Name}“ drücken."
                : $"Neue Taste für „{Keys.Of(act).Name}“ drücken. Rücktaste leert den Platz, Esc bricht ab.");
            places.Find(p => p.act == act && p.slot == slot).button.text = "…";

            probe = new InputAction("Belegen", InputActionType.Button, "<Keyboard>/space");
            waiting = probe.PerformInteractiveRebinding(0).WithTimeout(8f)
                .OnApplyBinding((_, path) => Choose(act, slot, path))
                .OnComplete(_ => Stop())
                .OnCancel(_ => { Stop(); Say(""); Refresh(); });
            if (pad) waiting.WithControlsHavingToMatchPath("<Gamepad>").WithControlsExcluding("<Gamepad>/leftStick").WithControlsExcluding("<Gamepad>/rightStick");
            else waiting.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>").WithControlsExcluding("<Keyboard>/anyKey");
            if (act != Act.Pause) waiting.WithCancelingThrough("<Keyboard>/escape");
            Keys.Listening = true;
            waiting.Start();
        }

        void Stop()
        {
            Keys.Listening = false;
            waiting?.Dispose();
            probe?.Dispose();
            waiting = null;
            probe = null;
        }

        /// <summary>Hört nicht länger zu.</summary>
        public void Cancel()
        {
            if (waiting != null) waiting.Cancel();
            Say("");
        }

        void Choose(Act act, int slot, string path)
        {
            // Manche Gamepads melden die Schultertasten doppelt.
            if (slot == Keys.PadSlot && path.EndsWith("TriggerButton")) path = "<Gamepad>/" + path.Substring(path.IndexOf('/') + 1).Replace("TriggerButton", "Trigger");
            string old = Keys.Of(act).Now[slot], title = Keys.Of(act).Name;
            if (path == Erase)
            {
                // Ohne Pausentaste käme niemand mehr hierher.
                if (act != Act.Pause) Keys.Set(act, slot, "");
                Say(act != Act.Pause ? $"Der Platz bei „{title}“ ist jetzt frei." : "Die Pause braucht eine Taste.");
                Refresh();
                return;
            }
            string key = Keys.NameOf(path);
            if (!Keys.Taken(act, slot, path, out var other, out int otherSlot))
            {
                Keys.Set(act, slot, path);
                Say($"„{title}“ liegt jetzt auf {key}.");
                return;
            }

            Refresh();
            string owner = Keys.Of(other).Name;
            var both = ("Für beides", (Action)(() => { Keys.Set(act, slot, path); Say($"{key} macht jetzt beides."); }));
            var leave = ("Lassen", (Action)(() => Say("")));
            // Die Pause gibt ihre Taste nur im Tausch gegen eine andere her.
            if (other == Act.Pause && old == "") Say($"{key} liegt schon auf „{owner}“.", both, leave);
            else Say($"{key} liegt schon auf „{owner}“.", (old == "" ? "Übernehmen" : "Tauschen", () =>
            {
                Keys.Swap(act, slot, other, otherSlot);
                Say(old == "" ? $"„{title}“ liegt jetzt auf {key}." : $"Getauscht: „{owner}“ liegt jetzt auf {Keys.NameOf(old)}.");
            }), both, leave);
        }
    }
}
