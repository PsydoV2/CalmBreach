using UnityEngine;

namespace CalmBreach
{
    /// <summary>Dünnes, massives Teil wie eine Leiste oder ein Regalbrett: Kugeln gehen durch, es bleiben nur Einschusslöcher.</summary>
    public sealed class Penetrable : MonoBehaviour
    {
        [Min(0.01f)] public float maxThickness = 0.35f;
        [Range(0f, 1f)] public float damageFactor = 0.7f;

        /// <summary>Sucht den Austrittspunkt. Zu dicke Stellen halten die Kugel auf.</summary>
        public bool TryPass(Collider shape, Vector3 point, Vector3 direction, out RaycastHit exit) =>
            shape.Raycast(new Ray(point + direction * maxThickness, -direction), out exit, maxThickness - 0.001f);
    }
}
