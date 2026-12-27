using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Nichts hängt in der Luft: Einschüsse und Blut liegen auf sichtbaren Flächen, Tote auf dem Boden.</summary>
    public abstract class FloatFixture : RoleFixture
    {
        protected const int World = Layers.ShotMask & ~(1 << Layers.Target) & ~(1 << Seen);
        protected const int Seen = 31;

        /// <summary>Was man sieht, als genaue Kollision auf einer eigenen Ebene.</summary>
        protected static List<GameObject> Trace()
        {
            var made = new List<GameObject>();
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent<MeshRenderer>(out var look) || !look.enabled || !filter.sharedMesh.isReadable) continue;
                if (filter.GetComponentInParent<TargetDummy>() != null || filter.GetComponentInParent<FxDirector>() != null || filter.GetComponentInParent<PlayerController>() != null) continue;
                if (filter.name == "Schwebstaub") continue; // schwebt in der Luft, das ist keine Fläche
                var copy = new GameObject(filter.name) { layer = Seen };
                copy.transform.SetParent(filter.transform, false);
                copy.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                made.Add(copy);
            }
            Physics.SyncTransforms();
            return made;
        }

        protected static bool Visible(Vector3 point, Vector3 normal, float slack = 0.03f) =>
            Physics.Raycast(point + normal * 0.06f, -normal, 0.06f + slack, 1 << Seen, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(point, slack, 1 << Seen, QueryTriggerInteraction.Ignore);
    }

    [Category("Schweben")]
    public sealed class FloatingMarkTests : FloatFixture
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator Kugeln_treffen_nur_was_man_sieht()
        {
            var report = new List<string>();
            int all = 0, bad = 0;
            foreach (string scene in new[] { Game.RangeScene, Game.TutorialScene, Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.3f);
                Random.InitState(7);
                var seen = Trace();
                var net = NavMesh.CalculateTriangulation();
                var wrong = new Dictionary<string, (int count, Vector3 where)>();
                for (int i = 0; i < 9000; i++)
                {
                    Vector3 from;
                    if (net.vertices.Length > 3)
                    {
                        int t = Random.Range(0, net.indices.Length / 3) * 3;
                        float a = Random.value, b = Random.value * (1f - a);
                        Vector3 p = net.vertices[net.indices[t]], q = net.vertices[net.indices[t + 1]], r = net.vertices[net.indices[t + 2]];
                        from = p + (q - p) * a + (r - p) * b + Vector3.up * Random.Range(0.6f, 1.7f);
                    }
                    else from = Look.cam.transform.position;
                    var way = Random.onUnitSphere;
                    way.y *= 0.5f;
                    if (!Physics.Raycast(from, way, out var hit, 40f, World, QueryTriggerInteraction.Ignore)) continue;
                    all++;
                    if (!Skin.Find(ref hit, way.normalized) || Visible(hit.point, hit.normal)) continue;
                    bad++;
                    string name = (hit.collider.transform.parent != null ? hit.collider.transform.parent.name + "/" : "") + hit.collider.name;
                    wrong[name] = (wrong.TryGetValue(name, out var had) ? had.count + 1 : 1, hit.point);
                }
                foreach (var pair in wrong.OrderByDescending(p => p.Value.count).Take(14)) report.Add($"{scene}: {pair.Value.count}x {pair.Key} bei {pair.Value.where:0.0}");
            }
            Debug.Log($"Unsichtbar getroffen: {bad} von {all}\n" + string.Join("\n", report));
            Assert.Less(bad, all * 0.001f, string.Join("\n", report));
        }
    }

    [Category("Schweben2")]
    public sealed class FloatingBodyTests : FloatFixture
    {
        static Collider Shape(Hitbox bone) => bone.GetComponent<Collider>();
        static bool Solid(in RaycastHit hit) => !(hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point));

        /// <summary>Was an diesem Toten nicht stimmt, sonst null.</summary>
        static string Wrong(TargetDummy dummy)
        {
            foreach (var bone in dummy.bones)
            {
                var up = bone.transform.parent != null ? bone.transform.parent.GetComponent<Hitbox>() : null;
                Vector3 at = Shape(bone).bounds.center, joint = bone.transform.position;
                if (up != null && (Physics.Linecast(Shape(up).bounds.center, joint, out var wall, World, QueryTriggerInteraction.Ignore) || Physics.Linecast(joint, at, out wall, World, QueryTriggerInteraction.Ignore)) && Solid(wall)) return $"{bone.name} hinter {wall.collider.name}";
                foreach (var other in Physics.OverlapBox(Shape(bone).bounds.center, Shape(bone).bounds.extents, Quaternion.identity, World, QueryTriggerInteraction.Ignore))
                    if (Physics.ComputePenetration(Shape(bone), bone.transform.position, bone.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float deep) && deep > 0.05f)
                        return $"{bone.name} steckt {deep:0.00} m in {other.name}";
            }
            float gap = Mathf.Min(Gap(dummy.bones[0]), Gap(dummy.chestBone));
            return gap > 0.3f ? $"hängt {gap:0.00} m über dem Boden, ruht {dummy.LimpFor:0.0} s, zwischen {string.Join(", ", Physics.OverlapSphere(dummy.pelvis.position, 0.5f, World, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct())}" : null;
        }

        static float Gap(Hitbox bone)
        {
            var box = Shape(bone).bounds;
            return Physics.Raycast(box.center, Vector3.down, out var hit, 5f, World, QueryTriggerInteraction.Ignore) ? hit.distance - box.extents.y : 5f;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Tote_liegen_frei_und_auf_dem_Boden()
        {
            var report = new List<string>();
            int all = 0;
            foreach (string scene in new[] { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.6f);
                Random.InitState(3);
                var fallen = new List<(Enemy who, string how, Door door)>();
                var doors = Mission.Doorways.Where(d => !d.Door.Open).OrderBy(_ => Random.value).ToArray();
                int turn = 0;
                foreach (var enemy in Mission.enemies.Where(e => e.isActiveAndEnabled))
                {
                    var from = enemy.transform.position;
                    Vector3 spot = from, face = enemy.transform.forward;
                    Door door = null;
                    string how = "am Platz";
                    if (turn % 3 != 2 && NavMesh.FindClosestEdge(from, out var edge, NavMesh.AllAreas))
                    {
                        // Dicht an der Wand, mal mit dem Gesicht, mal mit dem Rücken.
                        spot = edge.position + edge.normal * 0.02f;
                        face = turn % 3 == 0 ? -edge.normal : edge.normal;
                        how = turn % 3 == 0 ? "Gesicht zur Wand" : "Rücken zur Wand";
                    }
                    else if (turn / 3 < doors.Length)
                    {
                        door = doors[turn / 3].Door;
                        spot = door.transform.parent.position + door.transform.parent.forward * 0.35f;
                        face = -door.transform.parent.forward;
                        how = "an der Tür";
                    }
                    turn++;
                    enemy.agent.Warp(spot);
                    enemy.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(Flat(face).sqrMagnitude > 0.01f ? Flat(face) : Vector3.forward));
                    fallen.Add((enemy, how, door));
                }
                yield return null;
                yield return null;
                foreach (var (who, how, door) in fallen)
                {
                    var way = how == "Rücken zur Wand" ? -who.transform.forward : who.transform.forward;
                    var bone = Bone(who.dummy, "Brust");
                    bone.TakeHit(new HitInfo { Point = Center(bone) - way * 0.1f, Normal = -way, Direction = way, Damage = 1000f, ImpactFactor = 1f + Random.value * 2f, Blast = Random.value < 0.25f });
                }
                yield return new WaitForSeconds(0.5f);
                foreach (var (_, _, door) in fallen) if (door != null) door.Use(door.transform.parent.forward, true);
                yield return new WaitForSeconds(4f);
                foreach (var (_, _, door) in fallen) if (door != null) door.Use(door.transform.parent.forward, true);
                yield return new WaitForSeconds(5f);
                foreach (var (who, how, _) in fallen)
                {
                    all++;
                    string wrong = Wrong(who.dummy);
                    if (wrong != null) report.Add($"{scene}, {who.name}, {how}: {wrong} ({who.dummy.pelvis.position:0.0})");
                }
            }
            Debug.Log($"Tote falsch: {report.Count} von {all}\n" + string.Join("\n", report));
            Assert.IsEmpty(report, string.Join("\n", report));
        }
    }

    [Category("Schweben3")]
    public sealed class LostSupportTests : FloatFixture
    {
        static FxDirector Fx => Game.I.fx;

        static int Holes() => Fx.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Einschuss"));

        [UnityTest]
        public IEnumerator Einschuesse_und_Blut_verschwinden_mit_ihrer_Flaeche()
        {
            yield return new WaitForSeconds(0.3f);
            Fx.ClearDecals();
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.transform.SetPositionAndRotation(new Vector3(0f, 60f, 0f), Quaternion.identity);
            plate.transform.localScale = new Vector3(2f, 2f, 0.2f);
            Physics.SyncTransforms();
            void Shoot()
            {
                Assert.IsTrue(Physics.Raycast(new Vector3(0f, 60f, -2f), Vector3.forward, out var hit, 5f, World));
                Fx.Impact(hit, Vector3.forward);
                Fx.Blood(new Vector3(0f, 60f, -1.2f), Vector3.forward, 1f);
            }
            Shoot();
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, Holes());
            Assert.Greater(Fx.ActiveSplats, 0);
            plate.transform.position += Vector3.right * 0.5f;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Holes() + Fx.ActiveSplats + Fx.ActiveRuns, "weggeschoben");
            Physics.SyncTransforms();
            Shoot();
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(Fx.ActiveSplats, 0);
            Object.Destroy(plate);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Holes() + Fx.ActiveSplats + Fx.ActiveRuns, "zerstört");
        }

        [UnityTest]
        public IEnumerator Flecken_ragen_nicht_ueber_Kanten()
        {
            yield return new WaitForSeconds(0.3f);
            Fx.ClearDecals();
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.transform.position = new Vector3(0f, 60f, 0f);
            plate.transform.localScale = new Vector3(0.4f, 0.1f, 0.4f);
            Physics.SyncTransforms();
            for (int i = 0; i < 12; i++) Fx.Blood(new Vector3(Random.Range(-0.2f, 0.2f), 60.6f, Random.Range(-0.2f, 0.2f)), (Vector3.down + Random.insideUnitSphere * 0.6f).normalized, 1.5f);
            Fx.Pool(new Vector3(0.1f, 60.3f, 0f));
            yield return new WaitForSeconds(6f);
            float over = 0f;
            foreach (var mark in Fx.GetComponentsInChildren<MeshFilter>().Where(m => m.transform.position.y > 60f && m.transform.position.y < 60.2f && m.transform.up.y > 0.9f))
                foreach (var corner in mark.sharedMesh.vertices)
                {
                    var at = mark.transform.TransformPoint(corner);
                    over = Mathf.Max(over, Mathf.Abs(at.x) - 0.2f, Mathf.Abs(at.z) - 0.2f);
                }
            Debug.Log($"Überstand {over:0.000} m, {Fx.ActiveSplats} Flecken, {Fx.ActivePools} Lachen");
            Assert.Less(over, 0.05f);
            Object.Destroy(plate);
        }

        [UnityTest]
        public IEnumerator Wunden_liegen_auf_dem_Koerper()
        {
            var trace = Trace();
            var enemy = Mission.enemies.First(e => e.isActiveAndEnabled);
            yield return new WaitForSeconds(0.3f);
            float worst = 0f;
            int count = 0;
            foreach (var bone in enemy.dummy.bones)
                for (int i = 0; i < 6; i++)
                {
                    var way = Quaternion.Euler(0f, 60f * i + 13f, 0f) * Vector3.forward;
                    var shape = bone.GetComponent<Collider>();
                    if (!shape.Raycast(new Ray(shape.bounds.center - way * 2f + Vector3.up * 0.03f, way), out var hit, 4f)) continue;
                    Fx.ReleaseWounds(enemy.transform);
                    Fx.Wound(hit.point, hit.normal, bone.transform, way, shape);
                    foreach (var mark in bone.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith("Blut") || m.name.Contains("(Clone)")))
                    {
                        count++;
                        bool close = Skin.CastBody(bone, mark.transform.position + mark.transform.up * 0.015f, -mark.transform.up, 0.3f, out var skin, out _);
                        worst = Mathf.Max(worst, close ? Vector3.Distance(skin, mark.transform.position) : 1f);
                    }
                }
            Debug.Log($"{count} Wunden, höchstens {worst:0.000} m neben dem Körper");
            Assert.Greater(count, 40);
            Assert.Less(worst, 0.02f);
            foreach (var part in trace) Object.Destroy(part);
        }

        [UnityTest]
        public IEnumerator Ohne_Tisch_faellt_der_Tote_weiter()
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.transform.position = new Vector3(0f, 60f, 0f);
            plate.transform.localScale = new Vector3(4f, 0.2f, 4f);
            var enemy = Mission.enemies.First(e => e.isActiveAndEnabled);
            enemy.enabled = enemy.agent.enabled = false;
            enemy.transform.position = new Vector3(0f, 60.1f, 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(enemy.dummy.pelvis.position.y, 60f, "steht darauf");
            var bone = Bone(enemy.dummy, "Brust");
            bone.TakeHit(new HitInfo { Point = Center(bone), Normal = Vector3.back, Direction = Vector3.forward, Damage = 1000f, ImpactFactor = 1f });
            yield return new WaitForSeconds(7.5f);
            Assert.Less(enemy.dummy.pelvis.position.y, 60.6f, "liegt");
            Assert.Greater(enemy.dummy.pelvis.position.y, 59.9f);
            Object.Destroy(plate);
            yield return new WaitForSeconds(1.6f);
            Assert.Less(enemy.dummy.pelvis.position.y, 58f, "fällt weiter");
        }
    }

    [Category("Zuruf")]
    public sealed class ShoutTests : RoleFixture
    {
        [UnityTest]
        public IEnumerator F_fordert_auf_wen_man_im_Visier_hat()
        {
            var enemy = Only("Esszimmer", -5.6f, 2.2f, 180f);
            enemy.agent.speed = 0f;
            Feel.enemyDamage = 0f;
            Stand(-5.6f, 6.4f, enemy.Head);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.AreSame(enemy, Player.interaction.Suspect);
            Assert.AreEqual("Zum Aufgeben auffordern", Player.interaction.Hint);
            int before = Player.Callout.Count;
            Player.interaction.SetInput(true);
            Player.interaction.SetInput(true);
            Player.interaction.SetInput(false);
            Assert.AreEqual(before + 1, Player.Callout.Count, "einmal je Druck");
            Look.LookAt(enemy.Head + Vector3.right * 3f);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.IsNull(Player.interaction.Suspect, "daneben gezielt");
            enemy.Surrender();
            Look.LookAt(enemy.Head);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.IsNull(Player.interaction.Suspect, "wer aufgegeben hat, wird festgenommen");
        }

        [UnityTest]
        public IEnumerator Geiseln_rufen_ab_und_zu_bis_man_sie_findet()
        {
            Feel.hostageCallPause = 2f;
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var hostage = Mission.hostages[0];
            var lines = Game.I.sounds.voiceHelp;
            Assert.AreEqual(8, lines.Length);
            foreach (var line in lines) Assert.AreEqual("Geisel: Hilfe! (gedämpft)", Captions.Of(line));
            Assert.IsFalse(Mission.Quiet);
            // Der erste Ruf ist noch nach der normalen Pause geplant.
            for (float end = Time.time + 20f; Mission.hostages.Sum(h => h.Calls) == 0 && Time.time < end;) yield return null;
            yield return new WaitForSeconds(8f);
            int calls = Mission.hostages.Sum(h => h.Calls);
            Debug.Log($"{calls} Hilferufe in 8 s, Abstand {Vector3.Distance(Mission.Eye, hostage.dummy.head.position):0} m");
            Assert.Greater(calls, 0);
            Assert.LessOrEqual(calls, 3, "nie durcheinander");
            foreach (var one in Mission.hostages) one.Untie(5f);
            calls = Mission.hostages.Sum(h => h.Calls);
            yield return new WaitForSeconds(7f);
            Assert.AreEqual(calls, Mission.hostages.Sum(h => h.Calls), "befreit ist Ruhe");
        }
    }
}
