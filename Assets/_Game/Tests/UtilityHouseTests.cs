using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Rauch, Sprengladung und Türkamera im Einsatz mit echten Gegnern.</summary>
    [Category("Geraet2")]
    public sealed class UtilityHouseTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Im_Rauch_verliert_der_Gegner_den_Spieler_und_sucht_nicht_durch_ihn_hindurch()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 0f);
            Stand(-5.6f, 6.4f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf && enemy.Sees, 4f, "Gefecht");
            Object.Instantiate(Arsenal.grenades.smokePrefab.cloud, new Vector3(-5.6f, 0.1f, 4.6f), Quaternion.identity).Begin(null);
            yield return Until(() => !enemy.Sees, 4f, "sieht nichts mehr");
            float lost = Time.time;
            yield return new WaitForSeconds(1.5f);
            int fired = enemy.ShotsFired;
            Debug.Log($"Rauch: Gegner nach 1,5 s {enemy.Mood}, Sicht {enemy.Sees}");
            yield return Until(() => enemy.Mood != Mood.Kampf, 6f, "gibt das Gefecht auf");
            Debug.Log($"Rauch: Gefecht nach {Time.time - lost:0.0} s vorbei, noch {enemy.ShotsFired - fired} Schüsse");
            Assert.IsFalse(Sight.Clear(enemy.Head, Look.cam.transform.position));
        }

        [UnityTest]
        public IEnumerator Gesprengte_Wand_oeffnet_den_Weg_fuer_Gegner()
        {
            Feel.enemyDamage = 0f;
            int tried = 0;
            foreach (var wall in Object.FindObjectsByType<PerforatedPanel>().Where(p => p.GetComponentInParent<Door>() == null && p.size.x > 1.6f && p.size.z < 0.2f && p.transform.position.y < 3f && p.Passable(p.transform.position)))
            {
                var way = wall.transform.forward;
                var foot = wall.transform.position + Vector3.down * wall.size.y * 0.5f;
                if (!NavMesh.SamplePosition(foot - way * 0.7f, out var a, 0.35f, NavMesh.AllAreas) || !NavMesh.SamplePosition(foot + way * 0.7f, out var b, 0.35f, NavMesh.AllAreas)) continue;
                var path = new NavMeshPath();
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                float before = Length(path);
                if (before < 3f) continue;
                wall.OpenPassage(wall.transform.position, way);
                yield return null;
                yield return null;
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                Debug.Log($"Durchgang {wall.name} {wall.transform.position}: Weg vorher {before:0.0} m, jetzt {Length(path):0.0} m");
                Assert.Less(Length(path), 2.6f, "das Wegenetz führt hindurch");
                Assert.IsTrue(Sight.Open(foot - way + Vector3.up * 1.4f, foot + way + Vector3.up * 1.4f), "man sieht hindurch");

                var enemy = Mission.enemies.First();
                foreach (var other in Mission.enemies) other.gameObject.SetActive(other == enemy);
                enemy.Post(a.position, 0f);
                enemy.enabled = false;
                enemy.agent.isStopped = false;
                enemy.agent.speed = 2.5f;
                Assert.IsTrue(enemy.agent.SetDestination(b.position));
                yield return Until(() => Vector3.Dot(enemy.transform.position - foot, way) > 0.4f, 5f, "Gegner geht durch das Loch");

                wall.Repair();
                yield return null;
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                Assert.Greater(Length(path), 2.9f, "geflickt ist der Weg wieder zu");
                if (++tried == 1) break;
            }
            Assert.AreEqual(1, tried, "keine passende Wand gefunden");
        }

        static float Length(NavMeshPath path)
        {
            if (path.status != NavMeshPathStatus.PathComplete) return 1000f;
            float sum = 0f;
            for (int i = 1; i < path.corners.Length; i++) sum += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return sum;
        }

        [UnityTest]
        public IEnumerator Ladung_an_der_Tuer_erschreckt_die_Geisel_nur()
        {
            Feel.enemyDamage = 0f;
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            var door = Object.FindObjectsByType<Door>().First(d => !d.Open && d.transform.position.z > 1f && d.transform.position.y < 2.5f);
            var frame = door.transform.parent;
            Arsenal.Loadout.special = SpecialKind.Sprengladung;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            var from = frame.position - frame.forward * 1.05f;
            Stand(from.x, from.z, frame.position + Vector3.up * 1.3f, frame.position.y);
            yield return new WaitForSeconds(0.7f);
            var hostage = Mission.hostages[0];
            hostage.dummy.transform.position = frame.position + frame.forward * 1.1f;
            Physics.SyncTransforms();
            float end = Time.time + 2.5f;
            while (Arsenal.charge.Placed == null && Time.time < end) { Arsenal.charge.SetTrigger(true, false); yield return null; }
            Arsenal.charge.SetTrigger(false, false);
            Assert.IsNotNull(Arsenal.charge.Placed);
            Arsenal.charge.Placed.Ignite(0.05f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(door.Breached);
            Assert.IsTrue(hostage.dummy.Alive);
            Assert.IsFalse(hostage.dummy.Floored);
            Assert.AreEqual(0, Mission.HostagesLost);
        }

        [UnityTest]
        public IEnumerator Gesprengte_Tuer_wirft_den_Gegner_dahinter_um_und_er_steht_wieder_auf()
        {
            Feel.enemyDamage = 0f;
            var frame = DoorNear(0f, 0f).transform.parent;
            var inward = Mathf.Sign(Vector3.Dot(frame.forward, Vector3.forward)) * frame.forward;
            var enemy = Mission.enemies.First();
            foreach (var other in Mission.enemies) other.gameObject.SetActive(other == enemy);
            Assert.IsTrue(NavMesh.SamplePosition(frame.position + inward * 1.6f, out var ground, 1f, NavMesh.AllAreas));
            enemy.Post(ground.position, Quaternion.LookRotation(-inward).eulerAngles.y);
            enemy.patrol = new Transform[0];
            Arsenal.Loadout.special = SpecialKind.Sprengladung;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            var from = frame.position - inward * 1.1f;
            Stand(from.x, from.z, frame.position + Vector3.up * 1.3f, frame.position.y);
            yield return new WaitForSeconds(0.7f);
            float end = Time.time + 2.5f;
            while (Arsenal.charge.Placed == null && Time.time < end) { Arsenal.charge.SetTrigger(true, false); yield return null; }
            Arsenal.charge.SetTrigger(false, false);
            Arsenal.charge.Placed.Ignite(0.05f);
            yield return Until(() => enemy.dummy.Floored, 1.5f, "liegt");
            Assert.IsTrue(enemy.Alive);
            int fired = enemy.ShotsFired;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(fired, enemy.ShotsFired, "schießt nicht im Liegen");
            yield return Until(() => !enemy.dummy.Stunned, 6f, "erholt sich");
            Assert.IsTrue(enemy.Alive);
            Assert.Greater(enemy.dummy.head.position.y - ground.position.y, 1.1f, "steht wieder");
        }

        [UnityTest]
        public IEnumerator Tuerkamera_bleibt_unbemerkt()
        {
            var door = DoorNear(0f, 0f);
            var frame = door.transform.parent;
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            var peek = Player.interaction.doorCamera;
            var inward = Mathf.Sign(Vector3.Dot(frame.forward, Vector3.forward)) * frame.forward;
            var enemy = Mission.enemies.First();
            enemy.gameObject.SetActive(true);
            var spot = frame.position + inward * 2.6f;
            Assert.IsTrue(NavMesh.SamplePosition(spot, out var ground, 1f, NavMesh.AllAreas));
            enemy.Post(ground.position, Quaternion.LookRotation(-inward).eulerAngles.y);
            enemy.patrol = new Transform[0];
            var from = frame.position - inward * 1.2f;
            Stand(from.x, from.z, frame.position + Vector3.up * 1.1f, frame.position.y);
            Player.interaction.SetInput(false);
            yield return null;
            yield return null;
            float end = Time.time + 4f;
            while (Time.time < end) { peek.Drive(true, Vector2.zero); yield return null; }
            Assert.IsTrue(DoorCamera.Showing, "Kamera ist durch");
            Assert.Greater(DoorCamera.Reached, 0.95f);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood);
            Assert.Less(enemy.Awareness, 0.05f);
        }
    }
}
