using UnityEngine;

namespace CalmBreach
{
    /// <summary>Werte einer Waffe. Das allgemeine Schussgefühl steht in GameFeelConfig, hier nur der Faktor der Waffe.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Weapon Data", fileName = "WeaponData")]
    public sealed class WeaponData : ScriptableObject
    {
        [Header("Allgemein")]
        public string displayName = "Sturmgewehr";
        [Tooltip("Dauerfeuer, solange die Taste gehalten wird")] public bool automatic = true;
        [Min(1f)] public float roundsPerMinute = 700f;
        [Min(1)] public int magazineSize = 30;

        [Header("Wirkung")]
        [Min(0f)] public float damage = 45f;
        [Min(1f)] public float range = 120f;
        [Tooltip("Streuung aus der Hüfte in Grad")] [Range(0f, 5f)] public float hipSpread = 0.7f;
        [Tooltip("Streuung beim Zielen in Grad")] [Range(0f, 1f)] public float aimSpread = 0.02f;

        [Tooltip("Kugeln je Schuss, mehr als eine bei Schrot")] [Min(1)] public int pellets = 1;
        [Tooltip("Streukreis der Schrotkugeln in Grad")] [Range(0f, 10f)] public float pelletSpread;
        [Tooltip("Bis zu dieser Entfernung zerstört ein Treffer das Türschloss. 0 = nie")] [Min(0f)] public float breachRange;

        [Header("Durchschlag")]
        [Tooltip("Wie viele Schichten (Wand, Tür, Leiste) eine Kugel schafft")] [Range(0, 8)] public int maxLayers = 4;
        [Tooltip("Lochradius in Trockenbau und Türen in Metern")] [Range(0.01f, 0.3f)] public float holeRadius = 0.034f;

        [Header("Gefühl (Faktor auf GameFeelConfig)")]
        [Tooltip("Hochschlag")] [Range(0f, 5f)] public float recoilFactor = 1f;
        [Tooltip("Seitlicher Anteil am Hochschlag")] [Range(0f, 3f)] public float recoilSideFactor = 1f;
        [Tooltip("Dahin zieht sie im Feuerstoß, unter 0 nach links")] [Range(-1f, 1f)] public float recoilDrift = 0.25f;
        [Tooltip("Um so viel baut sich der Feuerstoß je Schuss auf, bei 1 ist er voll")] [Range(0f, 1f)] public float recoilHeat = 0.14f;
        [Tooltip("Dieser Anteil bleibt im vollen Feuerstoß stehen, bis der Spieler gegenhält")] [Range(0f, 1f)] public float recoilStay = 0.5f;
        [Tooltip("Wie schnell sie sich fängt")] [Range(0.2f, 2f)] public float recoilRecovery = 1f;
        [Tooltip("Zusätzliche Streuung im vollen Feuerstoß in Grad")] [Range(0f, 4f)] public float bloom = 0.8f;
        [Tooltip("Sichtbarer Stoß der Waffe nach hinten")] [Range(0f, 4f)] public float kickFactor = 1f;
        [Tooltip("Wie stark die Mündung dabei steigt")] [Range(0f, 4f)] public float kickFlip = 1f;
        [Tooltip("Schwere Waffen schwingen langsamer zurück")] [Range(0.4f, 1.6f)] public float kickSpeed = 1f;
        [Range(0f, 4f)] public float impactFactor = 1f;
        [Tooltip("Faktor auf die Anlegezeit, kleiner ist schneller")] [Range(0.3f, 2f)] public float aimTimeFactor = 1f;
        [Range(0.3f, 3f)] public float casingScale = 1f;
        [Tooltip("Faktor auf das Lauftempo")] [Range(0.5f, 1.3f)] public float speedFactor = 1f;

        [Header("Nachladen")]
        [Min(0.2f)] public float reloadTime = 1.25f;
        [Tooltip("Zusatzzeit zum Durchladen, wenn das Magazin leer war")] [Min(0f)] public float chargeTime = 0.5f;
        [Tooltip("Über 0 wird Patrone für Patrone geladen, so lange dauert eine. Ein Schuss unterbricht")] [Min(0f)] public float shellTime;

        [Header("Anbauteile (das erste je Platz ist Standard)")]
        public AttachmentData[] attachments = new AttachmentData[0];

        [Header("Ton")]
        public AudioClip[] shot;
        [Tooltip("Nachhall des Raums")] public AudioClip[] shotTail;
        [Tooltip("Mit Schalldämpfer")] public AudioClip[] shotSuppressed;
        public AudioClip dryFire;
        public AudioClip magOut;
        public AudioClip magIn;
        public AudioClip boltBack;
        public AudioClip boltForward;
        [Tooltip("Hülse auf hartem Boden")] public AudioClip[] casing;
        [Tooltip("Kunststoffhülsen klingen auch auf Teppich nicht viel anders")] public bool plasticCasing;
    }
}
