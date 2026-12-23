using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Nimmt Spielbild und Oberfläche zusammen auf.</summary>
    public abstract class PictureFixture : RangeFixture
    {
        const int Width = 1600, Height = 900;

        readonly System.Collections.Generic.List<Color[]> tiles = new System.Collections.Generic.List<Color[]>();

        /// <summary>Halb so großes Bild für einen Sammelbogen.</summary>
        protected IEnumerator Tile()
        {
            yield return Capture(null);
        }

        /// <summary>Legt die gesammelten Bilder zu zweit nebeneinander ab.</summary>
        protected void SaveSheet(string name)
        {
            const int w = Width / 2, h = Height / 2;
            int rows = (tiles.Count + 1) / 2;
            var sheet = new Texture2D(Width, rows * h, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % 2 * w, (rows - 1 - i / 2) * h, w, h, tiles[i]);
            File.WriteAllBytes($"TestResults/{name}.png", sheet.EncodeToPNG());
            tiles.Clear();
        }

        protected IEnumerator Capture(string name)
        {
            var world = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var ui = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var settings = Game.I.hud.GetComponent<UIDocument>().panelSettings;
            float scale = Time.timeScale;
            Game.I.clock.enabled = false;
            Time.timeScale = 0.0001f;
            Look.cam.targetTexture = world;
            settings.targetTexture = ui;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;
            // Menüs blenden ein, bevor sie fertig aussehen.
            if (Game.I.hud.MenuOpen) yield return new WaitForSecondsRealtime(0.4f);
            yield return null;
            yield return null;
            yield return null;

            var a = Read(world);
            var b = Read(ui);
            for (int i = 0; i < a.Length; i++) a[i] = Color.Lerp(a[i], new Color(b[i].r / Mathf.Max(b[i].a, 0.01f), b[i].g / Mathf.Max(b[i].a, 0.01f), b[i].b / Mathf.Max(b[i].a, 0.01f)), b[i].a);
            Directory.CreateDirectory("TestResults");
            if (name == null)
            {
                const int w = Width / 2, h = Height / 2;
                var tile = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int at = y * 2 * Width + x * 2;
                        tile[y * w + x] = (a[at] + a[at + 1] + a[at + Width] + a[at + Width + 1]) * 0.25f;
                    }
                tiles.Add(tile);
            }
            else
            {
                var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                image.SetPixels(a);
                File.WriteAllBytes($"TestResults/{name}.png", image.EncodeToPNG());
            }

            Look.cam.targetTexture = null;
            settings.targetTexture = null;
            settings.clearColor = false;
            Time.timeScale = scale;
            Game.I.clock.enabled = true;
        }

        static Color[] Read(RenderTexture source)
        {
            RenderTexture.active = source;
            var copy = new Texture2D(Width, Height, TextureFormat.ARGB32, false);
            copy.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            return copy.GetPixels();
        }
    }
}
