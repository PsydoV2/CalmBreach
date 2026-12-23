using UnityEngine;

namespace CalmBreach
{
    /// <summary>Einzige Stelle, die Time.timeScale schreibt. Pause schlägt Hitstop, Hitstop schlägt Zeitlupe.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class TimeController : MonoBehaviour
    {
        const float HitstopScale = 0.02f;

        float baseFixedDelta;
        float hitstopEnd;
        float slowStart = -1000f;
        float slowHold;
        float slowBlend;
        float slowTarget = 1f;

        public bool Paused { get; set; }
        public bool InHitstop => Time.unscaledTime < hitstopEnd;

        /// <summary>1 = normale Zeit, darunter Zeitlupe. Hitstop zählt nicht mit.</summary>
        public float SlowFactor { get; private set; } = 1f;

        void Awake() => baseFixedDelta = Time.fixedDeltaTime;

        void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = baseFixedDelta;
        }

        void Update() => Apply();

        public void Hitstop(float milliseconds)
        {
            if (milliseconds <= 0f) return;
            hitstopEnd = Mathf.Max(hitstopEnd, Time.unscaledTime + milliseconds / 1000f);
            Apply();
        }

        /// <summary>Zeitlupe über die Gesamtdauer, das Ausblenden ist darin enthalten.</summary>
        public void SlowMotion(float duration, float scale, float blendOut)
        {
            if (duration <= 0f) return;
            slowStart = Time.unscaledTime;
            slowBlend = Mathf.Min(blendOut, duration);
            slowHold = duration - slowBlend;
            slowTarget = scale;
            Apply();
        }

        void Apply()
        {
            float t = Time.unscaledTime - slowStart - slowHold;
            float blend = t <= 0f ? 0f : slowBlend <= 0f ? 1f : Mathf.Clamp01(t / slowBlend);
            SlowFactor = Mathf.Lerp(slowTarget, 1f, Mathf.SmoothStep(0f, 1f, blend));

            // Kleinere Physikschritte halten Ragdolls und Hülsen in Zeitlupe flüssig.
            Time.fixedDeltaTime = baseFixedDelta * Mathf.Max(SlowFactor, 0.1f);
            Time.timeScale = Paused ? 0f : InHitstop ? HitstopScale : SlowFactor;
        }
    }
}
