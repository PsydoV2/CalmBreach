using UnityEngine;

namespace CalmBreach
{
    /// <summary>Verteilt die Eingaben an Bewegung, Blick und Ausrüstung und verwaltet Menüs und Mauszeiger.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerController : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerLook look;
        public Arsenal arsenal;
        public PlayerHealth health;
        public Interaction interaction;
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

        static bool MenuOpen => Game.I != null && Game.I.hud.MenuOpen;

        static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            var hud = Game.I.hud;
            if (Mission.OpenLoadout)
            {
                // Erst hier, weil alle Startroutinen dann gelaufen sind.
                Mission.OpenLoadout = false;
                hud.LoadoutOpen = true;
            }
            bool wasOpen = MenuOpen;
            ToggleMenus(hud);
            Game.I.clock.Paused = hud.PauseOpen;
            Game.I.clock.Held = MenuOpen;

            bool open = MenuOpen;
            if (open != menuWasOpen) SetCursor(!open);
            // Der Klick, der ein Menü schließt, soll nicht gleichzeitig schießen.
            if (open || wasOpen) waitForFireRelease = true;
            menuWasOpen = open;
            if (waitForFireRelease && !open && !input.Fire.IsPressed()) waitForFireRelease = false;

            var item = arsenal.Current;
            if (open)
            {
                motor.SetInput(Vector2.zero, false, false, false);
                item.SetTrigger(false, false);
                item.SetAim(false);
                look.SetLean(0f);
                arsenal.grenades.Cancel();
                interaction.SetInput(false);
                return;
            }

            if (Game.I.mission != null && Game.I.mission.Arriving)
            {
                look.AddLook(input.LookDelta);
                look.SetLean(0f);
                if (input.Goggles.WasPressedThisFrame()) Game.I.nightVision.Toggle();
                if (input.Jump.WasPressedThisFrame() || input.Fire.WasPressedThisFrame() && !waitForFireRelease) Game.I.mission.insertion.Skip();
                waitForFireRelease |= input.Fire.IsPressed();
                interaction.SetInput(false);
                return;
            }

            ReadEquipment();
            item = arsenal.Current;
            bool fire = input.Fire.IsPressed() && !waitForFireRelease;
            bool aim = input.Aim.IsPressed();
            var move = input.Move.ReadValue<Vector2>();
            bool sneak = input.Sneak.IsPressed();
            bool sprint = input.Sprint.IsPressed() && move.y > 0.1f && !aim && !fire && !sneak;

            if (input.Crouch.WasPressedThisFrame()) motor.Toggle(Stance.Geduckt);
            if (input.Prone.WasPressedThisFrame()) motor.Toggle(Stance.Liegend);

            look.AddLook(input.LookDelta);
            look.SetLean(motor.Sprinting ? 0f : input.Lean);
            motor.SetInput(move, sprint, sneak, input.Jump.WasPressedThisFrame());
            item.SetAim(aim);
            item.SetTrigger(fire, input.Fire.WasPressedThisFrame() && !waitForFireRelease);
            if (input.Goggles.WasPressedThisFrame()) Game.I.nightVision.Toggle();
            if (input.Focus.WasPressedThisFrame()) Game.I.clock.ToggleFocus();
            if (input.Reload.WasPressedThisFrame()) item.Reload();
            if (input.ResetTargets.WasPressedThisFrame()) StartOver();
        }

        void ToggleMenus(Hud hud)
        {
            if (hud.ResultOpen)
            {
                if (input.ResetTargets.WasPressedThisFrame()) StartOver();
                return;
            }
            if (input.Missions.WasPressedThisFrame() && !hud.PauseOpen && !hud.LoadoutOpen && !hud.PanelOpen) hud.MissionsOpen = !hud.MissionsOpen;
            if (hud.MissionsOpen)
            {
                if (input.Pause.WasPressedThisFrame()) hud.MissionsOpen = false;
                return;
            }
            if (input.Panel.WasPressedThisFrame() && !hud.PauseOpen && !hud.LoadoutOpen) hud.PanelOpen = !hud.PanelOpen;
            if (input.Loadout.WasPressedThisFrame() && !hud.Typing && !hud.PauseOpen && !hud.PanelOpen) hud.LoadoutOpen = !hud.LoadoutOpen;
            if (!input.Pause.WasPressedThisFrame()) return;
            if (hud.PanelOpen) hud.PanelOpen = false;
            else if (hud.LoadoutOpen) hud.LoadoutOpen = false;
            else hud.PauseOpen = !hud.PauseOpen;
        }

        void ReadEquipment()
        {
            if (input.Primary.WasPressedThisFrame()) arsenal.Select(0);
            if (input.Secondary.WasPressedThisFrame()) arsenal.Select(1);
            if (input.Special.WasPressedThisFrame()) arsenal.Select(2);
            float wheel = input.Wheel.ReadValue<float>();
            if (input.Wheel.WasPerformedThisFrame() && wheel != 0f) arsenal.Cycle(wheel > 0f ? -1 : 1);

            var grenades = arsenal.grenades;
            if (input.Frag.WasPressedThisFrame()) grenades.Prepare(GrenadeKind.Splitter);
            if (input.Flash.WasPressedThisFrame()) grenades.Prepare(GrenadeKind.Blend);
            if (input.Frag.WasReleasedThisFrame()) grenades.Throw(GrenadeKind.Splitter);
            if (input.Flash.WasReleasedThisFrame()) grenades.Throw(GrenadeKind.Blend);

            interaction.SetInput(input.Bash.IsPressed());
            if (input.Lamp.WasPressedThisFrame() && arsenal.Current.Gun != null) arsenal.Current.Gun.ToggleLight();
        }

        /// <summary>Ein Einsatz beginnt von vorn, auf dem Schießstand wird nur aufgeräumt.</summary>
        public void StartOver()
        {
            if (Game.I.mission != null) Mission.Restart();
            else ResetRange();
        }

        /// <summary>Puppen aufstellen, Türen schließen, Wände flicken, Spuren entfernen, Munition auffüllen.</summary>
        public void ResetRange()
        {
            foreach (var door in FindObjectsByType<Door>()) door.Close();
            foreach (var panel in FindObjectsByType<PerforatedPanel>()) panel.Repair();
            Game.I.fx.ClearDecals();
            foreach (var group in targetGroups) group.ResetAll();
            arsenal.Refill();
        }
    }
}
