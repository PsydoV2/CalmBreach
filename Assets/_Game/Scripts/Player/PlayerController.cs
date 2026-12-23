using UnityEngine;

namespace CalmBreach
{
    /// <summary>Verteilt die Eingaben an Bewegung, Blick und Waffe und verwaltet Pause, Regler-Panel und Mauszeiger.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerController : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerLook look;
        public Weapon weapon;
        public TargetGroup[] targetGroups;

        GameInput input;
        bool waitForFireRelease;
        bool menuWasOpen;

        void OnEnable()
        {
            input = new GameInput();
            SetCursor(true);
        }

        void OnDisable()
        {
            input.Dispose();
            SetCursor(false);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && isActiveAndEnabled && !MenuOpen) SetCursor(true);
        }

        static bool MenuOpen => Game.I != null && (Game.I.hud.PanelOpen || Game.I.hud.PauseOpen);

        static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            var hud = Game.I.hud;
            bool wasOpen = MenuOpen;

            if (input.Panel.WasPressedThisFrame() && !hud.PauseOpen) hud.PanelOpen = !hud.PanelOpen;
            if (input.Pause.WasPressedThisFrame())
            {
                if (hud.PanelOpen) hud.PanelOpen = false;
                else hud.PauseOpen = !hud.PauseOpen;
            }

            Game.I.clock.Paused = hud.PauseOpen;

            bool open = MenuOpen;
            if (open != menuWasOpen) SetCursor(!open);
            // Der Klick, der ein Menü schließt, soll nicht gleichzeitig schießen.
            if (open || wasOpen) waitForFireRelease = true;
            menuWasOpen = open;
            if (waitForFireRelease && !open && !input.Fire.IsPressed()) waitForFireRelease = false;

            if (open)
            {
                motor.SetInput(Vector2.zero, false, false);
                weapon.SetTrigger(false, false);
                look.SetLean(0f);
                return;
            }

            bool fire = input.Fire.IsPressed() && !waitForFireRelease;
            bool aim = input.Aim.IsPressed();
            var move = input.Move.ReadValue<Vector2>();
            bool sprint = input.Sprint.IsPressed() && move.y > 0.1f && !aim && !fire;

            look.AddLook(input.LookDelta);
            look.SetLean(sprint ? 0f : input.Lean);
            motor.SetInput(move, sprint, input.Jump.WasPressedThisFrame());
            weapon.SetAim(aim);
            weapon.SetTrigger(fire, input.Fire.WasPressedThisFrame() && !waitForFireRelease);
            if (input.Reload.WasPressedThisFrame()) weapon.Reload();
            if (input.ResetTargets.WasPressedThisFrame()) ResetRange();
        }

        /// <summary>Puppen aufstellen, Wände flicken, Blut und Einschüsse entfernen.</summary>
        public void ResetRange()
        {
            Game.I.fx.ClearDecals();
            foreach (var group in targetGroups) group.ResetAll();
            foreach (var panel in FindObjectsByType<PerforatedPanel>()) panel.Repair();
        }
    }
}
