using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Legt Bilder typischer Momente in TestResults ab, zum Prüfen mit eigenen Augen.</summary>
    [Category("Bilder")]
    public sealed class PictureTests : RangeFixture
    {
        const int Width = 1600, Height = 900;

        IEnumerator Capture(string name)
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
            yield return null;
            yield return null;
            yield return null;

            var a = Read(world);
            var b = Read(ui);
            for (int i = 0; i < a.Length; i++) a[i] = Color.Lerp(a[i], new Color(b[i].r / Mathf.Max(b[i].a, 0.01f), b[i].g / Mathf.Max(b[i].a, 0.01f), b[i].b / Mathf.Max(b[i].a, 0.01f)), b[i].a);
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.SetPixels(a);
            Directory.CreateDirectory("TestResults");
            File.WriteAllBytes($"TestResults/{name}.png", image.EncodeToPNG());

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

        [UnityTest]
        public IEnumerator Momente()
        {
            yield return new WaitForSeconds(0.4f);
            yield return Capture("1_huefte");

            Look.LookAt(Center(Bone(Groups[0].members[2], "Brust")));
            Weapon.SetTrigger(true, true);
            yield return new WaitForSeconds(0.2f);
            Weapon.SetTrigger(false, true);
            while (!Weapon.GetComponent<WeaponView>().flash.activeSelf) yield return null;
            yield return Capture("2_schuss");
            Weapon.SetTrigger(false, false);
            yield return new WaitForSeconds(0.4f);

            yield return Aim();
            Look.LookAt(Center(Bone(Groups[0].members[1], "Kopf")));
            yield return new WaitForSeconds(0.1f);
            yield return Capture("3_zielen");
            int before = Weapon.Ammo;
            Weapon.SetTrigger(false, true);
            yield return new WaitForSeconds(0.22f);
            Assert.AreEqual(before - 1, Weapon.Ammo);
            yield return Capture("4_ragdoll");

            Weapon.SetAim(false);
            Look.LookAt(new Vector3(1f, 1.5f, 20f));
            yield return new WaitForSeconds(0.3f);
            Weapon.Reload();
            yield return new WaitForSeconds(0.75f);
            yield return Capture("5_nachladen");
            yield return new WaitForSeconds(1f);

            // Blut und Löcher
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(-2.2f, 0.05f, 7.6f);
            yield return Aim();
            var near = Groups[0].members[0];
            Look.LookAt(Center(Bone(near, "Brust")));
            yield return new WaitForSeconds(0.1f);
            yield return Capture("7_puppe_nah");
            for (int i = 0; i < 3; i++) yield return Shoot(near, "Brust");
            Weapon.SetAim(false);
            yield return new WaitForSeconds(2.5f);
            Look.LookAt(new Vector3(-4.8f, 0.5f, 11.5f));
            yield return new WaitForSeconds(0.2f);
            yield return Capture("8_blut");

            Player.transform.position = new Vector3(-4.6f, 0.05f, 11.2f);
            yield return Aim();
            var random = new System.Random(4);
            for (int i = 0; i < 26; i++)
            {
                bool door = i % 2 == 0;
                Look.LookAt(new Vector3((door ? -5.75f : -4.4f) + (float)random.NextDouble() * 0.6f - 0.3f, 1.55f + (float)random.NextDouble() * 0.6f - 0.3f, 13.4f));
                Weapon.SetTrigger(false, true);
                yield return new WaitForSeconds(0.11f);
            }
            Weapon.SetAim(false);
            Look.LookAt(new Vector3(-5f, 1.45f, 13.4f));
            yield return new WaitForSeconds(1f);
            yield return Capture("9_loecher");

            Player.transform.position = new Vector3(1.3f, 0.05f, 10f);
            Look.LookAt(new Vector3(1.5f, 1.4f, 20f));
            Look.SetLean(-1f);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("10_lehnen");
            Look.SetLean(0f);

            Game.I.hud.PanelOpen = true;
            yield return Capture("6_regler");
            Assert.IsTrue(File.Exists("TestResults/6_regler.png"));
        }
    }
}
