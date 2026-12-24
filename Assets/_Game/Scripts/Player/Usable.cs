using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Etwas, das der Spieler mit gehaltenem F benutzt: Geisel befreien, festnehmen, Beweise sichern, entschärfen.
    /// Interaction sucht sich das passende Ding selbst, neue Dinge brauchen dort keine eigene Zeile.
    /// </summary>
    public abstract class Usable : MonoBehaviour
    {
        static readonly List<Usable> all = new List<Usable>();
        public static IReadOnlyList<Usable> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => all.Clear();

        /// <summary>Lässt sich gerade benutzen.</summary>
        public abstract bool Ready { get; }
        /// <summary>Text neben der Taste, zum Beispiel "Halten: Geisel befreien".</summary>
        public abstract string UseHint { get; }
        /// <summary>Hierhin muss man schauen. Von hier zum Auge muss freie Sicht sein.</summary>
        public abstract Vector3 UsePoint { get; }
        /// <summary>So genau muss man hinschauen, 1 ist genau darauf.</summary>
        public virtual float Facing => 0.55f;
        /// <summary>0 bis 1.</summary>
        public abstract float Progress { get; }
        /// <summary>Wird bei gehaltener Taste jedes Bild aufgerufen.</summary>
        public abstract void Use(float seconds);

        protected virtual void OnEnable() => all.Add(this);
        protected virtual void OnDisable() => all.Remove(this);
    }
}
