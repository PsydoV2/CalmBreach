using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Trockenbauwand oder Türblatt aus einem Raster kleiner, unregelmäßiger Zellen. Schüsse brechen Zellen heraus:
    /// Durch die Löcher kann man sehen, schießen und Granaten werfen, Licht fällt hindurch, dicht gesetzte Treffer reißen größere Stücke heraus.
    /// Der BoxCollider bleibt für Bewegung und Trefferprüfung ganz, nur eine Sprengladung öffnet einen Durchgang, durch den man auch gehen kann.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PerforatedPanel : MonoBehaviour
    {
        const int ChunkCells = 16;
        const float MaxPath = 0.7f;
        const float PassageWidth = 1.04f, PassageHeight = 1.98f;
        const float Jitter = 0.48f; // darüber könnten sich Zellen nach innen falten

        [Tooltip("Breite, Höhe, Dicke in Metern")] public Vector3 size = new Vector3(2f, 2.7f, 0.12f);
        [Min(0.02f)] public float cell = 0.04f;
        public Material surface;
        [Tooltip("Bruchkante im Loch")] public Material core;
        public bool wood;
        [Tooltip("Anteil des Schadens, der nach dem Durchschuss bleibt")] [Range(0f, 1f)] public float damageFactor = 0.85f;
        [Tooltip("Die unversehrte Fläche in einem Stück. Erst der erste Treffer legt das Raster an")] public GameObject preview;

        int columns, rows;
        bool[] solid, held;
        Vector2[] points;
        MeshFilter[] chunks;
        GameObject grid;
        int chunkColumns, chunkRows;
        readonly HashSet<int> dirty = new HashSet<int>();
        readonly List<Vector2> passages = new List<Vector2>(); // links und rechts in eigenen Koordinaten
        readonly List<BoxCollider> frame = new List<BoxCollider>();
        readonly List<NavMeshLinkInstance> links = new List<NavMeshLinkInstance>();

        static readonly List<Vector3> vertices = new List<Vector3>();
        static readonly List<Vector3> normals = new List<Vector3>();
        static readonly List<int> faceTriangles = new List<int>();
        static readonly List<int> coreTriangles = new List<int>();
        static readonly Queue<int> open = new Queue<int>();

        public Color SurfaceColor => surface.GetColor("_BaseColor");
        public Color CoreColor => core.GetColor("_BaseColor");
        public int HoleCells { get; private set; }
        public int Passages => passages.Count;

        BoxCollider whole;

        void Awake()
        {
            whole = GetComponent<BoxCollider>();
            columns = Mathf.Max(1, Mathf.RoundToInt(size.x / cell));
            rows = Mathf.Max(1, Mathf.RoundToInt(size.y / cell));
            solid = new bool[columns * rows];
            held = new bool[columns * rows];
            for (int i = 0; i < solid.Length; i++) solid[i] = true;
            if (preview == null) BuildGrid();
        }

        void BuildGrid()
        {
            BuildPoints();
            grid = new GameObject("Raster") { layer = gameObject.layer };
            grid.transform.SetParent(transform, false);
            chunkColumns = (columns + ChunkCells - 1) / ChunkCells;
            chunkRows = (rows + ChunkCells - 1) / ChunkCells;
            chunks = new MeshFilter[chunkColumns * chunkRows];
            for (int i = 0; i < chunks.Length; i++)
            {
                var child = new GameObject("Feld " + i) { layer = gameObject.layer };
                child.transform.SetParent(grid.transform, false);
                chunks[i] = child.AddComponent<MeshFilter>();
                chunks[i].sharedMesh = new Mesh();
                child.AddComponent<MeshRenderer>().sharedMaterials = new[] { surface, core };
                dirty.Add(i);
            }
            if (preview == null) Rebuild();
        }

        void ShowWhole(bool whole)
        {
            if (preview == null || preview.activeSelf == whole) return;
            if (!whole && grid == null) BuildGrid();
            preview.SetActive(whole);
            if (grid != null) grid.SetActive(!whole);
        }

        void OnDestroy()
        {
            foreach (var link in links) NavMesh.RemoveLink(link);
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
                    // An Feldgrenzen gerade, damit unversehrte Felder aus einem einzigen Block bestehen können.
                    if (x % ChunkCells == 0) jitterX = 0f;
                    if (y % ChunkCells == 0) jitterY = 0f;
                    points[y * (columns + 1) + x] = new Vector2(x * dx - size.x * 0.5f + jitterX, y * dy - size.y * 0.5f + jitterY);
                }
            }
        }

        public void Repair()
        {
            Close();
            for (int i = 0; i < solid.Length; i++) solid[i] = true;
            HoleCells = 0;
            if (chunks == null) return;
            for (int i = 0; i < chunks.Length; i++) dirty.Add(i);
            Rebuild();
            ShowWhole(true);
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

            ShowWhole(false);
            radius *= Mathf.Max(0.1f, Game.I.feel.wallHoles);
            Carve(from, radius);
            Carve(to, radius * 1.3f); // Austritt reißt weiter auf
            DropIslands();
            Rebuild();
            return true;
        }

        // --- Durchgang ---------------------------------------------------------------

        /// <summary>Hier passt ein mannshohes Loch bis fast zum Boden hin.</summary>
        public bool Passable(Vector3 point)
        {
            if (wood || size.x < 0.85f || size.y < 1.9f || Mathf.Abs(transform.up.y) < 0.99f) return false;
            // Brüstungen und Stürze reichen nicht bis zum Boden.
            var foot = transform.TransformPoint(new Vector3(transform.InverseTransformPoint(point).x, -size.y * 0.5f, 0f));
            return Physics.Raycast(foot + transform.forward * (size.z * 0.5f + 0.25f) + Vector3.up * 0.5f, Vector3.down, 0.85f, Layers.ShotMask & ~(1 << Layers.Target), QueryTriggerInteraction.Ignore);
        }

        /// <summary>Reißt ein Loch auf, durch das Spieler und Gegner gehen können. Eine Fußleiste bleibt als flache Schwelle liegen.</summary>
        public void OpenPassage(Vector3 point, Vector3 direction)
        {
            float half = Mathf.Min(PassageWidth, size.x) * 0.5f, edge = size.x * 0.5f;
            float middle = Mathf.Clamp(transform.InverseTransformPoint(point).x, half - edge, edge - half);
            float left = middle - half, right = middle + half;
            // Ein schmaler Rest neben dem Loch hielte nicht.
            if (left + edge < 0.14f) left = -edge;
            if (edge - right < 0.14f) right = edge;

            ShowWhole(false);
            float dx = size.x / columns, dy = size.y / rows, seed = Random.value * 50f;
            for (int y = 0; y < rows; y++)
            {
                float up = (y + 0.5f) * dy;
                for (int x = 0; x < columns; x++)
                {
                    float at = (x + 0.5f) * dx - edge;
                    // Ausgefranster Rand nach außen, oben abgerundet
                    float ragged = 0.11f * Mathf.PerlinNoise(at * 5f + seed, up * 5f) + 0.05f * Random.value;
                    float over = Mathf.Max(0f, up - (PassageHeight - 0.35f)), round = over * over * 0.9f;
                    if (at > left - ragged + round && at < right + ragged - round && up < PassageHeight + ragged) Clear(x, y);
                }
            }
            // Rundherum brechen weitere Stücke aus, kein Loch ist wie das andere.
            for (int i = 0; i < 7; i++)
            {
                bool side = i < 5;
                var bite = side ? new Vector3(i % 2 == 0 ? left : right, Random.Range(0.25f, PassageHeight) - size.y * 0.5f, 0f) : new Vector3(Random.Range(left, right), PassageHeight - size.y * 0.5f, 0f);
                Carve(bite, Random.Range(0.06f, 0.17f));
            }
            TrimRim();
            Collapse(left, right, direction, point);
            DropIslands();
            Rebuild();

            // Überlappende Durchgänge werden einer.
            for (int i = passages.Count - 1; i >= 0; i--)
            {
                if (passages[i].x > right + 0.14f || passages[i].y < left - 0.14f) continue;
                left = Mathf.Min(left, passages[i].x);
                right = Mathf.Max(right, passages[i].y);
                passages.RemoveAt(i);
            }
            passages.Add(new Vector2(left, right));
            passages.Sort((a, b) => a.x.CompareTo(b.x));
            BuildFrame();
            Link(transform.TransformPoint(new Vector3(middle, -size.y * 0.5f, 0f)), direction);
        }

        /// <summary>Dünne Späne am Rand der Wand und einzelne Zacken hielten nicht.</summary>
        void TrimRim()
        {
            int top = Mathf.Min(rows, Mathf.CeilToInt(PassageHeight / size.y * rows)), thin = Mathf.CeilToInt(0.13f / size.x * columns);
            for (int y = 0; y < top; y++)
                foreach (bool fromLeft in new[] { true, false })
                {
                    int run = 0;
                    while (run < columns && solid[y * columns + (fromLeft ? run : columns - 1 - run)]) run++;
                    if (run > thin) continue;
                    for (int x = 0; x < run; x++) Clear(fromLeft ? x : columns - 1 - x, y);
                }
            for (int pass = 0; pass < 2; pass++)
                for (int y = 1; y < rows - 1; y++)
                    for (int x = 1; x < columns - 1; x++)
                    {
                        int at = y * columns + x;
                        if (solid[at] && (solid[at - 1] ? 1 : 0) + (solid[at + 1] ? 1 : 0) + (solid[at - columns] ? 1 : 0) + (solid[at + columns] ? 1 : 0) < 2) Clear(x, y);
                    }
        }

        /// <summary>Die herausgesprengte Fläche fliegt in großen Platten in den Raum dahinter, ein paar kommen zurück.</summary>
        void Collapse(float left, float right, Vector3 direction, Vector3 origin)
        {
            var rubble = Game.I.fx.Rubble;
            int columnsOut = Mathf.Max(2, Mathf.RoundToInt((right - left) / 0.32f));
            for (int skin = 0; skin < 2; skin++)
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < columnsOut; x++)
                    {
                        if (skin == 1 && Random.value < 0.35f) continue;
                        var at = transform.TransformPoint(new Vector3(Mathf.Lerp(left, right, (x + Random.Range(0.3f, 0.7f)) / columnsOut), (y + Random.Range(0.3f, 0.7f)) / 6f * PassageHeight - size.y * 0.5f, (skin - 0.5f) * size.z * 0.6f));
                        var way = (at - origin) * 1.5f + direction * Random.Range(2.2f, 6.2f) * (skin == 1 || Random.value > 0.18f ? 1f : -0.35f);
                        rubble.Chunk(at, transform.forward, Random.Range(0.2f, 0.44f), 0.016f, surface, core, way / (1f + 0.35f * (at - origin).magnitude) + Vector3.up * 0.7f + Random.insideUnitSphere * 0.8f);
                    }
        }

        /// <summary>Statt eines ganzen Kastens stehen danach einzelne um die Durchgänge herum.</summary>
        void BuildFrame()
        {
            foreach (var part in frame) DestroyImmediate(part);
            frame.Clear();
            void Add(float from, float to, float bottom)
            {
                if (to - from < 0.02f || size.y - bottom < 0.02f) return;
                var part = gameObject.AddComponent<BoxCollider>();
                part.center = new Vector3((from + to) * 0.5f, bottom * 0.5f, 0f);
                part.size = new Vector3(to - from, size.y - bottom, size.z);
                frame.Add(part);
            }
            float at = -size.x * 0.5f;
            foreach (var gap in passages)
            {
                Add(at, gap.x, 0f);
                Add(gap.x, gap.y, PassageHeight);
                at = gap.y;
            }
            Add(at, size.x * 0.5f, 0f);
            whole.enabled = false;
            Physics.SyncTransforms();
        }

        /// <summary>Das Wegenetz kennt die Wand nur als Hindernis, eine Verbindung führt hindurch.</summary>
        void Link(Vector3 foot, Vector3 direction)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * (size.z * 0.5f + 0.4f);
            if (!NavMesh.SamplePosition(foot - direction, out var from, 0.7f, NavMesh.AllAreas) || !NavMesh.SamplePosition(foot + direction, out var to, 0.7f, NavMesh.AllAreas)) return;
            if (Mathf.Abs(from.position.y - to.position.y) > 0.4f || Vector3.Dot(from.position - foot, direction) >= 0f || Vector3.Dot(to.position - foot, direction) <= 0f) return;
            links.Add(NavMesh.AddLink(new NavMeshLinkData { startPosition = from.position, endPosition = to.position, width = 0.3f, bidirectional = true, costModifier = -1f, area = 0 }));
        }

        void Close()
        {
            foreach (var link in links) NavMesh.RemoveLink(link);
            links.Clear();
            passages.Clear();
            foreach (var part in frame) DestroyImmediate(part);
            frame.Clear();
            whole.enabled = true;
        }

        /// <summary>Passt eine Kugel mit diesem Radius auf ihrem Weg durch ein Loch? Ohne Weg zählt nur, wo sie gerade ist.</summary>
        public bool Fits(Vector3 point, Vector3 direction, float radius)
        {
            var at = transform.InverseTransformPoint(point);
            var way = transform.InverseTransformDirection(direction);
            float half = size.z * 0.5f;
            if (Mathf.Abs(way.z) < 0.05f * way.magnitude || way.sqrMagnitude < 0.01f) return Gap(at, radius);
            float enter = Mathf.Max(0f, (-Mathf.Sign(way.z) * half - at.z) / way.z), leave = Mathf.Max(0f, (Mathf.Sign(way.z) * half - at.z) / way.z);
            return Gap(at + way * enter, radius) && Gap(at + way * ((enter + leave) * 0.5f), radius) && Gap(at + way * leave, radius);
        }

        bool Gap(Vector3 local, float radius)
        {
            if (!IsOpenLocal(local)) return false;
            for (int i = 0; i < 8; i++)
                if (!IsOpenLocal(local + new Vector3(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f), 0f) * radius)) return false;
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
            for (int start = 0; start < solid.Length; start++)
            {
                if (!solid[start] || held[start]) continue;
                // Ein ganzes Stück am Stück: Es kippt heraus und zerfällt nicht zu Staub.
                int minX = columns, maxX = 0, minY = rows, maxY = 0, count = 0;
                Visit(start % columns, start / columns);
                while (open.Count > 0)
                {
                    int i = open.Dequeue(), x = i % columns, y = i / columns;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    count++;
                    if (x > 0) Visit(x - 1, y);
                    if (x < columns - 1) Visit(x + 1, y);
                    if (y > 0) Visit(x, y - 1);
                    if (y < rows - 1) Visit(x, y + 1);
                    Clear(x, y);
                }
                if (shown++ > 12) continue;
                var middle = transform.TransformPoint(new Vector3(((minX + maxX + 1f) * 0.5f / columns - 0.5f) * size.x, ((minY + maxY + 1f) * 0.5f / rows - 0.5f) * size.y, 0f));
                Game.I.fx.Shards(middle, Vector3.down, SurfaceColor, 4);
                float wide = Mathf.Sqrt(count) * cell * 1.15f;
                if (count < 3) continue;
                foreach (int side in new[] { -1, 1 })
                    Game.I.fx.Rubble.Chunk(middle + transform.forward * (side * size.z * 0.3f), transform.forward, Mathf.Min(0.8f, wide), Mathf.Min(0.02f, size.z * 0.4f), surface, core, transform.forward * (side * Random.Range(0.1f, 0.7f)) + Random.insideUnitSphere * 0.2f, wood ? Stuff.Holz : Stuff.Keramik);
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
            int endX = Mathf.Min(columns, startX + ChunkCells), endY = Mathf.Min(rows, startY + ChunkCells);
            if (Intact(startX, startY, endX, endY)) AddBlock(startX, startY, endX, endY);
            else
                for (int y = startY; y < endY; y++)
                    for (int x = startX; x < endX; x++)
                        if (solid[y * columns + x]) AddBlock(x, y, x + 1, y + 1);

            var mesh = chunks[index].sharedMesh;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(faceTriangles, 0);
            mesh.SetTriangles(coreTriangles, 1);
        }

        /// <summary>Auch die Nachbarzellen müssen heil sein, sonst fehlt am Rand die Bruchkante.</summary>
        bool Intact(int startX, int startY, int endX, int endY)
        {
            for (int y = Mathf.Max(0, startY - 1); y < Mathf.Min(rows, endY + 1); y++)
                for (int x = Mathf.Max(0, startX - 1); x < Mathf.Min(columns, endX + 1); x++)
                    if (!solid[y * columns + x]) return false;
            return true;
        }

        void AddBlock(int x, int y, int toX, int toY)
        {
            int stride = columns + 1;
            Vector3 a = points[y * stride + x], b = points[toY * stride + x], c = points[toY * stride + toX], d = points[y * stride + toX];
            var near = Vector3.back * (size.z * 0.5f);
            var far = -near;

            Quad(faceTriangles, a + near, b + near, c + near, d + near);
            Quad(faceTriangles, a + far, d + far, c + far, b + far);
            Side(x - 1, y, a + far, b + far, b + near, a + near);
            Side(toX, y, d + near, c + near, c + far, d + far);
            Side(x, toY, b + near, b + far, c + far, c + near);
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
