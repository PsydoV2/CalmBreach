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

        [Tooltip("Je Etage ein Grundriss, Norden ist oben")] public Texture2D[] plans = new Texture2D[0];
        [Tooltip("Ausschnitt der Welt auf dem untersten Grundriss und auf den übrigen")] public Rect grounds, house;
        [Tooltip("Plätze, an denen der Einsatz beginnen kann. Der erste liegt am Fahrzeug")] public StartPoint[] starts = new StartPoint[0];
        [Tooltip("Türen und Tore nach draußen")] public Vector2[] entrances = new Vector2[0];
        public Vector2 fuseBox;

        /// <summary>Der gewählte Startplatz. Unbekanntes fällt auf den Platz am Fahrzeug zurück.</summary>
        public StartPoint StartOf(string name)
        {
            foreach (var start in starts)
                if (start.name == name) return start;
            return starts.Length > 0 ? starts[0] : null;
        }

        /// <summary>Auf höheren Stufen kommt Verstärkung dazu.</summary>
        public int EnemiesAt(Difficulty level) => enemies + Challenge.Of(level).Extra(enemies);

        public Texture2D PictureOf(Daytime time, Weather weather)
        {
            int index = (int)time * 3 + (int)weather;
            return pictures != null && index < pictures.Length && pictures[index] != null ? pictures[index] : picture;
        }
    }

    /// <summary>Hier kann ein Einsatz beginnen.</summary>
    [System.Serializable]
    public sealed class StartPoint
    {
        public string name;
        public Vector3 position;
        [Tooltip("Blickrichtung, 0 ist Norden")] public float yaw;

        public StartPoint(string name, Vector3 position, float yaw)
        {
            this.name = name;
            this.position = position;
            this.yaw = yaw;
        }
    }

    public enum Difficulty { Gelassen, Fordernd, Meisterlich }

    /// <summary>Was die Schwierigkeit an den Gegnern ändert. Grundlage bleiben die Regler in GameFeelConfig, 1 bedeutet dort keine Änderung.</summary>
    public sealed class Challenge
    {
        /// <summary>Faktoren auf Bemerken, Reaktionszeit, Trefferchance und Schaden.</summary>
        public float Notice = 1f, Reaction = 1f, Accuracy = 1f, Damage = 1f;
        public int ExtraShooters;
        /// <summary>Wie oft Gegner handeln, sobald sie den Spieler aus dem Blick verlieren. 0 = nie.</summary>
        public float Pressure = 0.25f;
        /// <summary>Zuschlag auf die Nerven: Je mehr, desto seltener gibt jemand auf.</summary>
        public float Grit;
        /// <summary>Wie oft in einem Einsatz jemand eine Geisel bedroht.</summary>
        public float Threat = 0.2f;

        /// <summary>Zielt mit der Zeit besser, schießt auf Geräusche und nutzt das Nachladen des Spielers aus.</summary>
        public bool Skilled;
        /// <summary>Faktor auf die Reaktionszeit, wenn der Spieler dort wieder auftaucht, wo er schon war.</summary>
        public float Recall = 1f;
        /// <summary>Faktor auf Feuerpausen und die Zeit hinter der Deckung.</summary>
        public float Pause = 1f;
        public int LongerBursts;
        /// <summary>Wie oft er nach einem Feuerstoß in Deckung geht.</summary>
        public float Caution = 0.6f;
        /// <summary>Wie oft er den Spieler umgeht, nachstößt oder zur Seite ausweicht.</summary>
        public float Push;
        /// <summary>Wie oft er eine Granate wirft, wie viele es im ganzen Einsatz sind und wie lange sie liegen bleiben.</summary>
        public float Throw;
        public int Grenades;
        public float Fuse = 2.5f;
        /// <summary>Tempo beim Suchen, wie viele zugleich suchen und wie weit ein Hilferuf reicht.</summary>
        public float Pace = 1.6f;
        public int Searchers;
        /// <summary>Wie viele zugleich vorstoßen, während die anderen ihre Deckung halten, und wie schnell sie in Deckung rennen.</summary>
        public int Rushers;
        public float Dash = 2.6f;
        public float Reach = 1f;
        /// <summary>Faktor auf die Erholung des Spielers.</summary>
        public float Recovery = 1f;
        /// <summary>Zusätzliche Gegner als Anteil derer, die ohnehin da sind.</summary>
        public float Backup;
        /// <summary>Anteil der Gegner mit Gasmaske. Karten können etwas aufschlagen.</summary>
        public float Masks;

        public int Extra(int enemies) => Mathf.RoundToInt(enemies * Backup);

        static readonly Challenge calm = new Challenge();
        static readonly Challenge firm = new Challenge
        {
            Notice = 0.8f, Reaction = 0.75f, Accuracy = 1.5f, Damage = 1.4f, ExtraShooters = 1, Pressure = 0.65f, Grit = 0.25f, Threat = 0.4f,
            Skilled = true, Recall = 0.7f, Pause = 0.4f, LongerBursts = 1, Caution = 0.5f, Push = 0.3f, Rushers = 1, Dash = 3f, Throw = 0.25f, Grenades = 2, Fuse = 2.4f,
            Pace = 2.1f, Searchers = 0, Reach = 1.6f, Recovery = 1.35f, Backup = 0.15f, Masks = 0.12f
        };
        static readonly Challenge masterly = new Challenge
        {
            Notice = 0.5f, Reaction = 0.5f, Accuracy = 1.62f, Damage = 1.9f, ExtraShooters = 2, Pressure = 0.95f, Grit = 0.55f, Threat = 0.55f,
            Skilled = true, Recall = 0.55f, Pause = 0.24f, LongerBursts = 2, Caution = 0.4f, Push = 0.6f, Rushers = 1, Dash = 3.6f, Throw = 0.55f, Grenades = 5, Fuse = 1.7f,
            Pace = 2.6f, Searchers = 0, Reach = 2.4f, Recovery = 1.9f, Backup = 0.35f, Masks = 0.25f
        };

        public static Challenge Of(Difficulty level) => level switch
        {
            Difficulty.Fordernd => firm,
            Difficulty.Meisterlich => masterly,
            _ => calm
        };

        public static string Describe(Difficulty level) => level switch
        {
            Difficulty.Fordernd => "Mehr Gegner. Fällt ein Schuss, gehen sie in Deckung und feuern von dort zurück. Granaten treiben sie heraus.",
            Difficulty.Meisterlich => "Ein Drittel mehr Gegner, die kaum danebenschießen. Sie halten ihre Deckung, während einer dich umgeht, und werfen Granaten. Nimm selbst genug mit.",
            _ => "Gegner lassen dir Zeit zum Zielen, sehen aber nach, wenn sie etwas hören."
        };
    }
}
