using UnityEngine;

namespace CalmBreach
{
    /// <summary>Alle Geräusche, die nicht zu einer bestimmten Waffe gehören.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Header("Treffer")]
        public AudioClip[] hit;
        public AudioClip headshot;
        public AudioClip kill;
        [Header("Einschläge")]
        public AudioClip[] impact;
        public AudioClip[] impactMetal;
        public AudioClip[] impactDrywall;
        public AudioClip[] impactWood;
        public AudioClip[] impactBody;
        public AudioClip[] shatter;
        [Tooltip("Brett oder Möbel zerbricht")] public AudioClip[] woodBreak;
        [Tooltip("Holzstück landet")] public AudioClip[] woodFall;
        [Tooltip("Brocken von Wand oder Keramik landet")] public AudioClip[] rubbleFall;
        [Tooltip("Patronenhülsen auf Teppich")] public AudioClip[] casingSoft;
        [Header("Körper")]
        public AudioClip[] bodyFall;
        public AudioClip[] stepConcrete;
        public AudioClip[] stepWood;
        public AudioClip[] stepCarpet;
        [Tooltip("Stoff und Riemen, bei jedem Schritt leise darunter")] public AudioClip[] stepGear;
        public AudioClip[] land;
        public AudioClip[] stance;
        [Header("Ausrüstung")]
        public AudioClip[] gearSwitch;
        public AudioClip[] aimIn;
        public AudioClip[] aimOut;
        public AudioClip[] whoosh;
        public AudioClip switchClick;
        public AudioClip ram;
        public AudioClip shieldHit;
        public AudioClip doorBurst;
        public AudioClip doorOpen;
        public AudioClip kick;
        [Header("Fokus")]
        public AudioClip focusIn;
        public AudioClip focusOut;
        [Header("Geiseln")]
        public AudioClip untie;
        public AudioClip freed;
        [Header("Rufe der Gegner")] // jeweils erst alle vom ersten Sprecher, dann dieselben vom zweiten
        [Tooltip("Hat den Spieler gesehen")] public AudioClip[] voiceNotice;
        [Tooltip("Hat etwas gehört")] public AudioClip[] voiceHold;
        [Tooltip("Hat einen Schuss gehört")] public AudioClip[] voiceAlert;
        [Tooltip("Schießt, ohne etwas zu sehen")] public AudioClip[] voiceFire;
        [Tooltip("Wechselt den Platz")] public AudioClip[] voiceMove;
        [Tooltip("Geht in Deckung")] public AudioClip[] voiceCover;
        [Tooltip("Ein anderer ist gefallen")] public AudioClip[] voiceDown;
        public AudioClip[] voiceGrenade;
        public AudioClip[] voiceHurt;
        public AudioClip[] voiceDeath;
        [Header("Umgebung")]
        public AudioClip[] birds;
        public AudioClip[] crickets;
        public AudioClip[] wind;
        public AudioClip[] thunder;
        public AudioClip[] creaks;
        [Tooltip("Schleife")] public AudioClip rain;
        [Header("Heli")]
        [Tooltip("Schleife")] public AudioClip rotor;
        public AudioClip ropeSlide;
        [Header("Granaten")]
        public AudioClip grenadePin;
        public AudioClip grenadeSpoon;
        [Tooltip("Magazinwechsel eines Gegners")] public AudioClip enemyMagOut, enemyMagIn;
        public AudioClip[] grenadeBounce;
        public AudioClip explosion;
        public AudioClip explosionTail;
        public AudioClip flashbang;
        public AudioClip flashbangTail;
        [Header("Festnehmen")]
        [Tooltip("Gibt auf")] public AudioClip[] voiceSurrender;
        [Tooltip("Der Spieler fordert zum Aufgeben auf")] public AudioClip[] voiceCall;
        [Tooltip("Bedroht eine Geisel")] public AudioClip[] voiceThreaten;
        [Tooltip("Gefesselte Geisel ruft gedämpft um Hilfe, zwei Einträge je Stimme")] public AudioClip[] voiceHelp;
        [Tooltip("Befreite Geisel bedankt sich, ein Eintrag je Stimme")] public AudioClip[] voiceHostage;
        [Tooltip("Antwort auf \"Komm mit\", ein Eintrag je Stimme")] public AudioClip[] voiceFollow;
        [Tooltip("Antwort auf \"Warte hier\", ein Eintrag je Stimme")] public AudioClip[] voiceStay;
        [Tooltip("Waffe fällt auf den Boden")] public AudioClip[] gunDrop;
        [Tooltip("Kabelbinder zuziehen")] public AudioClip zipTie;
        [Header("Einsatzgerät")]
        [Tooltip("Rauchgranate zündet")] public AudioClip smokePop;
        [Tooltip("Rauch strömt aus, einmalig")] public AudioClip smokeHiss;
        [Tooltip("Sprengladung andrücken")] public AudioClip chargePlace;
        [Tooltip("Zünder scharf")] public AudioClip chargeArm;
        [Tooltip("Türsprengung nah")] public AudioClip chargeBlast;
        [Tooltip("Türsprengung Nachhall")] public AudioClip chargeTail;
        [Tooltip("Türkamera durchschieben")] public AudioClip cameraIn;
        [Tooltip("Türkamera zurückziehen")] public AudioClip cameraOut;
        [Header("Granatwerfer und Gas")]
        [Tooltip("Granatwerfer nah")] public AudioClip[] launcherShot;
        [Tooltip("Granatwerfer Nachhall")] public AudioClip[] launcherTail;
        [Tooltip("Trommel eine Kammer weiter")] public AudioClip[] launcherTurn;
        [Tooltip("Zum Laden aufklappen")] public AudioClip launcherOpen;
        [Tooltip("Patrone einschieben")] public AudioClip[] launcherLoad;
        [Tooltip("Zuklappen")] public AudioClip launcherClose;
        [Tooltip("Husten im Tränengas")] public AudioClip[] cough;
        [Tooltip("Gasmaske aufsetzen")] public AudioClip maskOn;
        [Tooltip("Gasmaske absetzen")] public AudioClip maskOff;
        [Tooltip("Ein Atemzug durch den Filter")] public AudioClip[] maskBreath;
        [Tooltip("Stromkasten: aus und an")] public AudioClip powerOff, powerOn;
        [Header("Ziele")]
        [Tooltip("Beweis einstecken")] public AudioClip[] evidenceTake;
        [Tooltip("Leises mechanisches Ticken, ein Schlag")] public AudioClip bombTick;
        [Tooltip("Draht durchtrennen")] public AudioClip bombSnip;
        [Tooltip("Entschärft")] public AudioClip bombSafe;
        [Tooltip("Große Glaswand zerspringt")] public AudioClip[] glassPane;
        [Header("Musik")]
        [Tooltip("Schleife für Schießstand und Menüs")] public AudioClip musicRange;
        [Tooltip("Ruhigere Schleife im Einsatz")] public AudioClip musicMission;
        [Tooltip("Weitere Stücke für den Einsatz, sie wechseln sich ab")] public AudioClip[] musicMore;
        [Tooltip("Schleife für die Auswertung")] public AudioClip musicResult;
        [Header("Menü")]
        public AudioClip uiHover;
        public AudioClip uiClick;
        public AudioClip uiTab;
        public AudioClip uiEquip;
        public AudioClip uiBack;
        public AudioClip uiConfirm;
    }
}
