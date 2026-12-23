using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Erzeugt alle Platzhalter-Geräusche als WAV. Zum Ersetzen einfach eine Datei gleichen Namens ablegen.</summary>
    public static class SoundSynth
    {
        const int Rate = 48000;
        // Etwas Reserve nach oben, damit der Regler im Spiel in beide Richtungen wirkt
        const float Headroom = 1.5f;
        public const string Folder = "Assets/_Game/Audio";

        public static void WriteAll()
        {
            Directory.CreateDirectory(Folder);
            // Grundklang: dumpf und trocken. Jedes Geräusch hat eine Obergrenze in Hz, darüber wird steil abgeschnitten.
            // Wie dumpf es im Spiel klingt, stellt zusätzlich der Regler "Klanghelligkeit" ein.
            for (int i = 0; i < 3; i++) Save("rifle_shot_" + i, Boom(10 + i, 0.5f, 47f, 125f, 0.1f, 2600f, 0.05f, 1.5f), 0.95f, 3000f);
            SaveStereo("rifle_tail", Reverb(Boom(42, 0.5f, 47f, 125f, 0.1f, 2200f, 0.05f, 1.6f), 1.9f, 0.84f, 0.62f), 0.8f, 1800f);
            for (int i = 0; i < 3; i++) Save("rifle_quiet_" + i, Boom(15 + i, 0.3f, 72f, 90f, 0.045f, 1100f, 0.03f, 1.3f, 0.35f), 0.8f, 1900f);
            for (int i = 0; i < 3; i++) Save("pistol_shot_" + i, Boom(200 + i, 0.4f, 62f, 150f, 0.065f, 2700f, 0.034f, 1.5f), 0.9f, 3100f);
            SaveStereo("pistol_tail", Reverb(Boom(205, 0.4f, 62f, 150f, 0.065f, 2200f, 0.034f, 1.6f), 1.5f, 0.8f, 0.62f), 0.7f, 1800f);
            for (int i = 0; i < 3; i++) Save("pistol_quiet_" + i, Boom(210 + i, 0.24f, 88f, 80f, 0.032f, 1200f, 0.022f, 1.3f, 0.4f), 0.75f, 1900f);
            for (int i = 0; i < 2; i++) Save("shotgun_shot_" + i, Boom(220 + i, 0.7f, 38f, 105f, 0.16f, 2300f, 0.085f, 1.7f), 0.98f, 2700f);
            SaveStereo("shotgun_tail", Reverb(Boom(225, 0.7f, 38f, 105f, 0.16f, 2000f, 0.085f, 1.8f), 2.3f, 0.86f, 0.62f), 0.85f, 1600f);

            Save("rifle_dry", Mix(0.08f, Clank(1, 0f, 900f, 0.01f, 0.7f), Clank(2, 0.028f, 620f, 0.01f, 0.35f)), 0.5f, 2200f);
            Save("rifle_mag_out", Mix(0.32f, Clank(3, 0f, 640f, 0.014f, 0.8f), Scrape(4, 0.03f, 0.14f, 520f, 0.22f), Thud(0.15f, 150f, 0.035f, 0.4f)), 0.7f, 2400f);
            Save("rifle_mag_in", Mix(0.3f, Scrape(6, 0f, 0.06f, 560f, 0.2f), Thud(0.065f, 118f, 0.05f, 1f), Clank(8, 0.067f, 560f, 0.018f, 0.7f), Clank(9, 0.095f, 900f, 0.01f, 0.25f)), 0.9f, 2500f);
            Save("rifle_bolt_back", Mix(0.22f, Scrape(11, 0f, 0.08f, 800f, 0.26f), Clank(12, 0.08f, 680f, 0.016f, 0.8f), Thud(0.08f, 170f, 0.025f, 0.4f)), 0.7f, 2500f);
            Save("rifle_bolt_forward", Mix(0.28f, Scrape(13, 0f, 0.035f, 900f, 0.2f), Thud(0.036f, 135f, 0.045f, 1f), Clank(15, 0.038f, 760f, 0.02f, 0.8f), Clank(16, 0.05f, 1150f, 0.012f, 0.2f)), 0.9f, 2700f);
            Save("pistol_mag_out", Mix(0.26f, Clank(230, 0f, 760f, 0.011f, 0.8f), Scrape(231, 0.02f, 0.1f, 640f, 0.2f)), 0.55f, 2400f);
            Save("pistol_mag_in", Mix(0.22f, Scrape(232, 0f, 0.04f, 640f, 0.16f), Thud(0.045f, 150f, 0.035f, 1f), Clank(233, 0.046f, 720f, 0.014f, 0.7f)), 0.8f, 2500f);
            Save("pistol_slide_back", Mix(0.16f, Scrape(234, 0f, 0.05f, 900f, 0.24f), Clank(235, 0.05f, 820f, 0.012f, 0.8f)), 0.55f, 2500f);
            Save("pistol_slide_forward", Mix(0.2f, Thud(0f, 165f, 0.03f, 1f), Clank(236, 0.002f, 880f, 0.015f, 0.8f)), 0.8f, 2700f);
            Save("pump", Mix(0.4f, Scrape(240, 0f, 0.06f, 600f, 0.24f), Clank(241, 0.055f, 520f, 0.016f, 0.9f), Thud(0.055f, 130f, 0.03f, 0.7f), Scrape(242, 0.17f, 0.05f, 700f, 0.2f), Clank(243, 0.22f, 640f, 0.018f, 1f), Thud(0.22f, 115f, 0.04f, 0.9f)), 0.85f, 2500f);

            for (int i = 0; i < 2; i++) Save("hit_" + i, Mix(0.12f, Thud(0f, 175f, 0.024f, 1f), Tone(0f, 880f + 60f * i, 0.014f, 0.35f)), 0.75f, 2400f);
            Save("headshot", Mix(0.36f, Tone(0f, 1046.5f, 0.07f, 0.5f), Tone(0f, 1568f, 0.045f, 0.22f), Thud(0f, 160f, 0.03f, 0.4f)), 0.45f, 2800f);
            Save("kill", Mix(0.7f, Thud(0f, 58f, 0.12f, 1f), Tone(0.02f, 440f, 0.11f, 0.32f), Tone(0.085f, 659.3f, 0.17f, 0.34f)), 0.85f, 2400f);

            for (int i = 0; i < 3; i++) Save("casing_" + i, Casing(i), 0.5f, 2900f);
            for (int i = 0; i < 3; i++) Save("impact_" + i, Mix(0.22f, Noise(40 + i, 0f, 0.028f, 1100f, 0.8f), Thud(0f, 150f - 14f * i, 0.035f, 0.9f)), 0.75f, 2200f);
            for (int i = 0; i < 2; i++) Save("impact_metal_" + i, Mix(0.45f, Ping(610f + 120f * i, 0f, 0.1f, 0.7f), Thud(0f, 190f, 0.03f, 0.7f), Noise(50 + i, 0f, 0.01f, 1800f, 0.4f)), 0.65f, 2600f);
            for (int i = 0; i < 3; i++) Save("impact_drywall_" + i, Mix(0.26f, Thud(0f, 105f + 10f * i, 0.035f, 1f), Noise(143 + i, 0f, 0.028f, 800f, 0.8f), Noise(146 + i, 0.02f, 0.06f, 1200f, 0.12f)), 0.75f, 1900f);
            for (int i = 0; i < 3; i++) Save("impact_wood_" + i, Mix(0.22f, Tone(0f, 245f + 30f * i, 0.026f, 0.9f), Tone(0f, 560f + 45f * i, 0.012f, 0.4f), Noise(150 + i, 0f, 0.016f, 1300f, 0.6f)), 0.75f, 2200f);
            for (int i = 0; i < 2; i++) Save("impact_body_" + i, Mix(0.2f, Thud(0f, 86f + 10f * i, 0.042f, 1f), Noise(162 + i, 0f, 0.03f, 600f, 0.8f)), 0.8f, 1500f);
            for (int i = 0; i < 2; i++) Save("shatter_" + i, Shatter(60 + i), 0.65f, 3800f);
            for (int i = 0; i < 2; i++) Save("body_fall_" + i, Mix(0.36f, Thud(0f, 70f + 12f * i, 0.075f, 1f), Noise(72 + i, 0f, 0.05f, 450f, 0.6f)), 0.8f, 1200f);
            for (int i = 0; i < 4; i++) Save("footstep_" + i, Mix(0.18f, Thud(0f, 92f + 8f * i, 0.03f, 0.9f), Noise(84 + i, 0.006f, 0.03f, 620f + 70f * i, 0.35f)), 0.55f, 1300f);

            Save("gear_switch", Mix(0.3f, Swish(250, 0f, 0.2f, 700f, 0.7f), Clank(251, 0.17f, 560f, 0.012f, 0.35f), Thud(0.17f, 140f, 0.025f, 0.3f)), 0.55f, 1900f);
            Save("stance", Mix(0.32f, Swish(252, 0f, 0.26f, 420f, 0.8f), Thud(0.14f, 80f, 0.04f, 0.25f)), 0.5f, 1200f);
            Save("whoosh", Mix(0.26f, Swish(253, 0f, 0.24f, 520f, 1f)), 0.55f, 1400f);
            Save("ram", Mix(0.5f, Thud(0f, 52f, 0.11f, 1.2f), Noise(254, 0f, 0.04f, 800f, 0.8f), Clank(255, 0f, 310f, 0.04f, 0.4f)), 0.95f, 1800f);
            Save("door_burst", Mix(0.7f, Thud(0f, 64f, 0.1f, 1f), Noise(256, 0f, 0.05f, 1200f, 0.9f), Tone(0.004f, 230f, 0.04f, 0.5f), Noise(257, 0.05f, 0.03f, 1500f, 0.4f), Noise(258, 0.11f, 0.05f, 1000f, 0.25f), Thud(0.3f, 88f, 0.06f, 0.35f)), 0.95f, 2300f);
            Save("grenade_pin", Mix(0.24f, Clank(260, 0f, 980f, 0.014f, 0.5f), Clank(261, 0.1f, 720f, 0.016f, 0.8f)), 0.45f, 2600f);
            for (int i = 0; i < 2; i++) Save("grenade_bounce_" + i, Mix(0.2f, Thud(0f, 165f + 20f * i, 0.03f, 1f), Clank(262 + i, 0f, 540f + 50f * i, 0.022f, 0.6f)), 0.7f, 2200f);
            Save("explosion", Boom(270, 1.1f, 30f, 95f, 0.3f, 1700f, 0.17f, 2.1f), 0.98f, 2000f);
            SaveStereo("explosion_tail", Reverb(Boom(271, 1.1f, 30f, 95f, 0.3f, 1500f, 0.17f, 2.1f), 3f, 0.88f, 0.66f), 0.85f, 1200f);
            Save("flashbang", Boom(272, 0.6f, 52f, 160f, 0.1f, 3000f, 0.06f, 1.8f), 0.9f, 3000f);
            Save("menu_click", Mix(0.07f, Tone(0f, 520f, 0.012f, 0.7f), Thud(0f, 190f, 0.012f, 0.5f)), 0.4f, 2000f);
            Write("ambience", Ambience(), 0.35f); // schon dunkel, und ein Filter würde den Übergang der Schleife hörbar machen

            AssetDatabase.Refresh();
            foreach (var path in Directory.GetFiles(Folder, "*.wav"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                var settings = importer.defaultSampleSettings;
                // Unkomprimiert im Speicher: kein Dekodieren, also keine Verzögerung beim Schuss.
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        public static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        // --- Bausteine ---------------------------------------------------

        delegate float Layer(float t);

        static float[] Mix(float seconds, params Layer[] layers)
        {
            var data = new float[(int)(seconds * Rate)];
            foreach (var layer in layers)
                for (int i = 0; i < data.Length; i++) data[i] += layer((float)i / Rate);
            return data;
        }

        static Layer Tone(float start, float hz, float decay, float gain) => t =>
        {
            t -= start;
            return t < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t / decay) * Mathf.Min(1f, t / 0.002f) * gain;
        };

        // Unharmonische Teiltöne klingen nach Metall.
        static Layer Ping(float hz, float start, float decay, float gain)
        {
            var a = Tone(start, hz, decay, gain * 0.6f);
            var b = Tone(start, hz * 1.593f, decay * 0.7f, gain * 0.35f);
            var c = Tone(start, hz * 2.437f, decay * 0.5f, gain * 0.2f);
            return t => a(t) + b(t) + c(t);
        }

        static Layer Thud(float start, float hz, float decay, float gain)
        {
            double phase = 0d;
            return t =>
            {
                t -= start;
                if (t < 0f) return 0f;
                phase += (hz + hz * 1.4f * Mathf.Exp(-t / 0.012f)) / Rate;
                return (float)Math.Sin(2d * Math.PI * phase) * Mathf.Exp(-t / decay) * gain;
            };
        }

        static Layer Noise(int seed, float start, float decay, float cutoff, float gain)
        {
            var random = new System.Random(seed);
            float low = 0f;
            float k = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
            return t =>
            {
                t -= start;
                if (t < 0f) return 0f;
                low += ((float)random.NextDouble() * 2f - 1f - low) * k;
                return low * Mathf.Exp(-t / decay) * Mathf.Min(1f, t / 0.0012f) * gain * 2f;
            };
        }

        static Layer Clank(int seed, float start, float hz, float decay, float gain)
        {
            var ping = Ping(hz, start, decay, gain * 0.7f);
            var noise = Noise(seed, start, decay * 0.4f, 1800f, gain * 0.5f);
            return t => ping(t) + noise(t);
        }

        static Layer Scrape(int seed, float start, float length, float hz, float gain)
        {
            var random = new System.Random(seed);
            float low = 0f, band = 0f;
            float f = 2f * Mathf.Sin(Mathf.PI * hz / Rate);
            return t =>
            {
                t -= start;
                if (t < 0f || t > length) return 0f;
                float input = (float)random.NextDouble() * 2f - 1f;
                low += f * band;
                float high = input - low - 0.35f * band;
                band += f * high;
                return band * Mathf.Sin(Mathf.PI * t / length) * gain;
            };
        }

        /// <summary>Rauschen, das langsam an- und abschwillt: Stoff, Bewegung, Luftzug.</summary>
        static Layer Swish(int seed, float start, float length, float cutoff, float gain)
        {
            var noise = Noise(seed, start, 1000f, cutoff, gain);
            return t =>
            {
                float sample = noise(t);
                float shape = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - start) / length));
                return sample * shape * shape;
            };
        }

        /// <summary>Knall aus fallendem Bass und abgedunkeltem Druckrauschen. action mischt das Klicken des Verschlusses dazu.</summary>
        static float[] Boom(int seed, float seconds, float deep, float punch, float bassDecay, float brightness, float noiseDecay, float noiseGain, float action = 0f)
        {
            var random = new System.Random(seed);
            var data = new float[(int)(seconds * Rate)];
            float low = 0f, low2 = 0f;
            double phase = 0d;
            float tune = 1f + ((float)random.NextDouble() - 0.5f) * 0.07f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float white = (float)random.NextDouble() * 2f - 1f;
                float k = 1f - Mathf.Exp(-2f * Mathf.PI * (260f + brightness * Mathf.Exp(-t / 0.02f)) / Rate);
                low += (white - low) * k;
                low2 += (low - low2) * k;

                phase += tune * (deep + punch * Mathf.Exp(-t / 0.022f)) / Rate;
                float bass = (float)Math.Sin(2d * Math.PI * phase) * Mathf.Exp(-t / bassDecay);
                float mixed = bass * 1.1f + low2 * Mathf.Exp(-t / noiseDecay) * noiseGain;
                float late = t - 0.03f;
                if (action > 0f && late > 0f) mixed += (Mathf.Sin(2f * Mathf.PI * 720f * late) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1130f * late)) * Mathf.Exp(-late / 0.01f) * action;
                data[i] = (float)Math.Tanh(mixed * Mathf.Min(1f, t / 0.001f) * 1.1f);
            }
            return data;
        }

        /// <summary>Ein einzelner Aufschlag einer Messinghülse: weicher Anschlag, dunkler Grundton, kurzes Nachklingen.</summary>
        static float[] Casing(int variant)
        {
            float tune = 1f + 0.09f * variant;
            return Mix(0.16f,
                Tone(0f, 860f * tune, 0.022f, 0.7f),
                Tone(0f, 1390f * tune, 0.028f, 0.35f),
                Tone(0f, 2120f * tune, 0.014f, 0.1f),
                Thud(0f, 260f, 0.01f, 0.35f));
        }

        static float[] Shatter(int seed)
        {
            var random = new System.Random(seed);
            var layers = new Layer[16];
            layers[0] = Noise(seed, 0f, 0.02f, 2400f, 0.9f);
            for (int i = 1; i < layers.Length; i++)
                layers[i] = Ping(1100f + 1500f * (float)random.NextDouble(), 0.18f * (float)(random.NextDouble() * random.NextDouble()), 0.02f + 0.04f * (float)random.NextDouble(), 0.3f);
            return Mix(0.55f, layers);
        }

        /// <summary>Ruhiger Raumton. Die Enden sind überblendet, damit die Schleife nicht knackt.</summary>
        static float[][] Ambience()
        {
            const float length = 8f, fade = 1f;
            int count = (int)(length * Rate), overlap = (int)(fade * Rate);
            var result = new float[2][];
            for (int channel = 0; channel < 2; channel++)
            {
                var random = new System.Random(100 + channel);
                var raw = new float[count + overlap];
                float a = 0f, b = 0f;
                for (int i = 0; i < raw.Length; i++)
                {
                    a += ((float)random.NextDouble() * 2f - 1f - a) * 0.02f;
                    b += (a - b) * 0.03f;
                    raw[i] = b * 8f;
                }
                result[channel] = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float mix = i < overlap ? (float)i / overlap : 1f;
                    result[channel][i] = raw[i] * Mathf.Sqrt(mix) + (i < overlap ? raw[count + i] * Mathf.Sqrt(1f - mix) : 0f);
                }
            }
            return result;
        }

        /// <summary>Nur der Hallanteil eines Geräuschs: parallele Kammfilter, danach Allpässe.</summary>
        static float[][] Reverb(float[] dry, float seconds, float feedback, float damping)
        {
            int[] combs = { 1557, 1617, 1491, 1422, 1277, 1356, 1188, 1116 };
            int[] passes = { 556, 441, 341, 225 };
            int count = (int)(seconds * Rate);
            var result = new float[2][];
            for (int channel = 0; channel < 2; channel++)
            {
                var output = new float[count];
                foreach (int size in combs)
                {
                    var buffer = new float[size + channel * 23];
                    float store = 0f;
                    for (int i = 0, p = 0; i < count; i++, p = (p + 1) % buffer.Length)
                    {
                        float value = buffer[p];
                        store = value * (1f - damping) + store * damping;
                        buffer[p] = (i < dry.Length ? dry[i] : 0f) * 0.12f + store * feedback;
                        output[i] += value;
                    }
                }
                foreach (int size in passes)
                {
                    var buffer = new float[size + channel * 23];
                    for (int i = 0, p = 0; i < count; i++, p = (p + 1) % buffer.Length)
                    {
                        float value = buffer[p];
                        float input = output[i];
                        output[i] = value - input * 0.5f;
                        buffer[p] = input + value * 0.5f;
                    }
                }
                for (int i = 0; i < count; i++) output[i] *= Mathf.Clamp01((count - i) / (0.4f * Rate));
                result[channel] = output;
            }
            return result;
        }

        // --- WAV schreiben ------------------------------------------------

        static void Save(string name, float[] data, float peak, float ceiling)
        {
            Filter(data, ceiling);
            int fade = Math.Min(data.Length / 4, Rate / 60);
            for (int i = 0; i < fade; i++) data[data.Length - 1 - i] *= (float)i / fade;
            Write(name, new[] { data }, peak);
        }

        static void SaveStereo(string name, float[][] channels, float peak, float ceiling)
        {
            foreach (var channel in channels) Filter(channel, ceiling);
            Write(name, channels, peak);
        }

        /// <summary>Tiefpass mit 24 dB je Oktave gegen Zischen, dazu ein Hochpass bei 28 Hz gegen unhörbares Wummern.</summary>
        static void Filter(float[] data, float ceiling)
        {
            ceiling *= Headroom;
            Biquad(data, ceiling, 0.541f, false);
            Biquad(data, ceiling, 1.307f, false);
            Biquad(data, 28f, 0.707f, true);
        }

        static void Biquad(float[] data, float hz, float q, bool highpass)
        {
            double w = 2d * Math.PI * hz / Rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2d * q), a0 = 1d + alpha;
            double b1 = (highpass ? -(1d + cos) : 1d - cos) / a0, b0 = Math.Abs(b1) * 0.5d;
            double a1 = -2d * cos / a0, a2 = (1d - alpha) / a0;
            double x1 = 0d, x2 = 0d, y1 = 0d, y2 = 0d;
            for (int i = 0; i < data.Length; i++)
            {
                double x = data[i], y = b0 * x + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                data[i] = (float)y;
            }
        }

        static void Write(string name, float[][] channels, float peak)
        {
            float max = 0.0001f;
            foreach (var channel in channels)
                foreach (float sample in channel) max = Mathf.Max(max, Mathf.Abs(sample));
            float gain = peak / max;

            int frames = channels[0].Length, bytes = frames * channels.Length * 2;
            using var writer = new BinaryWriter(File.Create($"{Folder}/{name}.wav"));
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + bytes);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels.Length);
            writer.Write(Rate);
            writer.Write(Rate * channels.Length * 2);
            writer.Write((short)(channels.Length * 2));
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(bytes);
            for (int i = 0; i < frames; i++)
                foreach (var channel in channels)
                    writer.Write((short)(Mathf.Clamp(channel[i] * gain, -1f, 1f) * short.MaxValue));
        }
    }
}
