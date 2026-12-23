using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Wie ein Gegenstand im Ausrüstungsmenü gezeigt wird.</summary>
    [Serializable]
    public struct InspectPose
    {
        [Tooltip("Mitte des Gegenstands in eigenen Koordinaten")] public Vector3 center;
        [Tooltip("Gedachter Abstand zur Kamera in Metern")] public float distance;
        [Tooltip("Zusätzliche Drehung in Grad, 0 zeigt die Seite")] public float turn;
    }

    /// <summary>Alles, was der Spieler in den Händen halten kann.</summary>
    public abstract class HeldItem : MonoBehaviour
    {
        public string label;
        [Tooltip("Kurzer Zusatz unter dem Namen in der Anzeige")] public string hint;
        [Tooltip("Für das Menü, in Farbe")] public Texture2D icon;
        [Tooltip("Für die Anzeige im Spiel, hell zum Einfärben")] public Texture2D hudIcon;
        public InspectPose inspect;
        [Tooltip("Werden im Ausrüstungsmenü ausgeblendet")] public GameObject[] hands;

        /// <summary>Gezogen und einsatzbereit.</summary>
        public virtual bool Ready { get; set; }
        /// <summary>Die Schusswaffe dieses Gegenstands, falls es eine gibt.</summary>
        public virtual Weapon Gun => null;
        public virtual float AimBlend => 0f;
        /// <summary>Faktor auf das Sichtfeld beim Zielen, kleiner als 1 vergrößert.</summary>
        public virtual float Zoom => 1f;
        public virtual float SpeedFactor => 1f;
        /// <summary>Diese Hand wird gerade anderweitig gebraucht.</summary>
        public GameObject HiddenHand { get; set; }

        public virtual void SetTrigger(bool held, bool pressed) { }
        public virtual void SetAim(bool held) { }
        public virtual void Reload() { }
        public virtual void Bash() { }
        public virtual void Show(bool visible) => gameObject.SetActive(visible);
    }
}
