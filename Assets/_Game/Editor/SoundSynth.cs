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
        public const string Folder = "Assets/_Game/Audio";

        public static void WriteAll()
        {
            Directory.CreateDirectory(Folder);
            for (int i = 0; i < 3; i++) Save("rifle_shot_" + i, Shot(10 + i));
            SaveStereo("rifle_tail", Reverb(Shot(42), 2.2f, 0.86f, 0.3f), 0.8f);

            Save("rifle_dry", Mix(0.09f, Clank(1, 0f, 2600f, 0.012f, 0.7f), Clank(2, 0.03f, 1700f, 0.01f, 0.35f)), 0.55f);
            Save("rifle_mag_out", Mix(0.34f, Clank(3, 0f, 1900f, 0.018f, 0.9f), Scrape(4, 0.03f, 0.16f, 900f, 0.4f), Thud(5, 0.16f, 170f, 0.04f, 0.35f)), 0.8f);
            Save("rifle_mag_in", Mix(0.36f, Scrape(6, 0f, 0.07f, 1100f, 0.35f), Thud(7, 0.07f, 130f, 0.055f, 1f), Clank(8, 0.072f, 1500f, 0.024f, 0.9f), Clank(9, 0.1f, 2700f, 0.014f, 0.4f)), 0.95f);
            Save("rifle_bolt_back", Mix(0.24f, Scrape(11, 0f, 0.09f, 2100f, 0.5f), Clank(12, 0.09f, 1800f, 0.02f, 0.8f)), 0.8f);
            Save("rifle_bolt_forward", Mix(0.34f, Scrape(13, 0f, 0.04f, 2400f, 0.4f), Thud(14, 0.04f, 150f, 0.05f, 0.9f), Clank(15, 0.042f, 2100f, 0.03f, 1f), Clank(16, 0.055f, 3300f, 0.02f, 0.4f)), 0.95f);

            for (int i = 0; i < 2; i++) Save("hit_" + i, Mix(0.12f, Thud(20 + i, 0f, 210f, 0.022f, 0.9f), Tone(0f, 1850f + 120f * i, 0.012f, 0.45f), Noise(22 + i, 0f, 0.012f, 3800f, 0.5f)), 0.8f);
            Save("headshot", Mix(0.4f, Tone(0f, 2093f, 0.07f, 0.5f), Tone(0f, 3140f, 0.05f, 0.3f), Tone(0.004f, 4186f, 0.03f, 0.18f)), 0.5f);
            Save("kill", Mix(0.75f, Thud(30, 0f, 62f, 0.12f, 1f), Tone(0.02f, 659.3f, 0.11f, 0.34f), Tone(0.085f, 987.8f, 0.17f, 0.36f), Tone(0.085f, 1975.5f, 0.08f, 0.1f), Noise(31, 0f, 0.02f, 2200f, 0.35f)), 0.85f);

            for (int i = 0; i < 3; i++) Save("casing_" + i, Casing(i), 0.6f);
            for (int i = 0; i < 3; i++) Save("impact_" + i, Mix(0.25f, Noise(40 + i, 0f, 0.03f, 2600f, 0.9f), Thud(43 + i, 0f, 190f - 20f * i, 0.03f, 0.7f), Noise(46 + i, 0.03f, 0.07f, 5200f, 0.15f)), 0.75f);
            for (int i = 0; i < 2; i++) Save("impact_metal_" + i, Mix(0.6f, Ping(1250f + 260f * i, 0f, 0.13f, 0.8f), Ping(2920f + 310f * i, 0f, 0.07f, 0.5f), Noise(50 + i, 0f, 0.012f, 5000f, 0.7f)), 0.7f);
            for (int i = 0; i < 3; i++) Save("impact_drywall_" + i, Mix(0.3f, Thud(140 + i, 0f, 120f + 12f * i, 0.03f, 0.8f), Noise(143 + i, 0f, 0.028f, 1500f, 1f), Noise(146 + i, 0.02f, 0.09f, 3200f, 0.22f)), 0.75f);
            for (int i = 0; i < 3; i++) Save("impact_wood_" + i, Mix(0.25f, Tone(0f, 340f + 45f * i, 0.022f, 0.8f), Tone(0f, 810f + 70f * i, 0.012f, 0.5f), Noise(150 + i, 0f, 0.016f, 3500f, 0.9f), Noise(153 + i, 0.012f, 0.05f, 2500f, 0.2f)), 0.75f);
            for (int i = 0; i < 2; i++) Save("impact_body_" + i, Mix(0.22f, Thud(160 + i, 0f, 95f + 12f * i, 0.04f, 1f), Noise(162 + i, 0f, 0.035f, 900f, 0.9f), Noise(164 + i, 0.012f, 0.03f, 2300f, 0.25f)), 0.8f);
            for (int i = 0; i < 2; i++) Save("shatter_" + i, Shatter(60 + i), 0.8f);
            for (int i = 0; i < 2; i++) Save("body_fall_" + i, Mix(0.4f, Thud(70 + i, 0f, 78f + 14f * i, 0.075f, 1f), Noise(72 + i, 0f, 0.05f, 700f, 0.7f), Noise(74 + i, 0.07f, 0.06f, 1200f, 0.2f)), 0.8f);
            for (int i = 0; i < 4; i++) Save("footstep_" + i, Mix(0.2f, Thud(80 + i, 0f, 105f + 9f * i, 0.028f, 0.8f), Noise(84 + i, 0.006f, 0.035f, 1300f + 160f * i, 0.45f)), 0.6f);
            SaveStereo("ambience", Ambience(), 0.35f);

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

        static Layer Thud(int seed, float start, float hz, float decay, float gain)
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
                return low * Mathf.Exp(-t / decay) * gain * 2f;
            };
        }

        static Layer Clank(int seed, float start, float hz, float decay, float gain)
        {
            var ping = Ping(hz, start, decay, gain * 0.7f);
            var noise = Noise(seed, start, decay * 0.4f, 6000f, gain * 0.7f);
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

        static float[] Shot(int seed)
        {
            var random = new System.Random(seed);
            var data = new float[(int)(0.55f * Rate)];
            float low = 0f, low2 = 0f;
            double phase = 0d;
            float tune = 1f + ((float)random.NextDouble() - 0.5f) * 0.08f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float white = (float)random.NextDouble() * 2f - 1f;

                float crack = white * Mathf.Exp(-t / 0.0022f) * 1.1f;
                float cutoff = 600f + 7500f * Mathf.Exp(-t / 0.018f);
                float k = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
                low += (white - low) * k;
                low2 += (low - low2) * k;
                float body = low2 * Mathf.Exp(-t / 0.055f) * 2.4f;

                phase += tune * (46f + 135f * Mathf.Exp(-t / 0.022f)) / Rate;
                float thump = (float)Math.Sin(2d * Math.PI * phase) * Mathf.Exp(-t / 0.11f) * 1.35f;

                float action = 0f;
                float late = t - 0.032f;
                if (late > 0f) action = (Mathf.Sin(2f * Mathf.PI * 2150f * late) + 0.6f * Mathf.Sin(2f * Mathf.PI * 3420f * late)) * Mathf.Exp(-late / 0.013f) * 0.12f;

                data[i] = (float)Math.Tanh((crack + body + thump) * 1.7f) + action;
            }
            return data;
        }

        /// <summary>Ein einzelner Aufschlag einer Messinghülse: weicher Anschlag, dunkler Grundton, kurzes Nachklingen.</summary>
        static float[] Casing(int variant)
        {
            float tune = 1f + 0.09f * variant;
            return Mix(0.22f,
                Tone(0f, 1480f * tune, 0.03f, 0.55f),
                Tone(0f, 2350f * tune, 0.045f, 0.5f),
                Tone(0f, 2372f * tune, 0.04f, 0.3f), // knapp daneben: leichtes Schweben
                Tone(0f, 3890f * tune, 0.022f, 0.2f),
                Tone(0f, 5600f * tune, 0.01f, 0.07f),
                Noise(170 + variant, 0f, 0.004f, 2200f, 0.45f));
        }

        static float[] Shatter(int seed)
        {
            var random = new System.Random(seed);
            var layers = new Layer[16];
            layers[0] = Noise(seed, 0f, 0.02f, 7000f, 0.9f);
            for (int i = 1; i < layers.Length; i++)
                layers[i] = Ping(2300f + 4200f * (float)random.NextDouble(), 0.18f * (float)(random.NextDouble() * random.NextDouble()), 0.02f + 0.04f * (float)random.NextDouble(), 0.3f);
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

        static void Save(string name, float[] data, float peak = 0.95f)
        {
            int fade = Math.Min(data.Length / 4, Rate / 200);
            for (int i = 0; i < fade; i++) data[data.Length - 1 - i] *= (float)i / fade;
            Write(name, new[] { data }, peak);
        }

        static void SaveStereo(string name, float[][] channels, float peak) => Write(name, channels, peak);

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
