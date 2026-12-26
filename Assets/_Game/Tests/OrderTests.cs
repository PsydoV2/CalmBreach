using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Beginnt eine Karte mit einem bestimmten Auftrag.</summary>
    public abstract class OrderFixture : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        [SetUp]
        public void Hurry() => HoldGoal.Rush = 4f;

        [TearDown]
        public void Calmly() => HoldGoal.Rush = 1f;

        protected IEnumerator Begin(Order order, string scene, Difficulty level = Difficulty.Gelassen)
        {
            var loadout = LoadoutStore.Load();
            loadout.order = order;
            loadout.difficulty = level;
            LoadoutStore.Save(loadout);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            Find();
            yield return NoThreat();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(order, Mission.Order);
        }

        protected static void Calm()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
        }

        /// <summary>Alle sind frei und stehen am Fahrzeug.</summary>
        protected IEnumerator BringOut()
        {
            foreach (var hostage in Mission.hostages) hostage.Use(100f);
            yield return Until(() => Mission.hostages.All(h => h.Up && h.escort.agent.enabled), 6f, "aufgestanden");
            foreach (var hostage in Mission.hostages) hostage.escort.agent.Warp(Mission.Exit);
            yield return Until(() => Mission.HostagesSafe == Mission.hostages.Length, 3f, "am Fahrzeug");
        }

        protected IEnumerator Hold(int map)
        {
            yield return Begin(Order.Stellung, new[] { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene }[map], Difficulty.Meisterlich);
            Calm();
            var goal = Object.FindAnyObjectByType<HoldGoal>();
            Player.motor.enabled = false;
            Player.transform.position = Mission.hostages[0].transform.position + Vector3.up * 0.05f;
            foreach (var other in Mission.Objectives) if (other != goal) other.gameObject.SetActive(false);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            int before = Mission.enemies.Length;
            Assert.IsFalse(goal.Running, "erst müssen alle hinaus");
            yield return BringOut();
            yield return Until(() => goal.Running, 2f, "die Uhr läuft");
            Assert.AreEqual(Outcome.Offen, Mission.Outcome);
            float start = Time.time;
            for (int wave = 1; wave <= 3; wave++)
            {
                int known = goal.Back.Count;
                while (goal.Back.Count == known && Time.time < start + (24f + 35f * (wave - 1)) / HoldGoal.Rush + 2f) { Health.Restore(); yield return null; }
                Assert.Greater(goal.Back.Count, known + 1, $"Schub {wave}");
                yield return new WaitForSeconds(0.4f);
                foreach (var enemy in goal.Back.Skip(known))
                {
                    Assert.IsTrue(enemy.isActiveAndEnabled && enemy.agent.isOnNavMesh, enemy.name);
                    Assert.Greater(Vector3.Distance(enemy.transform.position, Player.transform.position), 6f, "nicht aus dem Nichts neben dem Spieler");
                    var path = new NavMeshPath();
                    Assert.IsTrue(enemy.agent.CalculatePath(enemy.patrol[1].position, path) && path.status == NavMeshPathStatus.PathComplete, enemy.name + " kommt hin");
                }
                if (wave < 3) foreach (var enemy in goal.Back.Skip(known)) Fell(enemy.dummy);
            }
            while (!goal.Done && Time.time < start + HoldGoal.Length / HoldGoal.Rush + 5f) { Health.Restore(); yield return null; }
            Assert.IsTrue(goal.Done, "abgelöst");
            Assert.AreEqual(0, Mission.Fighting, "wer noch steht, gibt auf");
            Assert.AreEqual(before + goal.Back.Count, Mission.enemies.Length);
        }
    }

    /// <summary>Unbemerkt hinaus, und Stellung halten auf den ersten beiden Karten.</summary>
    [Category("Auftrag")]
    public sealed class OrderTests : OrderFixture
    {
        [UnityTest]
        public IEnumerator Stellung_halten_in_drei_Schueben([Values(0, 1)] int map) => Hold(map);

        [UnityTest]
        public IEnumerator Unbemerkt_hinaus_genuegt()
        {
            yield return Begin(Order.Evakuierung, Game.InstituteScene);
            Assert.AreEqual(1, Mission.Objectives.Length, "Beweise, Bombe und Zielperson entfallen");
            Calm();
            int all = Mission.enemies.Length;
            yield return BringOut();
            yield return Until(() => Mission.Outcome == Outcome.Geschafft, 4f, "geschafft, obwohl alle Gegner noch da sind");
            Assert.AreEqual(all, Mission.EnemiesLeft);
            Assert.IsTrue(Mission.Unnoticed);
            Assert.IsNotNull(Records.File.Load().Of(Game.InstituteScene + "/Evakuierung", Difficulty.Gelassen), "eigener Bestwert");
            Assert.IsNull(Records.File.Load().Of(Game.InstituteScene, Difficulty.Gelassen));
            Assert.AreEqual(Rank.Meisterhaft, Records.File.Load().TopRank(Game.InstituteScene).Value.rank, "ganz ohne Schuss geht auch der beste Rang");
            Assert.IsTrue(Feats.Now.earned.Contains("GHOST"));
        }

        [UnityTest]
        public IEnumerator Wer_auffaellt_muss_doch_raeumen()
        {
            yield return Begin(Order.Evakuierung, Game.HouseScene);
            Calm();
            var goal = Object.FindAnyObjectByType<QuietGoal>();
            // Schnell zum Schweigen gebracht, zählt es nicht.
            goal.Called(Mission.enemies[0]);
            yield return new WaitForSeconds(1f);
            Fell(Mission.enemies[0].dummy);
            yield return new WaitForSeconds(4f);
            Assert.IsFalse(goal.Failed);
            goal.Called(Mission.enemies[1]);
            yield return Until(() => goal.Failed, 6f, "aufgefallen");
            yield return BringOut();
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "jetzt gilt der Zugriff");
            foreach (var enemy in Mission.enemies.Skip(1)) Fell(enemy.dummy);
            yield return Until(() => Mission.Outcome == Outcome.Geschafft, 5f, "geräumt");
            Assert.IsFalse(Mission.Unnoticed);
        }
    }

    /// <summary>Stellung halten auf den übrigen Karten.</summary>
    [Category("Auftrag2")]
    public sealed class OrderHoldTests : OrderFixture
    {
        [UnityTest]
        public IEnumerator Stellung_halten_in_drei_Schueben([Values(2, 3, 4)] int map) => Hold(map);
    }
}
