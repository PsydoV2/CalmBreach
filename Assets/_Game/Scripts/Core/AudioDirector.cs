using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Spielt alle Geräusche. Was in der Welt passiert, wird mit der Entfernung leiser und dumpfer, hinter Wänden erst recht,
    /// und klingt im Raum nach. Schüsse bringen ihren eigenen, aus der Halle berechneten Nachhall mit.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const int VoiceCount = 40;
        const int TailCount = 3;
        const float FullDistance = 2.5f;
        const float MaxDistance = 60f;
        const float Audible = 0.12f; // darunter versteht man auch mit guten Ohren kein Wort mehr
        const int WallMask = Layers.ShotMask & ~(1 << Layers.Target);

        [Tooltip("Nachhall des Raums, in dem der Spieler steht")] public AudioReverbZone room;

        Voice[] voices;
        AudioSource[] tails;
        AudioLowPassFilter tone;
        HelmetFilter helmet;
        Transform ear;
        int nextVoice;
        readonly Dictionary<AudioClip[], int> lastPick = new Dictionary<AudioClip[], int>();
        int tail;
        float muffle;

        /// <summary>Aktiver Gehörschutz: Schritte und Stimmen rücken deutlich näher.</summary>
        public bool KeenEars { get; set; }

        struct Voice
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public float Pitch;
        }

        void Awake()
        {
            var falloff = new AnimationCurve();
            for (int i = 0; i <= 16; i++)
            {
                float part = i / 16f;
                float distance = Mathf.Lerp(FullDistance, MaxDistance, part * part);
                falloff.AddKey(new Keyframe(distance / MaxDistance, Mathf.Pow(FullDistance / distance, 0.7f) * (1f - Mathf.Pow(part, 6f))));
            }
            for (int i = 0; i < falloff.length; i++) falloff.SmoothTangents(i, 0f);

            voices = new Voice[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var source = NewSource("Stimme " + i);
                source.maxDistance = MaxDistance;
                source.rolloffMode = AudioRolloffMode.Custom;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, falloff);
                source.spread = 25f;
                voices[i] = new Voice { Source = source, Filter = source.gameObject.AddComponent<AudioLowPassFilter>(), Pitch = 1f };
                voices[i].Filter.enabled = false;
            }

            tails = new AudioSource[TailCount];
            for (int i = 0; i < TailCount; i++)
            {
                tails[i] = NewSource("Nachhall " + i);
                tails[i].reverbZoneMix = 0f;
                tails[i].priority = 20;
            }
        }

        AudioSource NewSource(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            return source;
        }

        void Start()
        {
            ear = Game.I.look.cam.transform;
            tone = ear.gameObject.AddComponent<AudioLowPassFilter>();
            tone.lowpassResonanceQ = 0.7f;
            helmet = ear.gameObject.AddComponent<HelmetFilter>();
        }

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < VoiceCount; i++) voices[i].Source.pitch = voices[i].Pitch * Slowdown;
            muffle = Mathf.MoveTowards(muffle, 0f, dt / 2.6f);

            AudioListener.volume = feel.volumeMaster;
            helmet.amount = feel.helmetSound;
            helmet.lift = KeenEars ? 2.8f : 1.6f;
            tone.cutoffFrequency = feel.soundTone * 1000f * Mathf.Pow(0.06f, muffle) * Mathf.Lerp(1f, 0.4f, Game.I.clock.Focus);
            if (room != null) room.room = feel.volumeTail > 0.01f ? Mathf.RoundToInt(Mathf.Max(-10000f, 2000f * Mathf.Log10(feel.volumeTail) - 900f)) : -10000;

            for (int i = 0; i < TailCount; i++)
                if (i != tail) tails[i].volume = Mathf.MoveTowards(tails[i].volume, 0f, dt * 5f);
        }

        /// <summary>In der Zeitlupe klingt alles tiefer und länger.</summary>
        public static float Slowdown => Mathf.Lerp(1f, 0.62f, Game.I.clock.Focus);

        /// <summary>Dämpft das Gehör kurz, etwa nach einer Blendgranate. Klingt von allein ab.</summary>
        public void Muffle(float amount) => muffle = Mathf.Max(muffle, Mathf.Clamp01(amount));

        public void Play(AudioClip[] clips, float volume, float jitter, Vector3? at = null, float reverb = 1f)
        {
            if (clips != null && clips.Length > 0) Play(Next(clips), volume, jitter, at, reverb);
        }

        /// <summary>Zufällige Variante, aber nie zweimal hintereinander dieselbe.</summary>
        AudioClip Next(AudioClip[] clips)
        {
            if (clips.Length == 1) return clips[0];
            int pick = Random.Range(0, clips.Length);
            if (lastPick.TryGetValue(clips, out int last) && pick == last) pick = (pick + Random.Range(1, clips.Length)) % clips.Length;
            lastPick[clips] = pick;
            return clips[pick];
        }

        /// <summary>Eigener Schritt, nah am Körper und leicht zur Seite versetzt.</summary>
        public void Step(AudioClip[] clips, float volume, float side, float pitch)
        {
            if (clips == null || clips.Length == 0 || volume <= 0f) return;
            Begin(Next(clips), volume * Random.Range(0.88f, 1f), pitch * Random.Range(0.96f, 1.04f), null, 0.7f).panStereo = side;
        }

        /// <summary>Ohne Position klingt das Geräusch direkt am Ohr, mit Position räumlich. reverb regelt den Raumanteil.</summary>
        public void Play(AudioClip clip, float volume, float jitter, Vector3? at = null, float reverb = 1f)
        {
            if (clip != null && volume > 0f) Begin(clip, volume, 1f + Random.Range(-jitter, jitter), at, reverb);
        }

        /// <summary>Klang direkt am Ohr in fester Tonhöhe.</summary>
        public void Tone(AudioClip clip, float volume, float pitch)
        {
            if (clip != null && volume > 0f) Begin(clip, volume, pitch, null, 1f);
        }

        /// <summary>Ruf einer Figur in fester Tonlage. Die Quelle kommt zurück, damit er sich abbrechen lässt.</summary>
        public AudioSource Say(AudioClip clip, float volume, float pitch, Vector3 at)
        {
            float presence = Presence(at);
            MusicDirector.Duck(0.35f * presence, clip.length);
            if (presence > Audible) Game.I.hud.Captions.Say(clip);
            return Begin(clip, volume, pitch, at, 1f);
        }

        /// <summary>Dauergeräusch, etwa Regen. Lautstärke und Klangfarbe regelt der Aufrufer.</summary>
        public AudioSource Loop(AudioClip clip, out AudioLowPassFilter filter)
        {
            var source = NewSource("Schleife " + clip.name);
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.reverbZoneMix = 0f;
            source.priority = 10;
            filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            return source;
        }

        AudioSource Begin(AudioClip clip, float volume, float pitch, Vector3? at, float reverb)
        {
            var voice = voices[FindVoice()];
            float cutoff = 22000f;
            if (at.HasValue && ear != null) volume *= Hear(at.Value, out cutoff);

            var source = voice.Source;
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.panStereo = 0f;
            voices[nextVoice].Pitch = pitch;
            source.pitch = pitch * Slowdown;
            source.spatialBlend = at.HasValue ? 1f : 0f;
            source.reverbZoneMix = at.HasValue ? reverb : reverb * 0.45f;
            source.transform.position = at ?? transform.position;
            voice.Filter.enabled = cutoff < 14000f;
            voice.Filter.cutoffFrequency = cutoff;
            source.Play();
            return source;
        }

        /// <summary>Schuss mit eigenem Nachhall. Der Hall des vorigen Schusses blendet aus, damit Dauerfeuer nicht verwäscht.</summary>
        public void Shot(AudioClip[] shot, AudioClip[] tailClips, float volume, float tailVolume)
        {
            MusicDirector.Duck(Mathf.Lerp(0.35f, 0.7f, volume / 0.8f));
            Play(shot, volume, 0.025f, null, 0f);
            Tail(tailClips[Random.Range(0, tailClips.Length)], tailVolume);
        }

        public void Blast(AudioClip clip, AudioClip tailClip, float volume, float tailVolume, Vector3 at)
        {
            Play(clip, volume, 0.03f, at, 0.3f);
            float heard = Hear(at, out _);
            MusicDirector.Duck(0.75f * Presence(at), 0.2f);
            Tail(tailClip, tailVolume * Mathf.Lerp(0.55f, 1f, heard));
        }

        void Tail(AudioClip clip, float volume)
        {
            tail = (tail + 1) % TailCount;
            tails[tail].Stop();
            tails[tail].clip = clip;
            tails[tail].volume = volume;
            tails[tail].pitch = (1f + Random.Range(-0.03f, 0.03f)) * Slowdown;
            tails[tail].Play();
        }

        /// <summary>So deutlich ist ein Ereignis zu hören. Die Musik weicht nur dem, was man wirklich hört, sonst verriete sie ferne Gegner.</summary>
        float Presence(Vector3 at) => Hear(at, out _) * Mathf.Clamp01(1.2f - Vector3.Distance(ear.position, at) / 35f);

        /// <summary>Luft schluckt mit der Entfernung Höhen, Wände schlucken viel mehr. Gibt den Lautstärkefaktor zurück.</summary>
        float Hear(Vector3 at, out float cutoff)
        {
            var way = at - ear.position;
            float distance = way.magnitude;
            cutoff = 20000f / (1f + distance / 40f);
            if (distance < 0.5f) return 1f;

            var end = at - way * (0.15f / distance);
            if (!Physics.Linecast(ear.position, end, out var wall, WallMask, QueryTriggerInteraction.Ignore)) return 1f;
            if (wall.collider.TryGetComponent<PerforatedPanel>(out var panel))
            {
                if (panel.IsOpen(wall.point)) return 1f;
                cutoff = Mathf.Min(cutoff, 3600f);
                return 0.65f;
            }
            cutoff = Mathf.Min(cutoff, 1900f);
            return 0.5f;
        }

        int FindVoice()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                nextVoice = (nextVoice + 1) % VoiceCount;
                if (!voices[nextVoice].Source.isPlaying) return nextVoice;
            }
            return nextVoice = (nextVoice + 1) % VoiceCount;
        }
    }
}
