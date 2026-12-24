using UnityEngine;
using UnityEngine.Rendering;

namespace CalmBreach
{
    /// <summary>
    /// Tränengas und die Maske dagegen. Ohne Maske verschwimmt das Bild, der Spieler hustet und wird langsamer, verletzt wird er nicht.
    /// Eine Taste setzt sie auf und ab, am Gamepad geht das im Gas von allein.
    /// </summary>
    [DefaultExecutionOrder(61)]
    public sealed class GasMask : MonoBehaviour
    {
        const float DonTime = 0.75f, SealedAt = 0.6f;
        const float StingTime = 1.1f, EaseTime = 5.5f;
        const float BreathGap = 3.3f;
        const int BreathsAfter = 3;

        [Tooltip("Verschwommen und blass, solange die Augen tränen")] public Volume tears;

        float worn, sting, stingSpeed;
        float coughAt, breathAt, clearSince;
        int breaths;

        public bool On { get; private set; }
        /// <summary>0 = in der Tasche, 1 = dicht vor dem Gesicht.</summary>
        public float Worn => worn;
        /// <summary>Kurz dunkel, während sie übers Gesicht geht.</summary>
        public float Cover => On || worn > 0f ? 0.85f * Mathf.Clamp01(1f - Mathf.Abs(worn * 2f - 1f) * 1.7f) : 0f;
        /// <summary>Wie sehr es brennt, 0 bis 1.</summary>
        public float Sting => sting;
        /// <summary>So stark verschwimmt das Bild.</summary>
        public float Blur => tears.weight;
        /// <summary>Tränengas in der Luft vor den Augen.</summary>
        public float Gas { get; private set; }
        /// <summary>Faktor auf das Lauftempo.</summary>
        public float Pace => 1f - 0.32f * sting;
        public bool Fitted => Game.I.look.arsenal.Loadout != null && Game.I.look.arsenal.Loadout.mask;
        public string Prompt => Fitted && !On && Gas > 0.05f && !Keys.PadUsed ? "Gasmaske aufsetzen" : null;

        void Awake() => tears.weight = 0f;

        public void Toggle()
        {
            if (Fitted) Wear(!On);
        }

        public void Wear(bool on)
        {
            if (On == on) return;
            On = on;
            var game = Game.I;
            game.sound.Play(on ? game.sounds.maskOn : game.sounds.maskOff, game.feel.volumeMechanics * 0.9f, 0.03f, null, 0f);
            breaths = on ? BreathsAfter : 0;
            breathAt = Time.time + 1f;
            // Die linke Hand führt sie zum Gesicht, die Waffe sinkt etwas ab.
            var hands = game.look.arsenal.hands;
            hands.Nudge(new Vector3(0.01f, -0.03f, 0f), new Vector3(7f, -3f, 2f));
        }

        void Update()
        {
            var game = Game.I;
            float dt = game.clock.PlayerDelta;
            if (!Fitted && On) Wear(false);
            worn = Mathf.MoveTowards(worn, On ? 1f : 0f, dt / DonTime);
            var eye = game.look.cam.transform;
            if (worn > 0.02f && worn < 0.8f) game.look.arsenal.hands.Touch(eye.position + eye.forward * 0.3f + eye.up * (0.05f - 0.1f * worn), 0.08f);

            Gas = SmokeCloud.GasAt(eye.position);
            if (Gas > 0.05f) clearSince = Time.time;
            if (Keys.PadUsed && Fitted && On != Time.time < clearSince + 5f && Time.time > 6f) Wear(!On);

            bool stings = Gas > 0.1f && worn < SealedAt;
            sting = Mathf.MoveTowards(sting, stings ? 1f : 0f, dt / (stings ? StingTime : EaseTime));
            tears.weight = Mathf.SmoothStep(0f, 1f, sting) * game.feel.gasTears;

            if (sting > 0.45f && Time.time > coughAt)
            {
                coughAt = Time.time + Random.Range(1.3f, 2.6f);
                game.sound.Play(game.sounds.cough, game.feel.volumeVoices * 0.9f, 0.05f, null, 0.3f);
                game.look.arsenal.hands.Nudge(new Vector3(0f, -0.02f, 0.01f) * sting, new Vector3(5f, Random.Range(-3f, 3f), 0f) * sting);
                game.look.Punch(-eye.up * 0.6f + eye.forward * 0.4f, 0.22f * sting);
                game.Noise(eye.position, 7f);
            }

            // Der eigene Atem ist nur kurz nach dem Aufsetzen und im Gas zu hören.
            if (worn < 1f || Time.time < breathAt || breaths <= 0 && Gas < 0.05f) return;
            breaths--;
            breathAt = Time.time + BreathGap * Random.Range(0.94f, 1.08f);
            game.sound.Play(game.sounds.maskBreath, game.feel.volumeFeedback * 0.5f, 0.04f, null, 0f);
        }
    }
}
