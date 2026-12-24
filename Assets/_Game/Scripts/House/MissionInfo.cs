using UnityEngine;

namespace CalmBreach
{
    /// <summary>Beschreibung eines Einsatzes für die Auswahl im Schießstand. Die Zahlen trägt der Aufbau der Karte ein.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Einsatz", fileName = "Einsatz")]
    public sealed class MissionInfo : ScriptableObject
    {
        public string displayName = "Einsatz";
        [TextArea] public string briefing;
        [Tooltip("Name der Szene, sie muss in den Build Settings stehen")] public string scene;
        public Texture2D picture;
        [Tooltip("Je Tageszeit und Wetter ein Foto")] public Texture2D[] pictures;
        public int rooms, floors, enemies, hostages;
        [Tooltip("Zusatzziele in wenigen Worten, etwa \"Beweise sichern\"")] public string[] goals = new string[0];

        public Texture2D PictureOf(Daytime time, Weather weather)
        {
            int index = (int)time * 3 + (int)weather;
            return pictures != null && index < pictures.Length && pictures[index] != null ? pictures[index] : picture;
        }
    }

    public enum Difficulty { Gelassen, Fordernd, Meisterlich }

    /// <summary>Was die Schwierigkeit an den Gegnern ändert. Grundlage bleiben die Regler in GameFeelConfig.</summary>
    public readonly struct Challenge
    {
        /// <summary>Faktoren, 1 bedeutet keine Änderung.</summary>
        public readonly float Notice, Reaction, Accuracy, Damage;
        public readonly int ExtraShooters;
        /// <summary>Wie oft Gegner die Stellung wechseln oder dorthin schießen, wo sie den Spieler zuletzt sahen. 0 = nie.</summary>
        public readonly float Pressure;
        /// <summary>Zuschlag auf die Nerven: Je mehr, desto seltener gibt jemand auf.</summary>
        public readonly float Grit;
        /// <summary>Wie oft in einem Einsatz jemand eine Geisel bedroht.</summary>
        public readonly float Threat;

        Challenge(float notice, float reaction, float accuracy, float damage, int extraShooters, float pressure, float grit, float threat)
        {
            Notice = notice;
            Reaction = reaction;
            Accuracy = accuracy;
            Damage = damage;
            ExtraShooters = extraShooters;
            Pressure = pressure;
            Grit = grit;
            Threat = threat;
        }

        public static Challenge Of(Difficulty level) => level switch
        {
            Difficulty.Fordernd => new Challenge(0.85f, 0.8f, 1.3f, 1.25f, 1, 0.55f, 0.15f, 0.4f),
            Difficulty.Meisterlich => new Challenge(0.7f, 0.6f, 1.6f, 1.6f, 2, 0.85f, 0.3f, 0.55f),
            _ => new Challenge(1f, 1f, 1f, 1f, 0, 0.25f, 0f, 0.2f)
        };

        public static string Describe(Difficulty level) => level switch
        {
            Difficulty.Fordernd => "Gegner reagieren schneller, wechseln die Stellung und schießen auch durch dünne Wände.",
            Difficulty.Meisterlich => "Kaum Bedenkzeit, harte Treffer, und bis zu vier schießen zugleich.",
            _ => "Gegner lassen dir Zeit zum Zielen, sehen aber nach, wenn sie etwas hören."
        };
    }
}
