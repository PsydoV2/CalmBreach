using UnityEngine;

namespace CalmBreach
{
    /// <summary>Tür am Scharnier. Leise geöffnet schwingt sie ruhig auf, aufgebrochen fliegt sie vom Spieler weg.</summary>
    public sealed class Door : MonoBehaviour
    {
        const float Limit = 112f;
        const float BurstSpeed = 820f;
        const float Bounce = 0.16f;
        const float Friction = 2.2f;
        const float SwingAngle = 94f;
        const float SwingTime = 0.22f;

        public PerforatedPanel leaf;
        [Tooltip("Hier muss die Türschrotflinte treffen")] public Transform lockPoint;

        float angle;
        float speed;
        float swingTo;
        bool swinging;
        Quaternion closed;

        public bool Open { get; private set; }
        /// <summary>Aufgebrochen, lässt sich nicht mehr schließen.</summary>
        public bool Breached { get; private set; }
        public float Angle => angle;
        /// <summary>Wurde geöffnet oder aufgebrochen. true: von einem Gegner oder einer Geisel.</summary>
        public event System.Action<bool> Moved;

        void Awake() => closed = transform.localRotation;

        // Das Blatt zeigt entlang +X. Positive Drehung um Y bewegt es nach -Z.
        float Side(Vector3 direction) => Vector3.Dot(direction, transform.parent.rotation * closed * Vector3.forward) > 0f ? -1f : 1f;

        public void Breach(Vector3 direction)
        {
            if (Breached || Open && Mathf.Abs(angle) > 60f) return;
            Open = Breached = true;
            swinging = false;
            Moved?.Invoke(false);
            var game = Game.I;
            game.fx.ClearOn(leaf);

            speed = Side(direction) * BurstSpeed;
            game.fx.Shards(lockPoint.position, direction, leaf.CoreColor, 22);
            game.fx.Dust(lockPoint.position, direction, 8);
            game.sound.Play(game.sounds.doorBurst, game.feel.volumeMechanics, 0.05f, lockPoint.position);
            game.Noise(lockPoint.position, 18f);

            // Wer direkt dahinter steht, taumelt.
            var behind = leaf.transform.position + direction * 0.7f;
            foreach (var shape in Physics.OverlapSphere(behind, 0.9f, 1 << Layers.Target, QueryTriggerInteraction.Ignore))
                shape.GetComponentInParent<TargetDummy>()?.Stun(1.4f);
        }

        /// <summary>Leise öffnen oder wieder zuziehen. Beim Schleichen hört man es nur direkt daneben.</summary>
        public void Use(Vector3 direction, bool byEnemy = false)
        {
            if (Breached) return;
            Game.I.fx.ClearOn(leaf);
            swingTo = Open ? 0f : Side(direction) * SwingAngle;
            Open = !Open;
            if (Open) Moved?.Invoke(byEnemy);
            swinging = true;
            speed = 0f;
            Game.I.sound.Play(Game.I.sounds.doorOpen, Game.I.feel.volumeMechanics * 0.7f, 0.05f, lockPoint.position);
            if (!byEnemy) Game.I.Noise(lockPoint.position, Game.I.mission != null && Game.I.mission.player.motor.Sneaking ? 1.5f : 4.5f);
        }

        /// <summary>Sofort zu, für den Neuaufbau des Schießstands.</summary>
        public void Close()
        {
            if (!Open) return;
            Game.I.fx.ClearOn(leaf);
            Open = Breached = swinging = false;
            angle = speed = 0f;
            transform.localRotation = closed;
        }

        void Update()
        {
            if (swinging)
            {
                angle = Mathf.SmoothDamp(angle, swingTo, ref speed, SwingTime, 500f, Game.I.clock.PlayerDelta + 1e-5f);
                if (Mathf.Abs(angle - swingTo) < 0.2f)
                {
                    angle = swingTo;
                    speed = 0f;
                    swinging = false;
                }
            }
            else
            {
                if (Mathf.Abs(speed) < 1f) return;
                angle += speed * Time.deltaTime;
                speed *= Mathf.Exp(-Friction * Time.deltaTime);
                if (Mathf.Abs(angle) > Limit)
                {
                    angle = Mathf.Sign(angle) * Limit;
                    speed *= -Bounce;
                }
            }
            transform.localRotation = closed * Quaternion.Euler(0f, angle, 0f);
            TargetDummy.StirNear(leaf.transform.position, 0.9f); // wer daran lehnt oder davor liegt, macht Platz
        }
    }
}
