using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Oberflächen, Spiegelungen, Lampenschatten und Lichtnebel sind im Büro wirklich da und folgen der gewählten Qualität.</summary>
    [Category("Grafik")]
    public sealed class GraphicsTests : MissionFixture
    {
        protected override string Scene => Game.OfficeScene;
        static Radiance Radiance => Mission.sky.GetComponent<Radiance>();
        static Mirror Mirror => Mission.sky.GetComponent<Mirror>();

        static void Pick(Quality quality)
        {
            Settings.Now.quality = quality;
            Screenwork.Apply(Settings.Now);
        }

        static T Effect<T>() where T : VolumeComponent
        {
            var stack = VolumeManager.instance.CreateStack();
            VolumeManager.instance.Update(stack, Eye, ~0);
            return stack.GetComponent<T>();
        }

        static Transform Eye => Game.I.look.cam.transform;

        /// <summary>Stellt den Spieler auf den ersten spiegelnden Boden im Haus, Blick schräg nach unten.</summary>
        IEnumerator OnGloss()
        {
            var pane = Mirror.panes.First(p => p.normal.y > 0.9f && Mathf.Abs(p.offset) < 0.1f);
            var part = pane.parts.OrderByDescending(p => p.size.x * p.size.z).First();
            Stand(part.center.x, part.center.z, part.center + new Vector3(1.5f, 0f, 1.5f));
            yield return null;
            yield return null;
        }

        [Test]
        public void Jede_feste_Flaeche_hat_eine_berechnete_Struktur()
        {
            var lit = Object.FindObjectsByType<MeshRenderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null && m.shader.name.StartsWith("CalmBreach/Oberflaeche")).Distinct().ToArray();
            Assert.Greater(lit.Length, 30);
            foreach (var material in lit)
            {
                Assert.IsNotNull(material.GetTexture("_Strukturen"), material.name);
                Assert.Greater(material.GetVector("_Struktur").y, 0f, material.name);
            }
            Assert.Greater(lit.Select(m => m.GetVector("_Struktur").x).Distinct().Count(), 6, "verschiedene Oberflächen");
        }

        [UnityTest]
        public IEnumerator Glatter_Boden_spiegelt_den_Raum()
        {
            yield return OnGloss();
            Assert.GreaterOrEqual(Mirror.Current, 0);
            Assert.IsNotNull(Mirror.Image);
            Pick(Quality.Mittel);
            yield return null;
            Assert.AreEqual(-1, Mirror.Current, "erst ab Hoch");
        }

        [UnityTest]
        public IEnumerator Raeume_werden_fuer_Spiegelungen_aufgenommen()
        {
            Assert.Greater(Radiance.rooms.Length, 3);
            yield return Until(() => Radiance.Ready, 10f, "alle Räume aufgenommen");
            Mission.sky.Switch(false);
            Assert.IsFalse(Radiance.Ready, "Ohne Strom sieht der Raum anders aus");
        }

        [UnityTest]
        public IEnumerator Nur_die_naechsten_Lampen_werfen_Schatten()
        {
            yield return OnGloss();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Radiance.Casting, Is.InRange(1, 3));
            Pick(Quality.Niedrig);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(0, Radiance.Casting);
        }

        [UnityTest]
        public IEnumerator Effekte_folgen_Wetter_und_Einstellungen()
        {
            Mission.sky.Apply(Daytime.Tag, Weather.Klar);
            float clear = Effect<LightHaze>().density.value;
            Mission.sky.Apply(Daytime.Tag, Weather.Nebel);
            Assert.Greater(Effect<LightHaze>().density.value, clear * 2f);

            Settings.Now.motionBlur = 0f;
            Pick(Quality.Niedrig);
            Assert.IsFalse(Effect<MotionBlur>().IsActive());
            Assert.AreEqual(0, Effect<LightHaze>().steps.value);
            Assert.AreEqual(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled, Effect<ScreenSpaceReflectionVolumeSettings>().mode.value);
            Settings.Now.motionBlur = 0.5f;
            Pick(Quality.Hoch);
            Assert.IsTrue(Effect<MotionBlur>().IsActive());
            Assert.Greater(Effect<LightHaze>().steps.value, 0);
            Assert.AreNotEqual(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled, Effect<ScreenSpaceReflectionVolumeSettings>().mode.value);
            yield break;
        }
    }
}
