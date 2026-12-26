using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Theme = CalmBreach.MusicDirector.Theme;

namespace CalmBreach.Tests
{
    /// <summary>Musik: nahtlose Schleifen, passende Pegel, Überblenden, Ausweichen und Stille auf Wunsch.</summary>
    [Category("Klang")]
    public sealed class MusicTests : RangeFixture
    {
        static readonly Theme[] Themes = (Theme[])Enum.GetValues(typeof(Theme));

        static int Rate => AudioSettings.outputSampleRate;
        static MusicDirector Music => MusicDirector.I;
        static AudioSource Source(Theme theme) => Music.Source(theme);

        [UnitySetUp]
        public IEnumerator TurnOn()
        {
            Game.I.feel.volumeMusic = 0.35f;
            yield return new WaitForSecondsRealtime(4f);
        }

        static AudioClip Clip(Theme theme) => theme switch { Theme.Einsatz => Game.I.sounds.musicMission, Theme.Auswertung => Game.I.sounds.musicResult, _ => Game.I.sounds.musicRange };

        /// <summary>Linker Kanal der gemischten Datei, vor dem Packen.</summary>
        static float[] Samples(AudioClip clip, out int rate)
        {
            var bytes = File.ReadAllBytes($"Assets/_Game/Audio/{clip.name}.wav");
            rate = BitConverter.ToInt32(bytes, 24);
            Assert.AreEqual(2, BitConverter.ToInt16(bytes, 22), "Stereo");
            var result = new float[(bytes.Length - 44) / 4];
            for (int i = 0; i < result.Length; i++) result[i] = BitConverter.ToInt16(bytes, 44 + i * 4) / 32768f;
            return result;
        }

        /// <summary>Knackser zeigen sich als Knick: größte zweite Differenz im Abschnitt.</summary>
        static float Kink(Func<int, float> at, int from, int to)
        {
            float worst = 0f;
            for (int i = from; i < to; i++) worst = Mathf.Max(worst, Mathf.Abs(at(i - 1) - 2f * at(i) + at(i + 1)));
            return worst;
        }

