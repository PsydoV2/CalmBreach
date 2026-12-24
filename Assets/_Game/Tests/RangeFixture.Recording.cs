using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;

namespace CalmBreach.Tests
{
    /// <summary>Tonaufnahme für Tests, Bild für Bild und damit unabhängig vom Tempo des Rechners.</summary>
    public abstract partial class RangeFixture
    {
        const int FramesPerSecond = 60;

        protected readonly List<float> recorded = new List<float>();
        bool recording;

        protected int Rate => AudioSettings.outputSampleRate;

        protected IEnumerator Record(float seconds)
        {
            recorded.Clear();
            Time.captureFramerate = FramesPerSecond;
            AudioRenderer.Start();
            recording = true;
            yield return Continue(seconds);
        }

        protected IEnumerator Continue(float seconds)
        {
            for (int i = 0; i < seconds * FramesPerSecond; i++)
            {
                yield return null;
                using var part = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Allocator.Temp);
                AudioRenderer.Render(part);
                recorded.AddRange(part);
            }
        }

        protected void Stop(string name)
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

        protected float Peak(float from = 0f, float to = 1000f)
        {
            int a = (int)(from * Rate) * 2, b = Mathf.Min(recorded.Count, (int)(to * Rate) * 2);
            float peak = 0f;
            for (int i = a; i < b; i++) peak = Mathf.Max(peak, Mathf.Abs(recorded[i]));
            return peak;
        }

        protected float Loudness(float from, float to)
        {
            int a = (int)(from * Rate) * 2, b = Mathf.Min(recorded.Count, (int)(to * Rate) * 2);
            double sum = 0;
            for (int i = a; i < b; i++) sum += recorded[i] * recorded[i];
            return Mathf.Sqrt((float)(sum / Mathf.Max(1, b - a)));
        }

        protected void AssertClean(string what)
        {
            Assert.That(recorded.Any(float.IsNaN), Is.False, what);
            Assert.That(recorded.Count(x => Mathf.Abs(x) > 1f) / (float)recorded.Count, Is.LessThan(0.0005f), what + " übersteuert");
        }
    }
}
