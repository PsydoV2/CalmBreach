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

        const float HoldForProne = 0.4f, HoldForOverview = 0.3f, HoldForCant = 0.3f, HoldForRestart = 0.8f, HoldForCall = 0.3f;

        GameInput input;
        readonly StickLook stick = new StickLook();
        float viewHeld = -1f; // ebenso Nachtsicht und Übersicht
        float lampHeld = -1f; // und Licht und Kippen
        bool canted;
        float crouchHeld = -1f; // Ducken und Hinlegen auf demselben Knopf: läuft, solange er gedrückt ist
        bool crouchLater, rise;
        float restartHeld, nextHeld = -1f;
        readonly Callout callout = new Callout();
        /// <summary>Rufe des Spielers.</summary>
        public Callout Callout => callout;
        bool waitForFireRelease;
        bool menuWasOpen;

        void OnEnable()
        {
            interaction.Shout = callout.Call;
            input = new GameInput();
            SetCursor(true);
        }

        void OnDisable()
        {
            input.Dispose();
            Rumble.Stop();
            SetCursor(false);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!isActiveAndEnabled || MenuOpen || Passage.Busy || Game.I == null) return;
            if (focused) SetCursor(true);
            // Wer das Fenster wechselt, findet das Spiel danach angehalten vor.
            else Game.I.hud.PauseOpen = true;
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
            if (input.Stale)
            {
                input.Dispose();
                input = new GameInput();
            }
            GameInput.Watch();
            if (Passage.Busy)
            {
                Rest(false);
                return;
            }
            Rumble.Update(Time.unscaledDeltaTime);
            if (Mission.OpenLoadout)
            {
                // Erst hier, weil alle Startroutinen dann gelaufen sind.
                Mission.OpenLoadout = false;
                hud.LoadoutOpen = true;
            }
            if (Tutorial.OpenMissions)
            {
                Tutorial.OpenMissions = false;
                hud.MissionsOpen = true;
            }
            bool wasOpen = MenuOpen;
            if (!Keys.Listening) ToggleMenus(hud);
            hud.Navigate(input);
            Game.I.clock.Paused = hud.PauseOpen || hud.SettingsOpen || hud.AboutOpen || hud.CareerOpen;
            Game.I.clock.Held = MenuOpen;

            bool open = MenuOpen;
            if (open != menuWasOpen) SetCursor(!open);
            if (open) Cursor.visible = !Keys.PadUsed;
            // Der Klick, der ein Menü schließt, soll nicht gleichzeitig schießen.
            if (open || wasOpen) waitForFireRelease = true;
            menuWasOpen = open;
            if (waitForFireRelease && !open && !input.Fire.IsPressed()) waitForFireRelease = false;

            var item = arsenal.Current;
            // Auch im Bild des Schließens noch nichts tun, sonst springt der Knopf, der "Weiter" gedrückt hat.
            if (open || wasOpen)
            {
                Rest(true);
                return;
            }

            if (Game.I.mission != null && Game.I.mission.Arriving)
            {
                TurnHead(1f);
                look.SetLean(0f);
                ReadView();
                if (input.Jump.WasPressedThisFrame() || input.Fire.WasPressedThisFrame() && !waitForFireRelease) Game.I.mission.insertion.Skip();
                waitForFireRelease |= input.Fire.IsPressed();
                interaction.SetInput(false);
                return;
            }

            input.Read();
            if (interaction.doorCamera.Drive(input.Peek.IsPressed(), input.LookDelta, stick.Step(input.Stick, 1f, Time.unscaledDeltaTime)))
            {
                motor.SetInput(Vector2.zero, false, false, false);
                look.SetLean(0f);
                item.SetAim(false);
                item.SetTrigger(false, false);
                interaction.SetInput(false);
                ReadView();
                return;
            }

            ReadEquipment();
            item = arsenal.Current;
            bool fire = input.Fire.IsPressed() && !waitForFireRelease;
            bool aim = input.Aiming;
            var move = input.Walk;
            bool sneak = input.Sneaking;
            bool sprint = input.Sprinting && move.y > 0.1f && !aim && !fire && !sneak;
            ReadStance();
            // Vor einer geschlossenen Tür gehört der gemeinsame Knopf der Türkamera.
            bool jump = input.Jump.WasPressedThisFrame() && !(GameInput.Doubles(input.Jump, input.Peek) && interaction.Door != null && !interaction.Door.Open);

            TurnHead(Keys.PadUsed ? StickLook.Drag(look.cam.transform) : 1f);
            look.SetLean(motor.Sprinting ? 0f : input.Lean);
            motor.SetInput(move, sprint, sneak, jump);
            item.SetAim(aim);
            item.SetCant(canted);
            item.SetTrigger(fire, input.Fire.WasPressedThisFrame() && !waitForFireRelease);
            ReadView();
            if (input.Focus.WasPressedThisFrame()) Game.I.clock.ToggleFocus();
            // Ebenso geht Benutzen dem Nachladen vor, wenn beides auf einem Knopf liegt und etwas in Reichweite ist.
            if (input.Reload.WasPressedThisFrame() && !(GameInput.Doubles(input.Reload, input.Bash) && (interaction.Hint != null || item == arsenal.shield))) item.Reload();
            ReadRestart();
        }

        /// <summary>Lässt alles los.</summary>
        void Rest(bool cancel)
        {
            input.Release();
            stick.Stop();
            crouchHeld = viewHeld = lampHeld = nextHeld = -1f;
            Game.I.hud.Restarting = restartHeld = 0f;
            motor.SetInput(Vector2.zero, false, false, false);
            arsenal.Current.SetTrigger(false, false);
            arsenal.Current.SetAim(false);
            look.SetLean(0f);
            if (cancel) arsenal.grenades.Cancel();
            interaction.SetInput(false);
        }

        /// <summary>Auf dem Schießstand räumt ein Tippen auf. Im Einsatz geht dabei viel verloren, dort muss man halten.</summary>
        void ReadRestart()
        {
            var mission = Game.I.mission;
            if (mission != null && mission.Training) return;
            if (mission == null)
            {
                if (input.ResetTargets.WasPressedThisFrame()) StartOver();
                return;
            }
            restartHeld = input.ResetTargets.IsPressed() ? restartHeld + Time.unscaledDeltaTime : 0f;
            Game.I.hud.Restarting = restartHeld / HoldForRestart;
            if (restartHeld < HoldForRestart) return;
            if (mission.Homeward) mission.Finish();
            else StartOver();
        }

        void TurnHead(float drag)
        {
            look.AddLook(input.LookDelta);
            look.AddTurn(stick.Step(input.Stick, drag, Time.unscaledDeltaTime));
        }

        /// <summary>Nachtsicht und Einsatzübersicht. Am Gamepad teilen sie sich einen Knopf: antippen oder halten.</summary>
        void ReadView()
        {
            var mission = Game.I.mission;
            if (input.Goggles.WasPressedThisFrame())
            {
                if (mission != null && GameInput.Doubles(input.Goggles, input.Overview)) viewHeld = 0f;
                else Game.I.nightVision.Toggle();
            }
            if (viewHeld >= 0f)
            {
                viewHeld += Time.unscaledDeltaTime;
                if (input.Goggles.IsPressed())
                {
                    if (viewHeld >= HoldForOverview) Game.I.hud.ShowOverview(false);
                    return;
                }
                if (viewHeld < HoldForOverview) Game.I.nightVision.Toggle();
                viewHeld = -1f;
            }
            else if (input.Overview.IsPressed()) Game.I.hud.ShowOverview(input.Overview.WasPressedThisFrame());
        }

        void ReadStance()
        {
            if (input.Crouch.WasPressedThisFrame())
            {
                rise = false;
                if (GameInput.Doubles(input.Crouch, input.Prone))
                {
                    // Antippen duckt, halten legt hin. Aufgestanden wird erst beim Loslassen, falls es doch hinlegen werden soll.
                    crouchHeld = 0f;
                    crouchLater = motor.Stance != Stance.Stehend;
                    if (!crouchLater) motor.TrySetStance(Stance.Geduckt);
                }
                else if (Settings.Now.crouchHold) motor.TrySetStance(Stance.Geduckt);
                else motor.Toggle(Stance.Geduckt);
            }
            else if (input.Prone.WasPressedThisFrame()) motor.Toggle(Stance.Liegend);

            if (crouchHeld >= 0f)
            {
                crouchHeld += Time.unscaledDeltaTime;
                if (input.Crouch.IsPressed())
                {
                    if (crouchHeld < HoldForProne) return;
                    motor.TrySetStance(Stance.Liegend);
                }
                else if (crouchLater) motor.Toggle(Stance.Geduckt);
                crouchHeld = -1f;
            }
            else if (Settings.Now.crouchHold)
            {
                // Unter einem Tisch geht es erst wieder hoch, wenn Platz ist.
                rise |= input.Crouch.WasReleasedThisFrame();
                if (rise && (motor.Stance != Stance.Geduckt || motor.TrySetStance(Stance.Stehend))) rise = false;
            }
        }

        void ToggleMenus(Hud hud)
        {
            bool back = input.Pause.WasPressedThisFrame() || MenuOpen && input.Back.WasPressedThisFrame();
            if (hud.ResultOpen)
            {
                if (input.ResetTargets.WasPressedThisFrame()) StartOver();
                return;
            }
            if (hud.SettingsOpen)
            {
                if (back) hud.SettingsOpen = false;
                return;
            }
            if (hud.AboutOpen)
            {
                if (back) hud.AboutOpen = false;
                return;
            }
            if (hud.CareerOpen)
            {
                if (back) hud.CareerOpen = false;
                return;
            }
            var mission = Game.I.mission;
            bool training = mission != null && mission.Training;
            if (training && mission.tutorial.Over && input.Missions.WasPressedThisFrame() && !MenuOpen) Tutorial.Leave(true);
            if (input.Missions.WasPressedThisFrame() && !hud.PauseOpen && !hud.LoadoutOpen) hud.MissionsOpen = !hud.MissionsOpen;
            if (hud.MissionsOpen)
            {
                if (back) hud.MissionsOpen = false;
                return;
            }
            if (input.Loadout.WasPressedThisFrame() && !training && !hud.Typing && !hud.PauseOpen)
            {
                if (!hud.LoadoutOpen && !hud.MayEquip) hud.Tell("Ausrüsten geht nur vor dem Aufbruch.");
                else hud.LoadoutOpen = !hud.LoadoutOpen;
            }
            if (!back) return;
            if (hud.LoadoutOpen) hud.LoadoutOpen = false;
            else if (!hud.Unask()) hud.PauseOpen = !hud.PauseOpen;
        }

        void ReadEquipment()
        {
            if (input.Primary.WasPressedThisFrame()) arsenal.Select(0);
            if (input.Secondary.WasPressedThisFrame()) arsenal.Select(1);
            if (input.Special.WasPressedThisFrame()) arsenal.Select(2);
            ReadCall();
            if (input.PreviousWeapon.WasPressedThisFrame()) arsenal.Cycle(-1);

            var grenades = arsenal.grenades;
            if (input.Frag.WasPressedThisFrame()) grenades.Prepare(GrenadeKind.Splitter);
            if (input.Flash.WasPressedThisFrame()) grenades.Prepare(GrenadeKind.Blend);
            if (input.Smoke.WasPressedThisFrame()) grenades.Prepare(GrenadeKind.Rauch);
            if (input.Smoke.WasReleasedThisFrame()) grenades.Throw(GrenadeKind.Rauch);
            if (input.Frag.WasReleasedThisFrame()) grenades.Throw(GrenadeKind.Splitter);
            if (input.Flash.WasReleasedThisFrame()) grenades.Throw(GrenadeKind.Blend);

            if (input.Mask.WasPressedThisFrame()) Game.I.gasMask.Toggle();
            interaction.SetInput(input.Bash.IsPressed());
            ReadTilt();
        }

        /// <summary>Nächste Waffe und Rufen. Am Gamepad teilen sie sich einen Knopf: antippen oder halten.</summary>
        void ReadCall()
        {
            if (input.NextWeapon.WasPressedThisFrame())
            {
                if (GameInput.Doubles(input.NextWeapon, input.Call)) nextHeld = 0f;
                else arsenal.Cycle(1);
            }
            else if (input.Call.WasPressedThisFrame()) callout.Call();
            if (nextHeld < 0f) return;
            nextHeld += Time.unscaledDeltaTime;
            if (input.NextWeapon.IsPressed())
            {
                if (nextHeld < HoldForCall) return;
                callout.Call();
            }
            else arsenal.Cycle(1);
            nextHeld = -1f;
        }

        /// <summary>Licht und Kippen. Am Gamepad teilen sie sich einen Knopf: antippen oder halten.</summary>
        void ReadTilt()
        {
            if (input.Cant.WasPressedThisFrame())
            {
                if (GameInput.Doubles(input.Cant, input.Lamp)) lampHeld = 0f;
                else canted = !canted;
            }
            else if (input.Lamp.WasPressedThisFrame()) ToggleLamp();
            if (lampHeld < 0f) return;
            lampHeld += Time.unscaledDeltaTime;
            if (input.Cant.IsPressed())
            {
                if (lampHeld < HoldForCant) return;
                canted = !canted;
            }
            else ToggleLamp();
            lampHeld = -1f;
        }

        void ToggleLamp()
        {
            if (arsenal.Current.Gun != null) arsenal.Current.Gun.ToggleLight();
        }

        /// <summary>Ein Einsatz beginnt von vorn, auf dem Schießstand wird nur aufgeräumt.</summary>
        public void StartOver()
        {
            if (Game.I.mission != null)
            {
                Game.I.mission.GiveUp();
                Mission.Restart();
            }
            else ResetRange();
        }

        /// <summary>Puppen aufstellen, Türen schließen, Wände flicken, Spuren und Rauch entfernen, Munition auffüllen.</summary>
        public void ResetRange()
        {
            foreach (var door in FindObjectsByType<Door>()) door.Close();
            foreach (var panel in FindObjectsByType<PerforatedPanel>()) panel.Repair();
            Smashable.RestoreAll();
            foreach (var deco in FindObjectsByType<Breakable>()) deco.Restore();
            Game.I.fx.ClearDecals();
            Game.I.fx.Rubble.Clear();
            SmokeCloud.ClearAll();
            foreach (var group in targetGroups) group.ResetAll();
            arsenal.Refill();
        }
    }
}
