using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Musik für Schießstand, Einsatz und Auswertung. Lebt neben den Szenen, damit sie beim Laden weiterspielt.
    /// Sie umgeht Helm, Raumhall und Tonhöhe der Zeitlupe, weicht aber Schüssen und Rufen aus.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        public enum Theme { Schießstand, Einsatz, Auswertung }

        const float FadeTime = 1.1f;    // Glättung beim Überblenden, hörbar etwa das Dreifache
        const float DuckIn = 0.035f;
        const float DuckOut = 0.9f;
        const float PauseLevel = 0.5f;
        const float FocusLevel = 0.8f;
        const float FocusTone = 2600f, OpenTone = 20000f;

        public static MusicDirector I { get; private set; }

        struct Track
        {
            public AudioSource Source;
            public AudioLowPassFilter Tone;
            public float Weight, Speed;
        }

        /// <summary>So lange bleibt ein Stück im Einsatz, dann blendet das nächste ein. In Prüfungen kürzer.</summary>
        public static float Stay = 125f;
        const int Second = 3; // zweiter Platz für den Einsatz, damit zwei Stücke ineinanderblenden können

        Track[] tracks;
        readonly AudioClip[] pieces = new AudioClip[2];
        int slot;
        float played;
        Mission known;
        float volume, volumeSpeed;
        float duck, duckSpeed, duckGoal, duckUntil;
        float focus, focusSpeed;

        public Theme Current { get; private set; }
        /// <summary>1 = ungestört, kleiner, solange die Musik einem lauten Ereignis ausweicht.</summary>
        public float Room => 1f - duck;
        public AudioSource Source(Theme theme) => tracks[IndexOf(theme)].Source;
        int IndexOf(Theme theme) => theme == Theme.Einsatz && slot == 1 ? Second : (int)theme;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            I = null;
            Stay = 125f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (I != null) return;
            I = new GameObject("Musik").AddComponent<MusicDirector>();
            DontDestroyOnLoad(I.gameObject);
        }

        /// <summary>Kurz zurücknehmen. amount ist der Anteil, um den die Musik leiser wird, seconds die Dauer des Ereignisses.</summary>
        public static void Duck(float amount, float seconds = 0.12f)
        {
            if (I == null) return;
            bool holding = Time.unscaledTime < I.duckUntil;
            I.duckGoal = holding ? Mathf.Max(I.duckGoal, amount) : amount;
            I.duckUntil = Mathf.Max(I.duckUntil, Time.unscaledTime + seconds);
        }

        /// <summary>Verstummt sofort und blendet dann neu ein.</summary>
        public void Cut()
        {
            volume = volumeSpeed = duck = duckSpeed = duckUntil = 0f;
            foreach (var track in tracks) track.Source.volume = 0f;
        }

        void Awake()
        {
            tracks = new Track[4];
            for (int i = 0; i < tracks.Length; i++)
            {
                var child = new GameObject(i == Second ? "Einsatz, zweiter Platz" : ((Theme)i).ToString());
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.volume = 0f;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.priority = 0;
                source.bypassListenerEffects = true; // am Helmfilter vorbei
                source.bypassReverbZones = true;
                source.reverbZoneMix = 0f;
                var tone = child.AddComponent<AudioLowPassFilter>();
                tone.cutoffFrequency = OpenTone;
                tone.enabled = false;
                tracks[i] = new Track { Source = source, Tone = tone };
            }
        }

        void Update()
        {
            // Beim Laden dauert ein Bild lange. Danach soll die Blende nicht springen.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            var game = Game.I;
            if (game == null || dt <= 0f) return;

            var feel = game.feel;
            Current = Wanted(game);
            if (game.mission != known)
            {
                known = game.mission;
                if (known != null) Next(game.sounds);
            }
            if (Current == Theme.Einsatz && (played += dt) > Stay) Next(game.sounds);
            float wanted = feel.volumeMusic * (Current == Theme.Einsatz ? feel.missionMusic : 1f) * (game.clock.Paused ? PauseLevel : 1f);
            volume = Mathf.SmoothDamp(volume, wanted, ref volumeSpeed, 0.25f, Mathf.Infinity, dt);
            if (wanted <= 0f && volume < 0.0005f) volume = 0f;

            float goal = Time.unscaledTime < duckUntil ? duckGoal : 0f;
            duck = Mathf.SmoothDamp(duck, goal, ref duckSpeed, goal > duck ? DuckIn : DuckOut, Mathf.Infinity, dt);
            focus = Mathf.SmoothDamp(focus, game.clock.Focus, ref focusSpeed, 0.12f, Mathf.Infinity, dt);

            float level = volume * Room * Mathf.Lerp(1f, FocusLevel, focus);
            for (int i = 0; i < tracks.Length; i++) Drive(ref tracks[i], Clip(game.sounds, i), i == IndexOf(Current), level, dt);
        }

        /// <summary>Ein anderes Stück für den Einsatz, nie zweimal dasselbe hintereinander.</summary>
        void Next(SoundBank bank)
        {
            var all = new System.Collections.Generic.List<AudioClip>();
            if (bank.musicMission != null) all.Add(bank.musicMission);
            foreach (var clip in bank.musicMore ?? new AudioClip[0]) if (clip != null) all.Add(clip);
            if (all.Count > 1) all.Remove(pieces[slot]);
            played = 0f;
            if (all.Count == 0) return;
            slot = 1 - slot;
            pieces[slot] = all[Random.Range(0, all.Count)];
        }

        /// <summary>Vor dem ersten Schritt im Einsatz, also im Ausrüstungsmenü, läuft noch die Musik der Menüs.</summary>
        static Theme Wanted(Game game)
        {
            var mission = game.mission;
            if (mission == null) return Theme.Schießstand;
            if (mission.Outcome != Outcome.Offen) return Theme.Auswertung;
            return mission.Seconds <= 0f && game.hud.LoadoutOpen ? Theme.Schießstand : Theme.Einsatz;
        }

        AudioClip Clip(SoundBank bank, int track) => track switch { (int)Theme.Einsatz => pieces[0], Second => pieces[1], (int)Theme.Auswertung => bank.musicResult, _ => bank.musicRange };

        void Drive(ref Track track, AudioClip clip, bool on, float level, float dt)
        {
            track.Weight = Mathf.SmoothDamp(track.Weight, on ? 1f : 0f, ref track.Speed, FadeTime, Mathf.Infinity, dt);
            if (!on && track.Weight < 0.002f) track.Weight = 0f;

            var source = track.Source;
            // Beide Stücke sind verschieden, deshalb gleiche Leistung statt gleicher Summe.
            source.volume = level * Mathf.Sin(track.Weight * Mathf.PI * 0.5f);
            bool audible = clip != null && source.volume > 0f;
            if (!audible)
            {
                // Die Auswertung beginnt jedes Mal von vorn, die anderen dort, wo sie aufgehört haben.
                if (source.isPlaying) source.Pause();
                if (track.Weight == 0f && source.clip != null && source.clip == Game.I.sounds.musicResult) source.Stop();
                return;
            }
            if (source.clip != clip) source.clip = clip;
            if (!source.isPlaying)
            {
                source.UnPause();
                if (!source.isPlaying) source.Play();
            }
            track.Tone.enabled = focus > 0.01f;
            track.Tone.cutoffFrequency = OpenTone * Mathf.Pow(FocusTone / OpenTone, focus);
        }
    }
}
