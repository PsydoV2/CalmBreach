using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ausgeworfene Hülse, klimpert beim Aufprall.</summary>
    public sealed class Casing : MonoBehaviour
    {
        const float Lifetime = 7f;

        public Rigidbody body;
        float hideAt;
        int bounces;

        public void Launch(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(position, rotation);
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 35f;
            hideAt = Time.time + Lifetime;
            bounces = 0;
        }

        void Update()
        {
            if (Time.time >= hideAt) gameObject.SetActive(false);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (bounces++ > 1) return;
            var game = Game.I;
            game.sound.Play(game.sounds.casing, game.feel.volumeMechanics * (bounces == 1 ? 0.5f : 0.25f), 0.12f, transform.position);
        }
    }
}
