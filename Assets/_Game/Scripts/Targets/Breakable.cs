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
        float returnAt = float.PositiveInfinity;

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
            Game.I.sound.Play(dull ? Game.I.sounds.impactWood : Game.I.sounds.shatter, Game.I.feel.volumeFeedback, 0.12f, center);
            SetVisible(false);
            if (returnDelay > 0f) returnAt = Time.time + returnDelay;
            Game.I.Noise(center, glass ? 12f : 7f);
            return HitResult.None;
        }

        void Update()
        {
            if (Time.time < returnAt) return;
            returnAt = float.PositiveInfinity;
            SetVisible(true);
        }

        void SetVisible(bool visible)
        {
            foreach (var visual in visuals) visual.enabled = visible;
            foreach (var shape in shapes) shape.enabled = visible;
        }
    }
}
