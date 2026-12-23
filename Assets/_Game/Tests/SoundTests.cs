using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Nimmt den fertigen Spielton auf, prüft Pegel und Ablauf und legt die Aufnahmen in TestResults/Klang ab.</summary>
    [Category("Klang")]
    public sealed class SoundTests : RangeFixture
    {
        const int FramesPerSecond = 60;

        readonly List<float> recorded = new List<float>();
        bool recording;

        int Rate => AudioSettings.outputSampleRate;

        IEnumerator Record(float seconds)
        {
            recorded.Clear();
            Time.captureFramerate = FramesPerSecond;
            AudioRenderer.Start();
            recording = true;
            yield return Continue(seconds);
        }

        IEnumerator Continue(float seconds)
        {
            for (int i = 0; i < seconds * FramesPerSecond; i++)
            {
                yield return null;
                using var part = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Allocator.Temp);
                AudioRenderer.Render(part);
                recorded.AddRange(part);
            }
        }

        void Stop(string name)
        {
            StopRecording();
            Directory.CreateDirectory("TestResults/Klang");
            using var writer = new BinaryWriter(File.Create($"TestResults/Klang/{name}.wav"));
            int bytes = recorded.Count * 2;
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + bytes);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)2);
            writer.Write(Rate);
            writer.Write(Rate * 4);
            writer.Write((short)4);
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(bytes);
            foreach (float sample in recorded) writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue));
        }

        [TearDown]
        public void StopRecording()
        {
            if (recording) AudioRenderer.Stop();
            recording = false;
            Time.captureFramerate = 0;
        }

        float Peak(float from = 0f, float to = 1000f)
        {
            int a = (int)(from * Rate) * 2, b = Mathf.Min(recorded.Count, (int)(to * Rate) * 2);
            float peak = 0f;
            for (int i = a; i < b; i++) peak = Mathf.Max(peak, Mathf.Abs(recorded[i]));
            return peak;
        }

        float Loudness(float from, float to)
        {
            int a = (int)(from * Rate) * 2, b = Mathf.Min(recorded.Count, (int)(to * Rate) * 2);
            double sum = 0;
            for (int i = a; i < b; i++) sum += recorded[i] * recorded[i];
            return Mathf.Sqrt((float)(sum / Mathf.Max(1, b - a)));
        }

        void AssertClean(string what)
        {
            Assert.That(recorded.Any(float.IsNaN), Is.False, what);
            Assert.That(recorded.Count(x => Mathf.Abs(x) > 1f) / (float)recorded.Count, Is.LessThan(0.0005f), what + " übersteuert");
        }

        [UnityTest]
        public IEnumerator Schuesse_kommen_sofort_hallen_nach_und_uebersteuern_nicht()
        {
            foreach (var (slot, name) in new[] { (0, "gewehr"), (1, "pistole"), (2, "schrot") })
            {
                Arsenal.Select(slot);
                yield return new WaitForSeconds(0.6f);
                yield return Record(0.2f);
                Arsenal.Current.SetTrigger(false, true);
                yield return Continue(1.6f);
                Stop(name);

                AssertClean(name);
                float quiet = Peak(0f, 0.19f), loud = Peak(0.2f, 0.3f);
                Assert.That(loud, Is.GreaterThan(0.35f), name + " ist zu leise");
                Assert.That(quiet, Is.LessThan(loud * 0.05f), name);
                Assert.That(Loudness(0.5f, 0.7f), Is.GreaterThan(0.004f), name + " ohne Nachhall");
                Assert.That(Peak(1.6f, 1.8f), Is.LessThan(loud * 0.05f), name + " klingt nicht aus");
            }

            Arsenal.Select(0);
            yield return new WaitForSeconds(0.6f);
            yield return Record(0.1f);
            Weapon.SetTrigger(true, true);
            yield return Continue(1f);
            Weapon.SetTrigger(false, false);
            yield return Continue(1.3f);
            Stop("dauerfeuer");
            AssertClean("Dauerfeuer");
        }

        [UnityTest]
        public IEnumerator Schalldaempfer_ist_deutlich_leiser()
        {
            yield return Record(0.1f);
            Weapon.SetTrigger(false, true);
            yield return Continue(0.9f);
            Stop("offen");
            float open = Loudness(0.1f, 0.5f);

            Weapon.Configure(Weapon.data.attachments.Where(a => a.name == "Schalldämpfer").ToList());
            Weapon.Refill();
            yield return Record(0.1f);
            Weapon.SetTrigger(false, true);
            yield return Continue(0.9f);
            Stop("gedaempft");
            Assert.That(Loudness(0.1f, 0.5f), Is.InRange(open * 0.08f, open * 0.5f));
        }

        [UnityTest]
        public IEnumerator Huelsen_klimpern_nur_leise()
        {
            var feel = Game.I.feel;
            var peaks = new List<float>();
            var place = Look.cam.transform.position + Look.cam.transform.right * 0.2f;
            // 0,2 war dem Spieler zu laut
            foreach (float volume in new[] { 0.2f, feel.volumeCasings })
            {
                feel.volumeCasings = volume;
                float sum = 0f;
                for (int i = 0; i < 5; i++)
                {
                    Random.InitState(i);
                    yield return Record(0.05f);
                    Game.I.fx.EjectCasing(place, Look.cam.transform.rotation, Vector3.zero, Weapon.data);
                    yield return Continue(1.2f);
                    StopRecording();
                    sum += Peak();
                }
                peaks.Add(sum / 5f);
            }
            Debug.Log($"Hülse: vorher {20f * Mathf.Log10(peaks[0]):0.0} dB, jetzt {20f * Mathf.Log10(peaks[1]):0.0} dB");
            Assert.That(peaks[1], Is.InRange(0.0005f, peaks[0] * 0.45f));
        }

        [UnityTest]
        public IEnumerator Stille_Nachladen_und_Schritte()
        {
            var feel = Game.I.feel;
            yield return Record(3f);
            Stop("stille");
            Assert.That(Peak(), Is.LessThan(0.0005f), "Ohne Anlass ist es still, kein Dauerrauschen");

            while (Weapon.Ammo > 0)
            {
                Weapon.SetTrigger(true, false);
                yield return null;
            }
            Weapon.SetTrigger(false, false);
            yield return new WaitForSeconds(1.5f);
            yield return Record(0.1f);
            Weapon.Reload();
            yield return Continue(2.2f);
            Stop("nachladen");
            AssertClean("Nachladen");
            Assert.That(Peak(), Is.GreaterThan(0.1f));

            var steps = new List<float>();
            foreach (var (place, name) in new[] { (new Vector3(-3.2f, 0.05f, 10.2f), "teppich"), (new Vector3(0f, 0.05f, 0f), "beton") })
            {
                var body = Player.motor.GetComponent<CharacterController>();
                body.enabled = false;
                Player.transform.position = place;
                body.enabled = true;
                yield return new WaitForSeconds(0.3f);
                yield return Record(0.1f);
                for (int i = 0; i < 6; i++)
                {
                    Player.motor.SetInput(i % 2 == 0 ? Vector2.right : Vector2.left, false, false, false);
                    yield return Continue(0.4f);
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
                yield return Continue(0.4f);
                Stop("schritte_" + name);
                AssertClean(name);
                steps.Add(Loudness(0.1f, 2.5f));
            }
            Assert.That(steps[0], Is.LessThan(steps[1]), "Teppich schluckt den Schritt");
            Assert.That(steps[1], Is.GreaterThan(0.002f));
        }

        [UnityTest]
        public IEnumerator Helm_bremst_Lautes_und_holt_Leises_heran()
        {
            var feel = Game.I.feel;
            var levels = new List<(float loud, float quiet)>();
            foreach (float helmet in new[] { 0f, 1f })
            {
                feel.helmetSound = helmet;
                yield return Record(0.1f);
                Weapon.SetTrigger(false, true);
                yield return Continue(2f);
                Game.I.sound.Play(Game.I.sounds.stepConcrete[0], 0.15f, 0f);
                yield return Continue(0.6f);
                Stop("helm_" + helmet);
                AssertClean("Helm " + helmet);
                levels.Add((Loudness(0.1f, 0.3f), Loudness(2.1f, 2.4f)));
                Weapon.Refill();
            }
            Assert.That(levels[1].quiet, Is.GreaterThan(levels[0].quiet * 1.15f), "Leises rückt näher");
            Assert.That(levels[1].loud, Is.LessThan(levels[0].loud), "Lautes wird gebremst");
        }

        [UnityTest]
        public IEnumerator Entfernung_und_Waende_daempfen()
        {
            Game.I.feel.volumeTail = 0f;
            var clips = Game.I.sounds.impact;
            var eye = Look.cam.transform;
            var levels = new List<float>();
            foreach (var (at, name) in new[]
            {
                (eye.position + new Vector3(0f, 0f, 2f), "nah"), (eye.position + new Vector3(0f, 0f, 9f), "fern"), (eye.position + new Vector3(0f, 0f, -9f), "wand")
            })
            {
                yield return Record(0.1f);
                Game.I.sound.Play(clips[0], 1f, 0f, at);
                yield return Continue(0.6f);
                Stop("einschlag_" + name);
                levels.Add(Loudness(0.1f, 0.4f));
            }
            Assert.That(levels[1], Is.InRange(levels[0] * 0.2f, levels[0] * 0.8f), "Entfernung");
            Assert.That(levels[2], Is.LessThan(levels[1] * 0.75f), "Hinter der Wand");
        }

        [UnityTest]
        public IEnumerator Granaten_sind_laut_ohne_zu_uebersteuern()
        {
            var grenades = Arsenal.grenades;
            grenades.Refill(1, 1);
            foreach (var (kind, name) in new[] { (GrenadeKind.Splitter, "splitter"), (GrenadeKind.Blend, "blend") })
            {
                yield return Record(0.1f);
                grenades.Prepare(kind);
                yield return Continue(0.5f);
                grenades.Throw(kind);
                yield return Continue(4.2f);
                Stop("granate_" + name);
                AssertClean(name);
                Assert.That(Peak(), Is.GreaterThan(0.35f), name);
            }
        }
    }
}
