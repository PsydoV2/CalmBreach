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

        /// <summary>Konvexes Seitenprofil (x = vorne/hinten, y = oben/unten), quer ausgezogen, mit gebrochenen Kanten.</summary>
        public static Mesh Profile(string name, Vector2[] outline, float width, float chamfer = 0.004f)
        {
            return Cached(FormattableString($"Profil_{name}_{width:0.####}"), () =>
            {
                var center = Vector2.zero;
                foreach (var p in outline) center += p / outline.Length;
                float reach = 0f;
                foreach (var p in outline) reach = Mathf.Max(reach, (p - center).magnitude);
                float shrink = 1f - chamfer / reach * 1.4f;

                Vector3[] Loop(float x, float scale)
                {
                    var loop = new Vector3[outline.Length];
                    for (int i = 0; i < loop.Length; i++)
                    {
                        var p = center + (outline[i] - center) * scale;
                        loop[i] = new Vector3(x, p.y, p.x);
                    }
                    return loop;
                }

                float half = width * 0.5f;
                var loops = new[] { Loop(-half, shrink), Loop(-half + chamfer, 1f), Loop(half - chamfer, 1f), Loop(half, shrink) };
                var faces = new List<Vector3[]> { loops[0], loops[3] };
                for (int ring = 0; ring < 3; ring++)
                    for (int i = 0; i < outline.Length; i++)
                    {
                        int n = (i + 1) % outline.Length;
                        faces.Add(new[] { loops[ring][i], loops[ring][n], loops[ring + 1][n], loops[ring + 1][i] });
                    }
                return Convex(faces);
            });
        }

        /// <summary>Rechteckiger Rahmen mit abgeschrägten Ecken, offen entlang Z.</summary>
        public static Mesh Frame(float width, float height, float corner, float wall, float depth)
        {
            Vector2[] Loop(float w, float h, float c) => new[]
            {
                new Vector2(-w + c, -h), new Vector2(w - c, -h), new Vector2(w, -h + c), new Vector2(w, h - c),
                new Vector2(w - c, h), new Vector2(-w + c, h), new Vector2(-w, h - c), new Vector2(-w, -h + c)
            };
            return Cached(FormattableString($"Rahmen_{width:0.####}_{height:0.####}_{corner:0.####}_{wall:0.####}_{depth:0.####}"), () =>
                Hollow(Loop(width * 0.5f, height * 0.5f, corner), Loop(width * 0.5f - wall, height * 0.5f - wall, corner * 0.7f), depth));
        }

        /// <summary>Rohr oder flacher Ring, offen entlang Z.</summary>
        public static Mesh Ring(int sides, float outer, float inner, float depth)
        {
            Vector2[] Loop(float radius)
            {
                var loop = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i + 0.5f) / sides * Mathf.PI * 2f;
                    loop[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                return loop;
            }
            return Cached(FormattableString($"Ring_{sides}_{outer:0.#####}_{inner:0.#####}_{depth:0.#####}"), () => Hollow(Loop(outer), Loop(inner), depth));
        }

        /// <summary>Flacher Spritzer mit Zacken und einzelnen Tropfen, Oberseite nach +Y, Durchmesser etwa 1.</summary>
        public static Mesh Splat(int seed, bool round)
        {
            return Cached($"Spritzer_{seed}", () =>
            {
                var random = new System.Random(seed * 7919);
                float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
                var shape = new Shape();

                void Blob(Vector2 center, float radius, int corners, float rough)
                {
                    var loop = new Vector3[corners];
                    for (int i = 0; i < corners; i++)
                    {
                        float angle = (i + Next(-0.25f, 0.25f)) / corners * Mathf.PI * 2f;
                        float reach = radius * (i % 2 == 0 ? 1f : Next(1f - rough, 1f - rough * 0.4f));
                        loop[i] = new Vector3(center.x + Mathf.Cos(angle) * reach, 0f, center.y + Mathf.Sin(angle) * reach);
                    }
                    for (int i = 0; i < corners; i++)
                        shape.Add(Vector3.up, new Vector3(center.x, 0f, center.y), loop[i], loop[(i + 1) % corners]);
                }

                Blob(Vector2.zero, round ? 0.42f : 0.32f, round ? 18 : 16, round ? 0.22f : 0.6f);
                for (int i = 0; i < (round ? 3 : 8); i++)
                {
                    float angle = Next(0f, Mathf.PI * 2f);
                    Blob(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Next(0.33f, 0.52f), Next(0.02f, 0.065f), 6, 0.2f);
                }
                return shape.ToMesh();
            });
        }

        static Mesh Hollow(Vector2[] outer, Vector2[] inner, float depth)
        {
            var shape = new Shape();
            Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);
            float half = depth * 0.5f;
            for (int i = 0; i < outer.Length; i++)
            {
                int n = (i + 1) % outer.Length;
                var side = outer[n] - outer[i];
                var outward = new Vector3(side.y, -side.x, 0f).normalized; // Umlauf gegen den Uhrzeigersinn
                shape.Add(outward, At(outer[i], -half), At(outer[n], -half), At(outer[n], half), At(outer[i], half));
                shape.Add(-outward, At(inner[i], -half), At(inner[n], -half), At(inner[n], half), At(inner[i], half));
                shape.Add(Vector3.back, At(outer[i], -half), At(outer[n], -half), At(inner[n], -half), At(inner[i], -half));
                shape.Add(Vector3.forward, At(outer[i], half), At(outer[n], half), At(inner[n], half), At(inner[i], half));
            }
            return shape.ToMesh();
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

        // Bei konvexen Formen zeigt jede Fläche vom Mittelpunkt weg, damit ist die Außenseite eindeutig.
        static Mesh Convex(List<Vector3[]> faces)
        {
            var middle = Vector3.zero;
            int count = 0;
            foreach (var face in faces)
                foreach (var corner in face)
                {
                    middle += corner;
                    count++;
                }
            middle /= count;

            var shape = new Shape();
            foreach (var face in faces)
            {
                var center = Vector3.zero;
                foreach (var corner in face) center += corner / face.Length;
                shape.Add(center - middle, face);
            }
            return shape.ToMesh();
        }

        /// <summary>Sammelt Flächen mit harten Kanten. Die Umlaufrichtung ergibt sich aus der gewünschten Außenseite.</summary>
        sealed class Shape
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            public void Add(Vector3 outward, params Vector3[] face)
            {
                var normal = Vector3.zero;
                for (int i = 1; i < face.Length - 1; i++) normal += Vector3.Cross(face[i] - face[0], face[i + 1] - face[0]);
                normal /= Mathf.Max(normal.magnitude, 1e-20f); // Vector3.normalized rundet winzige Flächen auf null
                bool flip = Vector3.Dot(normal, outward) < 0f;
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

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
