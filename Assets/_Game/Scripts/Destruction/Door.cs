using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Tür am Scharnier. Leise geöffnet schwingt sie ruhig auf, aufgebrochen fliegt sie vom Spieler weg.
    /// Eine offene Tür steht nie im Weg: Wer dagegenläuft, schiebt sie auf, und wo sie nicht weiterkann, geht er trotzdem vorbei.
    /// </summary>
    public sealed class Door : MonoBehaviour
    {
        const float Limit = 112f;
        const float BurstSpeed = 820f;
        const float Bounce = 0.16f;
        const float Friction = 2.2f;
        const float SwingAngle = 94f;
        const float SwingTime = 0.22f;
        const float Width = 0.98f, Elbow = 0.06f; // so viel Luft bleibt zwischen Körper und Blatt
        const float Coast = 0.45f, FastestPush = 260f;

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

        CharacterController walker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LetPass() => Physics.IgnoreLayerCollision(Layers.Player, Layers.Ajar, true);

        void Awake() => closed = transform.localRotation;

        void Start() => walker = Game.I.look.body.GetComponentInParent<CharacterController>();

        /// <summary>Nur eine ganz geschlossene Tür hält den Spieler auf.</summary>
        void Settle() => leaf.gameObject.layer = Open || Mathf.Abs(angle) > 0.01f ? Layers.Ajar : 0;

        /// <summary>Steht der Spieler im Blatt? clear ist der nächste Winkel, bei dem er frei wäre.</summary>
        bool Touched(out float clear)
        {
            clear = angle;
            if (walker == null || !walker.enabled) return false;
            var at = Quaternion.Inverse(closed) * (transform.parent.InverseTransformPoint(walker.transform.position) - transform.localPosition);
            float away = new Vector2(at.x, at.z).magnitude, reach = walker.radius + Elbow;
            if (Mathf.Abs(at.y) > 1.7f || away > Width + reach || away < reach * 1.02f) return false;
            // Entweder berührt die Fläche den Körper oder nur noch die vordere Kante.
            float half = away * away - reach * reach < Width * Width ? Mathf.Asin(reach / away) : Mathf.Acos(Mathf.Clamp((away * away + Width * Width - reach * reach) / (2f * away * Width), -1f, 1f));
            half *= Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(Mathf.Atan2(-at.z, at.x) * Mathf.Rad2Deg, angle);
            if (Mathf.Abs(off) >= half) return false;
            clear = angle + Mathf.Sign(off) * half - off;
            return Mathf.Abs(clear) <= Limit;
        }

        /// <summary>Der Körper schiebt das Blatt vor sich her, danach schwingt es noch etwas nach.</summary>
        void Yield()
        {
            float dt = Game.I.clock.PlayerDelta;
            if (dt <= 0f || angle == 0f && !Open || !Touched(out float clear)) return;
            float push = clear - angle;
            angle = clear;
            if (swinging && Open && Mathf.Abs(angle) > Mathf.Abs(swingTo)) swinging = false;
            speed = swinging ? 0f : Mathf.Clamp(push / dt * Coast, -FastestPush, FastestPush);
            Turn();
        }

        void Turn()
        {
            transform.localRotation = closed * Quaternion.Euler(0f, angle, 0f);
            TargetDummy.StirNear(leaf.transform.position, 0.9f); // wer daran lehnt oder davor liegt, macht Platz
        }

        // Das Blatt zeigt entlang +X. Positive Drehung um Y bewegt es nach -Z.
        float Side(Vector3 direction) => Vector3.Dot(direction, transform.parent.rotation * closed * Vector3.forward) > 0f ? -1f : 1f;

        public void Breach(Vector3 direction)
        {
            if (Breached || Open && Mathf.Abs(angle) > 60f) return;
            Open = Breached = true;
            Settle();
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
            // Eine fast zugeschobene Tür geht wieder auf.
            bool wide = Open && (swinging || Mathf.Abs(angle) > 12f);
            swingTo = wide ? 0f : Side(direction) * SwingAngle;
            Open = !wide;
            Settle();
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
            Settle();
        }

        void Update()
        {
            Swing();
            Yield();
        }

        void Swing()
        {
            if (swinging)
            {
                angle = Mathf.SmoothDamp(angle, swingTo, ref speed, SwingTime, 500f, Game.I.clock.PlayerDelta + 1e-5f);
                if (Mathf.Abs(angle - swingTo) < 0.2f)
                {
                    angle = swingTo;
                    speed = 0f;
                    swinging = false;
                    Settle();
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
            Turn();
        }
    }
}
