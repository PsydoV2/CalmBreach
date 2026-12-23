using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ausgeworfene Hülse, klimpert beim Aufprall.</summary>
    public sealed class Casing : MonoBehaviour
    {
        const float Lifetime = 7f;
        const float SoundGap = 0.045f;
        static float lastSound;

        public Rigidbody body;
        float hideAt;
        int bounces;
        WeaponData source;

        public void Launch(WeaponData weapon, Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            source = weapon;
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
            // Höchstens drei echte Aufschläge, leiser je langsamer. Der Mindestabstand hält Dauerfeuer ruhig.
            float speed = collision.relativeVelocity.magnitude;
            if (bounces > 2 || speed < 0.5f || Mathf.Abs(Time.time - lastSound) < SoundGap) return;
            bounces++;
            lastSound = Time.time;
            var game = Game.I;
            bool soft = !source.plasticCasing && Surface.Of(collision.collider) == SurfaceKind.Teppich;
            game.sound.Play(soft ? game.sounds.casingSoft : source.casing, game.feel.volumeCasings * Mathf.Clamp01(speed / 5f), 0.06f, transform.position, 0.6f);
        }
    }
}
