using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Nimmt Spielbild und Oberfläche zusammen auf.</summary>
    public abstract class PictureFixture : MissionFixture
    {
        protected const int Width = 1600, Height = 900;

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

        /// <summary>Blick von einem Punkt zum anderen, ohne Namen als Teil des Sammelbogens.</summary>
        protected IEnumerator Shot(string name, float x, float z, float toX, float toY, float toZ, float floor = 0f)
        {
            var target = new Vector3(toX, floor + toY, toZ);
            Stand(x, z, target, floor);
            yield return new WaitForSeconds(0.12f);
            Look.LookAt(target);
            yield return null;
            yield return Capture(name);
        }

        /// <summary>Alle stehen still auf ihren Plätzen.</summary>
        protected static void Calm()
        {
            Feel.enemyDamage = 0f;
            Feel.enemyNoticeTime = 1000f;
        }

        /// <summary>Grundriss von oben. Alles über Türhöhe liegt vor der nahen Schnittebene.</summary>
        protected IEnumerator Plan(string name, float z, float size, float floor)
        {
            Look.enabled = false;
            Arsenal.Current.gameObject.SetActive(false);
            var cam = Look.cam;
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.nearClipPlane = 30f - 2.3f;
            cam.farClipPlane = 40f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, floor + 30f, z), Quaternion.Euler(90f, 0f, 0f));
            yield return Capture(name);
        }

        protected IEnumerator Capture(string name, int width = Width, int height = Height)
        {
            var world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var ui = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var settings = Game.I.hud.GetComponent<UIDocument>().panelSettings;
            float scale = Time.timeScale;
            Game.I.clock.enabled = false;
            Time.timeScale = 0.0001f;
            var eye = DoorCamera.Eye;
            eye.targetTexture = world;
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
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.SetPixels(a);
                File.WriteAllBytes($"TestResults/{name}.png", image.EncodeToPNG());
            }

            eye.targetTexture = null;
            settings.targetTexture = null;
            settings.clearColor = false;
            Time.timeScale = scale;
            Game.I.clock.enabled = true;
        }

        /// <summary>Nur die Oberfläche, mit offenem Pausenmenü und damit viel Text.</summary>
        protected IEnumerator Interface(System.Action<Color[]> done)
        {
            var ui = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var settings = Game.I.hud.GetComponent<UIDocument>().panelSettings;
            Game.I.hud.PauseOpen = true;
            settings.targetTexture = ui;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;
            done(Read(ui));
            settings.targetTexture = null;
            settings.clearColor = false;
            Game.I.hud.PauseOpen = false;
        }

        static Color[] Read(RenderTexture source)
        {
            RenderTexture.active = source;
            var copy = new Texture2D(source.width, source.height, TextureFormat.ARGB32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = null;
            return copy.GetPixels();
        }
    }
}
