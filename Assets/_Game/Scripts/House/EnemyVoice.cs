using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Stimme eines Gegners. Jeder hat seine eigene Tonlage, nie reden zwei zugleich, und wer fällt, verstummt mitten im Wort.
    /// </summary>
    public sealed class EnemyVoice
    {
        const float SharedGap = 0.9f;
        const float OwnGap = 4f;

        readonly Enemy owner;
        readonly float pitch = Random.Range(0.88f, 1.06f);
        AudioSource source;
        AudioClip clip;
        AudioClip[] later;
        float laterAt;
        float next;

        public EnemyVoice(Enemy owner) => this.owner = owner;

        public bool Speaking => source != null && source.isPlaying && source.clip == clip;
        /// <summary>Zuletzt gerufene Zeile.</summary>
        public AudioClip Last => clip;

        /// <summary>Ruft eine der Zeilen, wenn gerade niemand sonst redet.</summary>
        public bool Say(AudioClip[] lines, float chance = 1f)
        {
            var mission = Game.I.mission;
            if (lines == null || lines.Length == 0) return false;
            if (!owner.Alive || Time.time < next || Time.time < mission.VoicesFreeAt || Random.value > chance) return false;
            Speak(lines[Random.Range(0, lines.Length)], 1f);
            next = Time.time + OwnGap;
            mission.VoicesFreeAt = Time.time + clip.length + SharedGap;
            return true;
        }

        /// <summary>Wichtiger Ruf mit einer Schrecksekunde davor.</summary>
        public void SayLater(AudioClip[] lines, float delay)
        {
            later = lines;
            laterAt = Time.time + delay;
        }

        /// <summary>Wichtiger Ruf: bricht den eigenen Satz ab und wartet nur, bis kein anderer mehr redet.</summary>
        public void Insist(AudioClip[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            float free = Game.I.mission.VoicesFreeAt;
            if (Speaking) Game.I.mission.VoicesFreeAt = free = Time.time;
            Hush();
            next = 0f;
            if (!Say(lines)) SayLater(lines, Mathf.Clamp(free - Time.time, 0f, 2.5f) + 0.05f);
        }

        /// <summary>Schmerzlaut, geht immer vor.</summary>
        public void Cry(AudioClip[] sounds)
        {
            Hush();
            Speak(sounds[Random.Range(0, sounds.Length)], 0.75f);
        }

        public void Hush()
        {
            if (Speaking) source.Stop();
            later = null;
        }

        public void Update()
        {
            if (later == null || Time.time < laterAt) return;
            Insist(later);
        }

        void Speak(AudioClip line, float volume)
        {
            clip = line;
            source = Game.I.sound.Say(line, Game.I.feel.volumeVoices * volume, pitch, owner.Head);
        }
    }
}
