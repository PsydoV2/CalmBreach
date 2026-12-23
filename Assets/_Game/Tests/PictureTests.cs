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

        readonly System.Collections.Generic.List<Color[]> tiles = new System.Collections.Generic.List<Color[]>();

        /// <summary>Halb so großes Bild für einen Sammelbogen.</summary>
        IEnumerator Tile()
        {
            yield return Capture(null);
        }

        /// <summary>Legt die gesammelten Bilder zu zweit nebeneinander ab.</summary>
        void SaveSheet(string name)
        {
            const int w = Width / 2, h = Height / 2;
            int rows = (tiles.Count + 1) / 2;
            var sheet = new Texture2D(Width, rows * h, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % 2 * w, (rows - 1 - i / 2) * h, w, h, tiles[i]);
            File.WriteAllBytes($"TestResults/{name}.png", sheet.EncodeToPNG());
            tiles.Clear();
        }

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

        void Fit(int slot, params string[] names)
        {
            var weapon = (Weapon)Arsenal.ItemIn(slot);
            var parts = slot == 0 ? Arsenal.Loadout.primaryParts : Arsenal.Loadout.secondaryParts;
            foreach (var part in weapon.data.attachments)
                if (System.Array.IndexOf(names, part.name) >= 0) Loadout.Choose(weapon.data, parts, part);
            Arsenal.Apply(Arsenal.Loadout);
        }

        void Tab(int index)
        {
            var button = Game.I.hud.GetComponent<UIDocument>().rootVisualElement.Q<Button>("reiter-" + index);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator Ausruestungsmenue()
        {
            Game.I.hud.LoadoutOpen = true;
            yield return Capture("20_menue");
            using (var hover = PointerEnterEvent.GetPooled())
            {
                var option = Game.I.hud.GetComponent<UIDocument>().rootVisualElement.Q<Button>("teil-Zielfernrohr");
                hover.target = option;
                option.SendEvent(hover);
            }
            yield return Capture("30_vergleich");
            Fit(0, "Zielfernrohr", "Schalldämpfer", "Senkrechter Griff", "Magazin 45", "Laser");
            Fit(1, "Rotpunkt", "Schalldämpfer", "Pistolenmagazin 21", "Lampe");
            Tab(0);
            yield return Tile();
            Tab(1);
            yield return Tile();
            Fit(0, "Rotpunkt", "Mündung frei", "Winkelgriff", "Magazin 30", "Lampe");
            Fit(1, "Kimme und Korn", "Kompensator", "Pistolenmagazin 15", "Laser");
            Tab(0);
            yield return Tile();
            Tab(1);
            yield return Tile();
            Tab(2);
            yield return Tile();
            foreach (SpecialKind kind in System.Enum.GetValues(typeof(SpecialKind)))
            {
                Arsenal.Loadout.special = kind;
                Tab(3);
                yield return Tile();
            }
            SaveSheet("21_menue_alle");
            Game.I.hud.LoadoutOpen = false;
            Game.I.hud.PauseOpen = true;
            yield return Capture("29_pause");
            Game.I.hud.PauseOpen = false;
        }

        IEnumerator AimShot(Weapon weapon)
        {
            Look.LookAt(Center(Bone(Groups[0].members[1], "Brust")));
            weapon.SetAim(true);
            yield return new WaitForSeconds(0.45f);
            yield return Tile();
            weapon.SetAim(false);
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator Visiere_und_Haende()
        {
            foreach (var name in new[] { "Rotpunkt", "Zielfernrohr", "Kimme und Korn" })
            {
                Fit(0, name);
                yield return AimShot(Weapon);
                if (name != "Zielfernrohr") continue;
                Weapon.SetAim(true);
                yield return new WaitForSeconds(0.4f);
                yield return Capture("26_zielfernrohr");
                Weapon.SetAim(false);
            }
            Arsenal.Select(1);
            yield return new WaitForSeconds(0.6f);
            var pistol = Arsenal.secondary;
            yield return Tile();
            yield return AimShot(pistol);
            Fit(1, "Rotpunkt", "Laser");
            yield return AimShot(pistol);
            yield return Tile();
            pistol.SetTrigger(false, true);
            yield return new WaitForSeconds(0.1f);
            pistol.Reload();
            yield return new WaitForSeconds(0.62f);
            yield return Tile();
            SaveSheet("22_visiere");

            foreach (SpecialKind kind in System.Enum.GetValues(typeof(SpecialKind)))
            {
                Arsenal.Loadout.special = kind;
                Arsenal.Apply(Arsenal.Loadout);
                Arsenal.Select(2);
                yield return new WaitForSeconds(0.7f);
                yield return Tile();
                if (kind == SpecialKind.Ramme) yield return Capture("28_ramme");
                if (kind == SpecialKind.Türschrotflinte) yield return AimShot(Arsenal.shotgun);
                if (kind == SpecialKind.Schild) yield return AimShot(pistol);
            }
            Arsenal.Select(0);
            yield return new WaitForSeconds(0.6f);
            Arsenal.grenades.Prepare(GrenadeKind.Splitter);
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            Arsenal.grenades.Cancel();
            Arsenal.grenades.Prepare(GrenadeKind.Blend);
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            Arsenal.grenades.Cancel();
            Fit(0, "Holovisier", "Lampe");
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            SaveSheet("23_spezial");
        }

        [UnityTest]
        public IEnumerator Haltungen_und_Wirkung()
        {
            Player.motor.TrySetStance(Stance.Geduckt);
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            Player.motor.TrySetStance(Stance.Liegend);
            Look.SetLean(1f);
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            Look.SetLean(0f);
            Player.motor.TrySetStance(Stance.Stehend);
            yield return new WaitForSeconds(0.6f);

            Player.motor.enabled = false;
            Player.transform.position = new Vector3(-2.4f, 0.05f, 4.5f);
            Look.LookAt(new Vector3(-2.6f, 1f, 11f));
            var flash = Object.Instantiate(Arsenal.grenades.flashPrefab, new Vector3(-2.6f, 0.2f, 10f), Quaternion.identity);
            flash.fuse = 0.1f;
            flash.Launch(Vector3.zero);
            while (flash != null) yield return null;
            yield return Tile();
            yield return new WaitForSeconds(1.7f);
            yield return Tile();
            var frag = Object.Instantiate(Arsenal.grenades.fragPrefab, new Vector3(-2.6f, 0.2f, 12.6f), Quaternion.identity);
            frag.fuse = 0.1f;
            frag.Launch(Vector3.zero);
            while (frag != null) yield return null;
            yield return new WaitForSeconds(0.06f);
            yield return Tile();
            yield return new WaitForSeconds(2.5f);
            yield return Tile();
            Player.transform.position = new Vector3(-2.4f, 0.05f, 10.6f);
            Look.LookAt(new Vector3(-2.6f, 0.7f, 13.4f));
            Fit(0, "Laser");
            yield return new WaitForSeconds(0.1f);
            yield return Capture("25_loch_laser");

            Player.ResetRange();
            Player.transform.position = new Vector3(-5.3f, 0.05f, 11.7f);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.6f);
            var door = Object.FindObjectsByType<Door>()[0].transform.position.x < 0f ? Object.FindObjectsByType<Door>()[0] : Object.FindObjectsByType<Door>()[1];
            Look.LookAt(door.lockPoint.position);
            yield return null;
            Arsenal.shotgun.SetTrigger(false, true);
            yield return new WaitForSeconds(0.12f);
            yield return Tile();
            yield return new WaitForSeconds(1.2f);
            yield return Tile();
            SaveSheet("24_wirkung");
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
