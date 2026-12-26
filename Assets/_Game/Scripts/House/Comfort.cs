using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ein Stück Einrichtung im Schießstand. Es steht da, sobald es in der Laufbahn freigeschaltet ist.</summary>
    public sealed class Comfort : MonoBehaviour
    {
        [Tooltip("Name aus Career.Comforts")] public string item;
        public GameObject content;

        void OnEnable()
        {
            Career.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Career.Changed -= Refresh;

        void Refresh() => content.SetActive(Career.Owns(item));
    }
}
