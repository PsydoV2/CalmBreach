using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Stimme eines Gegners. Jeder gehört zu einem der Sprecher und hat seine eigene Tonlage, nie reden zwei zugleich, und wer fällt,
    /// verstummt mitten im Wort. Kein Ruf kommt bald wieder, egal von wem: Nebensächliches bleibt dann ungesagt, Wichtiges nimmt den ältesten.
    /// </summary>
    public sealed class EnemyVoice
    {
        public const int Speakers = 4;
        const float SharedGap = 0.9f, CasualGap = 3f; // Nebensächliches braucht mehr Ruhe davor
        const float OwnGap = 4f;
        const float Fresh = 30f, Stale = 14f; // so lange gilt ein Ruf als eben gehört, und so früh darf notfalls keiner wiederkommen

        readonly Enemy owner;
        readonly int speaker = Random.Range(0, Speakers);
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

        /// <summary>Ruft eine der Zeilen, wenn gerade niemand sonst redet. chance unter 1 heißt: nur nebenbei, das darf auch ausfallen.</summary>
        public bool Say(AudioClip[] lines, float chance = 1f)
        {
            var mission = Game.I.mission;
            if (lines == null || lines.Length == 0) return false;
            bool casual = chance < 1f;
            if (!owner.Alive || Time.time < next || Time.time < mission.VoicesFreeAt + (casual ? CasualGap : 0f) || Random.value > chance) return false;
            int own = lines.Length / Speakers;
            var line = Pick(lines, own * speaker, own, mission.Heard, out float age);
            if (casual && age < Stale) return false;
            Speak(line, 1f);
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
            Speak(Pick(sounds, 0, sounds.Length, Game.I.mission.Heard, out _), 0.75f);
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

        /// <summary>Etwas, das lange keiner gerufen hat, zufällig gewählt. Ist alles noch frisch im Ohr, dann das Älteste davon.</summary>
        static AudioClip Pick(AudioClip[] lines, int from, int count, Dictionary<string, float> heard, out float age)
        {
            AudioClip best = null;
            float top = -1f;
            age = 0f;
            for (int i = from; i < from + count; i++)
            {
                float since = heard.TryGetValue(Word(lines[i]), out float at) ? Time.time - at : float.MaxValue;
                float value = since > Fresh ? Fresh + Random.value : since;
                if (value <= top) continue;
                top = value;
                best = lines[i];
                age = since;
            }
            return best;
        }

        /// <summary>Derselbe Ruf aus anderem Mund zählt als derselbe. Schmerzlaute haben keine Worte, da zählt jede Aufnahme für sich.</summary>
        static string Word(AudioClip line) => line.name.StartsWith("voice_hurt") || line.name.StartsWith("voice_death") ? line.name : line.name.Substring(0, line.name.LastIndexOf('_'));

        void Speak(AudioClip line, float volume)
        {
            clip = line;
            Game.I.mission.Heard[Word(line)] = Time.time;
            source = Game.I.sound.Say(line, Game.I.feel.volumeVoices * volume, pitch, owner.Head);
        }
    }
}
