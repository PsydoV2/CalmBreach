#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Zeichnet die Bilder der Erfolge: farbig für erreicht, grau für offen. Raster 100 mal 100, oben links ist 0, 0.</summary>
    [Category("Kunst")]
    public sealed class FeatArt : PrintFixture
    {
        static readonly Color Teal = new Color32(0x2F, 0x8F, 0x89, 255), Wall = new Color32(0x24, 0x31, 0x45, 255), Dark = new Color32(0x17, 0x20, 0x2E, 255);

        sealed class Pen
        {
            public Painter2D To;
            public void Disc(float x, float y, float r, Color color) { To.fillColor = color; To.BeginPath(); To.Arc(P(x, y), r * 2.56f, 0f, 360f); To.Fill(); }
            public void Ring(float x, float y, float r, float w, Color color) { To.strokeColor = color; To.lineWidth = w * 2.56f; To.BeginPath(); To.Arc(P(x, y), r * 2.56f, 0f, 360f); To.ClosePath(); To.Stroke(); }
            public void Area(Color color, params float[] xy) { To.fillColor = color; Trace(xy); To.ClosePath(); To.Fill(); }
            public void Line(Color color, float w, params float[] xy) { To.strokeColor = color; To.lineWidth = w * 2.56f; To.lineCap = LineCap.Round; To.lineJoin = LineJoin.Round; Trace(xy); To.Stroke(); }
            public void Box(Color color, float x, float y, float w, float h) => Area(color, x, y, x + w, y, x + w, y + h, x, y + h);
            public void Star(Color color, float x, float y, float r)
            {
                var xy = new List<float>();
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 36f * Mathf.Deg2Rad, d = i % 2 == 0 ? r : r * 0.44f;
                    xy.Add(x + Mathf.Sin(a) * d);
                    xy.Add(y - Mathf.Cos(a) * d);
                }
                Area(color, xy.ToArray());
            }
            public void Head(float x, float y, float s, Color color) { Disc(x, y, 5.5f * s, color); Area(color, x - 8f * s, y + 18f * s, x - 6.5f * s, y + 8f * s, x + 6.5f * s, y + 8f * s, x + 8f * s, y + 18f * s); }
            void Trace(float[] xy) { To.BeginPath(); To.MoveTo(P(xy[0], xy[1])); for (int i = 2; i < xy.Length; i += 2) To.LineTo(P(xy[i], xy[i + 1])); }
            static Vector2 P(float x, float y) => new Vector2(x, y) * 2.56f;
        }

        static readonly Dictionary<string, Action<Pen>> Motifs = new Dictionary<string, Action<Pen>>
        {
            ["TUTORIAL"] = p => { p.Box(Cream, 28, 24, 44, 56); p.Box(Teal, 40, 18, 20, 12); p.Line(Amber, 7, 38, 54, 47, 63, 63, 42); },
            ["FIRST_MISSION"] = p => { p.Box(Amber, 36, 20, 32, 58); p.Area(Teal, 36, 20, 20, 12, 20, 88, 36, 78); p.Disc(31.5f, 52, 2.2f, Cream); p.Area(new Color(0.96f, 0.66f, 0.24f, 0.45f), 36, 78, 68, 78, 84, 90, 28, 90); },
            ["ALL_MAPS"] = p =>
            {
                p.Line(Teal, 4, 50, 22, 78, 43, 67, 76, 33, 76, 22, 43, 50, 22);
                foreach (var (x, y) in new[] { (50f, 22f), (78f, 43f), (67f, 76f), (33f, 76f), (22f, 43f) }) { p.Area(Amber, x - 11, y - 1, x, y - 12, x + 11, y - 1); p.Box(Cream, x - 8, y - 1, 16, 11); }
            },
            ["EVERYONE_HOME"] = p => { p.Area(Teal, 12, 48, 50, 16, 88, 48); p.Box(Wall, 20, 48, 60, 34); p.Head(34, 58, 1.1f, Cream); p.Head(66, 58, 1.1f, Cream); p.Head(50, 55, 1.3f, Amber); },
            ["TOP_RANK"] = p => { p.Ring(50, 50, 36, 4, Teal); p.Star(Amber, 50, 51, 28); },
            ["TOP_LEVEL"] = p => { p.Line(Teal, 9, 26, 80, 50, 62, 74, 80); p.Line(Cream, 9, 26, 60, 50, 42, 74, 60); p.Line(Amber, 9, 26, 40, 50, 22, 74, 40); },
            ["UNTOUCHED"] = p => { p.Area(Teal, 50, 14, 80, 24, 78, 54, 50, 86, 22, 54, 20, 24); p.Area(Cream, 50, 24, 50, 74, 30, 50, 29, 31); },
            ["SHARP"] = p => { p.Ring(50, 50, 33, 6, Cream); p.Ring(50, 50, 18, 6, Teal); p.Disc(50, 50, 7, Amber); },
            ["ARRESTS"] = p => { p.Ring(36, 50, 18, 7, Cream); p.Ring(66, 50, 18, 7, Amber); p.Box(Teal, 44, 43, 14, 14); },
            ["WIRE"] = p => { p.Box(Teal, 30, 14, 40, 72); p.Disc(62, 44, 3f, Cream); p.Line(Amber, 4, 12, 62, 42, 62, 46, 58); p.Line(Amber, 4, 88, 62, 60, 62, 55, 67); },
            ["BOMB"] = p => { p.Disc(46, 58, 26, Cream); p.Box(Cream, 54, 24, 14, 14); p.Line(Teal, 5, 64, 28, 70, 18, 78, 20); p.Line(Amber, 6, 35, 58, 43, 67, 58, 48); },
            ["MIDNIGHT"] = p => { p.Disc(48, 52, 31, Amber); p.Disc(61, 43, 27, Dark); p.Star(Cream, 68, 36, 11); p.Star(Teal, 80, 60, 6); },
            ["INSTITUTE_TOP"] = p => { p.Area(Teal, 8, 82, 44, 30, 64, 58, 72, 48, 92, 82); p.Area(Cream, 44, 30, 54, 44, 45, 50, 35, 43); p.Line(Cream, 3, 44, 30, 44, 12); p.Area(Amber, 45, 11, 66, 18, 45, 25); },
            ["DAILY"] = p => { Sheet(p); p.Line(Amber, 8, 36, 60, 47, 70, 66, 48); },
            ["DAILY_7"] = p => { Sheet(p); for (int i = 0; i < 7; i++) p.Disc(i < 4 ? 30 + i * 13.3f : 36.6f + (i - 4) * 13.3f, i < 4 ? 52 : 67, 4.6f, i == 6 ? Teal : Amber); },
            ["WINDOW"] = p => { p.Box(Cream, 22, 16, 56, 62); p.Box(Dark, 28, 22, 44, 50); p.Box(Teal, 16, 76, 68, 8); p.Head(50, 40, 1.4f, Amber); p.Line(Amber, 7, 40, 66, 30, 78); },
            ["WORDS"] = p => { p.Area(Cream, 16, 22, 84, 22, 84, 64, 46, 64, 30, 80, 32, 64, 16, 64); p.Line(Teal, 6, 28, 36, 72, 36); p.Line(Amber, 6, 28, 50, 58, 50); },
            ["GHOST"] = p => { p.Head(36, 38, 1.3f, Teal); p.Head(56, 38, 1.3f, Teal); p.Head(72, 30, 1.6f, Amber); p.Line(Cream, 5, 16, 74, 34, 74, 40, 70); p.Line(Cream, 5, 50, 82, 68, 82, 74, 78); },
            ["HOLD"] = p => { p.Area(Teal, 50, 12, 80, 24, 76, 62, 50, 88, 24, 62, 20, 24); p.Area(Wall, 50, 24, 69, 32, 66, 57, 50, 74, 34, 57, 31, 32); p.Star(Amber, 50, 47, 14); },
            ["COURSE"] = p => { p.Box(Teal, 44, 12, 12, 12); p.Ring(50, 56, 28, 7, Cream); p.Line(Amber, 6, 50, 56, 50, 38); p.Line(Amber, 6, 50, 56, 62, 62); },
            ["COMFORT"] = p => { p.Box(Teal, 24, 34, 52, 26); p.Box(Cream, 16, 46, 14, 30); p.Box(Cream, 70, 46, 14, 30); p.Box(Amber, 30, 56, 40, 16); p.Line(Cream, 5, 24, 78, 24, 86); p.Line(Cream, 5, 76, 78, 76, 86); },
            ["GRADE"] = p => { p.Line(Teal, 9, 26, 84, 50, 70, 74, 84); p.Line(Cream, 9, 26, 66, 50, 52, 74, 66); p.Star(Amber, 50, 30, 16); }
        };

        static void Sheet(Pen p) { p.Box(Cream, 20, 24, 60, 58); p.Box(Teal, 20, 24, 60, 15); p.Line(Cream, 5, 34, 17, 34, 28); p.Line(Cream, 5, 66, 17, 66, 28); }

        [UnityTest]
        public IEnumerator Erfolge()
        {
            Directory.CreateDirectory("TestResults");
            foreach (var feat in Feats.All)
            {
                Assert.IsTrue(Motifs.TryGetValue(feat.Id, out var draw), $"Kein Bild für {feat.Id}");
                var sheet = PrintFixture.Sheet(256, 256);
                yield return Print(sheet, root =>
                {
                    root.style.backgroundColor = Dark;
                    var art = new VisualElement();
                    art.style.flexGrow = 1f;
                    art.generateVisualContent += context => draw(new Pen { To = context.painter2D });
                    root.Add(art);
                });
                RenderTexture.active = sheet;
                var image = new Texture2D(256, 256, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"TestResults/erfolg_{feat.Id}.png", image.EncodeToPNG());
                var pixels = image.GetPixels();
                for (int i = 0; i < pixels.Length; i++) { float g = pixels[i].grayscale * 0.55f + 0.05f; pixels[i] = new Color(g, g, g * 1.04f); }
                image.SetPixels(pixels);
                File.WriteAllBytes($"TestResults/erfolg_{feat.Id}_grau.png", image.EncodeToPNG());
                sheet.Release();
            }
        }
    }
}
#endif
