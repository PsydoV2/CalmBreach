using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>Bringt das beim Aufbau berechnete Wegenetz der Karte in die Szene.</summary>
    [DefaultExecutionOrder(-300)]
    public sealed class NavMeshHolder : MonoBehaviour
    {
        public NavMeshData data;
        NavMeshDataInstance instance;

        void OnEnable() => instance = NavMesh.AddNavMeshData(data);
        void OnDisable() => instance.Remove();
    }
}
