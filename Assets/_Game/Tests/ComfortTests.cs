using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Regler für alle, denen Bewegung im Bild zu viel oder die Schrift zu klein ist.</summary>
    [Category("Menue")]
    public sealed class ComfortTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Kamera_steht_still_wenn_man_es_so_will()
        {
            Settings.Now.shake = Settings.Now.headMotion = 0f;
            yield return new WaitForSeconds(0.4f);
            var rest = Look.cam.transform.localRotation;
            Look.Shake(1f);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.Less(Quaternion.Angle(rest, Look.cam.transform.localRotation), 0.02f);
            }
            Settings.Now.shake = 1f;
            Look.Shake(1f);
            float most = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                most = Mathf.Max(most, Quaternion.Angle(rest, Look.cam.transform.localRotation));
            }
            Assert.Greater(most, 0.05f);
        }

        [UnityTest]
        public IEnumerator Regler_stehen_im_Menue_und_bleiben_gespeichert()
        {
            Hud.SettingsOpen = true;
            Press("einstellung-bild");
            Root.Q<Slider>("regler-wackeln").value = 0.5f;
            Root.Q<Slider>("regler-kopfbewegung").value = 0f;
            Root.Q<Slider>("regler-anzeigen").value = 1.3f;
            Press("wahl-fadenkreuz-3");
            yield return new WaitForSecondsRealtime(0.5f);
            var saved = Settings.File.Load();
            Assert.AreEqual(0.5f, saved.shake, 0.001f);
            Assert.AreEqual(0f, saved.headMotion, 0.001f);
            Assert.AreEqual(1.3f, saved.hudSize, 0.001f);
            Assert.AreEqual(Crosshair.Kreuz, saved.crosshair);
            Press("standard");
            Assert.AreEqual(1f, Settings.Now.shake);
            Assert.AreEqual(Crosshair.Punkt, Settings.Now.crosshair);
        }

        [UnityTest]
        public IEnumerator Groessere_Anzeigen_bleiben_an_ihrem_Platz()
        {
            var screen = Root.worldBound;
            var goals = Root.Q(className: "goals");
            yield return null;
            float height = goals.worldBound.height;
            Settings.Now.hudSize = 1.5f;
            yield return Frames(4);
            Assert.AreEqual(height * 1.5f, goals.worldBound.height, height * 0.05f);
            foreach (string part in new[] { "goals", "prompt", "bar--health" })
            {
                var box = Root.Q(className: part).worldBound;
                Assert.GreaterOrEqual(box.xMin, screen.xMin - 2f, part);
                Assert.LessOrEqual(box.xMax, screen.xMax + 2f, part);
                Assert.LessOrEqual(box.yMax, screen.yMax + 2f, part);
            }
            // Im kleinen Prüffenster ist ein Bildpunkt gut zwei Einheiten breit, darauf rundet das Layout.
            Assert.AreEqual(screen.center.x, Root.Q(className: "bar--health").worldBound.center.x, 4f, "Mitte bleibt Mitte");
        }
    }
}
