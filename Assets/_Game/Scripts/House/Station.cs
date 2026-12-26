using UnityEngine;

namespace CalmBreach
{
    /// <summary>Etwas zum Davorstellen im Schießstand: Wer hinschaut und F drückt, öffnet ein Menü.</summary>
    public abstract class Station : MonoBehaviour
    {
        /// <summary>Text neben der Taste.</summary>
        public abstract string UseHint { get; }
        public abstract void Open();
    }
}
