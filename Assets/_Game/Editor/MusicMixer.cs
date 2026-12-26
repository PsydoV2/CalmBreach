using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Sound = CalmBreach.EditorTools.SoundMixer.Sound;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Komponiert und spielt die Musik: weiches E-Piano, Vibraphon, Bass und ein leises Schlagzeug aus den Aufnahmen.
    /// Alles klingt über das Ende hinaus in den Anfang hinein, deshalb haben die Schleifen keine Naht.
    /// Kommt wie SoundMixer ohne Unity aus.
    /// </summary>
    public static class MusicMixer
    {
        const int Rate = SoundMixer.Rate;
        const int FileRate = 32000; // über 9 kHz ist nichts mehr, das spart ein Drittel
        const double Level = -18;

        public static void Build(string sourceFolder, string targetFolder)
        {
            SoundMixer.Open(sourceFolder, targetFolder);
            Parallel.Invoke(Range, Mission, Rain, Corridor, Dawn, Result);
        }

        // --- Noten -----------------------------------------------------------

        /// <summary>Basston und Griff ohne Grundton. Von Akkord zu Akkord bewegt sich jede Stimme so wenig wie möglich.</summary>
        static readonly Dictionary<string, (int root, int[] keys)> Chords = new Dictionary<string, (int, int[])>
        {
            ["Fmaj9"] = (41, new[] { 52, 57, 60, 67 }), ["Dm9"] = (38, new[] { 53, 57, 60, 64 }), ["Gm11"] = (43, new[] { 53, 58, 60, 65 }), ["C13"] = (36, new[] { 52, 58, 62, 69 }),
            ["C9sus"] = (36, new[] { 53, 58, 62, 67 }), ["C7b9"] = (36, new[] { 52, 58, 61, 67 }), ["Cm9"] = (36, new[] { 51, 58, 62, 67 }), ["F13"] = (41, new[] { 51, 57, 62, 67 }),
            ["Bbmaj9"] = (34, new[] { 50, 57, 60, 65 }), ["Bbm9"] = (34, new[] { 49, 56, 60, 65 }), ["Eb13"] = (39, new[] { 49, 55, 60, 65 }), ["Am7"] = (33, new[] { 48, 55, 60, 64 }),
            ["D7b9"] = (38, new[] { 48, 54, 57, 63 }), ["Abdim7"] = (32, new[] { 53, 59, 62, 68 })
        };

        /// <summary>Schießstand und Menüs: vier Teile zu acht Takten, im dritten ruht das Schlagzeug.</summary>
        static void Range()
        {
            var song = new Song(76, 32, 21);
            song.Harmony("Fmaj9 | Dm9 | Gm11 | C13 | Fmaj9 | Cm9 F13 | Bbmaj9 | Bbm9 Eb13 |" +
                         "Am7 | D7b9 | Gm11 | C9sus C13 | Fmaj9 | Dm9 | Gm11 C13 | Fmaj9 |" +
                         "Bbmaj9 | Bbm9 Eb13 | Am7 | Abdim7 | Gm11 | C13 | Fmaj9 | Cm9 F13 |" +
                         "Bbmaj9 | Am7 D7b9 | Gm11 | C13 | Am7 | Dm9 | Gm11 | C9sus C7b9");
            // Takte durch |, jede Note: Schlag=Taste/Länge
            var tune = song.Notes("1=69/.5 1.5=72/.5 2=76/1 3=74/.5 3.5=72/.5 | 0=69/2.5 | 1=70/.5 1.5=74/.5 2=77/1 3=76/.5 3.5=74/.5 | 0=69/1.5 2.5=67/.5 3=69/.5 3.5=70/.5 |" +
                                  "0=72/2 | 1=75/.5 1.5=74/.5 2=72/1 3=74/1 | 0=72/.5 .5=74/1.5 3=77/.5 3.5=74/.5 | 0=77/1.5 2=72/1.5 |" +
                                  "0=72/.5 .5=69/.5 1=67/2 | 1=69/.5 1.5=72/.5 2=75/1 3=74/1 | 0=70/2 2.5=69/.5 3=70/.5 3.5=74/.5 | 0=72/1 1=70/1 2=69/2 |" +
                                  "1=69/.5 1.5=72/.5 2=76/1 3=79/.5 3.5=76/.5 | 0=76/1.5 2=72/1 3=69/1 | 0=70/1 1=74/1 2=76/.5 2.5=74/.5 3=69/1 | 0=67/1 1=69/2.5 |" +
                                  "2=77/.5 2.5=74/.5 3=72/1 | 2=72/.5 2.5=70/.5 3=67/1 | 1=67/.5 1.5=72/.5 2=76/2 | 2=74/1 3=71/1 | 0=69/1 1=70/2 | 2=69/.5 2.5=74/.5 3=76/1 | 0=72/3 | 3=67/.5 3.5=69/.5 |" +
                                  "0=74/1 1.5=77/.5 2=81/1 3=77/.5 3.5=74/.5 | 0=76/1.5 2=72/.5 2.5=75/.5 3=74/1 | 0=70/1 1=74/.5 1.5=77/.5 2=77/1 3=74/1 | 0=76/2 2.5=74/.5 3=69/1 |" +
                                  "0=72/1 1.5=76/.5 2=79/1 3=76/.5 3.5=72/.5 | 0=69/2.5 | 1=70/.5 1.5=74/.5 2=77/.5 2.5=76/.5 3=74/1 | 0=72/2 2=70/1 3=73/.5 3.5=72/.5");
            song.Comp(0.62, bar => bar < 16 ? bar % 4 : bar < 20 ? 4 : (bar + 1) % 4);
            song.Lead(tune, 0.5);
            song.Walk(0.8, bar => bar >= 16 && bar < 20);
            for (int bar = 0; bar < 32; bar++)
            {
                bool quiet = bar >= 16 && bar < 20, last = bar % 8 == 7;
                if (!quiet)
                {
                    song.Kick(bar, 0, 0.85);
                    song.Kick(bar, 2.5, 0.6);
                    if (bar % 4 == 1) song.Kick(bar, 1.75, 0.35);
                    if (bar % 4 == 3) song.Kick(bar, 3.5, 0.4);
                }
                else if (bar % 2 == 0) song.Kick(bar, 0, 0.5);
                song.Snare(bar, 1, quiet ? 0.35 : 0.7, quiet);
                if (bar != 31) song.Snare(bar, 3, quiet ? 0.35 : 0.75, quiet);
                if (last && bar != 31) song.Snare(bar, 3.75, 0.22, true);
                for (int k = 0; k < 8; k++)
                    if (!(bar == 31 && k > 5)) song.Hat(bar, k * 0.5, (k % 2 == 0 ? 0.5 : 0.8) * (quiet ? 0.55 : 1), k == 7 && bar % 4 == 1);
                if (bar % 2 == 1 && !quiet) song.Hat(bar, 2.75, 0.3, false);
            }
            Finish("music_range", song, 8000, 0.65);
        }

        /// <summary>Im Einsatz: lange, dunkle Akkorde, einzelne Töne und ab und zu ein Holzklang. Kein Bassschlag, der wie ein Puls wirkt.</summary>
        static void Mission()
        {
            var song = new Song(72, 16, 22);
            song.Harmony("Dm9 | Dm9 | Bbmaj9 | Bbmaj9 | Fmaj9 | Fmaj9 | C9sus | C9sus | Dm9 | Dm9 | Gm11 | Gm11 | Bbmaj9 | Bbmaj9 | Am7 | C9sus");
            song.Comp(0.42, bar => bar == 15 ? 4 : 5 + bar % 2);
            song.Lead(song.Notes("| 2=69/2 | | 1=72/2.5 | | 2=67/1 3=69/2 | | | | 2=72/1 3=69/2 | | 1=70/2.5 | | 2=74/1 3=72/2 | |"), 0.3);
            song.Hold(0.6);
            for (int bar = 0; bar < 16; bar++)
            {
                if (bar % 2 == 1) song.Snare(bar, 3, 0.25, true);
                for (int k = 1; k < 8; k += 2) song.Hat(bar, k * 0.5, 0.26, false);
            }
            Finish("music_mission", song, 4200, 0.9);
        }

        /// <summary>Im Einsatz, zweites Stück: langsamer, weit auseinander, das Vibraphon antwortet dem Klavier.</summary>
        static void Rain()
        {
            var song = new Song(64, 16, 24);
            song.Harmony("Gm11 | Gm11 | Dm9 | Dm9 | Bbmaj9 | Bbmaj9 | Am7 | Am7 | Gm11 | Gm11 | Fmaj9 | Fmaj9 | Bbmaj9 | Bbmaj9 | Cm9 | Cm9");
            song.Comp(0.42, bar => 5 + bar % 2);
            song.Lead(song.Notes("| 1=70/1 2=74/2 | | 2=77/.5 2.5=76/1.5 | | 1=74/2.5 | | 2=72/1 3=67/1 | | 1=70/1 2=72/2 | | 1=69/2.5 | | 2=77/1 3=74/1 | | 1=75/1 2=74/1 3=70/1"), 0.28);
            song.Hold(0.58);
            for (int bar = 0; bar < 16; bar++)
            {
                if (bar % 4 == 3) song.Snare(bar, 2, 0.2, true);
                for (int k = 1; k < 4; k += 2) song.Hat(bar, k, 0.24, false);
            }
            Finish("music_mission_rain", song, 3800, 1);
        }

        /// <summary>Im Einsatz, drittes Stück: etwas wacher, der Bass geht in halben Takten, der Besen wischt.</summary>
        static void Corridor()
        {
            var song = new Song(78, 24, 25);
            song.Harmony("Dm9 | Dm9 | Gm11 | Gm11 | Cm9 | Cm9 | Fmaj9 | Fmaj9 | Bbmaj9 | Bbmaj9 | Am7 | Am7 | Gm11 | Gm11 | C9sus | C9sus | Dm9 | Dm9 | Bbmaj9 | Bbmaj9 | Gm11 | Gm11 | Am7 | D7b9");
            song.Comp(0.4, bar => bar >= 22 ? 4 : 5 + bar % 2);
            song.Lead(song.Notes("| 2.5=76/.5 3=77/1 | | 1=74/1 2=70/2 | | | 1=72/1 2=76/2 | | | 2=74/.5 2.5=77/1.5 | | 1=76/2.5 | | | 2=74/1 3=70/1 | | 1=69/1 2=72/2 | | | 1=77/1.5 3=74/1 | | 2=72/2 | 1=67/2 |"), 0.28);
            song.Hold(0.56);
            for (int bar = 0; bar < 24; bar++)
            {
                if (bar % 2 == 1) song.Snare(bar, 1, 0.18, false);
                if (bar % 4 == 2) song.Snare(bar, 3, 0.2, true);
                for (int k = 1; k < 8; k += 2) if (bar % 8 != 7) song.Hat(bar, k * 0.5, k == 5 ? 0.3 : 0.2, false);
            }
            Finish("music_mission_corridor", song, 4400, 0.85);
        }

        /// <summary>Im Einsatz, viertes Stück: fast nur liegende Akkorde, am Ende wird es ein wenig heller.</summary>
        static void Dawn()
        {
            var song = new Song(60, 16, 26);
            song.Harmony("Bbmaj9 | Bbmaj9 | Fmaj9 | Fmaj9 | Gm11 | Gm11 | Dm9 | Dm9 | Bbmaj9 | Bbmaj9 | C9sus | C9sus | Fmaj9 | Fmaj9 | Am7 | Am7");
            song.Comp(0.44, bar => bar % 4 == 3 ? 6 : bar % 2 == 0 ? 5 : 6);
            song.Lead(song.Notes("| | 2=72/2 | 1=76/2.5 | | | 1=77/1 2=76/2 | | | 2=74/2 | | 1=70/1 2=74/2 | 2=79/2 | 1=76/2.5 | | 2=72/1 3=67/1"), 0.26);
            song.Hold(0.55);
            for (int bar = 0; bar < 16; bar++) if (bar % 4 == 1) song.Snare(bar, 3, 0.16, true);
            Finish("music_mission_dawn", song, 4000, 1.05);
        }

        /// <summary>Auswertung: dieselbe Tonart, kommt von der vierten Stufe nach Hause.</summary>
        static void Result()
        {
            var song = new Song(72, 12, 23);
            song.Harmony("Bbmaj9 | C9sus C13 | Fmaj9 | Dm9 | Gm11 | C9sus C13 | Fmaj9 | Cm9 F13 | Bbmaj9 | Bbm9 Eb13 | Fmaj9 | Fmaj9");
            song.Comp(0.58, bar => bar % 4 == 3 ? 1 : bar >= 10 ? 4 : bar % 2 * 2);
            song.Lead(song.Notes("0=74/1 1=72/1 2=77/2 | 1=74/.5 1.5=72/.5 2=69/2 | 0=67/1 1=69/2.5 | 2=72/.5 2.5=69/.5 3=64/1 | 0=70/1 1=74/1 2=77/2 | 1=74/.5 1.5=72/.5 2=76/2 | 0=72/1 1=69/2.5 | 1=70/.5 1.5=72/.5 2=74/2 |" +
                                 "0=77/1.5 2=74/.5 2.5=72/1.5 | 0=68/2 2=67/2 | 0=69/3.5 | 2=67/.5 2.5=69/.5 3=72/1"), 0.5);
            song.Walk(0.75, bar => bar >= 10);
            for (int bar = 0; bar < 12; bar++)
            {
                song.Kick(bar, 0, 0.6);
                if (bar % 2 == 1 && bar < 10) song.Kick(bar, 2.5, 0.4);
                song.Snare(bar, 2, 0.45, bar % 4 == 3);
                for (int k = 0; k < 8; k++) if (bar < 11 || k < 5) song.Hat(bar, k * 0.5, k % 2 == 0 ? 0.3 : 0.55, false);
            }
            Finish("music_result", song, 7500, 0.75);
        }

        // --- Spielweise ------------------------------------------------------

        sealed class Song
        {
            const double Swing = 0.57;

            public readonly int Frames;
            public readonly float[][] Keys, Low, Beat, Wet;
            readonly int bars;
            readonly double beat;
            readonly Random random;
            readonly List<double> kicks = new List<double>();
            (string first, string second)[] chords;
            readonly Sound kick, rim, brush, hat, open;

            public Song(double bpm, int bars, int seed)
            {
                this.bars = bars;
                random = new Random(seed);
                beat = 60 / bpm;
                Frames = (int)Math.Round(bars * 4 * beat * Rate / 3) * 3; // durch drei teilbar, damit die Umrechnung auf 32 kHz aufgeht
                float[][] Bus() => new[] { new float[Frames], new float[Frames] };
                Keys = Bus();
                Low = Bus();
                Beat = Bus();
                Wet = Bus();

                Sound S(string name) { lock (Chords) return SoundMixer.S(name).Mono(); }
                kick = SoundMixer.Mix(0.4, (Drop(), 0, 0), (S("koerper_b").Pitch(0.9).High(60).Low(420).Env(0.001, 0.03, 0.06).Norm(), 0, -7), (S("tritt_0").Pitch(1.6).High(200).Low(1400).Env(0, 0.01, 0.02).Norm(), 0, -14)).Norm();
                rim = SoundMixer.Mix(0.2, (S("holz_klang").Pitch(0.92).High(250).Low(3200).Env(0.0005, 0.012, 0.035).Norm(), 0, 0), (S("holz_dumpf").Pitch(1.3).Low(900).Env(0, 0.01, 0.03).Norm(), 0, -10)).Norm();
                brush = SoundMixer.Mix(0.35, (S("rauschen").Cut(0.2, 0.3).High(900).Low(4800).Env(0.002, 0.012, 0.055).Norm(), 0, 0), (S("schlag_mitte").Pitch(1.15).High(150).Low(700).Env(0.001, 0.02, 0.05).Norm(), 0, -2), (S("stoff_1").Cut(0.1, 0.3).High(700).Env(0.004, 0.03, 0.06).Norm(), 0.004, -9)).Norm();
                hat = SoundMixer.Mix(0.12, (S("gas").Cut(0.05, 0.12).High(5200).Low(9500).Env(0.0008, 0.004, 0.016).Norm(), 0, 0), (S("messing_3").High(5000).Low(9000).Env(0, 0.003, 0.012).Norm(), 0, -8)).Norm();
                open = S("gas").Cut(0.05, 0.4).High(5000).Low(9000).Env(0.001, 0.02, 0.07).Norm();
            }

            /// <summary>Tiefer Körper der Bassdrum.</summary>
            static Sound Drop()
            {
                var d = new float[(int)(0.36 * Rate)];
                double phase = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    double t = i / (double)Rate;
                    phase += 2 * Math.PI * (50 + 58 * Math.Exp(-t / 0.022)) / Rate;
                    d[i] = (float)(Math.Sin(phase) * Math.Min(1, t / 0.002) * Math.Exp(-t / 0.085));
                }
                return new Sound(d);
            }

            public void Harmony(string text) => chords = text.Split('|').Select(bar =>
            {
                var names = bar.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                return (names[0], names.Length > 1 ? names[1] : null);
            }).ToArray();

            public List<(double at, int key, double length)> Notes(string text)
            {
                var result = new List<(double, int, double)>();
                var bars = text.Split('|');
                for (int bar = 0; bar < bars.Length; bar++)
                    foreach (var note in bars[bar].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var part = note.Split('=', '/');
                        result.Add((bar * 4 + double.Parse(part[0], CultureInfo.InvariantCulture), int.Parse(part[1]), double.Parse(part[2], CultureInfo.InvariantCulture)));
                    }
                return result;
            }

            /// <summary>Zeitpunkt in Sekunden. Der zweite Teil jedes Schlags kommt etwas später, dazu ein paar Millisekunden Mensch.</summary>
            double When(double beats, double loose)
            {
                double whole = Math.Floor(beats), part = beats - whole;
                part = part < 0.5 ? part * Swing / 0.5 : Swing + (part - 0.5) * (1 - Swing) / 0.5;
                return (whole + part) * beat + loose * (random.NextDouble() + random.NextDouble() - 1);
            }

            double Touch(double strength) => strength * (0.92 + 0.16 * random.NextDouble());

            void Put(float[][] bus, float[] note, double at, double gain, double pan, double send)
            {
                int start = (int)(at * Rate);
                double left = Math.Cos((pan + 1) * Math.PI / 4), right = Math.Sin((pan + 1) * Math.PI / 4);
                for (int i = 0; i < note.Length; i++)
                {
                    int k = ((start + i) % Frames + Frames) % Frames; // was über das Ende klingt, klingt am Anfang weiter
                    float l = (float)(note[i] * gain * left), r = (float)(note[i] * gain * right);
                    bus[0][k] += l;
                    bus[1][k] += r;
                    Wet[0][k] += (float)(l * send);
                    Wet[1][k] += (float)(r * send);
                }
            }

            /// <summary>Begleitung. Das Muster bestimmt, wo der Griff kommt und wo oben noch einmal nachgetupft wird.</summary>
            public void Comp(double level, Func<int, int> pattern)
            {
                for (int bar = 0; bar < bars; bar++)
                {
                    var (first, second) = chords[bar];
                    int kind = pattern(bar);
                    if (second != null)
                    {
                        Grip(first, bar * 4, 1.9, level, 0);
                        Grip(second, bar * 4 + (kind == 1 ? 1.5 : 2), kind == 1 ? 2.4 : 1.9, level * 0.9, 0);
                        continue;
                    }
                    switch (kind)
                    {
                        case 0: Grip(first, bar * 4, 2.3, level, 0); Grip(first, bar * 4 + 2.5, 1.2, level * 0.6, 1); break;
                        case 1: Grip(first, bar * 4, 1.4, level, 0); Grip(first, bar * 4 + 1.5, 2.2, level * 0.7, 1); break;
                        case 2: Grip(first, bar * 4, 3.4, level, 0); Grip(first, bar * 4 + 3.5, 0.45, level * 0.45, 2); break;
                        case 3: Grip(first, bar * 4 + 0.5, 1.8, level * 0.9, 0); Grip(first, bar * 4 + 2.5, 1.4, level * 0.65, 1); break;
                        case 4: Grip(first, bar * 4, 3.8, level * 0.85, 0); break;
                        case 5: Grip(first, bar * 4, 7.2, level, 0); break;
                        case 6: Grip(first, bar * 4 + 2, 2.8, level * 0.4, 2); break;
                    }
                }
            }

            /// <summary>Ein Griff, von unten nach oben ganz leicht aufgerollt.</summary>
            void Grip(string chord, double at, double length, double level, int skip)
            {
                var keys = Chords[chord].keys;
                double start = When(at, 0.007), roll = 0.007 + 0.008 * random.NextDouble();
                for (int i = skip; i < keys.Length; i++)
                    Put(Keys, Piano(keys[i], length * beat, Touch(level) * (i == keys.Length - 1 ? 1 : 0.86)), start + (i - skip) * roll, 0.16, (keys[i] - 59) / 22.0, 0.3);
            }

            public void Lead(List<(double at, int key, double length)> notes, double level)
            {
                foreach (var (at, key, length) in notes)
                    Put(Keys, Vibes(key, length * beat, Touch(level) * (at % 1 == 0 ? 1 : 0.86)), When(at, 0.009) + 0.008, 0.36, 0.14, 0.5);
            }

            /// <summary>Bass: Grundton auf eins, Quinte oder Oktave auf dem Weg, vor dem nächsten Takt ein Schritt zu ihm hin.</summary>
            public void Walk(double level, Func<int, bool> calm)
            {
                for (int bar = 0; bar < bars; bar++)
                {
                    var (first, second) = chords[bar];
                    int root = Chords[first].root, next = Chords[chords[(bar + 1) % bars].first].root;
                    if (second != null)
                    {
                        Pluck(root, bar * 4, 1.8, level);
                        Pluck(Chords[second].root, bar * 4 + 2, 1.7, level * 0.9);
                        continue;
                    }
                    if (calm(bar)) { Pluck(root, bar * 4, 3.6, level * 0.85); continue; }
                    Pluck(root, bar * 4, bar % 2 == 0 ? 2.2 : 1.4, level);
                    if (bar % 2 == 0) Pluck(first == "Abdim7" ? root + 6 : root > 38 ? root - 5 : root + 7, bar * 4 + 2.5, 0.95, level * 0.7);
                    else { Pluck(root, bar * 4 + 1.5, 0.9, level * 0.6); Pluck(first == "Abdim7" ? root + 6 : root > 38 ? root - 5 : root + 7, bar * 4 + 2.5, 0.9, level * 0.7); }
                    if (bar % 4 == 1 && next != root) Pluck(next > root ? next - 2 : next + 2, bar * 4 + 3.5, 0.45, level * 0.55);
                }
            }

            /// <summary>Liegende Basstöne, nur wo der Akkord wechselt.</summary>
            public void Hold(double level)
            {
                for (int bar = 0; bar < bars; bar++)
                    if (bar == 0 || chords[bar].first != chords[bar - 1].first) Pluck(Chords[chords[bar].first].root, bar * 4, bar + 1 < bars && chords[bar + 1].first == chords[bar].first ? 7.4 : 3.7, level);
            }

            void Pluck(int key, double at, double length, double level) => Put(Low, Bass(key, length * beat, Touch(level)), When(at, 0.005) + 0.004, 0.23, 0, 0.03);

            public void Kick(int bar, double at, double level)
            {
                double when = When(bar * 4 + at, 0.003);
                kicks.Add(when);
                Put(Beat, kick.ch[0], when, 0.4 * Touch(level), 0, 0.03);
            }

            /// <summary>Kommt eine Spur zu spät, das macht den Takt gemütlich.</summary>
            public void Snare(int bar, double at, double level, bool onlyRim)
            {
                double when = When(bar * 4 + at, 0.004) + 0.011;
                Put(Beat, rim.ch[0], when, (onlyRim ? 0.26 : 0.14) * Touch(level), -0.1, 0.35);
                if (!onlyRim) Put(Beat, brush.ch[0], when, 0.42 * Touch(level), 0.05, 0.3);
            }

            public void Hat(int bar, double at, double level, bool ring) => Put(Beat, (ring ? open : hat).ch[0], When(bar * 4 + at, 0.005), (ring ? 0.16 : 0.3) * Touch(level), 0.3, 0.12);

            /// <summary>Tasten und Bass weichen der Bassdrum ein wenig aus.</summary>
            public void MakeRoom(float[][] bus, double depth)
            {
                foreach (double at in kicks)
                    for (int i = 0; i < Rate / 2; i++)
                    {
                        double t = i / (double)Rate;
                        int k = (((int)(at * Rate) + i) % Frames + Frames) % Frames;
                        float gain = (float)(1 - depth * Math.Min(1, t / 0.012) * Math.Exp(-t / 0.13));
                        bus[0][k] *= gain;
                        bus[1][k] *= gain;
                    }
            }

            // --- Instrumente ---

            static double Hz(double key) => 440 * Math.Pow(2, (key - 69) / 12);

            /// <summary>
            /// E-Piano: Eine Metallzunge schwingt vor einem Tonabnehmer. Sitzt sie nicht genau in der Mitte, entstehen gerade Obertöne,
            /// und zwar umso mehr, je weiter sie ausschlägt. Deshalb wird jeder Ton beim Ausklingen von selbst weicher.
            /// </summary>
            float[] Piano(int key, double length, double strength)
            {
                double hz = Hz(key + 0.035 * (random.NextDouble() * 2 - 1)), slow = 1.9 * Math.Pow(262 / hz, 0.55), release = 0.11;
                var d = new float[(int)((length + release * 6) * Rate)];
                double step = 2 * Math.PI * hz / Rate, bell = step * 6.27, swing = 0.8 + 1.7 * strength, rest = Math.Tanh(0.55);
                for (int i = 0; i < d.Length; i++)
                {
                    double t = i / (double)Rate;
                    double ring = (0.4 * Math.Exp(-t / 0.25) + 0.6 * Math.Exp(-t / slow)) * (t < 0.003 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.003) : 1);
                    if (t > length) ring *= Math.Exp(-(t - length) / release);
                    double tine = Math.Sin(step * i) * ring * swing;
                    double y = Math.Tanh(tine + 0.55) - rest;
                    if (t < 0.4) y += 0.09 * strength * Math.Sin(bell * i) * Math.Exp(-t / 0.05) * Math.Min(1, t / 0.002);
                    d[i] = (float)(y * strength);
                }
                Settle(d);
                return d;
            }

            /// <summary>Vibraphon: Grundton und zwei Oktaven darüber ein kurzer Glanz, dazu das langsame Beben der Klappen.</summary>
            float[] Vibes(int key, double length, double strength)
            {
                double hz = Hz(key + 0.03 * (random.NextDouble() * 2 - 1)), slow = 1.9 * Math.Pow(440 / hz, 0.5), release = 0.3, turn = random.NextDouble() * 6;
                var d = new float[(int)((length + release * 5) * Rate)];
                double step = 2 * Math.PI * hz / Rate;
                for (int i = 0; i < d.Length; i++)
                {
                    double t = i / (double)Rate, ring = Math.Exp(-t / slow) * (t < 0.004 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.004) : 1);
                    if (t > length) ring *= Math.Exp(-(t - length) / release);
                    double y = Math.Sin(step * i) + 0.2 * Math.Sin(step * 4 * i) * Math.Exp(-t / 0.2) + 0.08 * Math.Sin(step * 2 * i);
                    d[i] = (float)(y * ring * strength * (1 - 0.13 * Math.Min(1, t / 0.5) * (1 + Math.Sin(2 * Math.PI * 4.6 * t + turn))));
                }
                Settle(d);
                return d;
            }

            /// <summary>Gezupfte Saite mit wenigen Obertönen, die höheren verklingen schneller.</summary>
            float[] Bass(int key, double length, double strength)
            {
                const double release = 0.06;
                double step = 2 * Math.PI * Hz(key) / Rate;
                var d = new float[(int)((length + release * 6) * Rate)];
                var shares = new[] { 1, 0.5, 0.24, 0.12, 0.06 };
                for (int i = 0; i < d.Length; i++)
                {
                    double t = i / (double)Rate, y = 0;
                    for (int n = 1; n <= shares.Length; n++) y += shares[n - 1] * Math.Sin(step * n * i * (1 + 0.0002 * n * n)) * Math.Exp(-t * Math.Pow(n, 0.9) / 1.5);
                    double ring = t < 0.007 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.007) : 1;
                    if (t > length) ring *= Math.Exp(-(t - length) / release);
                    d[i] = (float)(Math.Tanh(y * 0.9 * strength) * ring);
                }
                Settle(d);
                return d;
            }

            static void Settle(float[] d)
            {
                int fade = Math.Min(d.Length, Rate / 50);
                for (int i = 0; i < fade; i++) d[d.Length - 1 - i] *= i / (float)fade;
            }
        }

        // --- Mischpult -------------------------------------------------------

        static void Finish(string name, Song song, double bright, double room)
        {
            song.MakeRoom(song.Keys, 0.16);
            song.MakeRoom(song.Low, 0.3);
            Pan(song.Keys, song.Frames, 0.13);
            var keys = Around(new Sound(song.Keys), s => s.High(95).Bell(320, 0.8, -3).Shelf(800, 5).Low(6000));
            var low = Around(new Sound(song.Low), s => s.High(34).Low(900));
            var beat = Around(new Sound(song.Beat), s => s.High(34).Low(8500));
            var wet = Reverb(Around(new Sound(song.Wet), s => s.High(220).Low(3800)));

            var sum = new[] { new float[song.Frames], new float[song.Frames] };
            for (int c = 0; c < 2; c++)
                for (int i = 0; i < song.Frames; i++) sum[c][i] = keys.ch[c][i] + low.ch[c][i] + beat.ch[c][i] + (float)room * wet.ch[c][i];

            // Bandmaschine: rundet Spitzen, leiert ein wenig, nimmt die Höhen weg
            var tape = Around(Wobble(new Sound(sum).Drive(3)), s => s.High(30).Low(bright, 0.6).Shelf(bright * 0.6, -2));
            var file = Thin(tape);
            SoundMixer.Write(name, file, Math.Min(-1.5, 20 * Math.Log10(file.Peak()) + Level - Loudness(tape)), FileRate);
        }

        /// <summary>Filter mit Anlauf: Vor dem Anfang liegt das Ende der Schleife, so gehen auch die Filter nahtlos hindurch.</summary>
        static Sound Around(Sound loop, Func<Sound, Sound> change)
        {
            int n = loop.ch[0].Length, run = Rate;
            var longer = new Sound(loop.ch.Select(d =>
            {
                var result = new float[n + run];
                Array.Copy(d, n - run, result, 0, run);
                Array.Copy(d, 0, result, run, n);
                return result;
            }).ToArray());
            return new Sound(change(longer).ch.Select(d => d.Skip(run).ToArray()).ToArray());
        }

        /// <summary>Langsames Wandern zwischen links und rechts, wie beim Suitcase-Piano.</summary>
        static void Pan(float[][] bus, int frames, double depth)
        {
            double turns = Math.Round(frames / (double)Rate * 1.1);
            for (int i = 0; i < frames; i++)
            {
                float swing = (float)(depth * Math.Sin(2 * Math.PI * turns * i / frames));
                bus[0][i] *= 1 - swing;
                bus[1][i] *= 1 + swing;
            }
        }

        /// <summary>Bandleiern: Die Laufzeit schwankt um Bruchteile von Millisekunden, die Tonhöhe um etwa drei Cent.</summary>
        static Sound Wobble(Sound loop)
        {
            int n = loop.ch[0].Length;
            double seconds = n / (double)Rate;
            double a = Math.Round(seconds * 0.37), b = Math.Round(seconds * 0.83), c = Math.Round(seconds * 5.7);
            return new Sound(loop.ch.Select(d =>
            {
                var result = new float[n];
                for (int i = 0; i < n; i++)
                {
                    double t = 2 * Math.PI * i / n;
                    double at = i + 26 * Math.Sin(a * t) + 9 * Math.Sin(b * t + 1.3) + 0.35 * Math.Sin(c * t) + n;
                    int k = (int)at;
                    float f = (float)(at - k), p = d[(k - 1) % n], q = d[k % n], r = d[(k + 1) % n], s = d[(k + 2) % n];
                    result[i] = q + 0.5f * f * (r - p + f * (2 * p - 5 * q + 4 * r - s + f * (3 * (q - r) + s - p)));
                }
                return result;
            }).ToArray());
        }

        /// <summary>Kleiner warmer Raum aus acht verschränkten Echos. Der erste Durchlauf füllt ihn, erst der zweite wird aufgenommen.</summary>
        static Sound Reverb(Sound dry)
        {
            const double seconds = 1.5;
            var lengths = new[] { 1423, 1613, 1871, 2053, 2311, 2617, 2903, 3251 };
            var lines = lengths.Select(l => new float[l]).ToArray();
            var gains = lengths.Select(l => (float)Math.Pow(10, -3.0 * l / Rate / seconds)).ToArray();
            var soft = new float[8];
            var o = new float[8];
            int n = dry.ch[0].Length, run = Rate * 3;
            var result = new[] { new float[n], new float[n] };
            for (int i = -run; i < n; i++)
            {
                int k = (i + n) % n, clock = i + run;
                float sum = 0;
                for (int j = 0; j < 8; j++)
                {
                    soft[j] += 0.42f * (lines[j][clock % lengths[j]] - soft[j]);
                    o[j] = soft[j] * gains[j];
                    sum += o[j];
                }
                sum *= 0.25f;
                for (int j = 0; j < 8; j++) lines[j][clock % lengths[j]] = o[j] - sum + dry.ch[j % 2][k];
                if (i < 0) continue;
                result[0][i] = (o[0] - o[2] + o[4] - o[6] + 0.4f * (o[1] - o[5])) * 0.5f;
                result[1][i] = (o[1] - o[3] + o[5] - o[7] + 0.4f * (o[2] - o[6])) * 0.5f;
            }
            return new Sound(result);
        }

        /// <summary>Empfundene Lautheit wie beim Rundfunk: Tiefen zählen weniger, obere Mitten etwas mehr, leise Pausen gar nicht.</summary>
        static double Loudness(Sound sound)
        {
            var heard = sound.High(38).Shelf(1500, 4).ch;
            int step = Rate * 2 / 5;
            var parts = Enumerable.Range(0, heard[0].Length / step).Select(n => heard.Average(d =>
            {
                double sum = 0;
                for (int i = n * step; i < (n + 1) * step; i++) sum += (double)d[i] * d[i];
                return sum / step;
            })).ToArray();
            double gate = parts.Average() * 0.1;
            return 10 * Math.Log10(parts.Where(x => x > gate).Average());
        }

        /// <summary>Von 48 auf 32 kHz, ebenfalls ringförmig.</summary>
        static Sound Thin(Sound loop)
        {
            const int half = 36;
            int n = loop.ch[0].Length, m = n / 3 * 2;
            var taps = new[] { new double[half * 2 + 1], new double[half * 2 + 1] };
            for (int phase = 0; phase < 2; phase++)
            {
                double total = 0;
                for (int k = -half; k <= half; k++)
                {
                    double x = k - phase * 0.5, sinc = x == 0 ? 1 : Math.Sin(Math.PI * x * 0.62) / (Math.PI * x * 0.62);
                    total += taps[phase][k + half] = Math.Abs(x) > half ? 0 : sinc * (0.5 + 0.5 * Math.Cos(Math.PI * x / half));
                }
                for (int k = 0; k < taps[phase].Length; k++) taps[phase][k] /= total;
            }
            return new Sound(loop.ch.Select(d =>
            {
                var result = new float[m];
                var ring = new float[n + half * 2];
                for (int i = 0; i < ring.Length; i++) ring[i] = d[(i - half + n) % n];
                for (int i = 0; i < m; i++)
                {
                    int at = i / 2 * 3 + i % 2; // 1,5 Schritte je Wert
                    var tap = taps[i % 2];
                    double y = 0;
                    for (int k = 0; k < tap.Length; k++) y += tap[k] * ring[at + k];
                    result[i] = (float)y;
                }
                return result;
            }).ToArray());
        }
    }
}
