using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Puppen, die zusammengehören wie die Gegner eines Raums. Fällt die letzte, stehen nach einer Weile alle wieder auf.</summary>
    public sealed class TargetGroup : MonoBehaviour
    {
        public TargetDummy[] members;
        [Min(0.5f)] public float standUpDelay = 6f;

        /// <summary>Während des Parcours bleibt liegen, wer liegt.</summary>
        public static bool Held;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Held = false;

        float standUpAt = float.PositiveInfinity;

        public int AliveCount => members.Count(m => m.Alive);

        void OnEnable()
        {
            foreach (var member in members) member.Died += OnDied;
        }

        void OnDisable()
        {
            foreach (var member in members) member.Died -= OnDied;
        }

        void OnDied(TargetDummy dummy)
        {
            if (AliveCount == 0) standUpAt = Time.time + standUpDelay;
        }

        void Update()
        {
            if (Time.time >= standUpAt && !Held) ResetAll();
        }

        public void ResetAll()
        {
            standUpAt = float.PositiveInfinity;
            foreach (var member in members)
                if (!member.Alive) member.StandUp();
        }
    }
}
