using UnityEngine;

namespace CalmBreach
{
    /// <summary>Deko, die bei einem Treffer in Splitter zerspringt und später wieder auftaucht.</summary>
    public sealed class Breakable : MonoBehaviour, IHittable
    {
        public Color shardColor = Color.white;
        public float returnDelay = 8f;

        Renderer[] visuals;
        Collider[] shapes;
        float returnAt = float.PositiveInfinity;

        void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>();
            shapes = GetComponentsInChildren<Collider>();
        }

        public HitResult TakeHit(in HitInfo hit)
        {
            var center = visuals[0].bounds.center;
            Game.I.fx.Shards(center, hit.Direction, shardColor, 16);
            Game.I.fx.Dust(center, -hit.Direction, 4);
            Game.I.sound.Play(Game.I.sounds.shatter, Game.I.feel.volumeFeedback, 0.12f, center);
            SetVisible(false);
            returnAt = Time.time + returnDelay;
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
