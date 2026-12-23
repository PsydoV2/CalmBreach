using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Baut kantige Low-Poly-Formen mit harten Flächen und legt sie als Assets ab.</summary>
    public static class MeshFactory
    {
        const string Folder = "Assets/_Game/Art/Meshes";
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static void Begin()
        {
            cache.Clear();
            Directory.CreateDirectory(Folder);
        }

        /// <summary>Quader mit gebrochenen Kanten. topScale verjüngt die Oberseite.</summary>
        public static Mesh Box(Vector3 size, float chamfer, float topScale = 1f)
        {
            chamfer = Mathf.Min(chamfer, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            string key = FormattableString($"Box_{size.x:0.###}_{size.y:0.###}_{size.z:0.###}_{chamfer:0.###}_{topScale:0.##}");
            return Cached(key, () =>
            {
                var half = size * 0.5f;
                Vector3 V(int sx, int sy, int sz, int axis)
                {
                    var s = new Vector3(sx, sy, sz);
                    var v = new Vector3();
                    for (int i = 0; i < 3; i++) v[i] = s[i] * (i == axis ? half[i] : half[i] - chamfer);
                    float scale = Mathf.Lerp(1f, topScale, v.y / size.y + 0.5f);
                    v.x *= scale;
                    v.z *= scale;
                    return v;
                }

                var faces = new List<Vector3[]>();
                int[] signs = { -1, 1 };
                foreach (int s in signs)
                {
                    faces.Add(new[] { V(s, -1, -1, 0), V(s, 1, -1, 0), V(s, 1, 1, 0), V(s, -1, 1, 0) });
                    faces.Add(new[] { V(-1, s, -1, 1), V(1, s, -1, 1), V(1, s, 1, 1), V(-1, s, 1, 1) });
                    faces.Add(new[] { V(-1, -1, s, 2), V(1, -1, s, 2), V(1, 1, s, 2), V(-1, 1, s, 2) });
                    foreach (int t in signs)
                    {
                        faces.Add(new[] { V(s, t, -1, 0), V(s, t, 1, 0), V(s, t, 1, 1), V(s, t, -1, 1) });
                        faces.Add(new[] { V(s, -1, t, 0), V(s, 1, t, 0), V(s, 1, t, 2), V(s, -1, t, 2) });
                        faces.Add(new[] { V(-1, s, t, 1), V(1, s, t, 1), V(1, s, t, 2), V(-1, s, t, 2) });
                        foreach (int u in signs)
                            faces.Add(new[] { V(s, t, u, 0), V(s, t, u, 1), V(s, t, u, 2) });
                    }
                }
                return Convex(faces);
            });
        }

        /// <summary>Zylinder oder Kegelstumpf entlang Y.</summary>
        public static Mesh Cylinder(int sides, float bottom, float top, float height)
        {
            string key = FormattableString($"Cyl_{sides}_{bottom:0.####}_{top:0.####}_{height:0.###}");
            return Cached(key, () =>
            {
                var faces = new List<Vector3[]>();
                var lower = new Vector3[sides];
                var upper = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i + 0.5f) / sides * Mathf.PI * 2f;
                    var ring = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    lower[i] = ring * bottom + Vector3.down * (height * 0.5f);
                    upper[i] = ring * top + Vector3.up * (height * 0.5f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int n = (i + 1) % sides;
                    faces.Add(new[] { lower[i], lower[n], upper[n], upper[i] });
                }
                faces.Add(lower);
                faces.Add(upper);
                return Convex(faces);
            });
        }

        /// <summary>Doppelpyramide, für Funken, Splitter und Mündungsfeuer.</summary>
        public static Mesh Diamond(Vector3 size)
        {
            string key = FormattableString($"Diamond_{size.x:0.###}_{size.y:0.###}_{size.z:0.###}");
            return Cached(key, () =>
            {
                var faces = new List<Vector3[]>();
                foreach (int x in new[] { -1, 1 })
                    foreach (int y in new[] { -1, 1 })
                        foreach (int z in new[] { -1, 1 })
                            faces.Add(new[] { new Vector3(x * size.x, 0f, 0f), new Vector3(0f, y * size.y, 0f), new Vector3(0f, 0f, z * size.z) });
                return Convex(faces);
            });
        }

        /// <summary>Grobe Kugel aus 20 Flächen.</summary>
        public static Mesh Ball(float radius)
        {
            return Cached(FormattableString($"Ball_{radius:0.###}"), () =>
            {
                float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
                var v = new[]
                {
                    new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                    new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                    new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
                };
                int[] t = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                var faces = new List<Vector3[]>();
                for (int i = 0; i < t.Length; i += 3)
                    faces.Add(new[] { v[t[i]].normalized * radius, v[t[i + 1]].normalized * radius, v[t[i + 2]].normalized * radius });
                return Convex(faces);
            });
        }

        static string FormattableString(System.FormattableString text) => text.ToString(System.Globalization.CultureInfo.InvariantCulture);

        static Mesh Cached(string key, System.Func<Mesh> build)
        {
            if (cache.TryGetValue(key, out var known)) return known;

            string path = $"{Folder}/{key.Replace('.', 'p')}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = build();
                mesh.name = key;
                AssetDatabase.CreateAsset(mesh, path);
            }
            return cache[key] = mesh;
        }

        // Alle Formen sind konvex um den Ursprung, deshalb lässt sich die Außenseite eindeutig bestimmen.
        static Mesh Convex(List<Vector3[]> faces)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var face in faces)
            {
                var normal = Vector3.Cross(face[1] - face[0], face[2] - face[0]).normalized;
                var center = Vector3.zero;
                foreach (var corner in face) center += corner;
                bool flip = Vector3.Dot(normal, center) < 0f;
                if (flip) normal = -normal;

                int start = vertices.Count;
                foreach (var corner in face)
                {
                    vertices.Add(corner);
                    normals.Add(normal);
                }
                for (int i = 1; i < face.Length - 1; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + (flip ? i + 1 : i));
                    triangles.Add(start + (flip ? i : i + 1));
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
