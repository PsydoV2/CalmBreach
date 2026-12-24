using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Eine Hand des Spielers: Finger öffnen und schließen sich, der Zeigefinger liegt am Abzug oder gestreckt daneben,
    /// und der Unterarm zeigt immer zum Ellbogen, egal wohin die Hand greift.
    /// </summary>
    [DefaultExecutionOrder(58)] // nach allem, was Gegenstände bewegt
    public sealed class Hand : MonoBehaviour
    {
        public const float Upper = 0.34f;

        public Transform eye;
        [Tooltip("Beginnt am Handgelenk und liegt entlang +Y")] public Transform arm;
        [Tooltip("Beginnt am Ellbogen und liegt entlang +Y zur Schulter")] public Transform upper;
        public float forearm = 0.41f;
        [Tooltip("Schulter in Koordinaten der Kamera")] public Vector3 shoulder = new Vector3(0.2f, -0.36f, -0.04f);
        public Transform fingers, thumb, trigger;
        [Tooltip("Drehung bei offener Hand")] public Vector3 fingersOpen, thumbOpen;
        [Tooltip("Drehung vom Rahmen an den Abzug, danach die beim Abdrücken")] public Vector3 triggerOn, triggerPull;

        Quaternion armRest, fingersRest, thumbRest, triggerRest;
        float open, openSpeed, onTrigger, onSpeed;

        /// <summary>0 = Faust um den Gegenstand, 1 = offen.</summary>
        public float Open { get; set; }
        /// <summary>0 = Finger lang am Rahmen, 1 = am Abzug.</summary>
        public float OnTrigger { get; set; }
        /// <summary>1 = durchgedrückt.</summary>
        public float Squeeze { get; set; }
        /// <summary>Handgelenk in Koordinaten der Kamera, wie es im Bild steht.</summary>
        public Vector3 Wrist => eye.InverseTransformPoint(arm.position) / transform.lossyScale.x;
        /// <summary>Ellbogen in Koordinaten der Kamera.</summary>
        public Vector3 Elbow { get; private set; }

        void Awake()
        {
            armRest = arm.localRotation;
            if (fingers != null) fingersRest = fingers.localRotation;
            if (thumb != null) thumbRest = thumb.localRotation;
            if (trigger != null) triggerRest = trigger.localRotation;
        }

        void OnDisable()
        {
            open = openSpeed = onTrigger = onSpeed = 0f;
            Open = Squeeze = 0f;
        }

        void LateUpdate()
        {
            float dt = Game.I.clock.PlayerDelta;
            if (dt > 0f)
            {
                open = Mathf.SmoothDamp(open, Open, ref openSpeed, 0.03f, Mathf.Infinity, dt);
                onTrigger = Mathf.SmoothDamp(onTrigger, OnTrigger, ref onSpeed, 0.05f, Mathf.Infinity, dt);
            }
            if (fingers != null) fingers.localRotation = fingersRest * Quaternion.Euler(fingersOpen * open);
            if (thumb != null) thumb.localRotation = thumbRest * Quaternion.Euler(thumbOpen * open);
            if (trigger != null) trigger.localRotation = triggerRest * Quaternion.Euler(triggerOn * onTrigger + triggerPull * Squeeze);
            Bend();
        }

        /// <summary>Schulter, Ellbogen und Handgelenk bilden ein Dreieck, der Ellbogen hängt nach unten außen.</summary>
        void Bend()
        {
            var wrist = Wrist;
            var way = wrist - shoulder;
            var direction = way.normalized;
            // Greift er weiter, als der Arm lang ist, geht die Schulter mit.
            float reach = Mathf.Clamp(way.magnitude, 0.12f, Upper + forearm - 0.004f);
            var pivot = wrist - direction * reach;
            float cos = Mathf.Clamp((Upper * Upper + reach * reach - forearm * forearm) / (2f * Upper * reach), -1f, 1f);
            var hang = Vector3.ProjectOnPlane(new Vector3(Mathf.Sign(shoulder.x) * 0.45f, -1f, -0.15f), direction).normalized;
            Elbow = pivot + (direction * cos + hang * Mathf.Sqrt(1f - cos * cos)) * Upper;
            upper.SetPositionAndRotation(eye.TransformPoint(Elbow * transform.lossyScale.x), Quaternion.FromToRotation(Vector3.up, eye.TransformDirection(pivot - Elbow)));

            var rest = transform.rotation * armRest;
            arm.rotation = Quaternion.FromToRotation(rest * Vector3.up, eye.TransformDirection(Elbow - wrist)) * rest;
        }
    }
}
