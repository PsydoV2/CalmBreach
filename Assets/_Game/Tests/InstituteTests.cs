using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    public abstract class InstituteFixture : MissionFixture
    {
        protected const float Up = 3f, Top = 6f;
        protected override string Scene => Game.InstituteScene;

        protected static float FloorOf(Vector3 point) => point.y > Top - 0.2f ? Top : point.y > Up - 0.2f ? Up : 0f;

        protected static void Empty()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
        }

        /// <summary>Sucht rund um den Punkt einen erreichbaren Platz, von dem aus er zu benutzen ist.</summary>
        protected IEnumerator Usable(Usable thing, Vector3 at, List<string> wrong, string name)
        {
            float floor = FloorOf(at);
            var path = new NavMeshPath();
            for (float r = 0.5f; r < 1.7f; r += 0.15f)
                for (int a = 0; a < 360; a += 30)
                {
                    var wish = Flat(at) + Vector3.up * floor + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(wish, out var hit, 0.12f, NavMesh.AllAreas) || !NavMesh.CalculatePath(new Vector3(0f, 0f, 1f), hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    Stand(hit.position.x, hit.position.z, thing.UsePoint, floor);
                    yield return null;
                    Look.LookAt(thing.UsePoint);
                    Player.interaction.SetInput(false);
                    if (Player.interaction.Hint == thing.UseHint) yield break;
                }
            wrong.Add(name);
        }
    }

    [Category("Institut")]
    public sealed class InstituteTests : InstituteFixture
    {
        [UnityTest]
        public IEnumerator Institut_ist_die_groesste_Karte_und_ueberall_erreichbar()
        {
            Assert.AreEqual(30, Mission.enemies.Length);
            Assert.AreEqual(5, Mission.hostages.Length);
            Assert.AreEqual(10, Mission.hostageSpots.Length);
            Assert.AreEqual(3, Mission.info.floors);
            Assert.AreEqual(4, Mission.enemies.Count(e => e.transform.position.y > Top - 0.5f), "auch ganz oben");
            Assert.AreEqual(12, Mission.enemies.Count(e => e.transform.position.y > 2.5f && e.transform.position.y < Top - 0.5f));
            Assert.AreEqual(5, Mission.hostages.Select(h => Mission.hostageSpots.Single(s => Vector3.Distance(s.position, h.transform.position) < 0.1f)).Distinct().Count(), "jede Geisel hat ihr eigenes Versteck");
            CollectionAssert.AreEqual(new[] { "Beweise sichern", "Zielperson festnehmen", "Bombe entschärfen" }, Mission.info.goals);
            Assert.AreEqual(3, Mission.Objectives.Length);
            foreach (var other in Resources.FindObjectsOfTypeAll<MissionInfo>().Where(i => i != Mission.info && i.rooms > 0))
            {
                Assert.Less(other.rooms, Mission.info.rooms, other.name);
                Assert.Less(other.enemies, Mission.info.enemies, other.name);
            }
            AllReachable();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keine_Tuer_ist_verstellt()
        {
            var wrong = new List<string>();
            foreach (var door in Object.FindObjectsByType<Door>())
            {
                var leaf = door.leaf.GetComponentInChildren<Renderer>().bounds;
                var across = leaf.size.x < leaf.size.z ? Vector3.right : Vector3.forward;
                var middle = new Vector3(leaf.center.x, FloorOf(leaf.min + Vector3.up * 0.1f), leaf.center.z);
                if (middle.z < 0.3f || middle.z > 27.7f || Mathf.Abs(middle.x) > 20.7f) continue;
                if (!NavMesh.SamplePosition(middle - across * 0.7f, out var a, 0.3f, NavMesh.AllAreas) || !NavMesh.SamplePosition(middle + across * 0.7f, out var b, 0.3f, NavMesh.AllAreas)
                    || NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas)) wrong.Add($"{middle}");
            }
            Assert.IsEmpty(wrong, string.Join(" ", wrong));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bombe_und_Beweise_sind_an_jedem_Platz_zu_erreichen()
        {
            Empty();
            var wrong = new List<string>();
            var goal = Object.FindAnyObjectByType<EvidenceGoal>();
            Assert.AreEqual(10, goal.spots.Length);
            foreach (var other in goal.items) other.transform.position = Vector3.down * 20f;
            var bomb = Object.FindAnyObjectByType<Bomb>();
            Assert.AreEqual(10, bomb.spots.Length);
            foreach (var spot in bomb.spots)
            {
                bomb.PlaceAt(spot);
                Physics.SyncTransforms();
                yield return Usable(bomb.fuse, spot.position, wrong, "Bombe " + spot.name);
            }
            bomb.transform.position = Vector3.down * 20f;
            foreach (var spot in goal.spots)
            {
                goal.items[0].transform.SetPositionAndRotation(spot.position, spot.rotation);
                yield return Usable(goal.items[0], spot.position, wrong, "Beweis " + spot.name);
            }
            Assert.IsEmpty(wrong, string.Join(", ", wrong));
        }

        [UnityTest]
        public IEnumerator Einsatz_endet_erst_mit_allen_drei_Zielen()
        {
            var target = Object.FindAnyObjectByType<ArrestTarget>();
            foreach (var enemy in Mission.enemies) if (enemy != target.person) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            target.person.Surrender();
            yield return new WaitForSeconds(0.3f);
            target.person.Arrest();
            foreach (var piece in Object.FindObjectsByType<Evidence>()) piece.Use(2f);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "die Bombe tickt noch");
            Object.FindAnyObjectByType<Bomb>().Defuse(Bomb.DefuseTime + 0.1f);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
        }

        [UnityTest]
        public IEnumerator Frist_ist_der_Groesse_angemessen()
        {
            var bomb = Object.FindAnyObjectByType<Bomb>();
            foreach (var level in new[] { Difficulty.Gelassen, Difficulty.Fordernd, Difficulty.Meisterlich })
            {
                float usual = Bomb.LimitOf(level);
                Arsenal.Loadout.difficulty = level;
                yield return null;
                if (Mission.Level != level) continue;
                Assert.AreEqual(usual > 0f ? usual + 240f : 0f, bomb.Limit, level.ToString());
            }
        }

        [UnityTest]
        public IEnumerator Strom_aus_verdunkelt_alle_drei_Etagen()
        {
            Empty();
            var sky = Mission.sky;
            int Lit(float low, float high) => Object.FindObjectsByType<Light>().Count(l => l.isActiveAndEnabled && l.type != LightType.Directional && l.transform.position.y > low && l.transform.position.y < high && l.transform.position.z > 0f);
            var before = new[] { Lit(0f, 2.9f), Lit(3f, 5.9f), Lit(6f, 9f) };
            sky.Apply(Daytime.Mitternacht, Weather.Klar);
            yield return null;
            for (int i = 0; i < 3; i++) Assert.That(Lit(i * 3f, i * 3f + 2.9f), Is.InRange(2, before[i] / 2), "um Mitternacht nur Notlichter, Etage " + i);
            sky.Apply(Daytime.Abend, Weather.Klar);
            var box = Object.FindAnyObjectByType<FuseBox>();
            Assert.Less(box.transform.position.x, -21f, "außen an der Westseite");
            var at = box.transform.position + box.transform.forward * 0.9f;
            Stand(at.x, at.z, box.UsePoint);
            yield return null;
            Look.LookAt(box.UsePoint);
            Player.interaction.SetInput(false);
            Assert.AreEqual(box.UseHint, Player.interaction.Hint);
            Mission.Switch(false);
            yield return new WaitForSeconds(1.5f);
            var after = new[] { Lit(0f, 2.9f), Lit(3f, 5.9f), Lit(6f, 9f) };
            Debug.Log($"Institut: Lichter je Etage {string.Join("/", before)}, ohne Strom {string.Join("/", after)}");
            for (int i = 0; i < 3; i++) Assert.Less(after[i], before[i] * 0.5f, "Etage " + i);
        }
    }

    [Category("Institut2")]
    public sealed class InstituteWalkTests : InstituteFixture
    {
        [UnityTest]
        public IEnumerator Alle_fuenf_Treppenlaeufe_und_der_Ring_sind_begehbar()
        {
            Empty();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            yield return WalkTo(new Vector3(0f, 0f, 11f));
            yield return WalkTo(new Vector3(1.5f, Up, 26.8f));
            yield return WalkTo(new Vector3(-18.4f, Up, 26.8f));
            yield return WalkTo(new Vector3(-18.4f, Top, 21f));
            yield return WalkTo(new Vector3(18.4f, Top, 21f));
            yield return WalkTo(new Vector3(18.4f, Up, 26.8f));
            yield return WalkTo(new Vector3(18.4f, 0f, 21f));
            yield return WalkTo(new Vector3(-18.4f, 0f, 21f));
            yield return WalkTo(new Vector3(-18.4f, Up, 26.8f));
        }

        [UnityTest]
        public IEnumerator Sechs_Eingaenge_fuehren_hinein()
        {
            Empty();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            foreach (var (way, from, to) in new[]
            {
                ("Haupteingang", new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1.6f)), ("Westflur", new Vector3(-22.6f, 0f, 9f), new Vector3(-19f, 0f, 9f)), ("Ostflur", new Vector3(22.6f, 0f, 9f), new Vector3(19f, 0f, 9f)),
                ("Werkstatt", new Vector3(22.6f, 0f, 12f), new Vector3(19.4f, 0f, 12f)), ("Treppe West", new Vector3(-17.6f, 0f, 29.6f), new Vector3(-17.6f, 0f, 26.6f)), ("Treppe Ost", new Vector3(17.6f, 0f, 29.6f), new Vector3(17.6f, 0f, 26.6f))
            })
            {
                Stand(from.x, from.z, to + Vector3.up * 1.6f);
                Player.motor.enabled = true;
                yield return new WaitForSeconds(0.2f);
                float end = Time.time + 7f;
                while (Flat(to - Player.transform.position).magnitude > 0.25f)
                {
                    Assert.Less(Time.time, end, $"{way}: hängt bei {Player.transform.position}");
                    Look.LookAt(new Vector3(to.x, Look.cam.transform.position.y, to.z));
                    Player.motor.SetInput(Vector2.up, false, false, false);
                    yield return null;
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
            }
        }

        [UnityTest]
        public IEnumerator Durch_den_Hof_sieht_man_von_Fluegel_zu_Fluegel()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Flur Süd", 3f, 9f, 0f);
            Stand(3f, 19f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf, 8f, "über den Hof gesehen");
        }

        [UnityTest]
        public IEnumerator Bild_bleibt_fluessig()
        {
            Feel.enemyDamage = 0f;
            foreach (var door in Object.FindObjectsByType<Door>()) door.Use(Vector3.forward);
            var slow = new List<string>();
            foreach (var (x, z, toX, toZ, floor) in new[] { (0f, 0.8f, 0f, 9f, 0f), (20f, 9f, -20f, 9f, 0f), (-20f, 19f, 20f, 19f, Up), (0f, 9f, 0f, 20f, Up), (20f, 19f, -20f, 19f, Top), (24f, -14f, -10f, 14f, 0f), (0f, -15.4f, 0f, 10f, 0f) })
            {
                Stand(x, z, new Vector3(toX, floor + 1.4f, toZ), floor);
                yield return new WaitForSeconds(0.6f);
                var times = new List<float>();
                for (int i = 0; i < 160; i++)
                {
                    yield return null;
                    times.Add(Time.unscaledDeltaTime * 1000f);
                }
                times.Sort();
                Debug.Log($"Bildzeit im Institut bei {x} {z} Höhe {floor}: Mitte {times[80]:0.0} ms, 95 % unter {times[152]:0.0} ms");
                if (times[80] > 16.6f) slow.Add($"{x} {z} {floor}: {times[80]:0.0} ms");
            }
            Assert.IsEmpty(slow, string.Join("; ", slow));
        }
    }

    [Category("Institut3")]
    public sealed class InstituteArrivalTests : InsertionFixture
    {
        [UnityTest]
        public IEnumerator Der_Heli_setzt_frei_ab_und_draussen_hat_man_seine_Ruhe()
        {
            yield return Arrive(Game.InstituteScene);
            var mission = Game.I.mission;
            Assert.IsTrue(mission.Arriving);
            var heli = mission.insertion.heli;
            float begun = Time.time;
            while (mission.Arriving && Time.time < begun + 10f)
            {
                Assert.IsFalse(Physics.CheckSphere(heli.transform.position, 4.5f, 1, QueryTriggerInteraction.Ignore) && heli.transform.position.y < 12f, "Heli berührt etwas");
                yield return null;
            }
            for (float end = Time.time + 12f; Time.time < end;)
            {
                yield return null;
                var awake = mission.enemies.FirstOrDefault(e => e.Mood != Mood.Ruhig);
                Assert.IsNull(awake, awake == null ? "" : $"{awake.name} bemerkt den Landeplatz");
            }
        }
    }
}
