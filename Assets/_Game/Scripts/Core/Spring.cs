using UnityEngine;

namespace CalmBreach
{
    /// <summary>Gedämpfte Feder, unabhängig von der Bildrate. Dämpfung unter 1 schwingt nach.</summary>
    public struct Spring
    {
        const float MaxStep = 1f / 240f;
        public Vector3 Value;
        Vector3 velocity;

        /// <summary>Harter Schlag: sofort sichtbar, ohne ein Bild zu warten.</summary>
        public void Hit(Vector3 amount, float frequency)
        {
            Value += amount * 0.35f;
            Push(amount, frequency);
        }

        /// <summary>Weicher Stoß: beginnt aus der Ruhe.</summary>
        public void Push(Vector3 amount, float frequency) => velocity += amount * (frequency * 2f * Mathf.PI * 1.1f);

        public void Step(float frequency, float damping, float dt, Vector3 target = default)
        {
            float w = frequency * 2f * Mathf.PI;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxStep), 1, 32);
            float h = Mathf.Min(dt / steps, 2f * MaxStep);
            for (int i = 0; i < steps; i++)
            {
                velocity += (w * w * (target - Value) - 2f * damping * w * velocity) * h;
                Value += velocity * h;
            }
        }
    }
}
