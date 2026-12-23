using UnityEngine;

namespace CalmBreach
{
    /// <summary>Körperteil einer Zielpuppe.</summary>
    public sealed class Hitbox : MonoBehaviour, IHittable
    {
        public TargetDummy owner;
        public Rigidbody body;
        public float damageFactor = 1f;
        public bool head;

        public HitResult TakeHit(in HitInfo hit) => owner.TakeHit(hit, this);

        void OnCollisionEnter(Collision collision) => owner.OnBoneCollision(collision);
    }
}
