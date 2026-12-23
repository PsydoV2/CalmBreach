using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Tageszeit, Wetter und Nachtsicht wirken auf Bild und Gegner.</summary>
    [Category("Himmel")]
    public sealed class SkyTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        static Sky Sky => Mission.sky;

        static Light[] Lamps => Sky.GetComponentsInChildren<Light>(true).Where(l => l != Sky.sun).ToArray();

        [UnityTest]
        public IEnumerator Nachts_ist_der_Strom_aus_und_am_Abend_wieder_an()
        {
            float evening = RenderSettings.ambientEquatorColor.grayscale;
            Assert.IsTrue(Lamps.All(l => l.enabled));
            Assert.IsNotEmpty(Mission.enemies.Where(e => e.gun.lamp != null));
            Sky.Apply(Daytime.Nacht, Weather.Klar);
            yield return null;
            Assert.IsFalse(Lamps.Any(l => l.enabled));
            Assert.Less(RenderSettings.ambientEquatorColor.grayscale, evening * 0.5f);
            Assert.IsFalse(Object.FindObjectsByType<MeshRenderer>().Any(r => r.sharedMaterials.Any(m => Sky.glowing.Contains(m))), "Lampenschirme sind dunkel");
            Sky.Apply(Daytime.Abend, Weather.Klar);
            Assert.IsTrue(Lamps.All(l => l.enabled));
            Assert.AreEqual(evening, RenderSettings.ambientEquatorColor.grayscale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Regen_faellt_draussen_aber_nie_ins_Haus()
        {
            Assert.IsFalse(Sky.rain.Any(r => r.isPlaying));
            Sky.Apply(Daytime.Tag, Weather.Regen);
            yield return new WaitForSeconds(1.2f);
            int count = 0;
            var drops = new ParticleSystem.Particle[8000];
            var walls = new Bounds(Sky.inside.center, Sky.inside.size + new Vector3(0.6f, 20f, 0.6f));
            foreach (var system in Sky.rain)
            {
                int alive = system.GetParticles(drops);
                count += alive;
                for (int i = 0; i < alive; i++) Assert.IsFalse(walls.Contains(system.transform.TransformPoint(drops[i].position)), "Regen im Haus");
            }
            Assert.Greater(count, 1000);
        }

        [UnityTest]
        public IEnumerator Dunkelheit_versteckt_bis_die_eigene_Lampe_brennt()
        {
            float bright = Mission.Hidden(8f);
            Sky.Apply(Daytime.Nacht, Weather.Klar);
            Assert.Greater(Mission.Hidden(8f), bright * 2f);
            Assert.Less(Mission.Hidden(1.5f), bright * 1.2f, "direkt vor der Nase hilft die Nacht nicht");
            Loadout.Choose(Weapon.data, Arsenal.Loadout.primaryParts, Weapon.data.attachments.First(a => a.name == "Lampe"));
            Arsenal.Apply(Arsenal.Loadout);
            yield return null;
            Assert.IsTrue(Mission.Shining);
            Assert.Less(Mission.Hidden(8f), bright * 1.1f);
            Weapon.ToggleLight();
            Assert.IsFalse(Mission.Shining);
            Assert.Greater(Mission.Hidden(8f), bright * 2f);
        }

        [UnityTest]
        public IEnumerator Nebel_und_Regen_helfen_beim_Anschleichen()
        {
            float bright = Mission.Hidden(12f);
            Sky.Apply(Daytime.Abend, Weather.Nebel);
            Assert.Greater(Mission.Hidden(12f), bright * 1.4f);
            Assert.Less(Sky.Reach, 0.7f);
            Feel.enemyNoticeTime = 1000f;
            var enemy = Only("Wohnzimmer 1", -5f, 1.9f, 90f);
            yield return null;
            Sky.Apply(Daytime.Abend, Weather.Regen);
            Mission.Noise(enemy.Head + Vector3.right * 1.5f, 2f);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood, "leise Schritte gehen im Regen unter");
            Sky.Apply(Daytime.Abend, Weather.Klar);
            Mission.Noise(enemy.Head + Vector3.right * 1.5f, 2f);
            Assert.AreEqual(Mood.Aufmerksam, enemy.Mood);
        }

        [UnityTest]
        public IEnumerator Nachtsicht_klappt_herunter_und_macht_das_Bild_heller()
        {
            Calm();
            Sky.Apply(Daytime.Nacht, Weather.Klar);
            var goggles = Game.I.nightVision;
            Assert.IsFalse(goggles.On);
            Assert.IsFalse(goggles.Showing);
            goggles.Toggle();
            yield return new WaitForSecondsRealtime(0.13f);
            Assert.Greater(goggles.Cover, 0.5f, "kurz dunkel beim Umklappen");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(goggles.Showing);
            Assert.IsTrue(goggles.infrared.enabled);
            Assert.AreEqual(0f, goggles.Cover);
            goggles.Toggle();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(goggles.Showing);
            Assert.IsFalse(goggles.infrared.enabled);
        }

        static void Calm() => Feel.enemyNoticeTime = 1000f;
    }
}
