using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CalmBreach
{
    /// <summary>Eingaben des Spielers mit der Belegung aus Keys. Alle anderen Skripte fragen nur diese Klasse.</summary>
    public sealed class GameInput : System.IDisposable
    {
        const float GentleIn = 0.5f, GentleOut = 0.6f; // so weit gedrückt schleicht der Stick

        readonly InputActionMap map = new InputActionMap("Spiel");
        readonly InputActionMap menu = new InputActionMap("Menü");
        readonly int version = Keys.Version;

        public readonly InputAction Move, Look, Turn, Fire, Aim, Cant, Sprint, Jump, Reload, LeanLeft, LeanRight, Crouch, Prone, Sneak;
        public readonly InputAction Primary, Secondary, Special, NextWeapon, PreviousWeapon, Frag, Flash, Smoke, Peek, Call, Bash, Lamp, Goggles, Mask, Focus;
        public readonly InputAction ResetTargets, Overview, Loadout, Missions, Pause;
        /// <summary>Nur in Menüs, fest belegt.</summary>
        public readonly InputAction Navigate, Submit, Back, TabLeft, TabRight;

        readonly Latch aiming = new Latch(), sneaking = new Latch(), sprinting = new Latch();
        float leaned;
        bool gentle;

        /// <summary>Eine Taste, die je nach Einstellung gehalten oder umgeschaltet wird.</summary>
        sealed class Latch
        {
            bool on, sticky;

            public bool Read(InputAction key, bool toggle)
            {
                if (key.WasPressedThisFrame())
                {
                    on = !(sticky && on);
                    sticky = toggle;
                }
                else if (!sticky) on = key.IsPressed();
                return on;
            }

            public void Clear() => on = sticky = false;
        }

        public GameInput()
        {
            Move = map.AddAction("Move", InputActionType.Value);
            for (int slot = 0; slot < Keys.PadSlot; slot++)
                Move.AddCompositeBinding("2DVector")
                    .With("Up", Path(Act.Vorwärts, slot)).With("Down", Path(Act.Rückwärts, slot))
                    .With("Left", Path(Act.Links, slot)).With("Right", Path(Act.Rechts, slot));
            Move.AddBinding("<Gamepad>/leftStick");
            Look = map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            Turn = map.AddAction("Turn", InputActionType.Value, "<Gamepad>/rightStick");
            Fire = Button("Fire", Act.Schießen);
            Aim = Button("Aim", Act.Zielen);
            Cant = Button("Cant", Act.Kippen);
            Sprint = Button("Sprint", Act.Sprinten);
            Jump = Button("Jump", Act.Springen);
            Reload = Button("Reload", Act.Nachladen);
            LeanLeft = Button("LeanLeft", Act.LehnenLinks);
            LeanRight = Button("LeanRight", Act.LehnenRechts);
            Crouch = Button("Crouch", Act.Ducken);
            Prone = Button("Prone", Act.Hinlegen);
            Sneak = Button("Sneak", Act.Schleichen);
            Primary = Button("Primary", Act.Primärwaffe);
            Secondary = Button("Secondary", Act.Zweitwaffe);
            Special = Button("Special", Act.Spezialgerät);
            NextWeapon = Button("NextWeapon", Act.NächsteWaffe);
            PreviousWeapon = Button("PreviousWeapon", Act.VorigeWaffe);
            Frag = Button("Frag", Act.Splitter);
            Flash = Button("Flash", Act.Blend);
            Smoke = Button("Smoke", Act.Rauch);
            Peek = Button("Peek", Act.Türkamera);
            Call = Button("Call", Act.Rufen);
            Bash = Button("Bash", Act.Benutzen);
            Lamp = Button("Lamp", Act.Licht);
            Goggles = Button("Goggles", Act.Nachtsicht);
            Mask = Button("Mask", Act.Gasmaske);
            Focus = Button("Focus", Act.Fokus);
            ResetTargets = Button("ResetTargets", Act.Neustart);
            Overview = Button("Overview", Act.Übersicht);
            Loadout = Button("Loadout", Act.Ausrüstung);
            Missions = Button("Missions", Act.Einsätze);
            Pause = Button("Pause", Act.Pause);
            map.Enable();

            Navigate = menu.AddAction("Navigate", InputActionType.Value);
            Navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Navigate.AddBinding("<Gamepad>/dpad");
            Navigate.AddBinding("<Gamepad>/leftStick");
            Submit = menu.AddAction("Submit", InputActionType.Button, "<Gamepad>/buttonSouth");
            Submit.AddBinding("<Keyboard>/enter");
            Back = menu.AddAction("Back", InputActionType.Button, "<Gamepad>/buttonEast");
            TabLeft = menu.AddAction("TabLeft", InputActionType.Button, "<Gamepad>/leftShoulder");
            TabRight = menu.AddAction("TabRight", InputActionType.Button, "<Gamepad>/rightShoulder");
            menu.Enable();
        }

        static string Path(Act act, int slot) => Keys.Of(act).Now[slot];

        InputAction Button(string name, Act act)
        {
            var action = map.AddAction(name, InputActionType.Button);
            for (int slot = 0; slot < Keys.SlotCount; slot++)
                if (Path(act, slot) != "") action.AddBinding(Path(act, slot));
            return action;
        }

        /// <summary>Die Belegung wurde seitdem geändert, es braucht eine neue Instanz.</summary>
        public bool Stale => version != Keys.Version;

        /// <summary>-1 = links, 1 = rechts, beide Tasten zusammen heben sich auf.</summary>
        public float Lean { get; private set; }
        public bool Aiming { get; private set; }
        public bool Sneaking { get; private set; }
        public bool Sprinting { get; private set; }
        /// <summary>Gehrichtung. Ein sachte gedrückter Stick schleicht, darüber geht es ins normale Tempo.</summary>
        public Vector2 Walk { get; private set; }

        public Vector2 LookDelta
        {
            get
            {
                var delta = Look.ReadValue<Vector2>();
                return Settings.Now.invertY ? new Vector2(delta.x, -delta.y) : delta;
            }
        }

        public Vector2 Stick
        {
            get
            {
                var stick = Turn.ReadValue<Vector2>();
                return Settings.Now.invertY ? new Vector2(stick.x, -stick.y) : stick;
            }
        }

        /// <summary>Jedes Bild im Spiel, nicht in Menüs. Wertet Halten und Umschalten aus.</summary>
        public void Read()
        {
            var now = Settings.Now;
            var move = Move.ReadValue<Vector2>();
            float push = move.magnitude;
            gentle = push > 0f && OnPad(Move) && push < (gentle ? GentleOut : GentleIn);
            Walk = gentle ? move / GentleOut : move;

            Aiming = aiming.Read(Aim, now.aimToggle);
            Sneaking = sneaking.Read(Sneak, now.sneakToggle) || gentle;
            bool sprint = sprinting.Read(Sprint, now.sprintToggle || OnPad(Sprint));
            // Wer stehen bleibt oder zielt, sprintet danach nicht von selbst weiter.
            if (sprint && (move.y < 0.1f || Aiming)) sprinting.Clear();
            Sprinting = sprint;

            if (now.leanToggle)
            {
                if (LeanLeft.WasPressedThisFrame()) leaned = leaned < 0f ? 0f : -1f;
                if (LeanRight.WasPressedThisFrame()) leaned = leaned > 0f ? 0f : 1f;
            }
            else leaned = (LeanRight.IsPressed() ? 1f : 0f) - (LeanLeft.IsPressed() ? 1f : 0f);
            Lean = leaned;
        }

        /// <summary>In Menüs fällt alles Umgeschaltete zurück.</summary>
        public void Release()
        {
            aiming.Clear();
            sneaking.Clear();
            sprinting.Clear();
            leaned = 0f;
        }

        static bool OnPad(InputAction action) => action.activeControl?.device is Gamepad;

        /// <summary>Am Gamepad drückt derselbe Knopf gerade auch other.</summary>
        public static bool Doubles(InputAction action, InputAction other) => OnPad(action) && other.IsPressed();

        /// <summary>Merkt sich, ob zuletzt Gamepad oder Tastatur und Maus benutzt wurden.</summary>
        public static void Watch()
        {
            var pad = Gamepad.current;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (pad != null && Touched(pad)) Keys.PadUsed = true;
            else if (keyboard != null && keyboard.anyKey.wasPressedThisFrame || mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 9f || mouse.leftButton.isPressed || mouse.rightButton.isPressed)) Keys.PadUsed = false;
        }

        static bool Touched(Gamepad pad)
        {
            if (pad.leftStick.ReadValue().sqrMagnitude > 0.16f || pad.rightStick.ReadValue().sqrMagnitude > 0.16f) return true;
            var controls = pad.allControls;
            for (int i = 0; i < controls.Count; i++)
                if (controls[i] is ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
            return false;
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
            menu.Disable();
            menu.Dispose();
        }
    }
}
