using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Zusätzliches Ziel eines Einsatzes. Liegt irgendwo in der Szene, Mission findet es beim Start selbst.
    /// Der Einsatz endet erst, wenn jedes Ziel geschafft oder verfehlt ist.
    /// </summary>
    public abstract class Objective : MonoBehaviour
    {
        /// <summary>Kurz für Anzeige und Auswertung, zum Beispiel "Beweise".</summary>
        public abstract string Label { get; }
        /// <summary>Stand, zum Beispiel "1/3" oder "offen".</summary>
        public abstract string Status { get; }
        public abstract bool Done { get; }
        /// <summary>Nicht mehr zu schaffen. Kostet den besten Rang.</summary>
        public virtual bool Failed => false;
        /// <summary>Verfehlen bricht den Einsatz ab.</summary>
        public virtual bool Critical => false;
    }
}
