using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Schutzschild eines Gegners. Er hält jede Kugel auf, nur das Scharfschützengewehr geht hindurch. Dauerfeuer drückt ihn kurz zur Seite.
    /// Sonst hilft: außen herum, Blendgranate, Splitter, Tür auftreten oder auf die Beine zielen.
    /// </summary>
    public sealed class EnemyShield : MonoBehaviour, IHittable
    {
        const float Limit = 240f, Ease = 90f; // so viel Schaden kurz hintereinander hält er, und so viel baut er je Sekunde ab
        public const float StaggerTime = 1.3f;
        public const int PierceLayers = 8; // so tief muss eine Waffe durchschlagen

        public Enemy enemy;
        public Rigidbody body;
        public Collider shape;
        [Tooltip("Griff an der Rückseite")] public Transform handle;

        float strain;
        bool dropped;

        /// <summary>0 = in Ruhe, 1 = kurz davor, dem Druck nachzugeben.</summary>
        public float Strain => strain / Limit;
        public bool Dropped => dropped;

        void Awake() => body.isKinematic = true;

        public HitResult TakeHit(in HitInfo hit)
        {
            var game = Game.I;
            if (!hit.Blunt) game.fx.Sparks(hit.Point, hit.Normal, 9);
            game.sound.Play(game.sounds.impactMetal, game.feel.volumeMechanics * 1.1f, 0.06f, hit.Point);
            if (dropped)
            {
                body.AddForceAtPosition(hit.Direction * 2f, hit.Point, ForceMode.VelocityChange);
                return HitResult.None;
            }
            strain += hit.Damage;
            enemy.ShieldStruck(hit.Damage);
            if (strain < Limit) return HitResult.None;
            strain = 0f;
            enemy.Stagger(StaggerTime);
            return HitResult.None;
        }

        void Update() => strain = Mathf.MoveTowards(strain, 0f, Ease * Time.deltaTime);

        /// <summary>Fällt aus der Hand und bleibt liegen.</summary>
        public void Drop(Vector3 velocity)
        {
            if (dropped) return;
            dropped = true;
            transform.SetParent(null, true);
            gameObject.layer = Layers.Debris;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
            body.angularVelocity = transform.right * 1.6f;
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (dropped && speed > 1.2f) Game.I.sound.Play(Game.I.sounds.shieldHit, Game.I.feel.volumeMechanics * 0.5f * Mathf.Clamp01(speed / 4f), 0.06f, transform.position);
        }
    }
}
