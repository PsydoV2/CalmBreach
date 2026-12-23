using UnityEngine;
using UnityEngine.InputSystem;

namespace CalmBreach
{
    /// <summary>Tastenbelegung. Alle anderen Skripte fragen nur diese Klasse.</summary>
    public sealed class GameInput : System.IDisposable
    {
        readonly InputActionMap map = new InputActionMap("Spiel");

        public readonly InputAction Move, Look, Fire, Aim, Sprint, Jump, Reload, ResetTargets, Panel, Pause;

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
            ResetTargets = map.AddAction("ResetTargets", InputActionType.Button, "<Keyboard>/t");
            Panel = map.AddAction("Panel", InputActionType.Button, "<Keyboard>/tab");
            Panel.AddBinding("<Keyboard>/f1");
            Pause = map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            map.Enable();
        }

        public Vector2 LookDelta => Look.ReadValue<Vector2>();

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
