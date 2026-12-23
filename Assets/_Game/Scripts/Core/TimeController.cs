using UnityEngine;

namespace CalmBreach
{
    /// <summary>Einzige Stelle, die Time.timeScale schreibt. Pause schlägt Hitstop.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class TimeController : MonoBehaviour
    {
        const float HitstopScale = 0.02f;

        float hitstopEnd;

        public bool Paused { get; set; }
        public bool InHitstop => Time.unscaledTime < hitstopEnd;

        void OnDestroy() => Time.timeScale = 1f;

        void Update() => Apply();

        public void Hitstop(float milliseconds)
        {
            if (milliseconds <= 0f) return;
            hitstopEnd = Mathf.Max(hitstopEnd, Time.unscaledTime + milliseconds / 1000f);
            Apply();
        }

        void Apply() => Time.timeScale = Paused ? 0f : InHitstop ? HitstopScale : 1f;
    }
}
