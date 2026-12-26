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
            Assert.AreEqual(Game.RangeScene, System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)));
            foreach (var mission in Game.I.missions) Assert.IsTrue(Application.CanStreamedLevelBeLoaded(mission.scene), mission.scene);
            SceneManager.LoadScene(0);
            yield return Arrive(Game.RangeScene);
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
            Assert.AreSame(board, Player.interaction.Board);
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
