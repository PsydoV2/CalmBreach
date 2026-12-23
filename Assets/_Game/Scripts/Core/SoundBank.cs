using UnityEngine;

namespace CalmBreach
{
    /// <summary>Alle Geräusche, die nicht zu einer bestimmten Waffe gehören.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        public AudioClip[] hit;
        public AudioClip headshot;
        public AudioClip kill;
        public AudioClip[] casing;
        public AudioClip[] impact;
        public AudioClip[] impactMetal;
        public AudioClip[] impactDrywall;
        public AudioClip[] impactWood;
        public AudioClip[] impactBody;
        public AudioClip[] shatter;
        public AudioClip[] bodyFall;
        public AudioClip[] footstep;
        public AudioClip ambience;
    }
}
