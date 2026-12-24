using UnityEngine;
using UnityEngine.InputSystem;

namespace CalmBreach
{
    /// <summary>Zurückhaltendes Vibrieren des Gamepads. Jeder Stoß klingt weich aus.</summary>
    public static class Rumble
    {
        static float low, high, fade = 0.1f;
        static bool running;

        /// <summary>Stärke des tiefen und des hohen Motors, 0 bis 1.</summary>
        public static Vector2 Level => new Vector2(low, high);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            low = high = 0f;
            running = false;
        }

        public static void Pulse(float deep, float bright, float seconds)
        {
            if (!Keys.PadUsed || !Settings.Now.rumble) return;
            low = Mathf.Max(low, deep);
            high = Mathf.Max(high, bright);
            fade = Mathf.Max(0.02f, seconds);
        }

        public static void Update(float dt)
        {
            if (!running && low + high <= 0f) return;
            running = true;
            Gamepad.current?.SetMotorSpeeds(low, high);
            float rest = Mathf.Exp(-3f * dt / fade);
            low *= rest;
            high *= rest;
            if (low + high < 0.02f) Stop();
        }

        public static void Stop()
        {
            low = high = 0f;
            if (!running) return;
            running = false;
            Gamepad.current?.ResetHaptics();
        }
    }
}
