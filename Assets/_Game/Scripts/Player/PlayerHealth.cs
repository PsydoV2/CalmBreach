using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Gesundheit, die sich nach kurzer Ruhe von allein erholt.</summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        const float Full = 100f;

        public Arsenal arsenal;
        public Transform eye;

        float health = Full;
        float hurtAt = -100f;

        /// <summary>0 bis 1.</summary>
        public float Value => health / Full;
        public bool Down => health <= 0f;
        /// <summary>Getroffen, mit dem Ort des Schützen.</summary>
        public event Action<Vector3> Hurt;

        /// <summary>Der gehobene Schild hält alles auf, was von vorn kommt.</summary>
        public bool Shielded(Vector3 direction)
        {
            var flat = Vector3.ProjectOnPlane(-direction, Vector3.up).normalized;
            var front = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            return arsenal.Current == arsenal.shield && !arsenal.Switching && Vector3.Dot(flat, front) > 0.5f;
        }

        public void Hit(Vector3 from, float damage)
        {
            if (Down || damage <= 0f) return;
            var game = Game.I;
            // In der Einweisung geht niemand zu Boden.
            float least = game.mission != null && game.mission.Training ? Full * 0.2f : 0f;
            health = Mathf.Max(least, health - damage * arsenal.Loadout.Hurt);
            hurtAt = Time.time;
            game.sound.Play(game.sounds.impactBody, game.feel.volumeFeedback * 0.9f, 0.08f, null, 0.2f);
            game.look.Shake(0.28f);
            Rumble.Pulse(0.4f, 0.1f, 0.2f);
            Hurt?.Invoke(from);
        }

        void Update()
        {
            var feel = Game.I.feel;
            if (Down || health >= Full || Time.time < hurtAt + feel.healthDelay * Slow) return;
            health = Mathf.Min(Full, health + Full * Game.I.clock.PlayerDelta / (feel.healthTime * Slow));
        }

        /// <summary>Auf höheren Stufen dauert die Erholung länger.</summary>
        static float Slow => Game.I.mission != null ? Game.I.mission.Challenge.Recovery : 1f;
    }
}
