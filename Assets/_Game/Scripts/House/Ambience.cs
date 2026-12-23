using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Umgebungsgeräusche eines Einsatzes: vereinzelte Vögel, Grillen, Windstöße, fernes Donnern und knarrendes Holz mit Stille dazwischen.
    /// Durchgehend läuft nur der Regen, und nur wenn es regnet.
    /// </summary>
    public sealed class Ambience : MonoBehaviour
    {
        public Sky sky;

        AudioSource rain;
        AudioLowPassFilter walls;
        float bird, cricket, gust, rumble, creak;
        (Daytime, Weather) known;

        void Start()
        {
            rain = Game.I.sound.Loop(Game.I.sounds.rain, out walls);
            Settle();
        }

        /// <summary>Neue Tageszeit oder neues Wetter: Der erste Laut lässt nicht lange auf sich warten.</summary>
        void Settle()
        {
            known = (sky.Time, sky.Weather);
            bird = Time.time + Random.Range(1f, 4f);
            cricket = Time.time + Random.Range(1f, 3f);
            gust = Time.time + Random.Range(6f, 16f);
            rumble = Time.time + Random.Range(5f, 14f);
            creak = Time.time + Random.Range(10f, 25f);
        }

        void Update()
        {
            if (known != (sky.Time, sky.Weather)) Settle();
            var game = Game.I;
            var sounds = game.sounds;
            float volume = game.feel.volumeAmbience;
            bool wet = sky.Weather == Weather.Regen, night = sky.Time == Daytime.Nacht, day = sky.Time == Daytime.Tag;

            // Drinnen bleibt vom Regen nur ein leises, dumpfes Rauschen auf dem Dach.
            rain.volume = wet ? volume * Mathf.Lerp(0.45f, 0.22f, sky.Indoors) : 0f;
            rain.pitch = AudioDirector.Slowdown;
            walls.cutoffFrequency = Mathf.Lerp(8500f, 750f, sky.Indoors);
            if (wet != rain.isPlaying)
            {
                if (wet) rain.Play();
                else rain.Stop();
            }

            if (Due(ref bird, day ? 4f : 8f, day ? 11f : 20f) && !wet && !night) Outside(sounds.birds, volume, 9f, 22f, 5f);
            if (Due(ref cricket, night ? 2.5f : 9f, night ? 7f : 22f) && !wet && !day) Outside(sounds.crickets, volume * 0.8f, 6f, 15f, 0.2f);
            if (Due(ref gust, 16f, 38f)) Outside(sounds.wind, volume * 0.9f, 7f, 12f, 4f);
            if (Due(ref rumble, 22f, 55f) && wet) Outside(sounds.thunder, volume * 1.6f, 22f, 30f, 14f);
            if (Due(ref creak, 20f, 48f) && sky.Indoors > 0.9f) Inside(sounds.creaks, volume * 0.7f);
        }

        static bool Due(ref float next, float shortest, float longest)
        {
            if (Time.time < next) return false;
            next = Time.time + Random.Range(shortest, longest);
            return true;
        }

        /// <summary>Irgendwo rund um den Spieler, aber immer außerhalb des Hauses.</summary>
        void Outside(AudioClip[] clips, float volume, float near, float far, float height)
        {
            var eye = Game.I.look.cam.transform.position;
            for (int i = 0; i < 12; i++)
            {
                var at = eye + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(near, far);
                at.y = height * Random.Range(0.7f, 1.3f);
                if (sky.inside.Contains(new Vector3(at.x, sky.inside.center.y, at.z))) continue;
                Game.I.sound.Play(clips, volume, 0.06f, at, 0.35f);
                return;
            }
        }

        void Inside(AudioClip[] clips, float volume)
        {
            var eye = Game.I.look.cam.transform.position;
            var at = eye + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(4f, 9f) + Vector3.up * 1.2f;
            Game.I.sound.Play(clips, volume, 0.08f, sky.inside.ClosestPoint(at));
        }
    }
}
