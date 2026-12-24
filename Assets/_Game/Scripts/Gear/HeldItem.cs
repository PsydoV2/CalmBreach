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
        [Tooltip("Wohin er beim Wegstecken verschwindet")] public Vector3 stowPosition = new Vector3(0.02f, -0.36f, -0.06f), stowEuler = new Vector3(32f, -10f, 14f);

        /// <summary>Gezogen und einsatzbereit.</summary>
        public virtual bool Ready { get; set; }
        /// <summary>Die Schusswaffe dieses Gegenstands, falls es eine gibt.</summary>
        public virtual Weapon Gun => null;
        public virtual float AimBlend => 0f;
        /// <summary>So weit ist die Waffe überhaupt im Anschlag, über das Visier oder gekippt.</summary>
        public virtual float Raised => AimBlend;
        /// <summary>Vorderste Spitze in eigenen Koordinaten. Sie soll nicht in Wände ragen. 0 = egal.</summary>
        public virtual Vector3 Tip => Vector3.zero;
        /// <summary>Faktor auf das Sichtfeld beim Zielen, kleiner als 1 vergrößert.</summary>
        public virtual float Zoom => 1f;
        public virtual float SpeedFactor => 1f;
        /// <summary>Diese Hand wird gerade anderweitig gebraucht.</summary>
        public GameObject HiddenHand { get; set; }

        public virtual void SetTrigger(bool held, bool pressed) { }
        public virtual void SetAim(bool held) { }
        /// <summary>Um 45 Grad gekippt halten, um mit dem Laser zu zielen.</summary>
        public virtual void SetCant(bool held) { }
        public virtual void Reload() { }
        public virtual void Bash() { }
        public virtual void Show(bool visible) => gameObject.SetActive(visible);
    }
}
