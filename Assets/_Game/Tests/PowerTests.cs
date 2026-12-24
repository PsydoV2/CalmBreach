using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Stromkasten, Blackout und Mitternacht.</summary>
    [Category("Strom")]
    public sealed class PowerTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        static Sky Sky => Mission.sky;
        static FuseBox Box => Object.FindAnyObjectByType<FuseBox>();
        static Light[] Lamps => Sky.GetComponentsInChildren<Light>(true).Where(l => l != Sky.sun).ToArray();

        void AtBox()
        {
            var at = Box.transform.position + Box.transform.forward * 1f;
            Stand(at.x, at.z, Box.UsePoint);
        }

        [UnityTest]
        public IEnumerator Kasten_schaltet_das_ganze_Haus_dunkel_und_wieder_hell()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            AtBox();
            yield return null;
            Assert.AreEqual("Halten: Strom abschalten", Box.UseHint);
            yield return HoldF(FuseBox.SwitchTime + 0.35f);
            Assert.IsFalse(Sky.Power);
            Assert.IsFalse(Lamps.Any(l => l.enabled));
            Assert.AreEqual("Halten: Strom einschalten", Box.UseHint);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Box.lever.localEulerAngles.x, 10f, "Hebel liegt unten");
            Assert.Less(Box.lever.localEulerAngles.x, 90f);
            Assert.Less(Sky.Darkness, 0.2f, "draußen ist es noch Abend");
            Stand(0f, 2f, new Vector3(0f, 1.6f, 6f));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(Sky.Darkness, 0.7f, "drinnen ist es dunkel");
            AtBox();
            yield return null;
            yield return HoldF(FuseBox.SwitchTime + 0.35f);
            Assert.IsTrue(Sky.Power);
            Assert.IsTrue(Lamps.All(l => l.enabled));
        }

        [UnityTest]
        public IEnumerator Nachts_ist_der_Kasten_tot()
        {
            Assert.IsTrue(Box.Ready);
            Sky.Apply(Daytime.Nacht, Weather.Klar);
            Assert.IsFalse(Sky.Power);
            Assert.IsFalse(Box.Ready);
            Sky.Apply(Daytime.Mitternacht, Weather.Klar);
            Assert.IsTrue(Sky.Power);
            Assert.IsTrue(Box.Ready);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ohne_Strom_sind_die_Gegner_erst_blind_und_greifen_dann_zur_Lampe()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 0f);
            Assert.IsNotNull(enemy.gun.lamp);
            Assert.IsFalse(enemy.gun.lamp.enabled);
            Stand(6.5f, 12f, new Vector3(6.5f, 1.6f, 14f));
            float before = enemy.Seeing;
            yield return null;
            Mission.Switch(false);
            Assert.IsTrue(enemy.Blinded);
            Assert.Less(enemy.Seeing, 3f);
            Assert.AreEqual(Mood.Aufmerksam, enemy.Mood);
            // Der Spieler steht im Dunkeln fünf Meter vor ihm und wird nicht gesehen.
            Stand(-5.6f, 6.6f, enemy.Head);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(enemy.Sees);
            Stand(6.5f, 12f, new Vector3(6.5f, 1.6f, 14f));
            yield return Until(() => enemy.gun.lamp.enabled, 14f, "Waffenlampe an");
            Assert.IsFalse(enemy.Blinded);
            yield return new WaitForSeconds(0.6f);
            Assert.Less(enemy.Seeing, before * 0.8f, "sieht auch danach schlechter");
            Mission.Switch(true);
            Assert.IsFalse(enemy.gun.lamp.enabled);
        }

        [UnityTest]
        public IEnumerator Um_Mitternacht_brennen_nur_einzelne_Notlichter()
        {
            float evening = RenderSettings.ambientEquatorColor.grayscale;
            Sky.Apply(Daytime.Mitternacht, Weather.Klar);
            yield return null;
            var lit = Lamps.Where(l => l.enabled).ToArray();
            Debug.Log($"Notlichter: {lit.Length} von {Lamps.Length}");
            Assert.Greater(lit.Length, 0);
            Assert.Less(lit.Length, Lamps.Length * 0.5f);
            Assert.AreEqual(lit.Length, Object.FindObjectsByType<MeshRenderer>().Count(r => r.name == "Notlicht"));
            Assert.Less(RenderSettings.ambientEquatorColor.grayscale, evening * 0.2f);
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            // Im Schein eines Notlichts ist man zu sehen, in der dunkelsten Ecke nicht.
            var near = lit[0].transform.position;
            Stand(near.x, near.z, near + Vector3.forward * 3f);
            yield return new WaitForSeconds(1.4f);
            Assert.Greater(Sky.Lit, 0.5f);
            Assert.Less(Sky.Gloom, 0.5f);
            Mission.Switch(false);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(Lamps.Any(l => l.enabled));
            Assert.AreEqual(0, Object.FindObjectsByType<MeshRenderer>().Count(r => r.name == "Notlicht"));
            Assert.AreEqual(1f, Sky.Gloom, 0.01f);
        }

        [UnityTest]
        public IEnumerator Nachtsicht_macht_Mitternacht_erst_sichtbar()
        {
            Feel.enemyNoticeTime = 1000f;
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Sky.Apply(Daytime.Mitternacht, Weather.Klar);
            Mission.Switch(false);
            Stand(-5.6f, 6.4f, new Vector3(-5.6f, 1.2f, 1f));
            yield return new WaitForSeconds(1.2f);
            float dark = Brightness();
            Game.I.nightVision.Toggle();
            yield return new WaitForSecondsRealtime(0.8f);
            float seen = Brightness();
            Debug.Log($"Helligkeit ohne {dark:0.000}, mit Nachtsicht {seen:0.000}");
            Assert.Less(dark, 0.05f);
            Assert.Greater(seen, dark * 4f);
            Assert.Greater(seen, 0.12f);
        }

        float Brightness()
        {
            var target = new RenderTexture(160, 90, 24);
            var cam = Look.cam;
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = target;
            var image = new Texture2D(160, 90, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 160, 90), 0, 0);
            RenderTexture.active = null;
            return image.GetPixels().Average(c => c.grayscale);
        }
    }

    /// <summary>Werfer, Gas, Maske und Mitternacht zum Ansehen.</summary>
    [Category("Nachtbilder")]
    public sealed class NightPictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        IEnumerator Launcher()
        {
            Arsenal.Loadout.special = SpecialKind.Granatwerfer;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.8f);
        }

        [UnityTest]
        public IEnumerator Werfer()
        {
            Calm();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(-5.6f, 6.4f, new Vector3(-5f, 1.3f, 1f));
            yield return Launcher();
            var launcher = Arsenal.launcher;
            yield return Tile();
            launcher.SetAim(true);
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            launcher.SetAim(false);
            Arsenal.Select(2);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            launcher.SetTrigger(true, true);
            yield return new WaitForSeconds(0.05f);
            launcher.SetTrigger(false, false);
            yield return Tile();
            yield return new WaitForSeconds(0.8f);
            launcher.Reload();
            yield return new WaitForSeconds(0.45f);
            yield return Tile();
            yield return new WaitForSeconds(0.25f);
            yield return Tile();
            yield return new WaitForSeconds(0.15f);
            yield return Tile();
            yield return new WaitForSeconds(2f);
            yield return Tile();
            SaveSheet("werfer");
        }

        [UnityTest]
        public IEnumerator Gas()
        {
            Calm();
            var enemy = Only("Wohnzimmer 1", -5f, 2.2f, 0f);
            enemy.PutOnMask(true);
            Stand(-5.4f, 4.2f, enemy.Head);
            yield return new WaitForSeconds(0.3f);
            yield return Tile();
            Stand(-5.6f, 6.4f, enemy.Head);
            Object.Instantiate(Arsenal.grenades.gasPrefab.cloud, new Vector3(-5.6f, 0.1f, 4.4f), Quaternion.identity).Begin(null);
            yield return new WaitForSeconds(1.5f);
            yield return Tile();
            yield return new WaitForSeconds(4f);
            yield return Tile();
            Game.I.gasMask.Toggle();
            yield return new WaitForSeconds(0.32f);
            yield return Tile();
            yield return new WaitForSeconds(6f);
            yield return Tile();
            Game.I.hud.LoadoutOpen = true;
            yield return null;
            var root = Game.I.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            var tab = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "reiter-4");
            using (var click = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()) { click.target = tab; tab.SendEvent(click); }
            yield return null;
            yield return Tile();
            SaveSheet("gas");
        }

        [UnityTest]
        public IEnumerator Mitternacht()
        {
            Calm();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(enemy.name == "Gegner Wohnzimmer 1");
            var box = Object.FindAnyObjectByType<FuseBox>();
            var at = box.transform.position + box.transform.forward * 1.1f - box.transform.right * 0.3f;
            Stand(at.x, at.z, box.UsePoint);
            yield return new WaitForSeconds(0.3f);
            yield return Tile();
            var way = box.transform.position + box.transform.forward * 5f + Vector3.back * 5f;
            yield return Shot(null, way.x, way.z, box.transform.position.x, 1.3f, box.transform.position.z);
            foreach (bool power in new[] { true, false })
            {
                Mission.sky.Apply(Daytime.Mitternacht, Weather.Klar);
                Mission.Switch(power);
                Stand(-5.6f, 6.4f, new Vector3(-5f, 1.3f, 1f));
                yield return new WaitForSeconds(1.5f);
                yield return Tile();
                Stand(0f, 1.2f, new Vector3(0f, 1.4f, 8f));
                yield return new WaitForSeconds(0.5f);
                yield return Tile();
            }
            Game.I.nightVision.Toggle();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Tile();
            Stand(-5.6f, 6.4f, new Vector3(-5f, 1.3f, 1f));
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            SaveSheet("mitternacht");
        }

        [UnityTest]
        public IEnumerator Draussen()
        {
            Calm();
            foreach (var time in new[] { Daytime.Mitternacht, Daytime.Nacht, Daytime.Abend, Daytime.Tag })
            {
                Mission.sky.Apply(time, Weather.Klar);
                if (time < Daytime.Nacht) Mission.Switch(false);
                yield return Shot(null, 6f, -8f, 0f, 2f, 2f);
            }
            SaveSheet("draussen");
        }
    }
}
