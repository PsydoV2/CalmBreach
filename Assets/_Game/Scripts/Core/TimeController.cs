using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Einzige Stelle, die Time.timeScale schreibt. Pause schlägt Hitstop, Hitstop schlägt Fokus.
    /// Der Hitstop hält nur die Welt an. Bewegung, Blick und Feuertakt des Spielers laufen weiter, sonst stockt jeder Treffer.
    /// Im Fokus läuft die Welt stark verlangsamt, der Spieler bewegt sich etwas schneller als sie. Zielen und Umsehen bleiben unverändert flott.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public sealed class TimeController : MonoBehaviour
    {
        const float HitstopScale = 0.02f;
        const float HitstopRelease = 0.05f;
        const float FadeIn = 0.18f;
        const float FadeOut = 0.4f;
        /// <summary>So voll muss die Anzeige sein, damit der Fokus wieder startet.</summary>
        public const float MinCharge = 0.1f;

        float hitstopEnd = -1f;
        float normalStep;
        float frameScale = 1f; // galt für Time.deltaTime dieses Bildes

        public bool Paused { get; set; }
        /// <summary>Ein Menü ist offen: Der Fokus wird weder verbraucht noch geladen.</summary>
        public bool Held { get; set; }
        public bool InHitstop => Time.unscaledTime < hitstopEnd;

        public bool FocusOn { get; private set; }
        /// <summary>0 = normale Zeit, 1 = volle Zeitlupe, dazwischen weich.</summary>
        public float Focus { get; private set; }
        /// <summary>Vorrat von 0 bis 1.</summary>
        public float Charge { get; private set; } = 1f;

        /// <summary>Vergangene Zeit für alles, was der Spieler selbst tut.</summary>
        public float PlayerDelta => frameScale > 0f ? Time.deltaTime / frameScale * PlayerSpeed : 0f;
        /// <summary>Uhr des Spielers, etwa für die Feuerrate.</summary>
        public float PlayerTime { get; private set; }

        float WorldSpeed => Mathf.Lerp(1f, Game.I.feel.focusWorld, Focus);
        float PlayerSpeed => Mathf.Lerp(1f, Mathf.Max(Game.I.feel.focusPlayer, Game.I.feel.focusWorld), Focus);

        void Awake() => normalStep = Time.fixedDeltaTime;

        void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = normalStep;
        }

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.unscaledDeltaTime;
            frameScale = Time.timeScale;
            PlayerTime += PlayerDelta;
            if (!Paused && !Held)
            {
                Charge = Mathf.Clamp01(Charge + (FocusOn ? -dt / feel.focusTime : dt / feel.focusRecharge));
                if (FocusOn && Charge <= 0f) EndFocus();
                Focus = Mathf.MoveTowards(Focus, FocusOn ? 1f : 0f, dt / (FocusOn ? FadeIn : FadeOut));
            }
            Apply();
        }

        public void ToggleFocus()
        {
            if (FocusOn) EndFocus();
            else if (Daily.Ruled(Rule.OhneFokus)) return;
            else if (Charge >= MinCharge)
            {
                FocusOn = true;
                Game.I.sound.Play(Game.I.sounds.focusIn, Game.I.feel.volumeFeedback, 0f, null, 0f);
            }
        }

        public void EndFocus()
        {
            if (!FocusOn) return;
            FocusOn = false;
            Game.I.sound.Play(Game.I.sounds.focusOut, Game.I.feel.volumeFeedback, 0f, null, 0f);
        }

        public void AddCharge(float amount) => Charge = Mathf.Clamp01(Charge + amount);

        public void Hitstop(float milliseconds)
        {
            if (milliseconds <= 0f) return;
            hitstopEnd = Mathf.Max(hitstopEnd, Time.unscaledTime + milliseconds / 1000f);
            Apply();
        }

        void Apply()
        {
            Time.timeScale = Paused ? 0f : InHitstop ? HitstopScale : WorldSpeed * Mathf.Lerp(HitstopScale, 1f, (Time.unscaledTime - hitstopEnd) / HitstopRelease);
            // Feinere Physikschritte, sonst ruckeln Körper und Hülsen in der Zeitlupe.
            Time.fixedDeltaTime = normalStep * Mathf.Max(0.2f, WorldSpeed);
        }
    }
}
