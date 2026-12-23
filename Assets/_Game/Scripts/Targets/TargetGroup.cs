using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Puppen, die zusammengehören wie die Gegner eines Raums. Fällt die letzte, folgt Zeitlupe und danach stehen alle wieder auf.</summary>
    public sealed class TargetGroup : MonoBehaviour
    {
        public TargetDummy[] members;
        [Tooltip("Zeitlupe, wenn die letzte Puppe fällt")] public bool slowMotionOnClear = true;
        [Min(0.5f)] public float standUpDelay = 3f;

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
            if (AliveCount > 0) return;
            standUpAt = Time.time + standUpDelay;
            if (!slowMotionOnClear) return;

            var feel = Game.I.feel;
            Game.I.clock.SlowMotion(feel.slowDuration, feel.slowScale, feel.slowBlendOut);
            Game.I.sound.Play(Game.I.sounds.slowMotion, feel.volumeFeedback * 0.6f, 0f);
        }

        void Update()
        {
            if (Time.time >= standUpAt) ResetAll();
        }

        public void ResetAll()
        {
            standUpAt = float.PositiveInfinity;
            foreach (var member in members)
                if (!member.Alive) member.StandUp();
        }
    }
}