        [UnityTest]
        public IEnumerator Schleifen_haben_keine_Naht_und_sind_gleich_laut()
        {
            var clips = Themes.Select(Clip).Concat(Game.I.sounds.musicMore).ToArray();
            Assert.AreEqual(Themes.Length + 3, clips.Length);
            var levels = new float[clips.Length];
            for (int c = 0; c < clips.Length; c++)
            {
                Assert.IsNotNull(clips[c]);
                string theme = clips[c].name;
                var d = Samples(clips[c], out int rate);
                int n = d.Length;
                float At(int i) => d[(i % n + n) % n];
                float seam = Kink(At, -rate / 100, rate / 100), usual = Kink(At, rate, n - rate);
                float peak = d.Max(Mathf.Abs);
                levels[c] = 20f * Mathf.Log10(Mathf.Sqrt(d.Average(x => x * x)));
                Debug.Log($"Musik {theme}: {n / (float)rate:0.0} s, Pegel {levels[c]:0.0} dB, Spitze {peak:0.00}, Knick Naht {seam:0.0000}, sonst höchstens {usual:0.0000}");
                Assert.LessOrEqual(seam, usual, theme + " knackt an der Naht");
                Assert.Less(peak, 0.86f, theme + " zu nah an der Grenze");
                Assert.AreEqual(n / (float)rate, clips[c].length, 0.002f, theme + " wird beim Packen länger, das gäbe eine Lücke");
            }
            Assert.Less(levels.Max() - levels.Min(), 3.5f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Naht_ist_auch_im_Spiel_nicht_zu_hoeren()
        {
            var source = Source(Theme.Schießstand);
            Assert.IsTrue(source.isPlaying);
            Game.I.feel.volumeMusic = 1f;
            yield return new WaitForSecondsRealtime(1.5f);
            source.time = source.clip.length - 1.5f;
            yield return Record(3f);
            Stop("musik_naht");
            AssertClean("Naht");
            Assert.Less(source.time, 3f, "läuft von vorn weiter");
            float quietest = Enumerable.Range(4, 52).Min(i => Loudness(i * 0.05f, i * 0.05f + 0.05f));
            Debug.Log($"Naht im Spiel: leiseste 50 ms {quietest:0.0000}, gesamt {Loudness(0.2f, 2.8f):0.0000}, Knick um die Naht {Kink(i => recorded[i * 2], (int)(1.3f * Rate), (int)(1.7f * Rate)):0.0000}, davor {Kink(i => recorded[i * 2], (int)(0.2f * Rate), (int)(1.3f * Rate)):0.0000}");
            Assert.Greater(quietest, Loudness(0.2f, 2.8f) * 0.1f, "Lücke");
        }

        [UnityTest]
        public IEnumerator Szenenwechsel_blendet_weich_ueber_und_der_Einsatz_ist_leiser()
        {
            var range = Source(Theme.Schießstand);
            var director = Music;
            Assert.AreEqual(Theme.Schießstand, director.Current);
            Assert.IsTrue(range.isPlaying);
            float before = range.volume, at = range.time;
            Assert.AreEqual(0.35f, before, 0.02f);

            yield return SceneManager.LoadSceneAsync(Game.HouseScene);
            yield return null;
            Assert.AreSame(director, Music);
            Assert.IsTrue(range.isPlaying, "spielt beim Laden weiter");
            Assert.Greater(range.time, at);
            Assert.Greater(range.volume, before * 0.6f, "kein Sprung nach dem Laden");
            Find();

            float last = range.volume, jump = 0f, both = 1f;
            for (float t = 0f; t < 8f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                jump = Mathf.Max(jump, Mathf.Abs(range.volume - last) / Mathf.Max(0.004f, Time.unscaledDeltaTime));
                last = range.volume;
                both = Mathf.Min(both, new Vector2(range.volume, Source(Theme.Einsatz).volume).magnitude);
            }
            float inside = Source(Theme.Einsatz).volume;
            Debug.Log($"Musik: Schießstand {before:0.000}, Einsatz {inside:0.000}, schnellste Änderung {jump:0.00} je Sekunde, leisester Moment {both:0.000}");
            Assert.AreEqual(Theme.Einsatz, director.Current);
            Assert.IsFalse(range.isPlaying, "altes Stück ruht");
            Assert.AreEqual(before * Game.I.feel.missionMusic, inside, 0.01f);
            Assert.Less(jump, 1f, "blendet, statt zu springen");
            Assert.Greater(both, inside * 0.6f, "kein Loch beim Überblenden");

            Game.I.clock.Paused = true;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(inside * 0.5f, Source(Theme.Einsatz).volume, 0.01f, "Pause");
            Game.I.clock.Paused = false;

            Game.I.feel.missionMusic = 0f;
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(Source(Theme.Einsatz).isPlaying, "Regler 0 im Einsatz");

            Game.I.feel.missionMusic = 0.3f;
            for (int i = 0; i < 12; i++) Player.health.Hit(Vector3.zero, 20f);
            yield return new WaitForSecondsRealtime(5f);
            Assert.AreEqual(Theme.Auswertung, director.Current);
            Assert.AreEqual(0.35f, Source(Theme.Auswertung).volume, 0.03f);
            Assert.IsFalse(Source(Theme.Einsatz).isPlaying);
        }

        [UnityTest]
        public IEnumerator Im_Einsatz_wechseln_sich_die_Stuecke_ab()
        {
            yield return SceneManager.LoadSceneAsync(Game.HouseScene);
            yield return null;
            Find();
            MusicDirector.Stay = 6f;
            var heard = new System.Collections.Generic.HashSet<string>();
            AudioClip last = null;
            float quietest = 1f, start = Time.unscaledTime;
            for (int changes = 0; changes < 5 && Time.unscaledTime < start + 45f;)
            {
                yield return null;
                var now = Source(Theme.Einsatz).clip;
                if (now != null && now != last)
                {
                    last = now;
                    changes++;
                    heard.Add(now.name);
                }
                float sum = 0f;
                foreach (var source in Music.GetComponentsInChildren<AudioSource>()) sum += source.volume * source.volume;
                if (Time.unscaledTime > start + 5f) quietest = Mathf.Min(quietest, Mathf.Sqrt(sum));
            }
            MusicDirector.Stay = 125f;
            Assert.GreaterOrEqual(heard.Count, 2, string.Join(", ", heard));
            Assert.Greater(quietest, 0.35f * Game.I.feel.missionMusic * 0.6f, "kein Loch beim Wechsel");
        }

        [UnityTest]
        public IEnumerator Musik_weicht_dem_Schuss_aus_und_kommt_langsam_wieder()
        {
            var source = Source(Theme.Schießstand);
            float full = source.volume, lowest = full, early = 0f;
            Weapon.SetTrigger(false, true);
            float start = Time.unscaledTime;
            while (Time.unscaledTime < start + 0.4f)
            {
                yield return null;
                lowest = Mathf.Min(lowest, source.volume);
            }
            early = source.volume;
            yield return new WaitForSecondsRealtime(5f);
            Debug.Log($"Ausweichen: {full:0.000}, tiefster Wert {lowest:0.000}, nach 0,4 s {early:0.000}, später {source.volume:0.000}");
            Assert.Less(lowest, full * 0.5f);
            Assert.Less(early, full * 0.8f, "kommt nicht sofort wieder");
            Assert.AreEqual(full, source.volume, 0.01f);

            // Ferne Rufe verrät die Musik nicht.
            var ear = Look.cam.transform.position;
            Game.I.sound.Say(Game.I.sounds.voiceHold[0], 0.5f, 1f, ear + Vector3.forward * 50f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(1f, Music.Room, 0.01f);
            Game.I.sound.Say(Game.I.sounds.voiceHold[0], 0.5f, 1f, ear + Look.cam.transform.forward * 1.5f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Less(Music.Room, 0.75f);
        }

        [UnityTest]
        public IEnumerator Regler_auf_null_ist_wirklich_still()
        {
            Game.I.feel.volumeMusic = 0f;
            yield return new WaitForSecondsRealtime(3f);
            foreach (var theme in Themes) Assert.IsFalse(Source(theme).isPlaying, theme.ToString());
            yield return Record(1.5f);
            Stop("musik_aus");
            Assert.Less(Peak(), 0.0005f);
        }

        [UnityTest]
        public IEnumerator Helm_und_Zeitlupe_veraendern_die_Musik_nicht()
        {
            var source = Source(Theme.Schießstand);
            var loud = new float[2];
            var bright = new float[2];
            for (int i = 0; i < 2; i++)
            {
                Game.I.feel.helmetSound = i;
                Game.I.feel.soundTone = i == 0 ? 20f : 3f;
                yield return new WaitForSecondsRealtime(0.5f);
                source.time = 6.3f;
                yield return Record(3f);
                Stop("musik_" + (i == 0 ? "offen" : "helm"));
                loud[i] = Loudness(0.3f, 3f);
                double sum = 0;
                for (int k = (int)(0.3f * Rate) * 2; k < recorded.Count; k++) sum += Mathf.Pow(recorded[k] - recorded[k - 2], 2);
                bright[i] = Mathf.Sqrt((float)sum);
            }
            Debug.Log($"Musik ohne Helm {loud[0]:0.0000}/{bright[0]:0.000}, mit {loud[1]:0.0000}/{bright[1]:0.000}");
            Assert.Greater(loud[0], 0.005f);
            Assert.AreEqual(1f, loud[1] / loud[0], 0.05f);
            Assert.AreEqual(1f, bright[1] / bright[0], 0.08f);

            float full = source.volume;
            Game.I.clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1f, Game.I.clock.Focus, 0.01f);
            Assert.AreEqual(1f, source.pitch);
            Assert.That(source.volume, Is.InRange(full * 0.7f, full * 0.9f), "nur leicht gedämpft");
            Game.I.clock.EndFocus();
        }

        [Test]
        public void Alle_Klaenge_sind_da()
        {
            foreach (var field in typeof(SoundBank).GetFields())
            {
                object value = field.GetValue(Game.I.sounds);
                if (value is not (AudioClip or AudioClip[] or null)) continue;
                if (value is AudioClip[] clips) Assert.IsTrue(clips.Length > 0 && clips.All(c => c != null), field.Name);
                else Assert.IsNotNull(value as AudioClip, field.Name);
            }
        }
    }
}
