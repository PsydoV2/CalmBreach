using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Trockenbauwand oder Türblatt aus einem Raster kleiner, unregelmäßiger Zellen. Schüsse brechen Zellen heraus:
    /// Durch die Löcher kann man sehen und schießen, Licht fällt hindurch, dicht gesetzte Treffer reißen größere Stücke heraus.
    /// Der BoxCollider bleibt für Bewegung und Trefferprüfung ganz.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PerforatedPanel : MonoBehaviour
    {
        const int ChunkCells = 16;
        const float MaxPath = 0.7f;
        const float Jitter = 0.48f; // darüber könnten sich Zellen nach innen falten

        [Tooltip("Breite, Höhe, Dicke in Metern")] public Vector3 size = new Vector3(2f, 2.7f, 0.12f);
        [Min(0.02f)] public float cell = 0.04f;
        public Material surface;
        [Tooltip("Bruchkante im Loch")] public Material core;
        public bool wood;
        [Tooltip("Anteil des Schadens, der nach dem Durchschuss bleibt")] [Range(0f, 1f)] public float damageFactor = 0.85f;
        [Tooltip("Nur Vorschau im Editor, wird beim Start ersetzt")] public GameObject preview;

        int columns, rows;
        bool[] solid, held;
        Vector2[] points;
        MeshFilter[] chunks;
        int chunkColumns, chunkRows;
        readonly HashSet<int> dirty = new HashSet<int>();

        static readonly List<Vector3> vertices = new List<Vector3>();
        static readonly List<Vector3> normals = new List<Vector3>();
        static readonly List<int> faceTriangles = new List<int>();
        static readonly List<int> coreTriangles = new List<int>();
        static readonly Queue<int> open = new Queue<int>();

        public Color SurfaceColor => surface.GetColor("_BaseColor");
        public Color CoreColor => core.GetColor("_BaseColor");
        public int HoleCells { get; private set; }

        void Awake()
        {
            if (preview != null) preview.SetActive(false);
            columns = Mathf.Max(1, Mathf.RoundToInt(size.x / cell));
            rows = Mathf.Max(1, Mathf.RoundToInt(size.y / cell));
            solid = new bool[columns * rows];
            held = new bool[columns * rows];
            BuildPoints();

            chunkColumns = (columns + ChunkCells - 1) / ChunkCells;
            chunkRows = (rows + ChunkCells - 1) / ChunkCells;
            chunks = new MeshFilter[chunkColumns * chunkRows];
            for (int i = 0; i < chunks.Length; i++)
            {
                var child = new GameObject("Feld " + i) { layer = gameObject.layer };
                child.transform.SetParent(transform, false);
                chunks[i] = child.AddComponent<MeshFilter>();
                chunks[i].sharedMesh = new Mesh();
                child.AddComponent<MeshRenderer>().sharedMaterials = new[] { surface, core };
            }
            Repair();
        }

        void OnDestroy()
        {
            if (chunks == null) return;
            foreach (var chunk in chunks)
                if (chunk != null) Destroy(chunk.sharedMesh);
        }

        // Verschobene Rasterpunkte lassen Löcher gebrochen statt pixelig aussehen. Der Rand bleibt gerade.
        void BuildPoints()
        {
            points = new Vector2[(columns + 1) * (rows + 1)];
            float dx = size.x / columns, dy = size.y / rows;
            var random = new System.Random(columns * 73856093 ^ rows * 19349663);
            for (int y = 0; y <= rows; y++)
            {
                for (int x = 0; x <= columns; x++)
                {
                    float jitterX = ((float)random.NextDouble() - 0.5f) * Jitter * dx;
                    float jitterY = ((float)random.NextDouble() - 0.5f) * Jitter * dy;
                    if (x == 0 || x == columns) jitterX = 0f;
                    if (y == 0 || y == rows) jitterY = 0f;
                    points[y * (columns + 1) + x] = new Vector2(x * dx - size.x * 0.5f + jitterX, y * dy - size.y * 0.5f + jitterY);
                }
            }
        }

        public void Repair()
        {
            for (int i = 0; i < solid.Length; i++) solid[i] = true;
            HoleCells = 0;
            for (int i = 0; i < chunks.Length; i++) dirty.Add(i);
            Rebuild();
        }

        /// <summary>
        /// Schießt durch die Fläche. exit ist der Austrittspunkt. Gibt false zurück, wenn dort schon ein Loch war
        /// und die Kugel frei hindurchfliegt.
        /// </summary>
        public bool Punch(Vector3 point, Vector3 direction, float radius, out Vector3 exit)
        {
            var from = transform.InverseTransformPoint(point);
            var dir = transform.InverseTransformDirection(direction).normalized;
            float path = MaxPath;
            if (Mathf.Abs(dir.z) > 0.001f)
                path = Mathf.Clamp((Mathf.Sign(dir.z) * size.z * 0.5f - from.z) / dir.z, 0f, MaxPath);
            var to = from + dir * path;
            exit = transform.TransformPoint(to);

            if (IsOpenLocal(from) && IsOpenLocal(to)) return false;

            Carve(from, radius);
            Carve(to, radius * 1.25f); // Austritt reißt weiter auf
            DropIslands();
            Rebuild();
            return true;
        }

        /// <summary>Ist die Fläche an dieser Stelle durchbrochen?</summary>
        public bool IsOpen(Vector3 worldPoint) => IsOpenLocal(transform.InverseTransformPoint(worldPoint));

        bool IsOpenLocal(Vector3 local)
        {
            int x = Mathf.FloorToInt((local.x / size.x + 0.5f) * columns), y = Mathf.FloorToInt((local.y / size.y + 0.5f) * rows);
            return x >= 0 && y >= 0 && x < columns && y < rows && !solid[y * columns + x];
        }

        void Carve(Vector3 center, float radius)
        {
            float dx = size.x / columns, dy = size.y / rows;
            float fx = (center.x / size.x + 0.5f) * columns, fy = (center.y / size.y + 0.5f) * rows;
            int cx = Mathf.Clamp(Mathf.FloorToInt(fx), 0, columns - 1), cy = Mathf.Clamp(Mathf.FloorToInt(fy), 0, rows - 1);
            int reach = Mathf.CeilToInt(radius * 1.4f / Mathf.Min(dx, dy));
            for (int y = Mathf.Max(0, cy - reach); y <= Mathf.Min(rows - 1, cy + reach); y++)
            {
                for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(columns - 1, cx + reach); x++)
                {
                    float distance = new Vector2((x + 0.5f - fx) * dx, (y + 0.5f - fy) * dy).magnitude;
                    if ((x == cx && y == cy) || distance < radius * Random.Range(0.7f, 1.3f)) Clear(x, y);
                }
            }
        }

        void Clear(int x, int y)
        {
            int index = y * columns + x;
            if (!solid[index]) return;
            solid[index] = false;
            HoleCells++;
            // Nachbarn bekommen neue Bruchkanten und können in einem anderen Feld liegen.
            MarkDirty(x, y);
            MarkDirty(Mathf.Max(0, x - 1), y);
            MarkDirty(Mathf.Min(columns - 1, x + 1), y);
            MarkDirty(x, Mathf.Max(0, y - 1));
            MarkDirty(x, Mathf.Min(rows - 1, y + 1));
        }

        void MarkDirty(int x, int y) => dirty.Add(y / ChunkCells * chunkColumns + x / ChunkCells);

        /// <summary>Rundum freigeschossene Stücke fallen heraus, statt in der Luft zu hängen.</summary>
        void DropIslands()
        {
            System.Array.Clear(held, 0, held.Length);
            open.Clear();
            void Visit(int x, int y)
            {
                int i = y * columns + x;
                if (!solid[i] || held[i]) return;
                held[i] = true;
                open.Enqueue(i);
            }

            for (int x = 0; x < columns; x++) { Visit(x, 0); Visit(x, rows - 1); }
            for (int y = 0; y < rows; y++) { Visit(0, y); Visit(columns - 1, y); }
            while (open.Count > 0)
            {
                int i = open.Dequeue(), x = i % columns, y = i / columns;
                if (x > 0) Visit(x - 1, y);
                if (x < columns - 1) Visit(x + 1, y);
                if (y > 0) Visit(x, y - 1);
                if (y < rows - 1) Visit(x, y + 1);
            }

            int shown = 0;
            for (int i = 0; i < solid.Length; i++)
            {
                if (!solid[i] || held[i]) continue;
                int x = i % columns, y = i / columns;
                Clear(x, y);
                if (shown++ < 12) Game.I.fx.Shards(transform.TransformPoint(points[y * (columns + 1) + x]), Vector3.down, SurfaceColor, 2);
            }
        }

        void Rebuild()
        {
            foreach (int index in dirty) BuildChunk(index);
            dirty.Clear();
        }

        void BuildChunk(int index)
        {
            vertices.Clear();
            normals.Clear();
            faceTriangles.Clear();
            coreTriangles.Clear();

            int startX = index % chunkColumns * ChunkCells, startY = index / chunkColumns * ChunkCells;
            for (int y = startY; y < Mathf.Min(rows, startY + ChunkCells); y++)
                for (int x = startX; x < Mathf.Min(columns, startX + ChunkCells); x++)
                    if (solid[y * columns + x]) AddCell(x, y);

            var mesh = chunks[index].sharedMesh;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(faceTriangles, 0);
            mesh.SetTriangles(coreTriangles, 1);
        }

        void AddCell(int x, int y)
        {
            int stride = columns + 1;
            Vector3 a = points[y * stride + x], b = points[(y + 1) * stride + x], c = points[(y + 1) * stride + x + 1], d = points[y * stride + x + 1];
            var near = Vector3.back * (size.z * 0.5f);
            var far = -near;

            Quad(faceTriangles, a + near, b + near, c + near, d + near);
            Quad(faceTriangles, a + far, d + far, c + far, b + far);
            Side(x - 1, y, a + far, b + far, b + near, a + near);
            Side(x + 1, y, d + near, c + near, c + far, d + far);
            Side(x, y + 1, b + near, b + far, c + far, c + near);
            Side(x, y - 1, a + far, a + near, d + near, d + far);
        }

        void Side(int x, int y, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            bool outside = x < 0 || y < 0 || x >= columns || y >= rows;
            if (outside) Quad(faceTriangles, a, b, c, d);
            else if (!solid[y * columns + x]) Quad(coreTriangles, a, b, c, d);
        }

        static void Quad(List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            var normal = Vector3.Cross(b - a, c - a).normalized;
            for (int i = 0; i < 4; i++) normals.Add(normal);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }
    }
}
