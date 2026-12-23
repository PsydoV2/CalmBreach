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
        [Header("Rufe der Gegner")]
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
        public AudioClip[] grenadeBounce;
        public AudioClip explosion;
        public AudioClip explosionTail;
        public AudioClip flashbang;
        public AudioClip flashbangTail;
        [Header("Menü")]
        public AudioClip uiHover;
        public AudioClip uiClick;
        public AudioClip uiTab;
        public AudioClip uiEquip;
        public AudioClip uiBack;
        public AudioClip uiConfirm;
    }
}
