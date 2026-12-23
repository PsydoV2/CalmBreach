using UnityEngine;

namespace CalmBreach
{
    /// <summary>Spielt Geräusche aus einem festen Pool ab.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const int PoolSize = 40;

        AudioSource[] pool;
        AudioSource ambience;
        AudioLowPassFilter tone;
        int next;

        void Awake()
        {
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("Stimme " + i);
                child.transform.SetParent(transform, false);
                pool[i] = child.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].dopplerLevel = 0f;
                pool[i].rolloffMode = AudioRolloffMode.Linear;
                pool[i].minDistance = 2f;
                pool[i].maxDistance = 45f;
            }

            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true;
        }

        void Start()
        {
            ambience.clip = Game.I.sounds.ambience;
            ambience.Play();
            tone = Game.I.look.cam.gameObject.AddComponent<AudioLowPassFilter>();
            tone.lowpassResonanceQ = 0.7f;
        }

        void Update()
        {
            var feel = Game.I.feel;
            AudioListener.volume = feel.volumeMaster;
            ambience.volume = feel.volumeAmbience;
            tone.cutoffFrequency = feel.soundBrightness * 1000f;
        }

        public void Play(AudioClip[] clips, float volume, float jitter, Vector3? at = null)
        {
            if (clips != null && clips.Length > 0) Play(clips[Random.Range(0, clips.Length)], volume, jitter, at);
        }

        /// <summary>Ohne Position klingt das Geräusch direkt am Ohr, mit Position räumlich.</summary>
        public void Play(AudioClip clip, float volume, float jitter, Vector3? at = null)
        {
            if (clip == null || volume <= 0f) return;

            var source = pool[FindSlot()];
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.pitch = 1f + Random.Range(-jitter, jitter);
            source.spatialBlend = at.HasValue ? 1f : 0f;
            source.transform.position = at ?? transform.position;
            source.Play();
        }

        int FindSlot()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                next = (next + 1) % PoolSize;
                if (!pool[next].isPlaying) return next;
            }
            return next = (next + 1) % PoolSize;
        }
    }
}
