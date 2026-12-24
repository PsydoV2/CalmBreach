using UnityEngine;

namespace CalmBreach
{
    /// <summary>Deko, die bei einem Treffer in Splitter zerspringt und später wieder auftaucht.</summary>
    public sealed class Breakable : MonoBehaviour, IHittable
    {
        public Color shardColor = Color.white;
        [Tooltip("0 = bleibt zerbrochen")] public float returnDelay = 8f;
        [Tooltip("Scheibe: Kugeln und Blicke gehen hindurch")] public bool glass;
        [Tooltip("Glaswand im Haus: spiegelt nicht, auch Ahnungslose sehen hindurch")] public bool clear;
        [Tooltip("Pappe und Latten: bricht dumpf statt klirrend")] public bool dull;

        Renderer[] visuals;
        Collider[] shapes;
        GlassWall wall;
        float returnAt = float.PositiveInfinity, fallAt = float.PositiveInfinity;
        bool gone;

        void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>();
            shapes = GetComponentsInChildren<Collider>();
            wall = GetComponent<GlassWall>();
        }

        public HitResult TakeHit(in HitInfo hit)
        {
            if (wall != null)
            {
                wall.Shatter(hit);
                SetVisible(false);
                return HitResult.None;
            }
            var center = visuals[0].bounds.center;
            Game.I.fx.Shards(center, hit.Direction, shardColor, glass ? 40 : 16);
            Game.I.fx.Dust(center, -hit.Direction, 4);
            if (dull) Burst(hit, center);
            Game.I.sound.Play(dull ? Game.I.sounds.impactWood : Game.I.sounds.shatter, Game.I.feel.volumeFeedback, 0.12f, center);
            SetVisible(false);
            if (returnDelay > 0f && !gone) returnAt = Time.time + returnDelay;
            Game.I.Noise(center, glass ? 12f : 7f);
            return HitResult.None;
        }

        /// <summary>Pappe reißt in große Stücke, die liegen bleiben.</summary>
        void Burst(in HitInfo hit, Vector3 center)
        {
            var body = visuals[0].transform;
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            var size = Vector3.Scale(box.size, transform.lossyScale);
            for (int i = 0; i < 7; i++)
            {
                var normal = body.rotation * (i % 3 == 0 ? Vector3.right : i % 3 == 1 ? Vector3.up : Vector3.forward) * (i % 2 == 0 ? 1f : -1f);
                var at = center + Vector3.Scale(normal, body.rotation * size * 0.4f) + Random.insideUnitSphere * 0.08f;
                Game.I.fx.Rubble.Chunk(at, normal, Random.Range(0.45f, 0.85f) * Mathf.Min(size.x, size.y), 0.012f, visuals[0].sharedMaterial, visuals[0].sharedMaterial, hit.Direction * Random.Range(0.6f, 2.4f) + normal * 0.8f + Vector3.up * 0.6f, Stuff.Papier);
            }
        }

        /// <summary>Der Boden darunter bricht weg: Kurz darauf zerspringt es unten.</summary>
        public void Topple()
        {
            if (gone || wall != null || !shapes[0].enabled) return;
            gone = true;
            fallAt = Time.time + Random.Range(0.02f, 0.16f);
        }

        /// <summary>Für den Schießstand: wieder heil an seinem Platz.</summary>
        public void Restore()
        {
            if (wall != null) return;
            gone = false;
            returnAt = fallAt = float.PositiveInfinity;
            SetVisible(true);
        }

        void Update()
        {
            if (Time.time >= fallAt)
            {
                fallAt = float.PositiveInfinity;
                if (shapes[0].enabled) TakeHit(new HitInfo { Point = transform.position, Normal = Vector3.up, Direction = Vector3.down, Damage = 1f });
                returnAt = float.PositiveInfinity;
            }
            if (Time.time < returnAt) return;
            returnAt = float.PositiveInfinity;
            if (!gone) SetVisible(true);
        }

        void SetVisible(bool visible)
        {
            foreach (var visual in visuals) visual.enabled = visible;
            foreach (var shape in shapes) shape.enabled = visible;
        }
    }
}
