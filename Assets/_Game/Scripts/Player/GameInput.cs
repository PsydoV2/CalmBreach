using UnityEngine;
using UnityEngine.InputSystem;

namespace CalmBreach
{
    /// <summary>Tastenbelegung. Alle anderen Skripte fragen nur diese Klasse.</summary>
    public sealed class GameInput : System.IDisposable
    {
        readonly InputActionMap map = new InputActionMap("Spiel");

        public readonly InputAction Move, Look, Fire, Aim, Sprint, Jump, Reload, LeanLeft, LeanRight, Crouch, Prone, Sneak;
        public readonly InputAction Primary, Secondary, Special, Wheel, Frag, Flash, Smoke, Peek, Bash, Lamp, Goggles, Focus;
        public readonly InputAction ResetTargets, Panel, Loadout, Missions, Pause;

        public GameInput()
        {
            Move = map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Look = map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            Fire = map.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            Aim = map.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            Sprint = map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            Jump = map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            Reload = map.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            LeanLeft = map.AddAction("LeanLeft", InputActionType.Button, "<Keyboard>/q");
            LeanRight = map.AddAction("LeanRight", InputActionType.Button, "<Keyboard>/e");
            Crouch = map.AddAction("Crouch", InputActionType.Button, "<Keyboard>/c");
            Crouch.AddBinding("<Keyboard>/leftCtrl");
            Prone = map.AddAction("Prone", InputActionType.Button, "<Keyboard>/x");
            Sneak = map.AddAction("Sneak", InputActionType.Button, "<Keyboard>/leftAlt");
            Primary = map.AddAction("Primary", InputActionType.Button, "<Keyboard>/1");
            Secondary = map.AddAction("Secondary", InputActionType.Button, "<Keyboard>/2");
            Special = map.AddAction("Special", InputActionType.Button, "<Keyboard>/3");
            Wheel = map.AddAction("Wheel", InputActionType.PassThrough, "<Mouse>/scroll/y");
            Frag = map.AddAction("Frag", InputActionType.Button, "<Keyboard>/g");
            Flash = map.AddAction("Flash", InputActionType.Button, "<Keyboard>/v");
            Smoke = map.AddAction("Smoke", InputActionType.Button, "<Keyboard>/h");
            Peek = map.AddAction("Peek", InputActionType.Button, "<Keyboard>/z"); // Y auf deutschen Tastaturen
            Bash = map.AddAction("Bash", InputActionType.Button, "<Keyboard>/f");
            Lamp = map.AddAction("Lamp", InputActionType.Button, "<Keyboard>/l");
            Goggles = map.AddAction("Goggles", InputActionType.Button, "<Keyboard>/n");
            Focus = map.AddAction("Focus", InputActionType.Button, "<Mouse>/middleButton");
            Focus.AddBinding("<Keyboard>/capsLock");
            ResetTargets = map.AddAction("ResetTargets", InputActionType.Button, "<Keyboard>/t");
            Panel = map.AddAction("Panel", InputActionType.Button, "<Keyboard>/tab");
            Panel.AddBinding("<Keyboard>/f1");
            Loadout = map.AddAction("Loadout", InputActionType.Button, "<Keyboard>/b");
            Missions = map.AddAction("Missions", InputActionType.Button, "<Keyboard>/m");
            Pause = map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            map.Enable();
        }

        /// <summary>-1 = links, 1 = rechts, beide Tasten zusammen heben sich auf.</summary>
        public float Lean => (LeanRight.IsPressed() ? 1f : 0f) - (LeanLeft.IsPressed() ? 1f : 0f);
        public Vector2 LookDelta => Look.ReadValue<Vector2>();

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
