using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Nichts steckt ineinander: keine flimmernden Flächen auf gleicher Höhe, keine Möbel in Möbeln oder Wänden, Türen schwingen frei.</summary>
    [Category("Durchdringung")]
    public sealed class ClipTests : MissionFixture
    {
        const int World = Layers.ShotMask & ~(1 << Layers.Target);
        static readonly string[] Places = { Game.RangeScene, Game.TutorialScene, Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene };

        /// <summary>Alle Funde stehen ausführlich in TestResults, im Protokoll nur die Zahl.</summary>
        static void Write(string name, List<string> lines)
        {
            Directory.CreateDirectory("TestResults");
            File.WriteAllLines($"TestResults/{name}.txt", lines);
        }

        IEnumerator Visit(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            Find();
            Physics.SyncTransforms();
        }

        static bool Loose(Component part) => part.GetComponentInParent<TargetDummy>() != null || part.GetComponentInParent<FxDirector>() != null || part.GetComponentInParent<PlayerController>() != null || part.GetComponentInParent<Enemy>() != null;

        // --- Flimmern ----------------------------------------------------------------

        sealed class Face
        {
            public Vector2 A, B, C, Min, Max;
            public float Depth;
            public Material Look;
            public Transform Owner;
        }

        const float Visible = 0.004f; // Kleineres, etwa am Griff einer Waffe an der Wand, sieht niemand
        const float Same = 0.0006f, Speck = 0.0004f; // so dicht beieinander flimmert es, ab 2 x 2 cm fällt es auf

        [UnityTest, Timeout(900000)]
        public IEnumerator Keine_Flaechen_flimmern()
        {
            var report = new List<string>();
            foreach (string scene in Places)
            {
                yield return Visit(scene);
                var planes = new Dictionary<(int, int, int, int), List<Face>>();
                foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || !filter.TryGetComponent<MeshRenderer>(out var look) || !look.enabled || filter.name == "Schwebstaub" || Loose(filter)) continue;
                    var points = filter.sharedMesh.vertices;
                    for (int i = 0; i < points.Length; i++) points[i] = filter.transform.TransformPoint(points[i]);
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    {
                        var material = look.sharedMaterials[Mathf.Min(sub, look.sharedMaterials.Length - 1)];
                        var corners = filter.sharedMesh.GetTriangles(sub);
                        for (int t = 0; t < corners.Length; t += 3)
                        {
                            Vector3 a = points[corners[t]], b = points[corners[t + 1]], c = points[corners[t + 2]], normal = Vector3.Cross(b - a, c - a);
                            if (normal.magnitude < Speck) continue;
                            normal.Normalize();
                            var turn = Quaternion.Inverse(Quaternion.LookRotation(normal));
                            var face = new Face { A = turn * a, B = turn * b, C = turn * c, Depth = Vector3.Dot(normal, a), Look = material, Owner = filter.transform };
                            face.Min = Vector2.Min(face.A, Vector2.Min(face.B, face.C));
                            face.Max = Vector2.Max(face.A, Vector2.Max(face.B, face.C));
                            var key = (Mathf.RoundToInt(normal.x * 200f), Mathf.RoundToInt(normal.y * 200f), Mathf.RoundToInt(normal.z * 200f), Mathf.FloorToInt((face.Depth + 0.0037f) * 100f));
                            if (!planes.TryGetValue(key, out var list)) planes[key] = list = new List<Face>();
                            list.Add(face);
                        }
                    }
                }
                var found = new Dictionary<string, (float area, Vector3 where, int count)>();
                foreach (var pair in planes)
                {
                    if (pair.Value.Select(f => f.Look).Distinct().Count() < 2) continue;
                    var sorted = pair.Value.OrderBy(f => f.Min.x).ToArray();
                    var normal = new Vector3(pair.Key.Item1, pair.Key.Item2, pair.Key.Item3).normalized;
                    for (int i = 0; i < sorted.Length; i++)
                        for (int k = i + 1; k < sorted.Length && sorted[k].Min.x < sorted[i].Max.x; k++)
                        {
                            Face f = sorted[i], g = sorted[k];
                            if (f.Look == g.Look || Mathf.Abs(f.Depth - g.Depth) > Same || g.Min.y > f.Max.y || f.Min.y > g.Max.y) continue;
                            float area = Shared(f, g, out var middle);
                            if (area < Speck) continue;
                            var at = Quaternion.LookRotation(normal) * new Vector3(middle.x, middle.y, f.Depth);
                            // Wo zwei Wände aneinanderstoßen, sieht man die Oberkante nur von oben, und Unterseiten am Boden gar nicht.
                            if (f.Owner.name == "Vorschau" && g.Owner.name == "Vorschau" || normal.y < -0.9f && Physics.Raycast(at + Vector3.up * 0.02f, Vector3.down, 0.08f, World, QueryTriggerInteraction.Ignore)) continue;
                            if (Physics.CheckSphere(at + normal * 0.03f, 0.004f, World, QueryTriggerInteraction.Ignore)) continue; // steckt in etwas Festem, das sieht niemand
                            string name = string.CompareOrdinal(f.Look.name, g.Look.name) < 0 ? $"{f.Look.name} / {g.Look.name}" : $"{g.Look.name} / {f.Look.name}";
                            name += $" ({Root(f.Owner)}, {Root(g.Owner)}) {normal:0}";
                            found.TryGetValue(name, out var had);
                            found[name] = (had.area + area, at, had.count + 1);
                        }
                }
                report.AddRange(found.Where(f => f.Value.area > Visible).OrderByDescending(f => f.Value.area).Select(f => $"{scene}: {f.Value.area * 1e4f:0} cm², {f.Value.count}x {f.Key} bei {f.Value.where:0.00}"));
            }
            Write("Flimmern", report);
            Assert.IsEmpty(report, $"{report.Count} Stellen, alle in TestResults/Flimmern.txt:\n" + string.Join("\n", report.Take(12)));
        }

        static string Root(Transform part)
        {
            var names = new List<string>();
            for (var t = part; t != null && names.Count < 3; t = t.parent) if (!t.name.StartsWith("Verbund")) names.Insert(0, t.name);
            return string.Join("/", names);
        }

        /// <summary>Gemeinsame Fläche zweier Dreiecke in einer Ebene.</summary>
        static float Shared(Face f, Face g, out Vector2 middle)
        {
            var shape = new List<Vector2> { f.A, f.B, f.C };
            var cut = new[] { g.A, g.B, g.C };
            float turn = Mathf.Sign(Cross(cut[1] - cut[0], cut[2] - cut[0]));
            for (int i = 0; i < 3 && shape.Count > 0; i++)
            {
                Vector2 from = cut[i], way = cut[(i + 1) % 3] - from;
                var next = new List<Vector2>();
                for (int k = 0; k < shape.Count; k++)
                {
                    Vector2 p = shape[k], q = shape[(k + 1) % shape.Count];
                    float a = Cross(way, p - from) * turn, b = Cross(way, q - from) * turn;
                    if (a >= 0f) next.Add(p);
                    if (a >= 0f != b >= 0f) next.Add(Vector2.Lerp(p, q, a / (a - b)));
                }
                shape = next;
            }
            middle = Vector2.zero;
            if (shape.Count < 3) return 0f;
            float area = 0f;
            for (int i = 1; i < shape.Count - 1; i++) area += Mathf.Abs(Cross(shape[i] - shape[0], shape[i + 1] - shape[0])) * 0.5f;
            foreach (var p in shape) middle += p / shape.Count;
            return area;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // --- Möbel ineinander ----------------------------------------------------------

        static Transform Owner(Collider shape)
        {
            Transform top = null;
            for (var t = shape.transform; t != null; t = t.parent) if (t.GetComponent<Smashable>() != null) top = t;
            return top;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Moebel_stecken_nicht_ineinander()
        {
            var report = new List<string>();
            foreach (string scene in Places)
            {
                yield return Visit(scene);
                var found = new Dictionary<string, (float deep, Vector3 where)>();
                foreach (var shape in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                {
                    if (shape.isTrigger || Loose(shape) || shape is MeshCollider { convex: false }) continue;
                    var owner = Owner(shape);
                    if (owner == null) continue;
                    foreach (var other in Physics.OverlapBox(shape.bounds.center, shape.bounds.extents, Quaternion.identity, World, QueryTriggerInteraction.Ignore))
                    {
                        if (other == shape || Loose(other) || other is MeshCollider { convex: false }) continue;
                        var theirs = Owner(other);
                        if (theirs == owner) continue;
                        // Eine Kapsel ragt unten aus ihrem Topf in den Boden, das Aussehen nicht.
                        if (shape is CapsuleCollider && other.bounds.max.y < shape.bounds.center.y) continue;
                        if (!Physics.ComputePenetration(shape, shape.transform.position, shape.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float deep) || deep < (theirs == null ? 0.06f : 0.03f)) continue; // die Rückseite darf knapp in der Wand stehen
                        string mine = Root(shape.transform), his = Root(other.transform), name = string.CompareOrdinal(mine, his) < 0 ? $"{mine} <-> {his}" : $"{his} <-> {mine}";
                        if (!found.TryGetValue(name, out var had) || had.deep < deep) found[name] = (deep, shape.bounds.center);
                    }
                }
                report.AddRange(found.OrderByDescending(f => f.Value.deep).Select(f => $"{scene}: {f.Value.deep * 100f:0} cm {f.Key} bei {f.Value.where:0.0}"));
            }
            Write("Ineinander", report);
            Assert.IsEmpty(report, $"{report.Count} Stellen, alle in TestResults/Ineinander.txt:\n" + string.Join("\n", report.Take(12)));
        }

        // --- Türen ----------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Tueren_schwingen_frei()
        {
            var report = new List<string>();
            foreach (string scene in Places)
            {
                yield return Visit(scene);
                foreach (var door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
                {
                    var line = new List<string>();
                    foreach (int side in new[] { -1, 1 })
                    {
                        float free = 94f;
                        string by = "";
                        for (float angle = 12f; angle <= 94f && by == ""; angle += 4f)
                        {
                            var turn = door.transform.rotation * Quaternion.Euler(0f, side * angle, 0f);
                            var middle = door.transform.position + turn * new Vector3(0.55f, 1.05f, 0f);
                            var hit = Physics.OverlapBox(middle, new Vector3(0.4f, 0.96f, 0.02f), turn, World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !c.transform.IsChildOf(door.transform.parent) && !Loose(c) && c.GetComponentInParent<Bomb>() == null && c.GetComponentInParent<SinkingGate>() == null);
                            if (hit == null) continue;
                            free = angle - 4f;
                            by = Root(hit.transform);
                        }
                        if (free < 80f) line.Add($"{(side < 0 ? "nach +Z" : "nach -Z")} nur {free:0}° wegen {by}");
                    }
                    var bomb = Object.FindAnyObjectByType<Bomb>();
                    if (bomb != null)
                        foreach (var spot in bomb.spots)
                            if (Mathf.Abs(spot.position.y - door.transform.position.y) < 1f && Vector3.Distance(Flat(spot.position), Flat(door.transform.position)) < 1.2f && door.transform.InverseTransformPoint(spot.position).x > -0.2f) line.Add($"Bombenplatz {spot.name} im Weg");
                    if (line.Count > 0) report.Add($"{scene}: Tür bei {door.transform.position:0.0} {Root(door.transform.parent.parent)}: {string.Join(", ", line)}");
                }
            }
            Write("Tueren", report);
            Assert.IsEmpty(report, $"{report.Count} Türen, alle in TestResults/Tueren.txt:\n" + string.Join("\n", report.Take(12)));
        }
    }
}
