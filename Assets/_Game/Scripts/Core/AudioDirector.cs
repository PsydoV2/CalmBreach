using UnityEngine;

namespace CalmBreach
{
    /// <summary>Spielt Geräusche aus einem festen Pool ab und senkt in Zeitlupe die Tonhöhe.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const int PoolSize = 40;

        AudioSource[] pool;
        float[] basePitch;
        AudioSource ambience;
        int next;

        void Awake()
        {
            pool = new AudioSource[PoolSize];
            basePitch = new float[PoolSize];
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
                basePitch[i] = 1f;
            }

            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true;
        }

        void Start()
        {
            ambience.clip = Game.I.sounds.ambience;
            ambience.Play();
        }

        void Update()
        {
            var feel = Game.I.feel;
            AudioListener.volume = feel.volumeMaster;
            ambience.volume = feel.volumeAmbience;

            float slow = SlowPitch();
            for (int i = 0; i < PoolSize; i++)
                if (pool[i].isPlaying) pool[i].pitch = basePitch[i] * slow;
        }

        static float SlowPitch() => Mathf.Lerp(Game.I.feel.slowPitch, 1f, Mathf.InverseLerp(0.05f, 1f, Game.I.clock.SlowFactor));

        public void Play(AudioClip[] clips, float volume, float jitter, Vector3? at = null)
        {
            if (clips != null && clips.Length > 0) Play(clips[Random.Range(0, clips.Length)], volume, jitter, at);
        }

        /// <summary>Ohne Position klingt das Geräusch direkt am Ohr, mit Position räumlich.</summary>
        public void Play(AudioClip clip, float volume, float jitter, Vector3? at = null)
        {
            if (clip == null || volume <= 0f) return;

            int slot = FindSlot();
            var source = pool[slot];
            basePitch[slot] = 1f + Random.Range(-jitter, jitter);
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.pitch = basePitch[slot] * SlowPitch();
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
