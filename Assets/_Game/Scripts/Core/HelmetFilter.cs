using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Hören unter einem Helm mit aktivem Gehörschutz: weniger Wummern, klare Mitten, ein Hauch Schale am Ohr.
    /// Lautes wird sofort gebremst, Leises wie Schritte und Mechanik rückt näher. Sitzt auf dem Gehör und verarbeitet den fertigen Ton.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class HelmetFilter : MonoBehaviour
    {
        const float Threshold = 0.11f;   // etwa -19 dB
        const int DelaySize = 256;

        /// <summary>0 = ohne Helm, 1 = voller Helmklang.</summary>
        public float amount = 1f;
        /// <summary>Verstärkung für alles Leise, 1,6 sind etwa +4 dB.</summary>
        public float lift = 1.6f;

        struct Band
        {
            double b0, b1, b2, a1, a2;

            /// <summary>shelf unter 0 = Kuhschwanz für Tiefen, über 0 für Höhen, 0 = Glocke.</summary>
            public Band(int rate, double hz, double q, double db, int shelf)
            {
                double w = 2 * System.Math.PI * hz / rate, cos = System.Math.Cos(w), alpha = System.Math.Sin(w) / (2 * q);
                double g = System.Math.Pow(10, db / 40), a0;
                if (shelf == 0)
                {
                    a0 = 1 + alpha / g;
                    b0 = 1 + alpha * g; b1 = -2 * cos; b2 = 1 - alpha * g; a1 = b1; a2 = 1 - alpha / g;
                }
                else
                {
                    double s = shelf, root = 2 * System.Math.Sqrt(g) * alpha;
                    b0 = g * (g + 1 + s * (g - 1) * cos + root);
                    b1 = -s * 2 * g * (g - 1 + s * (g + 1) * cos);
                    b2 = g * (g + 1 + s * (g - 1) * cos - root);
                    a0 = g + 1 - s * (g - 1) * cos + root;
                    a1 = s * 2 * (g - 1 - s * (g + 1) * cos);
                    a2 = g + 1 - s * (g - 1) * cos - root;
                }
                b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
            }

            public double Run(double x, ref double z1, ref double z2)
            {
                double y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        Band[] bands;
        double[] memory;
        float[] delay;
        int delayAt, firstEcho, secondEcho;
        float level, attack, release;

        void Awake()
        {
            int rate = AudioSettings.outputSampleRate;
            bands = new[]
            {
                new Band(rate, 170, 0.7, -5, -1),   // Schale und Polster halten das Wummern ab
                new Band(rate, 420, 0.9, -2.5, 0),  // Mulm
                new Band(rate, 2700, 0.8, 4, 0),    // Mikrofone des Gehörschutzes
                new Band(rate, 9500, 0.7, -2, 1)
            };
            memory = new double[bands.Length * 2 * 2];
            delay = new float[DelaySize * 2];
            firstEcho = Mathf.Min(DelaySize - 1, (int)(rate * 0.0007f));
            secondEcho = Mathf.Min(DelaySize - 1, (int)(rate * 0.0019f));
            attack = 1f - Mathf.Exp(-1f / (rate * 0.0025f));
            release = 1f - Mathf.Exp(-1f / (rate * 0.13f));
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float mix = Mathf.Clamp01(amount);
            if (bands == null || channels != 2 || mix <= 0f) return;

            for (int i = 0; i < data.Length; i += 2)
            {
                float loud = 0f;
                for (int c = 0; c < 2; c++)
                {
                    double x = data[i + c];
                    for (int b = 0; b < bands.Length; b++)
                    {
                        int at = (b * 2 + c) * 2;
                        x = bands[b].Run(x, ref memory[at], ref memory[at + 1]);
                    }
                    // Zwei sehr kurze Rückwürfe der Helmschale
                    float dry = (float)x;
                    delay[delayAt * 2 + c] = dry;
                    float wet = dry
                        + 0.16f * delay[((delayAt - firstEcho) & (DelaySize - 1)) * 2 + c]
                        - 0.10f * delay[((delayAt - secondEcho) & (DelaySize - 1)) * 2 + c];
                    data[i + c] += (wet - data[i + c]) * mix;
                    loud = Mathf.Max(loud, Mathf.Abs(data[i + c]));
                }
                delayAt = (delayAt + 1) & (DelaySize - 1);

                level += (loud - level) * (loud > level ? attack : release);
                float gain = lift * (level > Threshold ? Mathf.Sqrt(Threshold / level) : 1f);
                gain = 1f + (gain - 1f) * mix;
                data[i] = Round(data[i] * gain);
                data[i + 1] = Round(data[i + 1] * gain);
            }
        }

        /// <summary>Rundet nur die obersten Spitzen ab, damit nichts hart abreißt.</summary>
        static float Round(float x)
        {
            const float knee = 0.8f;
            float size = Mathf.Abs(x);
            if (size <= knee) return x;
            float over = (size - knee) / (1f - knee);
            return Mathf.Sign(x) * (knee + (1f - knee) * over / (1f + over));
        }
    }
}
