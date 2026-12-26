using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Abschluss: Ist alles erledigt, endet der Einsatz erst am Fahrzeug.</summary>
    [Category("Rueckweg")]
    public sealed class HomewardTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;
        protected override bool Homecoming => true;

        void Settle()
        {
            foreach (var hostage in Mission.hostages) hostage.Use(100f);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
        }

        [UnityTest]
        public IEnumerator Der_Einsatz_endet_erst_am_Fahrzeug()
        {
            Stand(0f, 6f, new Vector3(0f, 1.5f, 10f));
            yield return new WaitForSeconds(0.3f);
            Settle();
            yield return Until(() => Mission.Homeward, 1f, "Heimweg");
            yield return Until(() => Hud.Told != null, 0.5f, "Hinweis blendet ein");
            Assert.AreEqual("Alles erledigt. Zurück zum Fahrzeug.", Hud.Told);
            float clock = Mission.Seconds;
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "nicht, solange er im Haus steht");
            Assert.AreEqual(clock, Mission.Seconds, 0.05f, "die Uhr steht");
            Stand(0f, -5f, Mission.Exit);
            yield return Until(() => Mission.Outcome == Outcome.Geschafft, 2f, "am Fahrzeug ist Schluss");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(Hud.ResultOpen);
            Assert.AreEqual(2, Mission.HostagesSafe);
        }

        [UnityTest]
        public IEnumerator Halten_kuerzt_den_Rueckweg_ab()
        {
            Player.enabled = true;
            Player.transform.position = new Vector3(0f, 0.05f, 6f);
            yield return new WaitForSeconds(0.3f);
            Settle();
            yield return Until(() => Mission.Homeward, 1f, "Heimweg");
            var mission = Mission;
            InputSystem.QueueStateEvent(Board, new KeyboardState(Key.T));
            yield return new WaitForSecondsRealtime(1.2f);
            InputSystem.QueueStateEvent(Board, new KeyboardState());
            yield return Frames(3);
            Assert.AreSame(mission, Mission, "kein Neustart");
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
        }
    }

    /// <summary>Zwischenstand: nur auf großen Karten und nur auf Gelassen.</summary>
    [Category("Rueckweg2")]
    public sealed class CheckpointTests : MissionFixture
    {
        protected override string Scene => Game.HotelScene;
        protected override bool Homecoming => true;

        [UnityTest]
        public IEnumerator Zu_Boden_heisst_zurueck_zum_Zwischenstand()
        {
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            var rest = Mission.enemies.Skip(7).ToArray();
            foreach (var enemy in rest) enemy.gameObject.SetActive(false);
            Stand(0f, -8f, new Vector3(0f, 1.5f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Mission.KeepsCheckpoints);
            Player.motor.enabled = true; // am Seil wird nichts gespeichert
            foreach (var enemy in Mission.enemies.Take(5)) Fell(enemy.dummy);
            for (float end = Time.time + 8f; !Mission.HasCheckpoint && Time.time < end;) yield return null;
            Assert.IsTrue(Mission.HasCheckpoint, $"nach fünf Gegnern gespeichert. Übrig {Mission.EnemiesLeft} von {Mission.enemies.Length}, getroffen {Mission.TimesHit}, heimwärts {Mission.Homeward}, gehalten {Player.motor.Held}, " +
                $"Boden {UnityEngine.AI.NavMesh.SamplePosition(Player.transform.position, out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas)}, " + string.Join(", ", Mission.enemies.Where(e => e.Alive && e.isActiveAndEnabled).Select(e => $"{e.name} {e.Mood} sieht {e.Sees}")));
            var saved = Player.transform.position;
            int left = Mission.EnemiesLeft;

            // Danach geht es schief
            var hunter = Mission.enemies[5];
            Stand(3f, -8f, new Vector3(0f, 1.5f, 0f));
            hunter.Tell(Mission.Eye, 0f);
            for (int i = 0; i < 40 && !Health.Down && Mission.Returns == 0; i++) Health.Hit(Mission.Eye + Vector3.forward, 20f);
            yield return Until(() => Mission.Returns == 1, 3f, "zurückgesetzt");
            yield return null;
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "der Einsatz läuft weiter");
            Assert.Less(Vector3.Distance(saved, Player.transform.position), 0.6f);
            Assert.AreEqual(1f, Health.Value, 0.01f);
            Assert.IsFalse(Health.Down);
            Assert.AreEqual(left, Mission.EnemiesLeft, "Geschafftes bleibt geschafft");
            Assert.AreEqual(Mood.Ruhig, hunter.Mood, "und alle sind wieder ruhig");
        }

        [UnityTest]
        public IEnumerator Auf_hoeheren_Stufen_gibt_es_keinen()
        {
            Arsenal.Loadout.difficulty = Difficulty.Fordernd;
            yield return new WaitForSeconds(0.3f);
            foreach (var enemy in Mission.enemies.Skip(6)) enemy.gameObject.SetActive(false);
            foreach (var enemy in Mission.enemies.Take(5)) Fell(enemy.dummy);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(Mission.KeepsCheckpoints || Mission.HasCheckpoint);
            for (int i = 0; i < 40 && !Health.Down; i++) Health.Hit(Mission.Eye + Vector3.forward, 20f);
            yield return Until(() => Mission.Outcome == Outcome.Abgebrochen, 2f, "wie bisher");
        }
    }
}
