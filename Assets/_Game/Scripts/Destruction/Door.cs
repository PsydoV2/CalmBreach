using UnityEngine;

namespace CalmBreach
{
    /// <summary>Verriegelte Tür. Sitzt am Scharnier und fliegt beim Aufbrechen vom Spieler weg auf.</summary>
    public sealed class Door : MonoBehaviour
    {
        const float Limit = 112f;
        const float BurstSpeed = 820f;
        const float Bounce = 0.16f;
        const float Friction = 2.2f;

        public PerforatedPanel leaf;
        [Tooltip("Hier muss die Türschrotflinte treffen")] public Transform lockPoint;

        float angle;
        float speed;
        Quaternion closed;

        public bool Open { get; private set; }
        public float Angle => angle;

        void Awake() => closed = transform.localRotation;

        public void Breach(Vector3 direction)
        {
            if (Open) return;
            Open = true;
            var game = Game.I;
            game.fx.ClearOn(leaf);

            // Das Blatt zeigt entlang +X. Positive Drehung um Y bewegt es nach -Z.
            float side = Vector3.Dot(direction, transform.forward) > 0f ? -1f : 1f;
            speed = side * BurstSpeed;
            game.fx.Shards(lockPoint.position, direction, leaf.CoreColor, 22);
            game.fx.Dust(lockPoint.position, direction, 8);
            game.sound.Play(game.sounds.doorBurst, game.feel.volumeMechanics, 0.05f, lockPoint.position);

            // Wer direkt dahinter steht, taumelt.
            var behind = leaf.transform.position + direction * 0.7f;
            foreach (var shape in Physics.OverlapSphere(behind, 0.9f, 1 << Layers.Target, QueryTriggerInteraction.Ignore))
                shape.GetComponentInParent<TargetDummy>()?.Stun(1.4f);
        }

        public void Close()
        {
            if (!Open) return;
            Game.I.fx.ClearOn(leaf);
            Open = false;
            angle = speed = 0f;
            transform.localRotation = closed;
        }

        void Update()
        {
            if (Mathf.Abs(speed) < 1f) return;
            angle += speed * Time.deltaTime;
            speed *= Mathf.Exp(-Friction * Time.deltaTime);
            if (Mathf.Abs(angle) > Limit)
            {
                angle = Mathf.Sign(angle) * Limit;
                speed *= -Bounce;
            }
            transform.localRotation = closed * Quaternion.Euler(0f, angle, 0f);
        }
    }
}
