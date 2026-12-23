using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Haus")]
    public sealed class HouseTests : RangeFixture
    {
        protected override string Scene => Game.HouseScene;

        static Mission Mission => Game.I.mission;
        static GameFeelConfig Feel => Game.I.feel;
        PlayerHealth Health => Player.health;

        void Stand(float x, float z, Vector3 lookAt)
        {
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(x, 0.05f, z);
            Physics.SyncTransforms();
            Look.LookAt(lookAt);
        }

        /// <summary>Lässt nur einen Gegner im Haus und stellt ihn an einen festen Ort.</summary>
        static Enemy Only(string room, float x, float z, float yaw)
        {
            foreach (var other in Mission.enemies) other.gameObject.SetActive(other.name == "Gegner " + room);
            var enemy = Mission.enemies.First(e => e.name == "Gegner " + room);
            enemy.Post(new Vector3(x, 0f, z), yaw);
            enemy.patrol = new Transform[0];
            return enemy;
        }

        static void Fell(TargetDummy dummy) =>
            Bone(dummy, "Brust").TakeHit(new HitInfo { Point = dummy.chest.position, Normal = Vector3.back, Direction = Vector3.forward, Damage = 1000f, ImpactFactor = 1f });

        IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
            Assert.IsTrue(done(), what);
        }

        IEnumerator HoldF(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) { Player.interaction.SetInput(true); yield return null; }
            Player.interaction.SetInput(false);
            yield return null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Door DoorNear(float x, float z) => Object.FindObjectsByType<Door>().OrderBy(d => (Flat(d.leaf.GetComponentInChildren<Renderer>().bounds.center) - new Vector3(x, 0f, z)).magnitude).First();

        Door FoundDoor()
        {
            Player.interaction.SetInput(false);
            return Player.interaction.Door;
        }

        [UnityTest]
        public IEnumerator Haus_ist_vollstaendig_und_ueberall_erreichbar()
        {
            Assert.That(Mission.enemies.Length, Is.InRange(8, 12));
            Assert.AreEqual(2, Mission.hostages.Length);
            var start = new Vector3(0f, 0f, 1f);
            var path = new NavMeshPath();
            var wrong = new System.Collections.Generic.List<string>();
            foreach (var enemy in Mission.enemies)
            {
                if (!enemy.agent.isOnNavMesh) wrong.Add(enemy.name + " steht nicht auf dem Wegenetz");
                foreach (var spot in enemy.places.Concat(enemy.patrol).Concat(enemy.covers))
                    if (!NavMesh.SamplePosition(spot.position, out var hit, 0.2f, NavMesh.AllAreas)) wrong.Add($"{enemy.name} {spot.name} {spot.position} verstellt");
                    else if (!NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) wrong.Add($"{enemy.name} {spot.name} {spot.position} unerreichbar");
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spieler_laeuft_vom_Garten_zu_beiden_Geiseln()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            // Der Test läuft stur geradeaus und wiche offenen Türflügeln nicht aus.
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            var path = new NavMeshPath();
            foreach (var hostage in Mission.hostages)
            {
                var from = Player.transform.position;
                if (from.z < 0f) from = new Vector3(0f, 0f, 0.6f);
                NavMesh.SamplePosition(from, out var a, 1f, NavMesh.AllAreas);
                NavMesh.SamplePosition(hostage.transform.position + hostage.transform.forward * 0.9f, out var b, 1f, NavMesh.AllAreas);
                Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path));
                foreach (var corner in path.corners)
                {
                    float end = Time.time + 8f;
                    while (Flat(corner - Player.transform.position).magnitude > 0.18f)
                    {
                        Assert.Less(Time.time, end, $"Hängt bei {Player.transform.position} auf dem Weg nach {corner}");
                        Look.LookAt(new Vector3(corner.x, Look.cam.transform.position.y, corner.z));
                        Player.motor.SetInput(Vector2.up * 0.8f, false, false, false);
                        yield return null;
                    }
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
                yield return new WaitForSeconds(0.3f);
                Look.LookAt(hostage.dummy.head.position);
                yield return HoldF(Hostage.UntieTime + 0.25f);
                Assert.IsTrue(hostage.Free, "befreit");
            }
            Assert.AreEqual(2, Mission.HostagesFree);
        }

        [UnityTest]
        public IEnumerator Gegner_schiesst_erst_nach_der_Reaktionszeit_und_man_erholt_sich()
        {
            var enemy = Only("Wohnzimmer 1", -5.8f, 6.4f, 180f);
            Feel.enemyAccuracy = 1f;
            Feel.healthDelay = 0.5f;
            Feel.healthTime = 1f;
            Stand(-6f, 1.4f, new Vector3(-5.8f, 1.4f, 6.4f));
            float at = Time.time;
            yield return Until(() => enemy.Mood == Mood.Kampf, 3f, "Gegner bemerkt den Spieler");
            float noticed = Time.time;
            Assert.Greater(noticed - at, 0.15f, "nicht sofort");
            Assert.AreEqual(0, enemy.ShotsFired);
            yield return Until(() => enemy.ShotsFired > 0, 4f, "Gegner schießt");
            Assert.GreaterOrEqual(Time.time - noticed, Feel.enemyReactionTime - 0.02f);
            yield return Until(() => Health.Value < 1f, 4f, "Treffer kommen an");
            yield return null;
            Assert.Greater(Game.I.hud.ThreatArcs, 0, "Richtung wird angezeigt");
            Assert.Greater(Health.Value, 0.5f, "Eine Salve ist nicht tödlich");
            enemy.gameObject.SetActive(false);
            yield return Until(() => Health.Value >= 1f, 3f, "Gesundheit kommt zurück");
        }

        [UnityTest]
        public IEnumerator Gegner_sucht_Deckung_und_kommt_wieder_hervor()
        {
            var enemy = Only("Büro 1", 2.4f, 12.4f, 160f);
            Feel.enemyDamage = 0f;
            Stand(5.2f, 9.9f, new Vector3(2.4f, 1.4f, 12.4f));
            yield return Until(() => enemy.Cover != null, 25f, "geht in Deckung");
            var cover = enemy.Cover;
            yield return Until(() => enemy.body.Hiding, 5f, "duckt sich");
            Assert.Less(Flat(enemy.transform.position - cover.position).magnitude, 0.5f);
            int shots = enemy.ShotsFired;
            yield return Until(() => enemy.ShotsFired > shots, 14f, "greift wieder an");
        }

        [UnityTest]
        public IEnumerator Geschlossene_Tuer_verbirgt_und_Laerm_macht_aufmerksam()
        {
            var enemy = Only("Wohnzimmer 1", -5f, 1.9f, 90f);
            Stand(0.2f, 2.4f, new Vector3(-1.6f, 1.4f, 2.4f));
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(enemy.Sees);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood);
            // Kurz tippen öffnet leise
            var door = DoorNear(-1.6f, 2.4f);
            Assert.AreSame(door, FoundDoor());
            yield return HoldF(0.05f);
            Assert.IsTrue(door.Open);
            Assert.IsFalse(door.Breached);
            yield return Until(() => enemy.Sees, 2.5f, "Durch die offene Tür sieht er");

            enemy = Only("Wohnzimmer 2", -2.4f, 6.2f, 270f);
            Stand(0.8f, 1f, new Vector3(1.6f, 1.4f, 1.9f));
            yield return new WaitForSeconds(0.1f);
            int shots = Mission.Shots;
            Assert.AreEqual(Mood.Ruhig, enemy.Mood);
            Weapon.SetTrigger(false, true);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(Mood.Aufmerksam, enemy.Mood, "Der Schuss war zu hören");
            Assert.AreEqual(shots + 1, Mission.Shots);
        }

        [UnityTest]
        public IEnumerator Eintreten_sprengt_die_Tuer_auf()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(0f, -1.1f, new Vector3(0f, 1.4f, 0f));
            yield return null;
            var door = DoorNear(0f, 0f);
            Assert.AreSame(door, FoundDoor());
            Assert.AreEqual("Tür öffnen, halten: eintreten", Player.interaction.Hint);
            yield return HoldF(0.45f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(door.Breached);
            Assert.Greater(Mathf.Abs(door.Angle), 60f);
        }

        [UnityTest]
        public IEnumerator Schild_haelt_Kugeln_von_vorn_auf()
        {
            Arsenal.Loadout.special = SpecialKind.Schild;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(3);
            yield return new WaitForSeconds(Feel.swapTime + 0.3f);
            Assert.AreSame(Arsenal.shield, Arsenal.Current);
            Look.LookAt(new Vector3(0f, 1.6f, 0f));
            yield return null;
            Assert.IsTrue(Health.Shielded(Vector3.back));
            Assert.IsFalse(Health.Shielded(Vector3.forward), "Von hinten schützt er nicht");
        }

        [UnityTest]
        public IEnumerator Einsatz_endet_mit_Auswertung_und_startet_sofort_neu()
        {
            Assert.AreEqual(Outcome.Offen, Mission.Outcome);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, Mission.EnemiesLeft);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "Erst die Geiseln");
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSecondsRealtime(2.2f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
            Assert.IsTrue(Game.I.hud.ResultOpen);
            Assert.IsNotEmpty(Game.I.hud.Rank);

            float at = Time.realtimeSinceStartup;
            Player.StartOver();
            yield return null;
            yield return null;
            Debug.Log($"Neustart in {Time.realtimeSinceStartup - at:0.00} s");
            Assert.Less(Time.realtimeSinceStartup - at, 2.5f);
            Assert.AreEqual(Game.HouseScene, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Game.I.hud.MenuOpen, "Kein Menü nach dem Neustart");
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.AreEqual(Mission.enemies.Length, Mission.EnemiesLeft);
        }

        [UnityTest]
        public IEnumerator Niederlage_und_getroffene_Geisel_werden_ruhig_ausgewertet()
        {
            Fell(Mission.hostages[0].dummy);
            yield return null;
            Assert.AreEqual(1, Mission.HostagesLost);
            for (int i = 0; i < 12; i++) Health.Hit(Vector3.zero, 20f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(Health.Down);
            Assert.AreEqual(Outcome.Abgebrochen, Mission.Outcome);
            Assert.IsTrue(Game.I.hud.ResultOpen);
            Assert.IsTrue(Mission.Quiet);
        }

        [UnityTest]
        public IEnumerator Bild_bleibt_fluessig()
        {
            // Mitten im Haus mit offenen Türen, dazu ein Gefecht
            Feel.enemyDamage = 0f;
            foreach (var door in Object.FindObjectsByType<Door>()) door.Use(Vector3.forward);
            Stand(0f, 1.2f, new Vector3(0f, 1.5f, 8f));
            yield return new WaitForSeconds(1f);
            var times = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 240; i++) { yield return null; times.Add(Time.unscaledDeltaTime * 1000f); }
            times.Sort();
            Debug.Log($"Bildzeit im Haus: Mitte {times[120]:0.0} ms, 95 % unter {times[228]:0.0} ms");
            Assert.Less(times[120], 16.6f);
        }
    }
}
