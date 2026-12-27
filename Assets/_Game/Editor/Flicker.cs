using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Liegen zwei Teile aus verschiedenem Material auf genau derselben Ebene, flimmert das Bild dort. Vor dem Zusammenfassen wächst
    /// deshalb das kleinere der beiden um einen guten Millimeter: Beschläge, Leisten und Schilder liegen dann sauber obenauf.
    /// </summary>
    public static class Flicker
    {
        const float Same = 0.0009f, Grow = 0.0015f, Speck = 0.0001f;
        const int Passes = 5;

        sealed class Face
        {
            public Vector2 A, B, C, Min, Max;
            public float Depth;
            public MeshRenderer Part;
        }

        public static void Settle(params Transform[] roots)
        {
            var parts = roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()).Where(r => r.enabled && r.GetComponent<MeshFilter>()?.sharedMesh != null).Distinct().ToArray();
            int moved = 0;
            for (int pass = 0; pass < Passes; pass++)
            {
                var wishes = Conflicts(parts);
                if (wishes.Count == 0) break;
                foreach (var (part, normals) in wishes.Select(w => (w.Key, w.Value)))
                    foreach (var normal in normals) Lift(part.transform, normal);
                moved += wishes.Count;
            }
            if (moved > 0) Debug.Log($"Flimmern: {moved} Teile leicht angehoben");
        }

        static Dictionary<MeshRenderer, List<Vector3>> Conflicts(MeshRenderer[] parts)
        {
            var planes = new Dictionary<(int, int, int, int), List<Face>>();
            foreach (var part in parts)
            {
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                var points = mesh.vertices;
                for (int i = 0; i < points.Length; i++) points[i] = part.transform.TransformPoint(points[i]);
                var corners = mesh.triangles;
                for (int t = 0; t < corners.Length; t += 3)
                {
                    Vector3 a = points[corners[t]], b = points[corners[t + 1]], c = points[corners[t + 2]], normal = Vector3.Cross(b - a, c - a);
                    if (normal.magnitude < Speck) continue;
                    normal.Normalize();
                    var turn = Quaternion.Inverse(Quaternion.LookRotation(normal));
                    var face = new Face { A = turn * a, B = turn * b, C = turn * c, Depth = Vector3.Dot(normal, a), Part = part };
                    face.Min = Vector2.Min(face.A, Vector2.Min(face.B, face.C));
                    face.Max = Vector2.Max(face.A, Vector2.Max(face.B, face.C));
                    // Der krumme Versatz hält runde Maße von den Grenzen der Fächer fern.
                    var key = (Mathf.RoundToInt(normal.x * 200f), Mathf.RoundToInt(normal.y * 200f), Mathf.RoundToInt(normal.z * 200f), Mathf.FloorToInt((face.Depth + 0.0037f) * 100f));
                    if (!planes.TryGetValue(key, out var list)) planes[key] = list = new List<Face>();
                    list.Add(face);
                }
            }

            var wishes = new Dictionary<MeshRenderer, List<Vector3>>();
            foreach (var pair in planes)
            {
                if (pair.Value.Select(f => f.Part.sharedMaterial).Distinct().Count() < 2) continue;
                var normal = new Vector3(pair.Key.Item1, pair.Key.Item2, pair.Key.Item3).normalized;
                var sorted = pair.Value.OrderBy(f => f.Min.x).ToArray();
                for (int i = 0; i < sorted.Length; i++)
                    for (int k = i + 1; k < sorted.Length && sorted[k].Min.x < sorted[i].Max.x; k++)
                    {
                        Face f = sorted[i], g = sorted[k];
                        if (f.Part == g.Part || f.Part.sharedMaterial == g.Part.sharedMaterial || Mathf.Abs(f.Depth - g.Depth) > Same || g.Min.y > f.Max.y || f.Min.y > g.Max.y || Shared(f, g) < Speck) continue;
                        var smaller = Smaller(f.Part, g.Part);
                        if (smaller == null) continue;
                        if (!wishes.TryGetValue(smaller, out var normals)) wishes[smaller] = normals = new List<Vector3>();
                        if (!normals.Any(n => Mathf.Abs(Vector3.Dot(n, normal)) > 0.99f)) normals.Add(normal);
                    }
            }
            return wishes;
        }

        /// <summary>Wände aus Trockenbau und Türblätter bleiben, wie sie sind: Ihr Raster muss genau darunterpassen.</summary>
        static bool Fixed(MeshRenderer part) => part.GetComponentInParent<PerforatedPanel>() != null;

        static MeshRenderer Smaller(MeshRenderer a, MeshRenderer b)
        {
            if (Fixed(a)) return Fixed(b) ? null : b;
            if (Fixed(b)) return a;
            float sizeA = a.bounds.size.sqrMagnitude, sizeB = b.bounds.size.sqrMagnitude;
            if (Mathf.Abs(sizeA - sizeB) < 1e-4f) return string.CompareOrdinal(a.sharedMaterial.name, b.sharedMaterial.name) < 0 ? a : b;
            return sizeA < sizeB ? a : b;
        }

        static void Lift(Transform part, Vector3 normal)
        {
            var local = part.InverseTransformDirection(normal);
            int axis = Mathf.Abs(local.x) > 0.99f ? 0 : Mathf.Abs(local.y) > 0.99f ? 1 : Mathf.Abs(local.z) > 0.99f ? 2 : -1;
            float size = axis < 0 ? 0f : part.GetComponent<MeshFilter>().sharedMesh.bounds.size[axis] * Mathf.Abs(part.lossyScale[axis]);
            // Hängt etwas daran oder steht die Fläche schräg im Teil, rückt es als Ganzes.
            if (axis < 0 || part.childCount > 0 || size < 0.002f)
            {
                part.position += normal * Grow;
                return;
            }
            var scale = part.localScale;
            scale[axis] *= 1f + 2f * Grow / size;
            part.localScale = scale;
        }

        static float Shared(Face f, Face g)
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
            float area = 0f;
            for (int i = 1; i < shape.Count - 1; i++) area += Mathf.Abs(Cross(shape[i] - shape[0], shape[i + 1] - shape[0])) * 0.5f;
            return area;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
