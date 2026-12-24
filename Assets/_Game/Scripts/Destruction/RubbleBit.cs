using UnityEngine;

namespace CalmBreach
{
    /// <summary>Meldet den Aufprall eines Trümmerstücks.</summary>
    public sealed class RubbleBit : MonoBehaviour
    {
        Rubble owner;
        Stuff stuff;
        Rigidbody body;

        public void Set(Rubble rubble, Stuff kind)
        {
            owner = rubble;
            stuff = kind;
            if (body == null) body = GetComponent<Rigidbody>();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (owner != null) owner.Landed(transform.position, collision.relativeVelocity.magnitude, body.mass, stuff);
        }
    }
}
