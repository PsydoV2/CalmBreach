using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Baut das Bürohaus Kontor Lindenhof: 28 x 18 Meter, zwei Etagen, 25 Räume. In der Mitte eine Halle über beide Etagen mit Galerie und Oberlicht,
    /// ringsum raumhohe Glaswände, die beim ersten Schuss zerspringen und dann ein Durchgang sind. Süden ist -Z.
    /// </summary>
    public static partial class RangeBuilder
    {
        public const string OfficePath = "Assets/_Game/Scenes/Buero.unity";
        const float OfficeWidth = 28f, OfficeDepth = 18f;
        const float GlassTop = 2.62f;

        // Luftraum der Halle, das Treppenloch hinten und das Oberlicht
        static readonly Rect Atrium = Rect.MinMaxRect(-4f, 0f, 4f, 7.2f);
        static readonly Rect OfficeWell = new Rect(12.45f, 12.1f, 1.55f, StairLength);
        static readonly Rect Skylight = Rect.MinMaxRect(-2.6f, 1.4f, 2.6f, 5.8f);

        static Material anthracite, oak, oakLight, cedar, cedarDark, render, screed, screedDark, stoneDark, carpet, carpetDark, carpetWarm, felt, feltWarm, frost, glassWall, shardGlass, asphalt, screenWarm, screenLilac, vendingGlow, ledTeal, ledAmber;
        static ParticleSystem glassShower;

        static void OfficeMaterials()
        {
            anthracite = Palette.Lit("Anthrazit", Palette.Hex("3B4046"), 0.3f);
            oak = Palette.Lit("Eiche", Palette.Hex("CFA36C"), 0.18f);
            oakLight = Palette.Lit("Eiche hell", Palette.Hex("DDB683"), 0.18f);
            cedar = Palette.Lit("Zeder", Palette.Hex("B8753F"), 0.08f);
            cedarDark = Palette.Lit("Zeder dunkel", Palette.Hex("A06234"), 0.08f);
            render = Palette.Lit("Putz warm", Palette.Hex("F0E3CC"), 0.02f);
            screed = Palette.Lit("Terrazzo hell", Palette.Hex("D9CBB4"), 0.5f);
            screedDark = Palette.Lit("Terrazzo", Palette.Hex("CDBDA4"), 0.5f);
            stoneDark = Palette.Lit("Wegplatte hell", Palette.Hex("CDBDA4"), 0.08f);
            carpet = Palette.Lit("Teppichfliese Salbei", Palette.Hex("7F938A"), 0f);
            carpetDark = Palette.Lit("Teppichfliese Petrol", Palette.Hex("5E7C7C"), 0f);
            carpetWarm = Palette.Lit("Teppichfliese Sand", Palette.Hex("B79E7C"), 0f);
            felt = Palette.Lit("Filz Petrol", Palette.Hex("4E8784"), 0f);
            feltWarm = Palette.Lit("Filz Ziegel", Palette.Hex("C9714A"), 0f);
            asphalt = Palette.Lit("Asphalt", Palette.Hex("6B665F"), 0.05f);
            frost = Palette.Glass("Milchglas", Palette.Hex("F4F1E6"), 0.42f);
            glassWall = Palette.Glass("Glaswand", Palette.Hex("CBE4E2"), 0.13f);
            shardGlass = Palette.Glass("Glasscherben", Palette.Hex("E2F3F1"), 0.5f);
            screenWarm = Palette.Glow("Bildschirm warm", Palette.Hex("F2C48A"), 0.95f);
            screenLilac = Palette.Glow("Bildschirm flieder", Palette.Hex("B3AEDC"), 0.9f);
            vendingGlow = Palette.Glow("Automatenlicht", Palette.Hex("FFE9C4"), 1.1f);
            ledTeal = Palette.Glow("Leuchtdiode petrol", Palette.Hex("6FE3D2"), 1.5f);
            ledAmber = Palette.Glow("Leuchtdiode bernstein", Palette.Hex("FFB84D"), 1.5f);
        }

        static void BuildOffice()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            OfficeMaterials();
            var lights = BuildMood("Stimmung Büro", new Vector3(18f, 50f, 0f), Palette.Hex("FFB676"), 2.7f, Palette.Hex("AEB0C8"), Palette.Hex("BE9C84"), Palette.Hex("F1BE90"));
            glassShower = BuildGlassShower();

            var office = Empty(null, "Kontor");
            var ground = Empty(office, "Erdgeschoss");
            var upper = Empty(office, "Obergeschoss", Vector3.up * Storey);
            OfficeGroundWalls(ground);
            OfficeUpperWalls(upper);
            OfficeFloors(ground, upper);
            var shell = Empty(office, "Hülle");
            OfficeShell(shell);

            var furniture = Empty(null, "Einrichtung");
            var below = Empty(furniture, "Möbel unten");
            var above = Empty(furniture, "Möbel oben", Vector3.up * Storey);
            FurnishOfficeGround(below, lights);
            FurnishOfficeUpper(above, lights);
            var garden = Empty(null, "Garten");
            OfficeGarden(garden);

            var inside = new Bounds(new Vector3(0f, Storey, OfficeDepth * 0.5f), new Vector3(OfficeWidth, Storey * 2f, OfficeDepth));
            BuildNavigation("Wegenetz Büro", inside, office, furniture);
            BuildFuseBox(new Vector3(OfficeWidth * 0.5f + 1.2f, 1.35f, 6.5f), Vector3.left);

            var posts = Empty(null, "Posten");
            var enemies = OfficeEnemies(posts);
            var hostages = new[] { "Geisel Flieder", "Geisel Petrol", "Geisel Senf" }.Select((h, i) => PlaceHostage(Prefab<Hostage>(h), i * 1.5f, -3f, 0f)).ToArray();
            var spots = OfficeHostageSpots(posts);
            for (int i = 0; i < hostages.Length; i++)
            {
                hostages[i].transform.SetPositionAndRotation(spots[i].position, spots[i].rotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(hostages[i].transform);
            }
            PlaceEvidence(posts);
            Empty(null, "Zielperson").gameObject.AddComponent<ArrestTarget>().person = enemies.First(e => e.name == "Gegner Chefbüro");

            const string asset = "Einsatz Büro";
            AssetDatabase.LoadAssetAtPath<MissionInfo>($"{Data}/{asset}.asset").goals = new[] { "Beweise sichern", "Zielperson festnehmen" };
            var sky = BuildSky(lights, inside, Rect.MinMaxRect(-21f, -14f, 21f, 26f));
            FinishMission(asset, 25, 2, new Vector3(0f, 0.05f, -10.6f), inside, enemies, hostages, spots, sky,
                new StartPoint("Seitentür", new Vector3(19f, 0.05f, 17f), 215f), new StartPoint("Lieferhof", new Vector3(-12.4f, 0.05f, 23.6f), 180f));
            var dark = Palette.Glass("Fensterglas Nacht", Palette.Hex("31435E"), 0.2f);
            sky.glowing = sky.glowing.Concat(new[] { glassWall, frost, shardGlass, screenWarm, screenLilac, vendingGlow }).ToArray();
            sky.dimmed = sky.dimmed.Concat(new[] { dark, Palette.Glass("Milchglas Nacht", Palette.Hex("55688A"), 0.4f), Palette.Glass("Glasscherben Nacht", Palette.Hex("7F95B8"), 0.4f), black, black, black }).ToArray();

            Flicker.Settle(ground, upper, shell, garden, below, above);
            foreach (var part in new[] { ground, upper, shell, garden, below, above }) MeshMerger.Merge(part.gameObject, "Büro " + part.name);
            Photograph("Buero", new Vector3(15.4f, 3.1f, -13.2f), new Vector3(-0.6f, 2.9f, 1f), 56f);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, OfficePath);
        }

        // --- Öffnungen in Außenwänden ----------------------------------------------

        /// <summary>Tür, Fensterband mit Brüstung oder Glasfront bis zum Boden.</summary>
        readonly struct Opening
        {
            public readonly float At, Width, Bottom, Top;
            public readonly bool Door;

            public Opening(float at, float width, float bottom, float top, bool door = false)
            {
                At = at;
                Width = width;
                Bottom = bottom;
                Top = top;
                Door = door;
            }
        }

        static Opening Exit(float at) => new Opening(at, 1.18f, 0f, 2.18f, true);
        static Opening Front(float at, float width) => new Opening(at, width, 0f, GlassTop);
        static Opening Band(float at, float width, float bottom = 0.72f) => new Opening(at, width, bottom, 2.46f);

        static void OfficeOuter(Transform house, string name, Vector2 from, Vector2 to, params Opening[] openings)
        {
            var root = WallRoot(house, name, from, to, out float length);
            const float half = OuterWall * 0.5f;
            bool ground = house.position.y < 0.1f;
            var planks = new System.Random(name.Length + (ground ? 0 : 40));

            void Piece(float a, float b, float low, float high)
            {
                float middle = (a + b) * 0.5f, width = b - a, center = (low + high) * 0.5f;
                if (width < 0.01f || high - low < 0.01f) return;
                Solid(root, "Mauer", new Vector3(width, high - low, OuterWall), new Vector3(middle, center, 0f), render, 0.004f);
                if (ground)
                {
                    if (low == 0f) Part(root, "Sockel", MeshFactory.Box(new Vector3(width, 0.3f, 0.04f), 0.01f), anthracite, new Vector3(middle, 0.13f, -half - 0.012f));
                }
                else
                {
                    // Oben eine Schalung aus Zedernholz, jede Latte ein wenig anders
                    int count = Mathf.Max(1, Mathf.RoundToInt(width / 0.15f));
                    for (int i = 0; i < count; i++)
                        Part(root, "Latte", RawBox(new Vector3(width / count - 0.025f, high - low, 0.045f)), planks.Next(3) == 0 ? cedarDark : cedar, new Vector3(a + (i + 0.5f) * width / count, center, -half - 0.02f));
                }
                if (low == 0f) Part(root, "Fußleiste", MeshFactory.Box(new Vector3(width, 0.09f, 0.025f), 0.006f), oak, new Vector3(middle, 0.045f, half + 0.01f));
            }

            float at = -half;
            foreach (var opening in openings.OrderBy(o => o.At))
            {
                float left = opening.At - opening.Width * 0.5f, right = opening.At + opening.Width * 0.5f;
                Piece(at, left, 0f, RoomHeight);
                Piece(left, right, opening.Top, RoomHeight);
                Piece(left, right, 0f, opening.Bottom);
                at = right;
                if (opening.Door) MakeDoor(root, new Vector3(opening.At, 0f, 0f), OuterWall);
                else WindowFront(root, opening, planks);
            }
            Piece(at, length + half, 0f, RoomHeight);
        }

        /// <summary>Großes Fenster aus mehreren Scheiben in schlankem, dunklem Rahmen.</summary>
        static void WindowFront(Transform root, Opening opening, System.Random random)
        {
            float height = opening.Top - opening.Bottom, middle = (opening.Top + opening.Bottom) * 0.5f, left = opening.At - opening.Width * 0.5f;
            const float half = OuterWall * 0.5f;
            foreach (int side in new[] { -1, 1 })
            {
                Part(root, "Rahmen", MeshFactory.Box(new Vector3(0.06f, height, 0.14f), 0.008f), anthracite, new Vector3(opening.At + side * (opening.Width * 0.5f - 0.03f), middle, 0f));
                Part(root, "Rahmen quer", MeshFactory.Box(new Vector3(opening.Width, 0.05f, 0.14f), 0.008f), anthracite, new Vector3(opening.At, middle + side * (height * 0.5f - 0.025f), 0f));
            }
            int count = Mathf.Max(1, Mathf.CeilToInt((opening.Width - 0.15f) / 1.35f));
            float width = opening.Width / count;
            for (int i = 0; i < count; i++)
            {
                float x = left + (i + 0.5f) * width;
                if (i > 0) Trim(root, "Pfosten", new Vector3(0.05f, height, 0.1f), new Vector3(x - width * 0.5f, middle, 0f), anthracite);
                GlassPane(root, new Vector3(x, middle, 0f), width, height, false);
                // Stoffrollo, unterschiedlich weit heruntergelassen
                float drop = 0.12f + random.Next(4) * 0.12f;
                Part(root, "Rollo", MeshFactory.Box(new Vector3(width - 0.08f, drop, 0.012f), 0.003f), linen, new Vector3(x, opening.Top - drop * 0.5f, half - 0.03f));
                Part(root, "Rollostab", MeshFactory.Box(new Vector3(width - 0.06f, 0.025f, 0.02f), 0.006f), oak, new Vector3(x, opening.Top - drop, half - 0.03f));
            }
            if (opening.Bottom > 0f)
            {
                Part(root, "Fensterbank", MeshFactory.Box(new Vector3(opening.Width + 0.06f, 0.035f, 0.2f), 0.01f), oak, new Vector3(opening.At, opening.Bottom - 0.005f, half + 0.03f));
                Part(root, "Sims", MeshFactory.Box(new Vector3(opening.Width + 0.08f, 0.04f, 0.13f), 0.01f), anthracite, new Vector3(opening.At, opening.Bottom - 0.01f, -half - 0.04f));
            }
        }

        // --- Glas ---------------------------------------------------------------------

        /// <summary>
        /// Eine Scheibe, die ganz zerspringt. inner: im Haus, nach beiden Seiten klar durchsichtig. Reicht sie bis zum Boden, ist der Weg danach frei.
        /// </summary>
        static void GlassPane(Transform parent, Vector3 at, float width, float height, bool inner, bool passage = true)
        {
            bool low = at.y - height * 0.5f < 0.15f && passage;
            var pane = Part(parent, "Scheibe", MeshFactory.Box(new Vector3(width - 0.03f, height - 0.03f, 0.014f), 0.002f), inner ? glassWall : windowGlass, at);
            pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            pane.AddComponent<BoxCollider>().size = new Vector3(width, height, 0.03f);
            var breakable = pane.AddComponent<Breakable>();
            breakable.glass = true;
            breakable.clear = inner;
            breakable.returnDelay = 0f;
            var wall = pane.AddComponent<GlassWall>();
            wall.size = new Vector2(width - 0.04f, height - 0.04f);
            wall.shower = glassShower;

            int variant = Mathf.Abs(Mathf.RoundToInt(at.x * 7f)) % 3;
            var teeth = Part(parent, "Zacken", TeethMesh(variant, Mathf.Round(width * 5f) / 5f, Mathf.Round(height * 5f) / 5f), shardGlass, at);
            teeth.transform.localScale = new Vector3(width / (Mathf.Round(width * 5f) / 5f), height / (Mathf.Round(height * 5f) / 5f), 1f);
            wall.teeth = Hidden(teeth);
            if (!low) return;
            wall.litter = Hidden(Part(parent, "Scherben", LitterMesh(variant), shardGlass, new Vector3(at.x, 0.027f, at.z)));
            wall.litter.transform.localScale = new Vector3(width, 1f, 1f);
            if (!inner) return;

            // Streifen auf Augenhöhe, damit niemand hineinläuft
            foreach (var (y, tall) in new[] { (1.02f, 0.2f), (1.17f, 0.035f), (1.55f, 0.035f) })
                Part(pane.transform, "Folie", MeshFactory.Box(new Vector3(width - 0.05f, tall, 0.018f), 0.002f), frost, new Vector3(0f, y - at.y, 0f)).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var barrier = pane.AddComponent<NavMeshObstacle>();
            barrier.shape = NavMeshObstacleShape.Box;
            barrier.size = new Vector3(width, height, 0.1f);
            barrier.carving = true;
            wall.barrier = barrier;
        }

        static GameObject Hidden(GameObject part)
        {
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            part.SetActive(false);
            return part;
        }

        /// <summary>Raumhohe Glaswand mit Türen (Gap wie bei Trockenbau). Rahmen und Türen halten, jede Scheibe zerspringt für sich.</summary>
        static void GlassRun(Transform house, string name, Vector2 from, Vector2 to, params Gap[] gaps)
        {
            var root = WallRoot(house, name, from, to, out float length);
            const float depth = 0.07f;
            Trim(root, "Kopfprofil", new Vector3(length, RoomHeight - GlassTop, depth), new Vector3(length * 0.5f, (RoomHeight + GlassTop) * 0.5f, 0f), anthracite);

            void Post(float x) => Trim(root, "Pfosten", new Vector3(0.05f, GlassTop, depth), new Vector3(Mathf.Clamp(x, 0.025f, length - 0.025f), GlassTop * 0.5f, 0f), anthracite);
            void Run(float a, float b)
            {
                if (b - a < 0.08f) return;
                int count = Mathf.CeilToInt((b - a - 0.1f) / 1.35f);
                float width = (b - a) / Mathf.Max(1, count);
                Part(root, "Fußprofil", MeshFactory.Box(new Vector3(b - a, 0.035f, depth), 0.006f), anthracite, new Vector3((a + b) * 0.5f, 0.018f, 0f));
                for (int i = 0; i < Mathf.Max(1, count); i++)
                {
                    if (i > 0) Post(a + i * width);
                    GlassPane(root, new Vector3(a + (i + 0.5f) * width, GlassTop * 0.5f, 0f), width, GlassTop, true);
                }
            }

            float at = 0f;
            Post(0f);
            foreach (var gap in gaps.OrderBy(g => g.At))
            {
                float left = gap.At - gap.Width * 0.5f, right = gap.At + gap.Width * 0.5f;
                Run(at, left);
                at = right;
                Post(left);
                Post(right);
                if (gap.Kind != GapKind.Tür) continue;
                MakeDoor(root, new Vector3(gap.At, 0f, 0f), 0.06f);
                GlassPane(root, new Vector3(gap.At, (gap.Top + GlassTop) * 0.5f, 0f), gap.Width, GlassTop - gap.Top, true, false);
            }
            Run(at, length);
            Post(length);
        }

        /// <summary>Brüstung aus Glas mit Handlauf. Die Scheiben zerspringen, der Handlauf hält.</summary>
        static void GlassRailing(Transform parent, Vector2 from, Vector2 to)
        {
            var root = WallRoot(parent, "Glasgeländer", from, to, out float length);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 1.3f));
            float width = length / count;
            Part(root, "Handlauf", MeshFactory.Box(new Vector3(length, 0.05f, 0.08f), 0.016f), oak, new Vector3(length * 0.5f, 1.05f, 0f));
            for (int i = 0; i <= count; i++) Part(root, "Pfosten", MeshFactory.Box(new Vector3(0.045f, 1.04f, 0.045f), 0.008f), anthracite, new Vector3(i * width, 0.52f, 0f));
            for (int i = 0; i < count; i++) GlassPane(root, new Vector3((i + 0.5f) * width, 0.54f, 0f), width - 0.05f, 0.88f, true, false);
            Barrier(root, new Vector3(length, 1.05f, 0.06f), new Vector3(length * 0.5f, 0.53f, 0f));
        }

        static Mesh FlatMesh(string name, System.Action<List<Vector3>> fill)
        {
            string path = $"Assets/_Game/Art/Meshes/{name.Replace('.', 'p').Replace(',', 'p')}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var corners = new List<Vector3>();
            fill(corners);
            mesh = new Mesh { name = name };
            mesh.SetVertices(corners);
            mesh.SetTriangles(Enumerable.Range(0, corners.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Spitze Reste rundum im Rahmen, von beiden Seiten zu sehen.</summary>
        static Mesh TeethMesh(int variant, float width, float height) => FlatMesh($"Zacken_{variant}_{width:0.0}_{height:0.0}", corners =>
        {
            var random = new System.Random(variant * 31 + 5);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            void Edge(Vector2 start, Vector2 along, Vector2 inward, float length)
            {
                for (float at = 0f; at < length - 0.02f;)
                {
                    float step = Mathf.Min(length - at, Next(0.05f, 0.17f));
                    if (random.Next(5) > 0)
                    {
                        Vector3 a = start + along * at, b = start + along * (at + step), c = start + along * (at + step * Next(0.1f, 0.9f)) + inward * (Next(0.03f, 0.1f) + (random.Next(6) == 0 ? 0.12f : 0f));
                        corners.AddRange(new[] { a, b, c, a, c, b });
                    }
                    at += step;
                }
            }
            float x = width * 0.5f - 0.02f, y = height * 0.5f - 0.02f;
            Edge(new Vector2(-x, -y), Vector2.right, Vector2.up, x * 2f);
            Edge(new Vector2(-x, y), Vector2.right, Vector2.down, x * 2f);
            Edge(new Vector2(-x, -y), Vector2.up, Vector2.right, y * 2f);
            Edge(new Vector2(x, -y), Vector2.up, Vector2.left, y * 2f);
        });

        /// <summary>Scherben am Boden, 1 breit und etwa 1,6 m tief, zur Scheibe hin dichter.</summary>
        static Mesh LitterMesh(int variant) => FlatMesh($"Scherben_{variant}", corners =>
        {
            var random = new System.Random(variant * 17 + 3);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            for (int i = 0; i < 110; i++)
            {
                var center = new Vector3(Next(-0.52f, 0.52f), Next(0f, 0.006f), Next(-1f, 1f) * Next(0.05f, 0.85f));
                float size = Next(0.012f, 0.05f), turn = Next(0f, 360f);
                for (int k = 0; k < 3; k++) corners.Add(center + Quaternion.Euler(0f, turn + k * 120f + Next(-35f, 35f), 0f) * Vector3.forward * (size * Next(0.6f, 1.2f)));
            }
        });

        /// <summary>Der eine Schauer für alle Scheiben. GlassWall gibt nur die Scherben hinein.</summary>
        static ParticleSystem BuildGlassShower()
        {
            var system = Empty(null, "Scherbenregen").gameObject.AddComponent<ParticleSystem>();
            system.gameObject.layer = Layers.Debris;
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.15f;
            main.maxParticles = 1500;
            main.startRotation3D = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.bounce = 0.22f;
            collision.dampen = 0.45f;
            collision.radiusScale = 0.2f;
            collision.collidesWith = ~((1 << Layers.Player) | (1 << Layers.Debris) | (1 << Layers.Target) | (1 << 2));

            var material = Palette.Glass("Glassplitter", Color.white, 1f);
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var visual = system.GetComponent<ParticleSystemRenderer>();
            visual.renderMode = ParticleSystemRenderMode.Mesh;
            visual.mesh = FlatMesh("Glassplitter", corners =>
            {
                Vector3 a = new Vector3(-0.035f, -0.02f), b = new Vector3(0.04f, -0.028f), c = new Vector3(-0.008f, 0.045f);
                corners.AddRange(new[] { a, b, c, a, c, b });
            });
            visual.sharedMaterial = material;
            visual.alignment = ParticleSystemRenderSpace.World;
            visual.shadowCastingMode = ShadowCastingMode.Off;
            visual.receiveShadows = false;
            return system;
        }

        // --- Wände ---------------------------------------------------------------------

        static void OfficeGroundWalls(Transform floor)
        {
            const float x = OfficeWidth * 0.5f, z = OfficeDepth;
            OfficeOuter(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Band(2.7f, 3.9f), Band(7.3f, 3.9f), Front(11.75f, 3f), Exit(14f), Front(16.25f, 3f), Band(20.5f, 3.9f), Band(25.4f, 3.9f));
            OfficeOuter(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), Band(3.6f, 4f), Exit(8.2f), Band(10.7f, 1.1f));
            OfficeOuter(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), Band(6.5f, 2.6f, 1.5f), Band(19.8f, 1.4f, 1.1f), Front(23.4f, 2.6f), Exit(26.4f));
            OfficeOuter(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), Band(3.5f, 3.9f), Band(9.6f, 3.9f), Band(14.6f, 3.9f));

            GlassRun(floor, "Glas Großraum", new Vector2(-4f, 0f), new Vector2(-4f, 11f), ArchAt(3.5f), ArchAt(9.1f));
            GlassRun(floor, "Glas Besprechung", new Vector2(4f, 0f), new Vector2(4f, 7.2f), DoorAt(1.6f));
            GlassRun(floor, "Glas Flur Süd", new Vector2(4f, 7.2f), new Vector2(x, 7.2f), DoorAt(3.4f), DoorAt(7.2f));
            GlassRun(floor, "Glas Flur Nord", new Vector2(4f, 9.2f), new Vector2(11f, 9.2f), DoorAt(1.2f), DoorAt(5.8f));
            GlassRun(floor, "Glas Server", new Vector2(-4f, 11f), new Vector2(4f, 11f), DoorAt(1.6f));

            Inner(floor, "Kern Ost", new Vector2(4f, 7.2f), new Vector2(4f, z), cream, ArchAt(1f), DoorAt(8.6f));
            Inner(floor, "Besprechung Mitte", new Vector2(9f, 0f), new Vector2(9f, 7.2f), sage, DoorAt(6.2f));
            Inner(floor, "Hintertreppe Süd", new Vector2(11f, 9.2f), new Vector2(x, 9.2f), cream, ArchAt(1.5f));
            Inner(floor, "Büro Mitte", new Vector2(7.5f, 9.2f), new Vector2(7.5f, 13.6f), peach);
            Inner(floor, "Archiv Süd", new Vector2(4f, 13.6f), new Vector2(11f, 13.6f), mist, DoorAt(1.9f), DoorAt(5.4f));
            Inner(floor, "Hintertreppe West", new Vector2(11f, 9.2f), new Vector2(11f, z), cream, DoorAt(7.8f));
            Inner(floor, "Server West", new Vector2(-4f, 11f), new Vector2(-4f, z), mist, DoorAt(3.5f));
            Inner(floor, "Großraum Nord", new Vector2(-x, 11f), new Vector2(-4f, 11f), sage, ArchAt(3.2f), DoorAt(8.3f));
            Inner(floor, "Teeküche Ost", new Vector2(-7.5f, 11f), new Vector2(-7.5f, z), peach, DoorAt(2f));
        }

        static void OfficeUpperWalls(Transform floor)
        {
            const float x = OfficeWidth * 0.5f, z = OfficeDepth;
            OfficeOuter(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Band(2.7f, 3.9f), Band(7.3f, 3.9f), Front(14f, 7.4f), Band(20f, 2.6f), Front(25f, 4.6f));
            OfficeOuter(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), Front(3.6f, 5.2f), Band(8.2f, 1.3f), Band(10.7f, 1.1f));
            OfficeOuter(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), Band(1.5f, 1.3f, 1.1f), Band(6.6f, 4f), Front(14f, 6.6f), Band(20f, 2.6f), Band(25f, 3.9f));
            OfficeOuter(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), Band(2.6f, 3.4f), Band(6.7f, 3.4f), Band(13.6f, 5.2f));

            GlassRun(floor, "Glas West", new Vector2(-4f, 0f), new Vector2(-4f, 7.2f));
            GlassRun(floor, "Glas Ost", new Vector2(4f, 0f), new Vector2(4f, 7.2f));
            GlassRun(floor, "Glas Konferenz", new Vector2(-4f, 11f), new Vector2(4f, 11f), DoorAt(1.6f), DoorAt(6.4f));
            GlassRun(floor, "Glas Vorzimmer", new Vector2(4f, 7.2f), new Vector2(8f, 7.2f), DoorAt(2.2f));
            GlassRun(floor, "Glas Chef", new Vector2(8f, 0f), new Vector2(8f, 7.2f), DoorAt(4.6f));
            GlassRun(floor, "Glas Flur Nord", new Vector2(4f, 9.2f), new Vector2(11f, 9.2f), DoorAt(1.2f), DoorAt(5.8f));

            Inner(floor, "Kern West", new Vector2(-4f, 7.2f), new Vector2(-4f, z), sage, ArchAt(0.92f), DoorAt(3f), DoorAt(8.6f));
            Inner(floor, "Kern Ost", new Vector2(4f, 7.2f), new Vector2(4f, z), cream, ArchAt(1f), DoorAt(8.6f));
            Inner(floor, "Großraum Nord", new Vector2(-x, 9f), new Vector2(-4f, 9f), peach, DoorAt(3f));
            Inner(floor, "Kreativraum Ost", new Vector2(-8f, 9f), new Vector2(-8f, z), sage, DoorAt(6.8f));
            Inner(floor, "Bad Nord", new Vector2(-8f, 13.4f), new Vector2(-4f, 13.4f), mist);
            Inner(floor, "Chef Nord", new Vector2(8f, 7.2f), new Vector2(x, 7.2f), peach, DoorAt(4f));
            Inner(floor, "Büro Mitte", new Vector2(7.5f, 9.2f), new Vector2(7.5f, 13.6f), sage);
            Inner(floor, "Buchhaltung Süd", new Vector2(4f, 13.6f), new Vector2(11f, 13.6f), mist, DoorAt(5.4f));
            Inner(floor, "Hintertreppe Süd", new Vector2(11f, 9.2f), new Vector2(x, 9.2f), cream, ArchAt(1.5f));
            Inner(floor, "Hintertreppe West", new Vector2(11f, 9.2f), new Vector2(11f, z), cream, DoorAt(7.9f));
        }

        // --- Böden und Hülle --------------------------------------------------------------

        /// <summary>Quadratische Platten: Terrazzo, Teppichfliesen. Die Farben wechseln zufällig, die erste am häufigsten.</summary>
        static void Slabs(Transform house, string name, float x0, float x1, float z0, float z1, float size, SurfaceKind kind, params Material[] tones)
        {
            var root = FloorBase(house, name, x0, x1, z0, z1, kind);
            int columns = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / size)), rows = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / size));
            float dx = (x1 - x0) / columns, dz = (z1 - z0) / rows, gap = kind == SurfaceKind.Teppich ? 0.004f : 0.008f;
            var mesh = RawBox(new Vector3(dx - gap, 0.04f, dz - gap));
            var random = new System.Random(name.Length * 13 + columns);
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    Part(root, "Platte", mesh, tones[Mathf.Max(0, random.Next(-1, tones.Length))], new Vector3(-(x1 - x0) * 0.5f + (x + 0.5f) * dx, -0.02f, -(z1 - z0) * 0.5f + (z + 0.5f) * dz));
        }

        static void OfficeFloors(Transform ground, Transform upper)
        {
            const float x = OfficeWidth * 0.5f, z = OfficeDepth;
            Slabs(ground, "Halle", -4f, 4f, 0f, 11f, 1f, SurfaceKind.Stein, screed, screedDark);
            Slabs(ground, "Großraum", -x, -4f, 0f, 11f, 0.5f, SurfaceKind.Teppich, carpet, carpet, carpetDark);
            Slabs(ground, "Besprechung 1", 4f, 9f, 0f, 7.2f, 0.5f, SurfaceKind.Teppich, carpetWarm, carpetWarm, carpet);
            Planks(ground, "Besprechung 2", 9f, x, 0f, 7.2f, true);
            Slabs(ground, "Flur", 4f, x, 7.2f, 9.2f, 1f, SurfaceKind.Stein, screed, screedDark);
            Slabs(ground, "Büro 1", 4f, 7.5f, 9.2f, 13.6f, 0.5f, SurfaceKind.Teppich, carpetDark, carpet);
            Slabs(ground, "Büro 2", 7.5f, 11f, 9.2f, 13.6f, 0.5f, SurfaceKind.Teppich, carpetWarm, carpet);
            Planks(ground, "Archiv", 4f, 11f, 13.6f, z, false);
            Slabs(ground, "Hintertreppe", 11f, x, 9.2f, z, 1f, SurfaceKind.Stein, screedDark, screed);
            Tiles(ground, "Server", -4f, 4f, 11f, z);
            Tiles(ground, "Teeküche", -x, -7.5f, 11f, z);
            Slabs(ground, "Kopierraum", -7.5f, -4f, 11f, z, 0.5f, SurfaceKind.Teppich, carpetWarm, carpet);

            Slabs(upper, "Großraum oben", -x, -4f, 0f, 9f, 0.5f, SurfaceKind.Teppich, carpetDark, carpetDark, carpet);
            Planks(upper, "Galerie", -4f, 4f, 7.2f, 11f, false);
            Planks(upper, "Kreativraum", -x, -8f, 9f, z, true);
            Tiles(upper, "Bad", -8f, -4f, 9f, 13.4f);
            Slabs(upper, "Ruheraum", -8f, -4f, 13.4f, z, 0.5f, SurfaceKind.Teppich, carpetWarm, carpet);
            Slabs(upper, "Konferenz", -4f, 4f, 11f, z, 0.5f, SurfaceKind.Teppich, carpet, carpetDark);
            Slabs(upper, "Vorzimmer", 4f, 8f, 0f, 7.2f, 0.5f, SurfaceKind.Teppich, carpetWarm, carpetWarm, carpet);
            Planks(upper, "Chefbüro", 8f, x, 0f, 7.2f, false);
            Planks(upper, "Flur oben", 4f, x, 7.2f, 9.2f, false);
            Slabs(upper, "Büro 3", 4f, 7.5f, 9.2f, 13.6f, 0.5f, SurfaceKind.Teppich, carpet, carpetDark);
            Slabs(upper, "Büro 4", 7.5f, 11f, 9.2f, 13.6f, 0.5f, SurfaceKind.Teppich, carpetDark, carpet);
            Slabs(upper, "Buchhaltung", 4f, 11f, 13.6f, z, 0.5f, SurfaceKind.Teppich, carpetWarm, carpet);
            var back = Rect.MinMaxRect(11f, 9.2f, x, z);
            int part = 0;
            foreach (var piece in Around(back, OfficeWell)) Planks(upper, "Treppenabsatz " + ++part, piece.xMin, piece.xMax, piece.yMin, piece.yMax, piece.height > piece.width);

            var ceilings = new List<Rect> { Rect.MinMaxRect(-x, 0f, -4f, z), Rect.MinMaxRect(-4f, 7.2f, 4f, z), Rect.MinMaxRect(4f, 0f, 11f, z), Rect.MinMaxRect(11f, 0f, x, 9.2f) };
            ceilings.AddRange(Around(back, OfficeWell));
            foreach (var piece in ceilings) Part(ground, "Decke", MeshFactory.Box(new Vector3(piece.width, 0.18f, piece.height), 0.002f), linen, new Vector3(piece.center.x, RoomHeight + 0.09f, piece.center.y));
            foreach (var piece in Around(Rect.MinMaxRect(-x - 0.15f, -0.15f, x + 0.15f, z + 0.15f), Skylight))
                Solid(upper, "Decke", new Vector3(piece.width, 0.2f, piece.height), new Vector3(piece.center.x, RoomHeight + 0.1f, piece.center.y), linen, 0.002f);

            // Holzlamellen unter der Decke im Großraum, Stahlträger in der Halle
            for (float bx = -13.4f; bx < -4.3f; bx += 0.62f) Part(ground, "Lamelle", MeshFactory.Box(new Vector3(0.05f, 0.14f, 6.6f), 0.008f), oak, new Vector3(bx, RoomHeight - 0.07f, 4.2f));
            for (float bz = 0.9f; bz < 7f; bz += 0.45f) Part(upper, "Lamelle", MeshFactory.Box(new Vector3(5.6f, 0.12f, 0.05f), 0.008f), oak, new Vector3(11f, RoomHeight - 0.06f, bz));

            // Blenden um die Öffnungen
            void Rim(Rect hole, float top, float height, Material material, bool south)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Part(upper, "Blende", MeshFactory.Box(new Vector3(0.03f, height, hole.height), 0.006f), material, new Vector3(side < 0 ? hole.xMin : hole.xMax, top - height * 0.5f, hole.center.y));
                    if (side > 0 || south) Part(upper, "Blende", MeshFactory.Box(new Vector3(hole.width, height, 0.03f), 0.006f), material, new Vector3(hole.center.x, top - height * 0.5f, side < 0 ? hole.yMin : hole.yMax));
                }
            }
            Rim(OfficeWell, 0.01f, 0.33f, oak, true);
            Rim(Atrium, 0.0f, 0.32f, oak, false);
            Rim(Skylight, RoomHeight + 0.2f, 0.24f, oak, true);

            Stairs(ground, 3.06f, Atrium.yMax - StairLength, 1.6f, true, true);
            GlassRailing(upper, new Vector2(-3.95f, Atrium.yMax + 0.05f), new Vector2(2.2f, Atrium.yMax + 0.05f));
            Stairs(ground, x - 0.83f, OfficeWell.yMin, 1.34f, true, false);
            Railing(upper, new Vector2(OfficeWell.xMin - 0.05f, OfficeWell.yMax), new Vector2(OfficeWell.xMin - 0.05f, OfficeWell.yMin - 0.05f));
            Railing(upper, new Vector2(OfficeWell.xMin - 0.05f, OfficeWell.yMin - 0.05f), new Vector2(x - OuterWall * 0.5f, OfficeWell.yMin - 0.05f));
        }

        /// <summary>Flachdach mit Attika, Oberlicht und Technik, Geschossband und Schriftzug.</summary>
        static void OfficeShell(Transform shell)
        {
            const float x = OfficeWidth * 0.5f, z = OfficeDepth, top = Storey + RoomHeight + 0.2f, thick = OuterWall + 0.1f;
            foreach (int side in new[] { -1, 1 })
            {
                foreach (var (y, height, material) in new[] { (RoomHeight + 0.15f, 0.34f, anthracite), (top + 0.2f, 0.5f, anthracite) })
                {
                    Solid(shell, "Band", new Vector3(OfficeWidth + thick, height, thick), new Vector3(0f, y, side < 0 ? 0f : z), material, 0.015f);
                    Solid(shell, "Band", new Vector3(thick, height, z + thick), new Vector3(side * x, y, z * 0.5f), material, 0.015f);
                }
                Part(shell, "Attikablech", MeshFactory.Box(new Vector3(OfficeWidth + thick + 0.08f, 0.04f, thick + 0.08f), 0.01f), gunLight, new Vector3(0f, top + 0.47f, side < 0 ? 0f : z));
                Part(shell, "Attikablech", MeshFactory.Box(new Vector3(thick + 0.08f, 0.04f, z + thick + 0.08f), 0.01f), gunLight, new Vector3(side * x, top + 0.47f, z * 0.5f));
            }
            // Holzlamellen als Sonnenschutz über den Fenstern im Süden
            foreach (var (at, width) in new[] { (-11.3f, 4.1f), (-6.7f, 4.1f), (6f, 2.8f), (11f, 4.8f) })
                for (int i = 0; i < 4; i++) Part(shell, "Sonnenschutz", MeshFactory.Box(new Vector3(width, 0.03f, 0.09f), 0.008f), cedar, new Vector3(at, Storey + 2.56f, -0.28f - i * 0.15f), new Vector3(24f, 0f, 0f));

            // Dach: Kies, Solarfelder, Lüftung
            foreach (var piece in Around(Rect.MinMaxRect(-x + 0.2f, 0.2f, x - 0.2f, z - 0.2f), Skylight)) Part(shell, "Kies", MeshFactory.Box(new Vector3(piece.width, 0.04f, piece.height), 0.004f), stone, new Vector3(piece.center.x, top + 0.02f, piece.center.y));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    var panel = Empty(shell, "Solarfeld", new Vector3(-12f + i * 1.45f, top + 0.35f, 9.2f + row * 2.3f));
                    panel.localEulerAngles = new Vector3(-24f, 0f, 0f);
                    Part(panel, "Rahmen", MeshFactory.Box(new Vector3(1.38f, 0.04f, 0.95f), 0.01f), gunLight, Vector3.zero);
                    Part(panel, "Zellen", MeshFactory.Box(new Vector3(1.3f, 0.01f, 0.87f), 0.003f), navy, new Vector3(0f, 0.022f, 0f));
                }
            foreach (var (ax, az, size) in new[] { (6.5f, 12f, 1.5f), (9.4f, 12.4f, 1.1f), (6.8f, 4f, 1.2f) })
            {
                Part(shell, "Lüftung", MeshFactory.Box(new Vector3(size * 1.3f, size * 0.75f, size), 0.04f), linen, new Vector3(ax, top + size * 0.4f, az));
                Part(shell, "Lüfterrad", MeshFactory.Cylinder(12, size * 0.36f, size * 0.36f, 0.06f), anthracite, new Vector3(ax, top + size * 0.79f, az));
                for (int i = 0; i < 5; i++) Part(shell, "Schlitz", MeshFactory.Box(new Vector3(size * 1.1f, 0.025f, 0.02f), 0.004f), anthracite, new Vector3(ax, top + size * (0.2f + i * 0.1f), az - size * 0.505f));
            }
            Part(shell, "Mast", MeshFactory.Cylinder(6, 0.03f, 0.02f, 3.2f), gunLight, new Vector3(11.8f, top + 1.6f, 15.6f));

            // Oberlicht: flache Haube über der Halle
            float curb = top + 0.18f;
            foreach (int side in new[] { -1, 1 })
            {
                Part(shell, "Kranz", MeshFactory.Box(new Vector3(0.12f, 0.36f, Skylight.height + 0.24f), 0.01f), anthracite, new Vector3(side * (Skylight.width * 0.5f + 0.06f), curb, Skylight.center.y));
                Part(shell, "Kranz", MeshFactory.Box(new Vector3(Skylight.width, 0.36f, 0.12f), 0.01f), anthracite, new Vector3(0f, curb, Skylight.center.y + side * (Skylight.height * 0.5f + 0.06f)));
            }
            for (int i = 0; i < 4; i++)
            {
                float width = Skylight.width / 4f;
                var pane = Empty(shell, "Oberlicht", new Vector3(Skylight.xMin + (i + 0.5f) * width, curb + 0.17f, Skylight.center.y));
                pane.localEulerAngles = new Vector3(90f, 0f, 0f);
                GlassPane(pane, Vector3.up * 0.001f, width, Skylight.height, false, false);
                if (i > 0) Part(shell, "Sprosse", MeshFactory.Box(new Vector3(0.06f, 0.1f, Skylight.height), 0.01f), anthracite, new Vector3(Skylight.xMin + i * width, curb + 0.14f, Skylight.center.y));
            }

            // Schriftzug aus Klötzchen auf einer Tafel über dem Vordach
            var letters = new[] { "1001 1010 1100 1010 1001", "1111 1001 1001 1001 1111", "1001 1101 1011 1001 1001", "11111 00100 00100 00100 00100", "1111 1001 1001 1001 1111", "1110 1001 1110 1010 1001" };
            var board = Empty(shell, "Schriftzug", new Vector3(0f, 3.12f, -1.72f));
            Part(board, "Tafel", MeshFactory.Box(new Vector3(3.7f, 0.74f, 0.05f), 0.012f), anthracite, new Vector3(0f, 0f, 0.05f));
            foreach (int side in new[] { -1, 1 }) Part(board, "Halter", MeshFactory.Box(new Vector3(0.06f, 0.16f, 0.06f), 0.01f), anthracite, new Vector3(side * 1.4f, -0.42f, 0.05f));
            var glow = Palette.Glow("Leuchtschrift", Palette.Hex("FFC25A"), 1.7f);
            const float dot = 0.105f;
            float pen = -1.6f;
            foreach (string letter in letters)
            {
                var rows = letter.Split(' ');
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < rows[r].Length; c++)
                        if (rows[r][c] == '1') Part(board, "Klotz", MeshFactory.Box(new Vector3(dot, dot, 0.05f), 0.008f), glow, new Vector3(pen + (c + 0.5f) * dot, (2 - r) * dot, 0f));
                pen += (rows[0].Length + 1.05f) * dot;
            }

            // Rankgitter an der Ostseite
            foreach (var (at0, wide) in new[] { (12.4f, 2.6f), (16f, 2.2f) })
            {
                const float face = x + 0.24f;
                for (int i = 0; i < 7; i++) Part(shell, "Rankstab", MeshFactory.Box(new Vector3(0.03f, 5.3f, 0.03f), 0.006f), cedar, new Vector3(face, 2.7f, at0 - wide * 0.5f + i * wide / 6f));
                for (int i = 0; i < 10; i++) Part(shell, "Rankstab", MeshFactory.Box(new Vector3(0.03f, 0.03f, wide), 0.006f), cedar, new Vector3(face + 0.02f, 0.4f + i * 0.54f, at0));
                var random = new System.Random((int)(at0 * 10f));
                for (int i = 0; i < 190; i++)
                {
                    // Unten dicht, oben licht
                    float y = 5.2f * Mathf.Pow((float)random.NextDouble(), 1.35f), side = ((float)random.NextDouble() - 0.5f) * wide * (1f - y * 0.08f);
                    Part(shell, "Efeu", MeshFactory.Diamond(new Vector3(0.1f, 0.14f, 0.012f)), i % 3 == 0 ? leaf : hedge, new Vector3(face + 0.04f + (float)random.NextDouble() * 0.06f, 0.1f + y, at0 + side), new Vector3(random.Next(-25, 25), 90f + random.Next(-30, 30), random.Next(0, 180)));
                }
                for (int i = 0; i < 12; i++) Part(shell, "Blüte", MeshFactory.Ball(0.045f), i % 2 == 0 ? coral : cream, new Vector3(face + 0.12f, 0.4f + (float)random.NextDouble() * 3.4f, at0 + ((float)random.NextDouble() - 0.5f) * wide * 0.8f));
            }
        }

        // --- Außenanlage ------------------------------------------------------------------

        static void OfficeGarden(Transform garden)
        {
            Grounds(garden, 21f, -14f, 26f, new Rect(-15.6f, -9f, 31.2f, 31f));
            var random = new System.Random(12);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();

            void Paving(float x0, float x1, float z0, float z1)
            {
                int columns = Mathf.RoundToInt((x1 - x0) / 0.8f), rows = Mathf.RoundToInt((z1 - z0) / 0.8f);
                float dx = (x1 - x0) / columns, dz = (z1 - z0) / rows;
                for (int c = 0; c < columns; c++)
                    for (int r = 0; r < rows; r++)
                        Part(garden, "Gehwegplatte", RawBox(new Vector3(dx - 0.02f, 0.06f, dz - 0.02f)), random.Next(4) == 0 ? stoneDark : stone, new Vector3(x0 + (c + 0.5f) * dx, -0.045f + Next(0f, 0.006f), z0 + (r + 0.5f) * dz));
            }
            Paving(-3.6f, 3.6f, -7.2f, -0.15f);
            Paving(-1.6f, 1.6f, -13.6f, -7.2f);
            Paving(3.6f, 17.6f, -3f, -1.4f);
            Paving(16f, 17.6f, -1.4f, 9f);
            Paving(14.15f, 16f, 7.4f, 9f);
            Paving(-13.8f, -7f, 18.15f, 22.2f);

            Canopy(garden, new Vector3(0f, 0f, -0.15f), 0f, 4.2f, 1.7f);
            Canopy(garden, new Vector3(OfficeWidth * 0.5f + 0.15f, 0f, 8.2f), -90f, 1.9f, 1.2f);
            Canopy(garden, new Vector3(-12.4f, 0f, OfficeDepth + 0.15f), 180f, 1.9f, 1.2f);

            // Parkplatz
            Part(garden, "Asphalt", MeshFactory.Box(new Vector3(14.6f, 0.05f, 7.4f), 0.01f), asphalt, new Vector3(12.4f, -0.045f, -8.6f));
            for (int i = 0; i < 6; i++) Part(garden, "Markierung", MeshFactory.Box(new Vector3(0.09f, 0.008f, 4.4f), 0.002f), linen, new Vector3(6f + i * 2.6f, -0.018f, -7.3f));
            Car(garden, new Vector3(7.3f, 0f, -7.2f), 2f, coral);
            Car(garden, new Vector3(12.5f, 0f, -7.3f), 181f, teal);
            Car(garden, new Vector3(17.7f, 0f, -7.1f), -2f, amber);
            Van(garden, new Vector3(-6.6f, 0f, -10.2f), 74f);
            Van(garden, new Vector3(-12.4f, 0f, -9.4f), 98f);

            // Hochbeete rechts und links vom Eingang, Fahrräder, Bank, Wegweiser
            foreach (int side in new[] { -1, 1 })
            {
                Planter(garden, side * 4.7f, -1.2f, 0f, 1.7f);
                Planter(garden, side * 4.7f, -5.2f, 90f, 1.7f);
                Lantern(garden, new Vector3(side * 3.9f, 0f, -7.6f));
                var flag = Empty(garden, "Fahne", new Vector3(side * 6.4f, 0f, -3.6f));
                Part(flag, "Mast", MeshFactory.Cylinder(8, 0.045f, 0.03f, 6.6f), linen, Vector3.up * 3.3f);
                Part(flag, "Tuch", MeshFactory.Box(new Vector3(0.95f, 2.3f, 0.02f), 0.006f), side < 0 ? teal : coral, new Vector3(0.52f, 5.3f, 0f), new Vector3(0f, 18f, 0f));
                Part(flag, "Zeichen", MeshFactory.Cylinder(6, 0.24f, 0.24f, 0.03f), cream, new Vector3(0.52f, 5.6f, 0f), new Vector3(90f, 18f, 0f));
            }
            for (int i = 0; i < 4; i++) Bicycle(garden, new Vector3(-9.4f - i * 0.75f, 0f, -2.2f), 6f - i * 4f, new[] { coral, teal, amber, navy }[i]);
            Part(garden, "Radbügel", MeshFactory.Box(new Vector3(3.2f, 0.05f, 0.05f), 0.012f), gunLight, new Vector3(-10.5f, 0.34f, -1.6f));
            var sign = Empty(garden, "Stele", new Vector3(3.4f, 0f, -11.4f));
            Solid(sign, "Tafel", new Vector3(0.8f, 1.9f, 0.14f), new Vector3(0f, 0.9f, 0f), anthracite, 0.02f);
            Part(sign, "Zeichen", MeshFactory.Cylinder(6, 0.16f, 0.16f, 0.02f), amber, new Vector3(0f, 1.5f, -0.075f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 4; i++) Part(sign, "Zeile", MeshFactory.Box(new Vector3(0.5f - i % 2 * 0.14f, 0.045f, 0.01f), 0.003f), cream, new Vector3(-i % 2 * 0.07f, 1.1f - i * 0.13f, -0.072f));

            // Terrasse hinter der Teeküche
            foreach (float x in new[] { -11.6f, -8.8f })
            {
                var table = Empty(garden, "Gartentisch", new Vector3(x, 0f, 20.8f));
                Part(table, "Platte", MeshFactory.Cylinder(12, 0.5f, 0.5f, 0.05f), oak, Vector3.up * 0.74f);
                Part(table, "Fuß", MeshFactory.Cylinder(8, 0.05f, 0.05f, 0.72f), anthracite, Vector3.up * 0.36f);
                Part(table, "Schirmstange", MeshFactory.Cylinder(6, 0.025f, 0.025f, 1.7f), linen, Vector3.up * 1.6f);
                Part(table, "Sonnenschirm", MeshFactory.Cylinder(8, 1.35f, 0.06f, 0.42f), x < -10f ? amber : coral, Vector3.up * 2.4f);
                var shape = table.gameObject.AddComponent<CapsuleCollider>();
                shape.center = Vector3.up * 0.5f;
                shape.radius = 0.45f;
                foreach (int side in new[] { -1, 1 }) Chair(garden, x + side * 0.85f, 20.8f, side < 0 ? East : West);
            }

            foreach (float x in new[] { -13f, -7f, 8.4f, 12.8f })
                for (int i = 0; i < 6; i++)
                    Part(garden, "Busch", MeshFactory.Ball(0.42f), i % 3 == 0 ? leaf : hedge, new Vector3(x + Next(-1f, 1f), Next(0.1f, 0.3f), -0.75f + Next(-0.15f, 0.2f)), new Vector3(0f, Next(0f, 360f), 0f)).transform.localScale = Vector3.one * Next(0.6f, 1.05f);
            for (int i = 0; i < 26; i++)
            {
                // Ziergräser entlang der Westseite
                var at = new Vector3(-15f + Next(-0.35f, 0.35f), 0f, 1f + i * 0.62f);
                for (int k = 0; k < 3; k++) Part(garden, "Gras", MeshFactory.Diamond(new Vector3(0.05f, 0.45f, 0.02f)), k == 0 ? meadow : leaf, at + new Vector3(Next(-0.12f, 0.12f), 0.38f, Next(-0.12f, 0.12f)), new Vector3(Next(-16f, 16f), Next(0f, 180f), Next(-16f, 16f)));
            }
            Tree(garden, new Vector3(-17.8f, -0.1f, 1.4f), 1.35f, 40f, true);
            Tree(garden, new Vector3(18.6f, -0.1f, 14f), 1.2f, 10f, true);
            Tree(garden, new Vector3(-17.4f, -0.1f, 14.5f), 1.3f, 80f, false);
            Tree(garden, new Vector3(4.8f, -0.1f, 22.4f), 1.25f, 120f, true);
            Tree(garden, new Vector3(-17.2f, -0.1f, -5.4f), 1.2f, 200f, true);
        }

        /// <summary>Flaches Vordach mit Holzuntersicht. Ohne Drehung zeigt es nach Süden.</summary>
        static void Canopy(Transform parent, Vector3 position, float turn, float width, float depth)
        {
            var canopy = Empty(parent, "Vordach", position);
            canopy.localEulerAngles = new Vector3(0f, turn, 0f);
            Part(canopy, "Platte", MeshFactory.Box(new Vector3(width, 0.14f, depth), 0.015f), anthracite, new Vector3(0f, 2.62f, -depth * 0.5f));
            for (float z = 0.12f; z < depth; z += 0.17f) Part(canopy, "Untersicht", MeshFactory.Box(new Vector3(width - 0.12f, 0.03f, 0.13f), 0.006f), cedar, new Vector3(0f, 2.535f, -z));
            foreach (int side in new[] { -1, 1 })
            {
                Solid(canopy, "Stütze", new Vector3(0.08f, 2.55f, 0.08f), new Vector3(side * (width * 0.5f - 0.12f), 1.27f, -depth + 0.12f), anthracite, 0.012f);
                Part(canopy, "Leuchte", MeshFactory.Cylinder(8, 0.06f, 0.06f, 0.03f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), new Vector3(side * width * 0.25f, 2.51f, -depth * 0.5f));
            }
            Part(canopy, "Fußmatte", MeshFactory.Box(new Vector3(1.3f, 0.02f, 0.75f), 0.006f), anthracite, new Vector3(0f, 0.005f, -0.55f));
        }

        static void Lantern(Transform parent, Vector3 position)
        {
            var lamp = Empty(parent, "Pollerleuchte", position);
            Solid(lamp, "Poller", new Vector3(0.14f, 0.8f, 0.14f), new Vector3(0f, 0.36f, 0f), anthracite, 0.02f);
            Part(lamp, "Licht", MeshFactory.Box(new Vector3(0.12f, 0.1f, 0.12f), 0.015f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), new Vector3(0f, 0.81f, 0f));
            Part(lamp, "Kappe", MeshFactory.Box(new Vector3(0.17f, 0.03f, 0.17f), 0.01f), anthracite, new Vector3(0f, 0.87f, 0f));
        }

        static void Car(Transform parent, Vector3 position, float turn, Material paint)
        {
            var car = Empty(parent, "Auto", position);
            car.localEulerAngles = new Vector3(0f, turn, 0f);
            Solid(car, "Karosserie", new Vector3(1.7f, 0.55f, 3.9f), new Vector3(0f, 0.6f, 0f), paint, 0.12f).AddComponent<Surface>();
            var cabin = Part(car, "Kabine", MeshFactory.Box(new Vector3(1.5f, 0.55f, 2.1f), 0.08f, 0.78f), glass, new Vector3(0f, 1.12f, -0.2f));
            cabin.AddComponent<BoxCollider>().size = new Vector3(1.4f, 0.55f, 1.9f);
            Part(car, "Dach", MeshFactory.Box(new Vector3(1.2f, 0.05f, 1.6f), 0.02f), paint, new Vector3(0f, 1.41f, -0.2f));
            foreach (int side in new[] { -1, 1 })
            {
                Part(car, "Scheinwerfer", MeshFactory.Box(new Vector3(0.34f, 0.13f, 0.05f), 0.02f), linen, new Vector3(side * 0.58f, 0.66f, 1.95f));
                Part(car, "Rücklicht", MeshFactory.Box(new Vector3(0.3f, 0.12f, 0.05f), 0.02f), roofTile, new Vector3(side * 0.6f, 0.68f, -1.95f));
                Part(car, "Spiegel", MeshFactory.Box(new Vector3(0.14f, 0.1f, 0.08f), 0.02f), paint, new Vector3(side * 0.88f, 0.95f, 0.72f));
                foreach (float z in new[] { -1.2f, 1.2f })
                {
                    Part(car, "Reifen", MeshFactory.Cylinder(14, 0.32f, 0.32f, 0.2f), black, new Vector3(side * 0.78f, 0.28f, z), new Vector3(0f, 0f, 90f));
                    Part(car, "Felge", MeshFactory.Cylinder(8, 0.18f, 0.18f, 0.22f), gunLight, new Vector3(side * 0.785f, 0.28f, z), new Vector3(0f, 0f, 90f));
                }
            }
            foreach (int end in new[] { -1, 1 })
            {
                Part(car, "Stoßstange", MeshFactory.Box(new Vector3(1.66f, 0.16f, 0.1f), 0.03f), anthracite, new Vector3(0f, 0.42f, end * 1.95f));
                Part(car, "Kennzeichen", MeshFactory.Box(new Vector3(0.44f, 0.1f, 0.02f), 0.004f), linen, new Vector3(0f, 0.44f, end * 2.01f));
            }
        }

        static void Bicycle(Transform parent, Vector3 position, float turn, Material paint)
        {
            var bike = Empty(parent, "Fahrrad", position);
            bike.localEulerAngles = new Vector3(0f, turn, 5f);
            foreach (int end in new[] { -1, 1 })
            {
                Part(bike, "Reifen", MeshFactory.Ring(16, 0.34f, 0.31f, 0.035f), black, new Vector3(0f, 0.33f, end * 0.52f), new Vector3(0f, 90f, 0f));
                Part(bike, "Nabe", MeshFactory.Cylinder(8, 0.03f, 0.03f, 0.09f), gunLight, new Vector3(0f, 0.33f, end * 0.52f), new Vector3(0f, 0f, 90f));
            }
            void Tube(Vector2 a, Vector2 b)
            {
                var along = b - a;
                Part(bike, "Rohr", MeshFactory.Cylinder(6, 0.02f, 0.02f, 1f), paint, new Vector3(0f, (a.y + b.y) * 0.5f, (a.x + b.x) * 0.5f), new Vector3(Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg, 0f, 0f)).transform.localScale = new Vector3(1f, along.magnitude, 1f);
            }
            Vector2 rear = new Vector2(-0.52f, 0.33f), crank = new Vector2(-0.08f, 0.3f), saddle = new Vector2(-0.2f, 0.78f), head = new Vector2(0.36f, 0.82f), front = new Vector2(0.52f, 0.33f);
            Tube(rear, crank);
            Tube(rear, saddle);
            Tube(crank, saddle);
            Tube(crank, head);
            Tube(saddle, head);
            Tube(head + Vector2.up * 0.12f, front);
            Part(bike, "Sattel", MeshFactory.Box(new Vector3(0.12f, 0.05f, 0.24f), 0.02f), leather, new Vector3(0f, 0.86f, -0.22f));
            Part(bike, "Lenker", MeshFactory.Box(new Vector3(0.52f, 0.03f, 0.03f), 0.01f), black, new Vector3(0f, 0.96f, 0.34f));
            Part(bike, "Korb", MeshFactory.Box(new Vector3(0.3f, 0.2f, 0.22f), 0.02f), rawWood, new Vector3(0f, 0.86f, 0.52f));
        }
    }
}
