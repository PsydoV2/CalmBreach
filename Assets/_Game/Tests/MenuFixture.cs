using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Gedachte Tastatur und gedachtes Gamepad, dazu Handgriffe für Menüs.</summary>
    public abstract class MenuFixture : PictureFixture
    {
        protected static Hud Hud => Game.I.hud;
        protected static VisualElement Root => Hud.GetComponent<UIDocument>().rootVisualElement;

        protected Keyboard Board;
        protected Gamepad Pad;
        InputSettings.BackgroundBehavior background;

        [SetUp]
        public void Plug()
        {
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            Board = InputSystem.AddDevice<Keyboard>();
            Pad = InputSystem.AddDevice<Gamepad>();
        }

        [TearDown]
        public void Unplug()
        {
            InputSystem.RemoveDevice(Board);
            InputSystem.RemoveDevice(Pad);
            InputSystem.settings.backgroundBehavior = background;
            Rumble.Stop();
            Keys.PadUsed = false;
        }

        protected static void Press(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.IsNotNull(button, name);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        protected IEnumerator Type(params Key[] keys)
        {
            InputSystem.QueueStateEvent(Board, new KeyboardState(keys));
            yield return Frames(2);
            InputSystem.QueueStateEvent(Board, new KeyboardState());
            yield return Frames(2);
        }

        protected void Hold(GamepadState state) => InputSystem.QueueStateEvent(Pad, state);

        protected static GamepadState Knob(params GamepadButton[] buttons) => buttons.Aggregate(new GamepadState(), (s, b) => s.WithButton(b));

        /// <summary>Kurz antippen.</summary>
        protected IEnumerator Tap(params GamepadButton[] buttons)
        {
            Hold(Knob(buttons));
            yield return Frames(2);
            Hold(new GamepadState());
            yield return Frames(2);
        }

        /// <summary>Vier Einsätze, der dritte ohne Geiseln und mit Zusatzzielen.</summary>
        protected static List<MissionInfo> Extend(int count)
        {
            var missions = Game.I.missions.Take(2).ToList();
            while (missions.Count < count)
            {
                var info = Object.Instantiate(missions[missions.Count % 2]);
                bool office = missions.Count % 2 == 0;
                info.displayName = office ? "Bürohaus am Kanal" : "Lagerhalle 7";
                info.scene = "Probe" + missions.Count;
                info.hostages = office ? 0 : 1;
                info.goals = office ? new[] { "Beweise sichern", "Zielperson festnehmen" } : new[] { "Bombe entschärfen" };
                missions.Add(info);
            }
            Game.I.missions = missions.ToArray();
            Hud.enabled = false;
            Hud.enabled = true;
            return missions;
        }
    }
}
