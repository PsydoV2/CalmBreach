using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Trümmer mit Gewicht: gesplitterte Bretter, Gipsplatten, Bücher, Kissen. Sie fallen, kippen, klappern und bleiben liegen.
    /// Alle kommen aus einem festen Vorrat. Ist er leer, verschwindet das älteste Stück. Wer zur Ruhe kommt, kostet nichts mehr.
    /// </summary>
    public sealed class Rubble : MonoBehaviour
    {
        const int Capacity = 420;
        const float MinThickness = 0.022f; // dünnere Körper fielen durch den Boden
        const float RestTime = 0.7f, Longest = 9f;

        /// <summary>Bruchstück einer Platte und gesplittertes Brett. Jeweils 1 × 1 × 1 groß, die Dicke liegt in Z, die Länge in X.</summary>
        static Mesh[] slabs, boards;

        sealed class Bit
        {
            public GameObject Object;
            public MeshFilter Filter;
            public MeshRenderer View;
            public BoxCollider Shape;
            public Rigidbody Body;
            public RubbleBit Contact;
            public float Born, StillSince;
            public bool Moving;
        }

        readonly List<Bit> bits = new List<Bit>();
        readonly Material[] pair = new Material[2], single = new Material[1];
        int next;
        float nextSound;

        /// <summary>Stücke, die gerade zu sehen sind.</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (var bit in bits) if (bit.Object.activeSelf) count++;
                return count;
            }
        }

        public int Flying
        {
            get
            {
                int count = 0;
                foreach (var bit in bits) if (bit.Object.activeSelf && bit.Moving) count++;
                return count;
            }
        }

        static float Amount => Game.I.feel.debrisAmount;

        void Awake()
        {
            if (slabs != null && slabs[0] != null) return;
            slabs = new Mesh[5];
            boards = new Mesh[6];
            for (int i = 0; i < slabs.Length; i++) slabs[i] = Slab(new System.Random(31 + i * 17));
            for (int i = 0; i < boards.Length; i++) boards[i] = Board(new System.Random(7 + i * 13), i % 2 == 1);
        }

        // --- Werfen ----------------------------------------------------------------

        /// <summary>Ein Stück in genau dieser Lage loslassen. edge ist das Material der Bruchkanten, falls die Form welche hat.</summary>
        public void Throw(Mesh mesh, Material surface, Material edge, Vector3 position, Quaternion rotation, Vector3 scale, Vector3 velocity, float density, Stuff stuff, float spin = 6f)
        {
            if (Amount <= 0f) return;
            var bit = Next();
            bit.Moving = true;
            bit.Born = bit.StillSince = Time.time;
            bit.Object.SetActive(true);
            bit.Object.transform.SetPositionAndRotation(position, rotation);
            bit.Object.transform.localScale = scale;
            bit.Filter.sharedMesh = mesh;
            if (mesh.subMeshCount > 1)
            {
                pair[0] = surface;
                pair[1] = edge != null ? edge : surface;
                bit.View.sharedMaterials = pair;
            }
            else
            {
                single[0] = surface;
                bit.View.sharedMaterials = single;
            }

            var bounds = mesh.bounds;
            var size = Vector3.Scale(bounds.size, scale);
            bit.Shape.center = bounds.center;
            // Etwas kleiner als das Bild, damit sich Nachbarn beim Loslassen nicht wegdrücken.
            bit.Shape.size = new Vector3(Grown(size.x, scale.x), Grown(size.y, scale.y), Grown(size.z, scale.z));
            bit.Shape.enabled = true;
            bit.Contact.Set(this, stuff);

            var body = bit.Body;
            body.isKinematic = false;
            body.mass = Mathf.Clamp(Mathf.Abs(size.x * size.y * size.z) * density, 0.08f, 30f);
            body.linearDamping = stuff == Stuff.Papier ? 0.5f : 0.05f;
            body.angularDamping = 0.25f;
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * spin;
        }

        static float Grown(float size, float scale) => Mathf.Max(Mathf.Abs(size) * 0.92f, MinThickness) / Mathf.Max(0.0001f, Mathf.Abs(scale));

        /// <summary>Zerlegt einen Quader der Länge nach in gesplitterte Bretter. axes zeigt mit X in die Länge und mit Z in die Dicke.</summary>
        public void Split(Vector3 center, Quaternion axes, Vector3 size, Material surface, Material edge, Vector3 velocity, float density, Stuff stuff, Vector3 origin, float force)
        {
            int along = Mathf.Clamp(Mathf.RoundToInt(size.x / 0.42f * Mathf.Min(1.5f, Amount)), 1, 5), across = size.y > 0.34f ? Mathf.Clamp(Mathf.RoundToInt(size.y / 0.24f), 2, 4) : 1;
            if (along == 1 && across == 1 && size.x > 0.3f) along = 2;
            for (int row = 0; row < across; row++)
            {
                float at = 0f;
                for (int i = 0; i < along; i++)
                {
                    float end = i == along - 1 ? 1f : Mathf.Clamp01((i + 1f + Random.Range(-0.28f, 0.28f)) / along);
                    float length = (end - at) * size.x;
                    var offset = axes * new Vector3((at + end - 1f) * 0.5f * size.x, ((row + 0.5f) / across - 0.5f) * size.y, 0f);
                    at = end;
                    // Das gesplitterte Ende zeigt zur Bruchstelle.
                    var turn = i == 0 && along > 1 ? axes : axes * Quaternion.Euler(0f, 180f, 0f);
                    var mesh = boards[Random.Range(0, boards.Length / 2) * 2 + (i > 0 && i < along - 1 ? 1 : 0)];
                    Throw(mesh, surface, edge, center + offset, turn, new Vector3(length + Mathf.Min(0.08f, length * 0.2f), size.y / across * 0.97f, size.z), velocity + Away(center + offset, origin, force), density, stuff, 3f + force);
                }
            }
        }

        /// <summary>Ein Kasten zerfällt in die Bretter, aus denen er besteht.</summary>
        public void Burst(Vector3 center, Quaternion rotation, Vector3 size, Material surface, Material edge, Vector3 velocity, float density, Stuff stuff, Vector3 origin, float force)
        {
            float thick = Mathf.Min(0.024f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.4f);
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                if (size[u] < size[v]) (u, v) = (v, u);
                Vector3 normal = Unit(axis), mid = Unit(v);
                foreach (int side in new[] { -1, 1 })
                {
                    var at = center + rotation * (normal * (side * (size[axis] - thick) * 0.5f));
                    Split(at, rotation * Quaternion.LookRotation(normal, mid), new Vector3(size[u], size[v], thick), surface, edge, velocity, density, stuff, origin, force);
                }
            }
        }

        static Vector3 Unit(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;

        /// <summary>Unregelmäßiger Brocken, etwa aus Gipskarton.</summary>
        public void Chunk(Vector3 center, Vector3 normal, float width, float thick, Material surface, Material core, Vector3 velocity, Stuff stuff = Stuff.Keramik)
        {
            var turn = Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            Throw(slabs[Random.Range(0, slabs.Length)], surface, core, center, turn, new Vector3(width, width * Random.Range(0.6f, 1f), thick), velocity, 700f, stuff);
        }

        /// <summary>Schwung vom Ursprung der Wucht weg, nah dran am meisten.</summary>
        static Vector3 Away(Vector3 point, Vector3 origin, float force)
        {
            var way = point - origin;
            return way.normalized * (force * Random.Range(0.6f, 1.2f) / (1f + way.magnitude)) + Random.insideUnitSphere * (0.25f + 0.2f * force);
        }

        // --- Vorrat -----------------------------------------------------------------

        Bit Next()
        {
            int limit = Mathf.Max(20, Mathf.RoundToInt(Capacity * Mathf.Min(1f, Amount)));
            if (bits.Count < limit)
            {
                var fresh = Make();
                bits.Add(fresh);
                return fresh;
            }
            next = (next + 1) % limit;
            var bit = bits[next];
            bit.Object.SetActive(false);
            return bit;
        }

        Bit Make()
        {
            var bit = new Bit { Object = new GameObject("Trümmer") { layer = Layers.Debris } };
            bit.Object.transform.SetParent(transform, false);
            bit.Filter = bit.Object.AddComponent<MeshFilter>();
            bit.View = bit.Object.AddComponent<MeshRenderer>();
            bit.Shape = bit.Object.AddComponent<BoxCollider>();
            bit.Body = bit.Object.AddComponent<Rigidbody>();
            bit.Body.interpolation = RigidbodyInterpolation.Interpolate;
            bit.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            bit.Body.maxDepenetrationVelocity = 1.5f;
            bit.Contact = bit.Object.AddComponent<RubbleBit>();
            return bit;
        }

        void Update()
        {
            foreach (var bit in bits)
            {
                if (!bit.Moving) continue;
                if (bit.Object.transform.position.y < -20f)
                {
                    bit.Moving = false;
                    bit.Object.SetActive(false);
                    continue;
                }
                if (bit.Body.linearVelocity.sqrMagnitude > 0.012f || bit.Body.angularVelocity.sqrMagnitude > 0.06f) bit.StillSince = Time.time;
                if (Time.time < bit.StillSince + RestTime && Time.time < bit.Born + Longest) continue;
                bit.Moving = false;
                bit.Body.isKinematic = true;
                bit.Shape.enabled = false;
            }
        }

        /// <summary>Was in diesem Bereich liegt, hat seinen Halt verloren und fällt weiter.</summary>
        public void Wake(Bounds area)
        {
            foreach (var bit in bits)
            {
                if (bit.Moving || !bit.Object.activeSelf || !area.Contains(bit.Object.transform.position)) continue;
                bit.Moving = true;
                bit.Born = bit.StillSince = Time.time;
                bit.Shape.enabled = true;
                bit.Body.isKinematic = false;
            }
        }

        public void Clear()
        {
            foreach (var bit in bits)
            {
                bit.Moving = false;
                bit.Object.SetActive(false);
            }
        }

        /// <summary>Aufprall eines Stücks. Viele zugleich klingen wie ein Poltern, nicht wie ein Trommelwirbel.</summary>
        public void Landed(Vector3 point, float speed, float mass, Stuff stuff)
        {
            if (speed < 1.1f || Time.time < nextSound) return;
            var sounds = Game.I.sounds;
            var clips = stuff switch { Stuff.Holz => sounds.woodFall, Stuff.Metall => sounds.impactMetal, Stuff.Keramik => sounds.rubbleFall, _ => sounds.casingSoft };
            float loud = Mathf.Clamp01(speed / 6f) * Mathf.Clamp(Mathf.Sqrt(mass) * 0.7f, 0.12f, 1f);
            if (loud < 0.05f || clips == null || clips.Length == 0) return;
            nextSound = Time.time + Random.Range(0.045f, 0.09f);
            Game.I.sound.Play(clips, Game.I.feel.volumeMechanics * 0.8f * loud, 0.14f, point);
        }

        // --- Formen ------------------------------------------------------------------

        /// <summary>Unregelmäßiges Vieleck mit Dicke. Teil 0 sind die beiden Flächen, Teil 1 ist der Rand.</summary>
        static Mesh Slab(System.Random random)
        {
            int corners = random.Next(6, 9);
            var outline = new Vector2[corners];
            for (int i = 0; i < corners; i++)
            {
                float angle = (i + 0.7f * (float)random.NextDouble()) / corners * Mathf.PI * 2f, reach = 0.34f + 0.16f * (float)random.NextDouble();
                outline[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
            }
            var shape = new Builder();
            for (int i = 1; i < corners - 1; i++)
            {
                shape.Triangle(0, At(outline[0], -0.5f), At(outline[i + 1], -0.5f), At(outline[i], -0.5f));
                shape.Triangle(0, At(outline[0], 0.5f), At(outline[i], 0.5f), At(outline[i + 1], 0.5f));
            }
            for (int i = 0; i < corners; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % corners];
                shape.Quad(1, At(a, -0.5f), At(b, -0.5f), At(b, 0.5f), At(a, 0.5f));
            }
            return shape.Finish("Brocken");
        }

        /// <summary>Brett mit gezacktem Ende. Teil 0 ist die Oberfläche, Teil 1 die Bruchstelle.</summary>
        static Mesh Board(System.Random random, bool both)
        {
            const int teeth = 7;
            float[] right = new float[teeth + 1], left = new float[teeth + 1];
            for (int i = 0; i <= teeth; i++)
            {
                float jag = (i % 2 == 0 ? 0.02f : 0.16f) + 0.12f * (float)random.NextDouble();
                right[i] = 0.5f - jag;
                left[i] = both ? -0.5f + (i % 2 == 1 ? 0.02f : 0.14f) + 0.1f * (float)random.NextDouble() : -0.5f;
            }
            var shape = new Builder();
            for (int i = 0; i < teeth; i++)
            {
                float low = (float)i / teeth - 0.5f, high = (i + 1f) / teeth - 0.5f;
                Vector2 a = new Vector2(left[i], low), b = new Vector2(right[i], low), c = new Vector2(right[i + 1], high), d = new Vector2(left[i + 1], high);
                shape.Quad(0, At(a, 0.5f), At(b, 0.5f), At(c, 0.5f), At(d, 0.5f));
                shape.Quad(0, At(d, -0.5f), At(c, -0.5f), At(b, -0.5f), At(a, -0.5f));
                shape.Quad(1, At(b, -0.5f), At(c, -0.5f), At(c, 0.5f), At(b, 0.5f));
                shape.Quad(both ? 1 : 0, At(d, -0.5f), At(a, -0.5f), At(a, 0.5f), At(d, 0.5f));
            }
            shape.Quad(0, new Vector3(left[0], -0.5f, -0.5f), new Vector3(right[0], -0.5f, -0.5f), new Vector3(right[0], -0.5f, 0.5f), new Vector3(left[0], -0.5f, 0.5f));
            shape.Quad(0, new Vector3(right[teeth], 0.5f, -0.5f), new Vector3(left[teeth], 0.5f, -0.5f), new Vector3(left[teeth], 0.5f, 0.5f), new Vector3(right[teeth], 0.5f, 0.5f));
            return shape.Finish("Splitterbrett");
        }

        static Vector3 At(Vector2 flat, float z) => new Vector3(flat.x, flat.y, z);

        sealed class Builder
        {
            readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<int>[] parts = { new List<int>(), new List<int>() };

            public void Triangle(int part, Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                foreach (var corner in new[] { a, b, c })
                {
                    parts[part].Add(vertices.Count);
                    vertices.Add(corner);
                    normals.Add(normal);
                }
            }

            public void Quad(int part, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(part, a, b, c);
                Triangle(part, a, c, d);
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(parts[0], 0);
                mesh.SetTriangles(parts[1], 1);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one);
                return mesh;
            }
        }
    }
}
