using UnityEngine;

namespace CalmBreach
{
    /// <summary>Waffe eines Gegners. Durchschlägt Trockenbau und Türen wie die eigenen, trifft aber nur den Spieler und die Einrichtung.</summary>
    public sealed class EnemyGun : MonoBehaviour
    {
        const int Mask = ~((1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        public WeaponData data;
        public Transform muzzle;
        public GameObject flash;
        [Tooltip("Waffenlampe, nur nachts an. Leer bei Pistolen")] public Light lamp;
        public GameObject lampGlass;
        public Rigidbody body;
        public Collider shape;
        [Min(1)] public int burst = 3;
        [Min(0.03f)] public float interval = 0.13f;
        [Tooltip("Faktor auf den Schaden, beim Scharfschützen hoch")] [Min(0f)] public float force = 1f;

        float flashUntil;
        bool dropped;

        void Awake()
        {
            flash.SetActive(false);
            Carry(false);
            shape.enabled = false;
            body.isKinematic = true;
        }

        void Update()
        {
            if (flash.activeSelf && Time.time >= flashUntil) flash.SetActive(false);
        }

        /// <summary>Schaltet die Waffenlampe. Wer eine trägt, ist im Dunkeln schon von Weitem zu sehen.</summary>
        public void Carry(bool on)
        {
            if (lamp == null) return;
            lamp.enabled = on;
            lampGlass.SetActive(on);
        }

        /// <summary>Durchladen als Ankündigung: Der Spieler hört, dass ihn jemand bemerkt hat.</summary>
        public void Announce() => Game.I.sound.Play(data.boltBack, Game.I.feel.volumeMechanics * 1.4f, 0.04f, transform.position, 1f);

        /// <summary>from: Ausgangspunkt der Kugel, falls der Lauf gerade in einer Ecke steckt.</summary>
        public void Fire(Vector3 target, Vector3? origin = null)
        {
            var game = Game.I;
            var from = muzzle.position;
            var direction = (target - from).normalized;
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flash.SetActive(true);
            flashUntil = Time.time + 0.035f;
            var clip = data.shot[Random.Range(0, data.shot.Length)];
            game.sound.Blast(clip, data.shotTail[Random.Range(0, data.shotTail.Length)], game.feel.volumeShot * 0.75f, game.feel.volumeShot * game.feel.volumeTail * 0.5f, from);
            game.Noise(from, 25f);
            // Vom Lauf aus könnte die Kugel hinter einer nahen Deckung starten, deshalb etwas zurückgesetzt.
            var start = from - direction * 0.3f;
            if (origin.HasValue)
            {
                start = origin.Value;
                direction = (target - start).normalized;
            }
            var end = Travel(start, direction);
            Smashable.Shoot(start, end, direction, data.damage, data.impactFactor);
            game.fx.Tracer(from, end);
        }

        Vector3 Travel(Vector3 origin, Vector3 direction)
        {
            var game = Game.I;
            float left = data.range;
            int layers = 0;
            float strength = 1f;
            for (int guard = 0; guard < 10; guard++)
            {
                if (!Physics.Raycast(origin, direction, out var hit, left, Mask, QueryTriggerInteraction.Ignore)) return origin + direction * left;
                var exit = hit.point;
                if (hit.collider.TryGetComponent<PlayerHealth>(out var player))
                {
                    if (player.Shielded(direction))
                    {
                        game.fx.Sparks(hit.point, -direction, 12);
                        game.sound.Play(game.sounds.impactMetal, game.feel.volumeMechanics, 0.06f, hit.point);
                        game.look.Shake(0.15f);
                    }
                    else player.Hit(transform.position, game.mission.Damage * strength * force);
                    return hit.point;
                }
                if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && (layers < 2 || panel.IsOpen(hit.point)))
                {
                    if (panel.Punch(hit.point, direction, data.holeRadius, out exit))
                    {
                        game.fx.PanelPunch(panel, hit.point, exit, direction);
                        strength *= 0.85f;
                        layers++;
                    }
                }
                else if (hit.collider.GetComponentInParent<Breakable>() is Breakable deco)
                {
                    deco.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = direction, Damage = data.damage });
                    if (!deco.glass) return hit.point;
                }
                else if (layers < 2 && hit.collider.TryGetComponent<Penetrable>(out var thin) && thin.TryPass(hit.collider, hit.point, direction, out var back))
                {
                    // Eine dünne Tischplatte hält auch seine Kugeln nicht auf.
                    game.fx.Impact(hit, direction);
                    game.fx.Impact(back, -direction);
                    strength *= thin.damageFactor;
                    layers++;
                    exit = back.point;
                }
                else
                {
                    game.fx.Impact(hit, direction);
                    return hit.point;
                }
                left -= Vector3.Distance(origin, exit) + 0.05f;
                origin = exit + direction * 0.05f;
            }
            return origin;
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (!dropped || speed < 1f) return;
            dropped = speed > 3f; // Ein zweiter, leiser Aufprall gehört dazu, mehr nicht.
            Game.I.sound.Play(Game.I.sounds.gunDrop, Game.I.feel.volumeMechanics * Mathf.Clamp01(speed / 4f), 0.06f, transform.position);
        }

        /// <summary>Fällt aus der Hand.</summary>
        public void Drop(Vector3 velocity)
        {
            dropped = true;
            flash.SetActive(false);
            transform.SetParent(null, true);
            shape.enabled = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 5f;
        }
    }
}
