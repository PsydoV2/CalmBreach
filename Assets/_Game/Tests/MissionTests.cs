using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Vom Start im Schießstand über die Einsatztafel in den Einsatz und zurück.</summary>
    [Category("Hotel")]
    public sealed class MissionTests : RangeFixture
    {
        static Hud Hud => Game.I.hud;

        static void Press(string name)
        {
            var button = Hud.GetComponent<UIDocument>().rootVisualElement.Q<Button>(name);
            Assert.IsNotNull(button, name);
            using var click = new NavigationSubmitEvent { target = button };
            button.SendEvent(click);
        }

        static IEnumerator Arrive(string scene)
        {
            float end = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spiel_beginnt_im_Schiessstand_ohne_Menue()
        {
            Assert.AreEqual("Ladebild", System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)));
            foreach (var mission in Game.I.missions) Assert.IsTrue(Application.CanStreamedLevelBeLoaded(mission.scene), mission.scene);
            Passage.Swift = false;
            SceneManager.LoadScene(0);
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<Boot>();
            Assert.IsNotNull(boot, "Ladebild");
            float before = 0f;
            for (float end = Time.realtimeSinceStartup + 20f; boot != null && Time.realtimeSinceStartup < end;)
            {
                Assert.GreaterOrEqual(boot.Shown, before - 0.001f, "der Balken läuft nie zurück");
                before = boot.Shown;
                yield return null;
            }
            Assert.Greater(before, 0.9f, "der Balken läuft voll");
            Assert.IsNotNull(Passage.Welcome, "der Vorhang übernimmt das Bild");
            yield return Arrive(Game.RangeScene);
            for (float end = Time.realtimeSinceStartup + 6f; Passage.Covered > 0f && Time.realtimeSinceStartup < end;) yield return null;
            yield return null;
            Assert.AreEqual(0f, Passage.Covered);
            Assert.IsNull(Passage.Welcome, "danach ist es weg");
            Passage.Swift = true;
            Assert.IsFalse(Hud.MenuOpen);
        }

        [Test]
        public void Alle_Einsaetze_passen_auf_die_Tafel()
        {
            var board = Object.FindAnyObjectByType<MissionBoard>().transform;
            var parts = board.GetComponentsInChildren<MeshRenderer>();
            Rect Area(MeshRenderer part)
            {
                var shape = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                var min = Vector2.one * 100f;
                var max = -min;
                for (int i = 0; i < 8; i++)
                {
                    var corner = shape.center + Vector3.Scale(shape.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    Vector2 at = board.InverseTransformPoint(part.transform.TransformPoint(corner));
                    min = Vector2.Min(min, at);
                    max = Vector2.Max(max, at);
                }
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            var cork = Area(parts.Single(p => p.sharedMaterial.name == "Kork"));
            var photos = parts.Where(p => p.sharedMaterial.name.StartsWith("Foto ")).Select(Area).ToArray();
            Assert.AreEqual(Game.I.missions.Length, photos.Length, "ein Foto je Einsatz");
            for (int i = 0; i < photos.Length; i++)
            {
                Assert.IsTrue(photos[i].xMin > cork.xMin && photos[i].xMax < cork.xMax && photos[i].yMin > cork.yMin && photos[i].yMax < cork.yMax, $"Foto {i} {photos[i]} hängt auf dem Kork {cork}");
                for (int j = 0; j < i; j++) Assert.IsFalse(photos[i].Overlaps(photos[j]), $"Foto {i} verdeckt {j}");
            }
        }

        [UnityTest]
        public IEnumerator An_der_Werkbank_oeffnet_sich_die_Ausruestung_und_die_uebrigen_Waffen_haengen_an_der_Wand()
        {
            var bench = Object.FindAnyObjectByType<Workbench>();
            var guns = Arsenal.primaries.Concat(Arsenal.secondaries).ToArray();
            Assert.AreEqual(guns.Length, bench.hooks.Length, "ein Haken je Waffe");
            var front = bench.transform.position + bench.transform.forward * 1.3f;
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(front.x, 0.05f, front.z);
            Physics.SyncTransforms();
            Look.LookAt(bench.transform.position + Vector3.up * 1.7f);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.AreSame(bench, Player.interaction.Station);
            Assert.AreEqual("Ausrüstung anpassen", Player.interaction.Hint);
            Player.interaction.SetInput(true);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.IsTrue(Hud.LoadoutOpen);

            void Check() => CollectionAssert.AreEquivalent(guns.Where(g => g != Arsenal.primary && g != Arsenal.secondary).Select(g => g.data.name), bench.Hanging);
            Check();
            string before = Arsenal.primary.data.name;
            Press("waffe-" + Arsenal.primaries.First(g => g != Arsenal.primary).data.name);
            yield return null;
            Check();
            CollectionAssert.Contains(bench.Hanging, before, "die abgelegte Waffe hängt wieder dort");
            Hud.LoadoutOpen = false;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Hud.MenuOpen);
        }

        [UnityTest]
        public IEnumerator Tafel_oeffnet_die_Auswahl_und_der_Einsatz_startet()
        {
            var board = Object.FindAnyObjectByType<MissionBoard>();
            var front = board.transform.position + board.transform.forward * 1.8f;
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(front.x, 0.05f, front.z);
            Physics.SyncTransforms();
            Look.LookAt(board.transform.position + Vector3.up * 1.4f);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.AreSame(board, Player.interaction.Station);
            Assert.AreEqual("Einsatz wählen", Player.interaction.Hint);
            Player.interaction.SetInput(true);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.IsTrue(Hud.MissionsOpen);
            yield return new WaitForSecondsRealtime(0.3f);

            Press("einsatz-1");
            Press("stufe-2");
            Assert.AreEqual(Game.HotelScene, Arsenal.Loadout.mission);
            Assert.AreEqual(Difficulty.Meisterlich, Arsenal.Loadout.difficulty);

            // Ausrüstung führt zurück zur Einsatzauswahl
            Press("ausruestung");
            Assert.IsTrue(Hud.LoadoutOpen);
            Assert.IsFalse(Hud.MissionsOpen);
            Hud.LoadoutOpen = false;
            Assert.IsTrue(Hud.MissionsOpen);

            Press("starten");
            yield return Arrive(Game.HotelScene);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Hud.MenuOpen, "gleich im Einsatz");
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.AreEqual(Difficulty.Meisterlich, Game.I.mission.Level, "gewählte Schwierigkeit bleibt");
            Assert.AreEqual(24, Game.I.mission.EnemiesLeft);

            Hud.PauseOpen = true;
            Press("andere-karte");
            Assert.IsNotNull(Game.I.mission, "erst nach der Rückfrage");
            Press("ja");
            yield return Arrive(Game.RangeScene);
            Assert.IsNull(Game.I.mission);
        }

        [UnityTest]
        public IEnumerator Beschreibung_stimmt_mit_den_Karten_ueberein()
        {
            foreach (var info in Game.I.missions.ToArray())
            {
                Assert.IsNotNull(info.picture);
                SceneManager.LoadScene(info.scene);
                yield return Arrive(info.scene);
                Assert.AreSame(info, Game.I.mission.info);
                Assert.AreEqual(info.enemies, Game.I.mission.enemies.Length);
                Assert.AreEqual(info.hostages, Game.I.mission.hostages.Length);
            }
        }
    }
}
