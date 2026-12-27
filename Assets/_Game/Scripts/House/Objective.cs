using System.Collections.Generic;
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
        /// <summary>Stand, zum Beispiel "1/3".</summary>
        public abstract string Status { get; }
        /// <summary>Was in der Übersicht steht, zum Beispiel "Beweise sichern".</summary>
        public abstract string Task { get; }
        /// <summary>Wie viel davon noch offen ist, 0 = erledigt.</summary>
        public abstract int Remaining { get; }
        /// <summary>Zusatz in der Übersicht, zum Beispiel "von 3".</summary>
        public virtual string Detail => "";
        /// <summary>Wie eines davon am Fundort heißt, zum Beispiel "Beweis".</summary>
        public virtual string Thing => Label;
        /// <summary>Wo noch etwas offen ist. Daraus werden die Wegweiser (Leads).</summary>
        public virtual IEnumerable<Vector3> Places => System.Array.Empty<Vector3>();
        public abstract bool Done { get; }
        /// <summary>Nicht mehr zu schaffen. Kostet den besten Rang.</summary>
        public virtual bool Failed => false;
        /// <summary>Verfehlen bricht den Einsatz ab.</summary>
        public virtual bool Critical => false;
    }
}
