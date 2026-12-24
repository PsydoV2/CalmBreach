using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Buero")]
    public sealed class OfficeTests : MissionFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.OfficeScene;

        static EvidenceGoal Goal => Object.FindAnyObjectByType<EvidenceGoal>();

        /// <summary>Die bodentiefe Innenscheibe, die dem Punkt am nächsten steht.</summary>
        static GlassWall Pane(float x, float z, float floor = 0f) =>
            Object.FindObjectsByType<GlassWall>().Where(g => g.barrier != null && Mathf.Abs(g.transform.position.y - floor - 1.3f) < 0.5f).OrderBy(g => Flat(g.transform.position - new Vector3(x, 0f, z)).magnitude).First();

        static void Break(GlassWall pane) =>
            pane.GetComponent<Breakable>().TakeHit(new HitInfo { Point = pane.transform.position, Normal = -pane.transform.forward, Direction = pane.transform.forward, Damage = 40f, ImpactFactor = 1f });

        static void Clear()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator Buero_ist_vollstaendig_und_ueberall_erreichbar()
        {
            Assert.AreEqual(19, Mission.enemies.Length);
            Assert.AreEqual(3, Mission.hostages.Length);
            Assert.AreEqual(7, Mission.hostageSpots.Length);
            Assert.AreEqual(8, Mission.enemies.Count(e => e.transform.position.y > 2.5f), "beide Etagen besetzt");
            Assert.AreEqual(3, Mission.hostages.Select(h => Mission.hostageSpots.Single(s => Vector3.Distance(s.position, h.transform.position) < 0.1f)).Distinct().Count(), "jede Geisel hat ihr eigenes Versteck");
            CollectionAssert.AreEqual(new[] { "Beweise sichern", "Zielperson festnehmen" }, Mission.info.goals);
            AllReachable();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keine_Tuer_ist_verstellt()
        {
            var wrong = new List<string>();
            var path = new NavMeshPath();
            foreach (var door in Object.FindObjectsByType<Door>())
            {
                var leaf = door.leaf.GetComponentInChildren<Renderer>().bounds;
                var across = leaf.size.x < leaf.size.z ? Vector3.right : Vector3.forward;
                var middle = new Vector3(leaf.center.x, leaf.min.y > 2f ? Up : 0f, leaf.center.z);
                // Draußen gibt es kein Wegenetz.
                if (middle.z < 0.3f || middle.z > 17.7f || Mathf.Abs(middle.x) > 13.7f) continue;
                if (!NavMesh.SamplePosition(middle - across * 0.7f, out var a, 0.3f, NavMesh.AllAreas) || !NavMesh.SamplePosition(middle + across * 0.7f, out var b, 0.3f, NavMesh.AllAreas)
                    || NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas)) wrong.Add($"{middle}");
            }
            Assert.IsEmpty(wrong, string.Join(" ", wrong));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spieler_steigt_beide_Treppen_ohne_zu_haken()
        {
            Clear();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
            yield return WalkTo(new Vector3(1f, Up, 9f));
            yield return WalkTo(new Vector3(-9f, Up, 8f));
            yield return WalkTo(new Vector3(11.8f, Up, 10.5f));
            yield return WalkTo(new Vector3(12.4f, 0f, 10f));
            yield return WalkTo(new Vector3(6f, 0f, 8.2f));
        }

        [UnityTest]
        public IEnumerator Einsatz_endet_erst_mit_Beweisen_und_festgenommener_Zielperson()
        {
            var target = Object.FindAnyObjectByType<ArrestTarget>();
            Assert.IsTrue(target.person.evasive);
            Assert.AreEqual(new[] { "Beweise", "Zielperson" }, Mission.Objectives.Select(o => o.Label).ToArray());
            foreach (var enemy in Mission.enemies) if (enemy != target.person) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            target.person.Surrender();
            yield return new WaitForSeconds(0.3f);
            target.person.Arrest();
            Assert.IsTrue(target.Done);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "die Beweise fehlen noch");
            foreach (var piece in Object.FindObjectsByType<Evidence>()) piece.Use(2f);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
            Assert.IsTrue(Game.I.hud.ResultOpen);
            Assert.AreEqual(1, Mission.Arrests);
        }

        [UnityTest]
        public IEnumerator Schuss_zerspringt_die_Glaswand_und_man_geht_hindurch()
        {
            Clear();
            var pane = Pane(-4f, 6.3f);
            var at = pane.transform.position;
            var before = new Vector3(-2.4f, 0f, at.z);
            var behind = new Vector3(-4.6f, 0f, at.z);
            Assert.IsTrue(NavMesh.Raycast(before, behind, out _, NavMesh.AllAreas), "heile Scheibe sperrt den Weg");
            Assert.IsTrue(Physics.Linecast(before + Vector3.up, behind + Vector3.up, 1));

            Stand(-2.4f, at.z, at);
            yield return null;
            Weapon.SetTrigger(false, true);
            yield return null;
            Assert.IsTrue(pane.Broken, "ein Schuss genügt");
            Assert.Greater(pane.shower.particleCount, 100, "viele Scherben");
            Assert.IsTrue(pane.teeth.activeSelf);
            Assert.AreEqual(0, Object.FindObjectsByType<Rigidbody>().Count(b => b.name.Contains("Scherbe")), "keine Starrkörper");
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(pane.litter.activeSelf, "Scherben am Boden");
            Assert.IsFalse(NavMesh.Raycast(before, behind, out _, NavMesh.AllAreas), "der Weg ist frei");

            Player.motor.enabled = true;
            float end = Time.time + 4f;
            while (Player.transform.position.x > -4.6f && Time.time < end)
            {
                Look.LookAt(new Vector3(-9f, 1.6f, at.z));
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Assert.Less(Player.transform.position.x, -4.5f, "steht im Großraum");
        }

        [UnityTest]
        public IEnumerator Gegner_nimmt_den_Weg_durch_die_zersprungene_Wand()
        {
            var enemy = Only("Serverraum", 2.5f, 12.2f, 180f);
            enemy.enabled = false;
            var pane = Pane(2.4f, 11f);
            var goal = new Vector3(2.5f, 0f, 9.9f);
            var path = new NavMeshPath();
            float Length()
            {
                NavMesh.CalculatePath(enemy.transform.position, goal, NavMesh.AllAreas, path);
                float sum = 0f;
                for (int i = 1; i < path.corners.Length; i++) sum += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                return sum;
            }
            float around = Length();
            Break(pane);
            yield return new WaitForSeconds(0.5f);
            float through = Length();
            Debug.Log($"Büro: außen herum {around:0.0} m, hindurch {through:0.0} m");
            Assert.Less(through, around - 3f);
            Assert.Less(through, 5f);
        }

        [UnityTest]
        public IEnumerator Durch_Innenglas_sieht_auch_ein_Ahnungsloser_durch_Fenster_nur_nah()
        {
            var pane = Pane(-4f, 6.3f).transform.position + Vector3.up * 0.45f;
            Assert.IsTrue(Sight.Clear(pane + Vector3.left, pane + Vector3.right, false), "Glaswand");
            Assert.IsFalse(Sight.Reachable(pane + Vector3.left, pane + Vector3.right), "greifen kann man nicht hindurch");
            var window = new Vector3(2.3f, 1.6f, 0f);
            Assert.IsTrue(Sight.Clear(window + Vector3.back, window + Vector3.forward * 0.6f));
            Assert.IsFalse(Sight.Clear(window + Vector3.back, window + Vector3.forward * 0.6f, false), "Fenster spiegelt");

            Feel.enemyDamage = 0f;
            var enemy = Only("Großraum 1", -13f, 4.7f, 90f);
            Stand(0.4f, 5.4f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf, 6f, "über zwölf Meter durch die Glaswand gesehen");
        }

        [UnityTest]
        public IEnumerator Heiles_Glas_daempft_den_Schall_offenes_nicht()
        {
            var enemy = Only("Serverraum", 2.4f, 12.3f, 90f);
            Stand(0f, -40f, Vector3.back * 60f);
            yield return null;
            var pane = Pane(2.4f, 11f);
            var noise = new Vector3(2.3f, 1.3f, 9.6f);
            float range = Vector3.Distance(noise, enemy.Head) * 1.15f;
            Mission.Noise(noise, range);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood, "hinter Glas nicht gehört");
            pane.GetComponent<Breakable>().enabled = false;
            pane.gameObject.SetActive(false);
            Physics.SyncTransforms();
            Mission.Noise(noise, range);
            yield return Until(() => enemy.Mood != Mood.Ruhig, 1.5f, "ohne Glas gehört");
        }

        [UnityTest]
        public IEnumerator Beweise_liegen_jedes_Mal_anders_und_man_kommt_an_alle_heran()
        {
            Clear();
            var goal = Goal;
            Assert.AreEqual(3, goal.items.Length);
            Assert.AreEqual(9, goal.spots.Length);
            var seen = new HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                goal.Scatter();
                Assert.AreEqual(3, goal.items.Select(e => goal.spots.Single(s => (s.position - e.transform.position).sqrMagnitude < 0.001f)).Distinct().Count());
                seen.Add(string.Join("|", goal.items.Select(e => e.transform.position.ToString())));
            }
            Assert.Greater(seen.Count, 6);

            var wrong = new List<string>();
            var item = goal.items[0];
            goal.items[1].transform.position = goal.items[2].transform.position = Vector3.down * 20f;
            var path = new NavMeshPath();
            foreach (var spot in goal.spots)
            {
                item.transform.SetPositionAndRotation(spot.position, spot.rotation);
                float floor = spot.position.y > Up ? Up : 0f;
                bool found = false;
                for (float r = 0.5f; r < 1.7f && !found; r += 0.15f)
                    for (int a = 0; a < 360 && !found; a += 30)
                    {
                        var at = Flat(spot.position) + Vector3.up * floor + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                        if (!NavMesh.SamplePosition(at, out var hit, 0.12f, NavMesh.AllAreas) || !NavMesh.CalculatePath(new Vector3(0f, 0f, 1f), hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                        Stand(hit.position.x, hit.position.z, item.UsePoint, floor);
                        yield return null;
                        Look.LookAt(item.UsePoint);
                        Player.interaction.SetInput(false);
                        found = Player.interaction.Hint == item.UseHint;
                    }
                if (!found) wrong.Add(spot.name);
            }
            Assert.IsEmpty(wrong, string.Join(", ", wrong));
        }

        [UnityTest]
        public IEnumerator Beweis_sichern_dauert_einen_Moment_und_zaehlt()
        {
            Clear();
            var goal = Goal;
            var item = goal.items[0];
            var spot = goal.spots.Single(s => s.name == "Besprechung 1");
            foreach (var other in goal.items) other.transform.position = Vector3.down * 20f;
            item.transform.SetPositionAndRotation(spot.position, spot.rotation);
            Assert.AreEqual("Beweise", goal.Label);
            Assert.AreEqual("0/3", goal.Status);
            Stand(spot.position.x + 1.1f, spot.position.z + 0.2f, item.UsePoint);
            yield return null;
            Look.LookAt(item.UsePoint);
            yield return HoldF(0.4f);
            Assert.IsFalse(item.Taken, "loslassen bricht ab");
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0f, item.Progress, 0.01f);
            yield return HoldF(Evidence.TakeTime + 0.2f);
            Assert.IsTrue(item.Taken);
            Assert.AreEqual("1/3", goal.Status);
            Assert.IsFalse(goal.Done);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(item.gameObject.activeSelf, "eingesteckt");
        }

        [UnityTest]
        public IEnumerator Nachts_leuchten_nur_noch_die_Serverschraenke()
        {
            var sky = Object.FindAnyObjectByType<Sky>();
            sky.Apply(Daytime.Nacht, Weather.Klar);
            yield return null;
            var lit = Object.FindObjectsByType<Light>().Where(l => l.enabled && l.type == LightType.Point && l.gameObject.activeInHierarchy && l.transform.position.y < 6f && l.transform.position.z > 0f && l.transform.position.z < 18f).ToArray();
            Assert.IsNotEmpty(lit);
            foreach (var light in lit) Assert.IsTrue(Mathf.Abs(light.transform.position.x) < 4f && light.transform.position.z > 11f && light.transform.position.y < 3f, $"{light.name} {light.transform.position}");
        }

        [UnityTest]
        public IEnumerator Bild_bleibt_fluessig_auch_wenn_Glas_zerspringt()
        {
            Feel.enemyDamage = 0f;
            foreach (var door in Object.FindObjectsByType<Door>()) door.Use(Vector3.forward);
            foreach (var (x, z, toX, toZ, floor) in new[] { (0f, 0.8f, 0f, 9f, 0f), (13.5f, 8.2f, -14f, 6f, 0f), (3f, 9f, -14f, 3f, Up), (-13.4f, 4.6f, 14f, 5f, 0f), (17f, -12.5f, 0f, 5f, 0f) })
            {
                Stand(x, z, new Vector3(toX, floor + 1.4f, toZ), floor);
                yield return new WaitForSeconds(0.7f);
                yield return Measure($"bei {x} {z} Etage {(floor > 0f ? 1 : 0)}", null);
            }
            Stand(0.5f, 5f, new Vector3(4f, 1.3f, 4f));
            yield return new WaitForSeconds(0.5f);
            var panes = new Queue<GlassWall>(Object.FindObjectsByType<GlassWall>().Where(g => g.barrier != null && g.transform.position.y < 2f).OrderBy(g => Vector3.Distance(g.transform.position, new Vector3(4f, 1.3f, 4f))).Take(8));
            yield return Measure("während acht Scheiben zerspringen", () => { if (panes.Count > 0) Break(panes.Dequeue()); });
        }

        IEnumerator Measure(string what, System.Action every)
        {
            var times = new List<float>();
            for (int i = 0; i < 200; i++)
            {
                if (i % 20 == 0) every?.Invoke();
                yield return null;
                times.Add(Time.unscaledDeltaTime * 1000f);
            }
            float worst = times.Max();
            times.Sort();
            Debug.Log($"Bildzeit im Büro {what}: Mitte {times[100]:0.0} ms, 95 % unter {times[190]:0.0} ms, längstes {worst:0.0} ms");
            Assert.Less(times[100], 16.6f);
        }
    }
}
