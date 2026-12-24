using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Handgriffe für Tests in einem Einsatz.</summary>
    public abstract class MissionFixture : RangeFixture
    {
        protected static Mission Mission => Game.I.mission;
        protected static GameFeelConfig Feel => Game.I.feel;
        protected PlayerHealth Health => Player.health;

        /// <summary>Gegner haben starke Nerven und geben nicht zufällig mitten im Test auf.</summary>
        protected virtual bool StrongNerves => true;

        /// <summary>Geiselnahmen gibt es nur in Tests, die sie wollen.</summary>
        [UnitySetUp]
        public IEnumerator NoThreat()
        {
            if (Game.I.mission == null) yield break;
            Mission.ThreatDice = 1f;
            if (StrongNerves) foreach (var enemy in Mission.enemies) enemy.Nerve = 5f;
        }

        protected void Stand(float x, float z, Vector3 lookAt, float floor = 0f)
        {
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(x, floor + 0.05f, z);
            Physics.SyncTransforms();
            Look.LookAt(lookAt);
        }

        /// <summary>Lässt nur einen Gegner im Haus und stellt ihn an einen festen Ort.</summary>
        protected static Enemy Only(string room, float x, float z, float yaw, float floor = 0f)
        {
            foreach (var other in Mission.enemies) other.gameObject.SetActive(other.name == "Gegner " + room);
            var enemy = Mission.enemies.First(e => e.name == "Gegner " + room);
            enemy.Post(new Vector3(x, floor, z), yaw);
            enemy.patrol = new Transform[0];
            return enemy;
        }

        protected static void Fell(TargetDummy dummy, Vector3? push = null) =>
            Bone(dummy, "Brust").TakeHit(new HitInfo { Point = dummy.chest.position, Normal = Vector3.back, Direction = push ?? Vector3.forward, Damage = 1000f, ImpactFactor = 1f });

        protected IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
            Assert.IsTrue(done(), what);
        }

        protected IEnumerator HoldF(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) { Player.interaction.SetInput(true); yield return null; }
            Player.interaction.SetInput(false);
            yield return null;
        }

        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        protected static Door DoorNear(float x, float z) => Object.FindObjectsByType<Door>().OrderBy(d => (Flat(d.leaf.GetComponentInChildren<Renderer>().bounds.center) - new Vector3(x, 0f, z)).magnitude).First();

        protected Door FoundDoor()
        {
            Player.interaction.SetInput(false);
            return Player.interaction.Door;
        }

        /// <summary>Jeder Posten und jedes Versteck muss frei und von der Haustür aus zu Fuß erreichbar sein.</summary>
        protected static void AllReachable()
        {
            var path = new NavMeshPath();
            var wrong = new List<string>();
            void Check(string what, Transform spot)
            {
                if (!NavMesh.SamplePosition(spot.position, out var hit, 0.2f, NavMesh.AllAreas)) wrong.Add($"{what} {spot.position} verstellt");
                else if (!NavMesh.CalculatePath(new Vector3(0f, 0f, 1f), hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) wrong.Add($"{what} {spot.position} unerreichbar");
            }
            foreach (var enemy in Mission.enemies)
            {
                if (!enemy.agent.isOnNavMesh) wrong.Add(enemy.name + " steht nicht auf dem Wegenetz");
                foreach (var spot in enemy.places.Concat(enemy.patrol).Concat(enemy.covers)) Check($"{enemy.name} {spot.name}", spot);
            }
            foreach (var spot in Mission.hostageSpots) Check(spot.parent.name + " " + spot.name, spot);
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }

        /// <summary>Läuft den Weg wirklich ab, stur von Ecke zu Ecke.</summary>
        protected IEnumerator WalkTo(Vector3 goal)
        {
            var from = Player.transform.position;
            if (from.z < 0f) from = new Vector3(0f, 0f, 0.6f);
            var path = new NavMeshPath();
            NavMesh.SamplePosition(from, out var a, 1f, NavMesh.AllAreas);
            NavMesh.SamplePosition(goal, out var b, 1f, NavMesh.AllAreas);
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path));
            foreach (var corner in path.corners)
            {
                float end = Time.time + 12f;
                while (Flat(corner - Player.transform.position).magnitude > 0.18f)
                {
                    Assert.Less(Time.time, end, $"Hängt bei {Player.transform.position} auf dem Weg nach {corner}");
                    Look.LookAt(new Vector3(corner.x, Look.cam.transform.position.y, corner.z));
                    Player.motor.SetInput(Vector2.up * 0.8f, false, false, false);
                    yield return null;
                }
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Assert.AreEqual(b.position.y, Player.transform.position.y, 0.3f, "richtige Etage");
            yield return new WaitForSeconds(0.3f);
        }
    }
}
