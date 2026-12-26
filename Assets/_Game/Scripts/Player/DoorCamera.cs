using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>
    /// Kamera am biegsamen Stab: Vor einer geschlossenen Tür gehalten schiebt sie sich darunter durch und zeigt den Raum dahinter aus Bodennähe.
    /// Es ist eine zweite Kamera, Kopf und Körper bleiben vor der Tür. Gegner sehen deshalb nichts davon.
    /// </summary>
    [DefaultExecutionOrder(65)]
    public sealed class DoorCamera : MonoBehaviour
    {
        const float Kneel = 0.58f; // bis hier geht es hinunter, danach unter der Tür hindurch
        const float LeafAt = 0.83f;
        const float SideTurn = 52f, UpTurn = 30f, DownTurn = 8f;

        public Interaction interaction;
        public PlayerHealth health;
        public Camera view;
        [Tooltip("Hellt dunkle Räume etwas auf")] public Volume image;
        [Tooltip("Schwacher Schein, den nur der Spieler sieht")] public Light glow;

        static DoorCamera current;

        Door door;
        Vector3 low, beyond, into;
        Vector2 aim, turn, turnSpeed;
        float way, speed;
        bool wanted, blocked;
        int driven;
        ColorAdjustments gain;

        /// <summary>Die Kamera, durch die der Spieler gerade sieht.</summary>
        public static Camera Eye => Showing ? current.view : Game.I.look.cam;
        public static bool Showing => current != null && current.view.enabled;
        /// <summary>0 = am Auge, 1 = hinter der Tür.</summary>
        public static float Reached => Showing ? Mathf.InverseLerp(Kneel, 1f, current.way) : 0f;
        /// <summary>Kurz dunkel, während die Linse unter dem Türblatt durchgleitet.</summary>
        public static float Cover => Showing ? Mathf.Clamp01(1.35f - Mathf.Abs(current.way - LeafAt) / 0.07f) : 0f;
        /// <summary>Vor dieser Tür lässt sie sich einsetzen.</summary>
        public static bool Offers(Interaction reach) => reach.Thing == null && reach.Door != null && !reach.Door.Open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => current = null;

        void Awake()
        {
            view.enabled = glow.enabled = false;
            image.weight = 0f;
            image.profile.TryGet(out gain);
        }

        void OnEnable()
        {
            current = this;
            health.Hurt += OnHurt;
        }

        void OnDisable()
        {
            health.Hurt -= OnHurt;
            Show(false);
            if (current == this) current = null;
        }

        void OnDestroy() => Destroy(image.profile);

        // Wer getroffen wird, braucht die Hände.
        void OnHurt(Vector3 _) => blocked = true;

        /// <summary>Jeden Frame mit dem Zustand der Taste, der Mausbewegung und der Stickdrehung in Grad aufrufen. true: Die Hände sind beschäftigt, der Spieler steht.</summary>
        public bool Drive(bool held, Vector2 look, Vector2 turned = default)
        {
            driven = Time.frameCount;
            blocked &= held;
            if (held && !blocked && !wanted && way <= 0f)
            {
                if (Offers(interaction) && !interaction.arsenal.grenades.Busy && !interaction.arsenal.Switching) Begin(interaction.Door);
                else blocked = true;
            }
            wanted &= held && !blocked && door != null && !door.Open;
            if (wanted && way > Kneel)
            {
                look = look * (PlayerLook.DegreesPerCount * Game.I.feel.mouseSensitivity * 0.8f) + turned * 0.6f;
                aim.x = Mathf.Clamp(aim.x + look.x, -SideTurn, SideTurn);
                aim.y = Mathf.Clamp(aim.y + look.y, -DownTurn, UpTurn);
            }
            return wanted || way > 0f;
        }

        void Begin(Door at)
        {
            door = at;
            wanted = true;
            aim = turn = turnSpeed = Vector2.zero;
            speed = 0f;
            var frame = at.transform.parent;
            into = frame.forward * Mathf.Sign(Vector3.Dot(frame.forward, frame.position - interaction.eye.position));
            low = frame.position - into * 0.48f + Vector3.up * 0.17f;
            beyond = frame.position + into * 0.24f + Vector3.up * 0.075f;
            Game.I.sound.Play(Game.I.sounds.cameraIn, Game.I.feel.volumeMechanics, 0.03f, null, 0f);
            Game.I.Noise(low, 1.2f);
        }

        void Update()
        {
            // Menü, Neustart und Ähnliches rufen Drive nicht auf.
            if (wanted && driven < Time.frameCount - 1) wanted = false;
        }

        void LateUpdate()
        {
            var arsenal = interaction.arsenal;
            if (!wanted && way <= 0f)
            {
                arsenal.Lowered = interaction.motor.Climbing;
                return;
            }
            arsenal.Lowered = true;
            float dt = Game.I.clock.PlayerDelta;
            // Erst die Waffe senken, dann bücken
            if (wanted && way <= 0f && arsenal.hands.Drop < 1f) return;

            float before = way;
            way = Mathf.SmoothDamp(way, wanted ? 1f : 0f, ref speed, wanted ? 0.27f : 0.2f, Mathf.Infinity, dt);
            if (before > 0.9f && !wanted && way <= 0.9f) Game.I.sound.Play(Game.I.sounds.cameraOut, Game.I.feel.volumeMechanics, 0.03f, null, 0f);
            if (!wanted && way < 0.004f) way = 0f;
            Show(way > 0f);
            if (way <= 0f) return;

            turn = Vector2.SmoothDamp(turn, aim, ref turnSpeed, 0.09f, Mathf.Infinity, Mathf.Max(dt, 1e-5f));
            var eye = interaction.eye;
            float down = Mathf.SmoothStep(0f, 1f, way / Kneel), slide = Mathf.SmoothStep(0f, 1f, (way - Kneel) / (1f - Kneel));
            // Im Bogen nach vorn unten statt schräg durch die Klinke
            var middle = new Vector3(eye.position.x, low.y + 0.5f, eye.position.z);
            var bent = Vector3.Lerp(Vector3.Lerp(eye.position, middle, down), Vector3.Lerp(middle, low, down), down);
            var place = Vector3.Lerp(bent, beyond, slide);
            var gap = Quaternion.LookRotation(into, Vector3.up);
            var through = gap * Quaternion.Euler(-7f - turn.y, turn.x, 0f);
            var rotation = Quaternion.Slerp(Quaternion.Slerp(eye.rotation, gap * Quaternion.Euler(16f, 0f, 0f), down), through, slide);
            view.transform.SetPositionAndRotation(place, rotation);
            view.fieldOfView = Mathf.Lerp(Game.I.look.cam.fieldOfView, 62f, slide);

            var sky = Game.I.mission != null ? Game.I.mission.sky : null;
            float dark = sky != null ? sky.Darkness : 0f;
            var goggles = Game.I.nightVision;
            bool seeing = goggles != null && goggles.Showing;
            image.weight = seeing ? 0f : slide;
            gain.postExposure.value = Mathf.Lerp(0.2f, 1.5f, dark);
            glow.enabled = !seeing && dark > 0.2f && slide > 0f;
            glow.intensity = 0.55f * dark * slide;
            if (seeing) goggles.infrared.transform.SetPositionAndRotation(place - rotation * Vector3.forward * (0.6f * slide), rotation);
        }

        void Show(bool on)
        {
            if (view.enabled == on) return;
            view.enabled = on;
            if (Game.I != null && Game.I.look != null) Game.I.look.cam.enabled = !on;
            if (on)
            {
                view.clearFlags = Game.I.look.cam.clearFlags; // im Einsatz der Himmel
                return;
            }
            way = speed = 0f;
            wanted = false;
            image.weight = 0f;
            glow.enabled = false;
        }
    }
}
