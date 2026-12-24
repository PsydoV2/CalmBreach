using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>Bringt das beim Aufbau berechnete Wegenetz der Karte in die Szene.</summary>
    [DefaultExecutionOrder(-300)]
    public sealed class NavMeshHolder : MonoBehaviour
    {
        /// <summary>Bereich im Wegenetz vor dem Gebäude. Nur befreite Geiseln betreten ihn, Gegner bleiben drinnen.</summary>
        public const int Outside = 3;

        public NavMeshData data;
        NavMeshDataInstance instance;

        void OnEnable() => instance = NavMesh.AddNavMeshData(data);
        void OnDisable() => instance.Remove();
    }
}
