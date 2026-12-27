using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Baut die Lagerhalle am Hafen: 40 x 28 Meter unter einem Sheddach, dessen Glas nach Westen in die Abendsonne zeigt. Süden ist -Z.
    /// Im Norden liegen Werkstatt, Pausenraum und Umkleide, darüber auf der Empore Büro und Archiv. Der Laufsteg führt ganz herum.
    /// Regale, Waren und Posten stehen in WarehouseFurniture.cs, der Hafen in WarehouseHarbor.cs.
    /// </summary>
    public static partial class RangeBuilder
    {
        public const string WarehousePath = "Assets/_Game/Scenes/Lagerhalle.unity";
        const float HallWidth = 40f, HallDepth = 28f, HallEaves = 6f, ShedTop = 8.6f, ShedWidth = 8f;
        const float RoomsFront = 20.6f, UpperFront = 22.2f, DeckEast = 3.5f, StegWidth = 1.5f;
        const float GateHeight = 2.7f, DockEdge = 22.2f, PitDepth = 1.1f;

        static Material brick, brickLight, brickDark, concrete, concreteLight, concreteDark, yardAsphalt, paintWhite, steel, cladding, shedRoof, kraft, kraftDark, foil, sack;

        static void WarehouseMaterials()
        {
            brick = Palette.Lit("Klinker", Palette.Hex("9E6A56"), 0.03f);
            brickLight = Palette.Lit("Klinker hell", Palette.Hex("B07F66"), 0.03f);
            brickDark = Palette.Lit("Klinker dunkel", Palette.Hex("855344"), 0.03f);
            concrete = Palette.Lit("Beton", Palette.Hex("A89B8A"), 0.18f);
            concreteLight = Palette.Lit("Beton hell", Palette.Hex("B5A896"), 0.18f);
            concreteDark = Palette.Lit("Beton dunkel", Palette.Hex("8F8375"), 0.12f);
            yardAsphalt = Palette.Lit("Asphalt Hafen", Palette.Hex("6F6862"), 0.05f);
            paintWhite = Palette.Lit("Markierung", Palette.Hex("E9DFC9"), 0.05f);
            steel = Palette.Lit("Stahlbau", Palette.Hex("4C6C6C"), 0.3f);
            cladding = Palette.Lit("Trapezblech", Palette.Hex("D8C4A0"), 0.12f);
            shedRoof = Palette.Lit("Blechdach", Palette.Hex("586468"), 0.25f);
            kraft = Palette.Lit("Pappe", Palette.Hex("CB9D66"), 0.02f);
            kraftDark = Palette.Lit("Pappe dunkel", Palette.Hex("A97C4C"), 0.02f);
            foil = Palette.Lit("Folie", Palette.Hex("BFD0CB"), 0.65f);
            sack = Palette.Lit("Sackleinen", Palette.Hex("D6C49C"), 0f);
        }

        static void BuildWarehouse()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lights = BuildMood("Stimmung Lagerhalle", new Vector3(27f, 50f, 0f), Palette.Hex("FFC07E"), 2.9f, Palette.Hex("9FA8C4"), Palette.Hex("AE8F7E"), Palette.Hex("F0BE8E"));

            var hall = Empty(null, "Halle");
            var walls = Empty(hall, "Hülle");
            var openings = HallWalls(walls);
            var roof = Empty(hall, "Sheddach");
            openings.AddRange(HallRoof(roof));
            var ground = Empty(hall, "Einbauten unten");
            var upper = Empty(hall, "Empore", Vector3.up * Storey);
            HallRooms(ground, upper);
            HallFloor(ground);
            var steg = Empty(hall, "Laufsteg", Vector3.up * Storey);
            Catwalk(steg);

            var goods = Empty(null, "Einrichtung");
            var racks = Empty(goods, "Regale");
            var stores = Empty(goods, "Waren");
            var below = Empty(goods, "Räume unten");
            var above = Empty(goods, "Räume oben", Vector3.up * Storey);
            HallRacks(racks);
            HallStores(stores);
            HallLamps(stores, lights);
            FurnishRooms(below, lights);
            FurnishDeck(above, lights);
            var harbor = Empty(null, "Hafen");
            var dock = Empty(harbor, "Verladerampe");
            HallDock(dock);
            var yard = Empty(harbor, "Hof");
            HarborYard(yard);
            var distance = Empty(harbor, "Ferne");
            HarborDistance(distance);

            var inside = new Bounds(new Vector3(0f, 4.4f, HallDepth * 0.5f), new Vector3(HallWidth, 8.8f, HallDepth));
            BuildNavigation("Wegenetz Lagerhalle", new Bounds(new Vector3(0f, 3f, HallDepth * 0.5f), new Vector3(HallWidth, 6f, HallDepth)), hall, goods);
            BuildFuseBox(new Vector3(-HallWidth * 0.5f - 1.2f, 1.35f, 2.6f), Vector3.right);

            var posts = Empty(null, "Posten");
            var enemies = WarehouseEnemies(posts);
            var spots = WarehouseHostageSpots(posts);
            var hostages = new[] { "Geisel Warnweste", "Geisel Blaumann" }.Select((h, i) =>
                PlaceHostage(Prefab<Hostage>(h), spots[i].position.x, spots[i].position.z, spots[i].eulerAngles.y)).ToArray();
            for (int i = 0; i < hostages.Length; i++)
            {
                hostages[i].transform.position = spots[i].position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(hostages[i].transform);
            }
            BuildBomb(BombSpots(posts));

            // Die Grube vor der Rampe liegt tiefer, dort fallen Tropfen ohne Spritzer.
            var sky = BuildSky(lights, inside, Rect.MinMaxRect(-27f, -20f, 21.35f, 33f));
            var wet = sky.rain[0].transform.parent;
            var drops = Palette.Particle("Regen", false);
            var south = Rect.MinMaxRect(21.35f, -20f, 37f, 3.6f);
            sky.rain = sky.rain.Append(Rain(wet, south, drops)).Append(Splashes(wet, south, drops)).Append(Rain(wet, Rect.MinMaxRect(25.4f, 3.6f, 37f, 33f), drops)).ToArray();
            sky.shafts = Shafts(lights, openings);

            FinishMission("Einsatz Lagerhalle", 7, 2, new Vector3(0f, 0.05f, -12f), inside, enemies, hostages, spots, sky,
                new StartPoint("Kaiseite", new Vector3(-23.6f, 0.05f, 22.4f), 80f), new StartPoint("Verladerampe", new Vector3(29f, 0.05f, -3f), 315f));
            var mission = Object.FindAnyObjectByType<Mission>();
            mission.farEase = 3f;
            mission.info.goals = new[] { "Bombe entschärfen" };
            EditorUtility.SetDirty(mission.info);
            HallTone(Object.FindAnyObjectByType<Game>().sound.room);
            Flicker.Settle(walls, roof, ground, upper, steg, racks, stores, below, above, dock, yard, distance);
            foreach (var part in new[] { walls, roof, ground, upper, steg, racks, stores, below, above, dock, yard, distance }) MeshMerger.Merge(part.gameObject, "Lagerhalle " + part.name);
            Photograph("Lagerhalle", new Vector3(23f, 5.2f, -17.5f), new Vector3(-3f, 3.4f, 2f), 58f);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, WarehousePath);
        }

        /// <summary>Weit und hart: längerer Nachhall mit spätem Einsatz, die Höhen klingen schnell ab, damit nichts verwäscht.</summary>
        static void HallTone(AudioReverbZone zone)
        {
            zone.decayTime = 1.7f;
            zone.decayHFRatio = 0.55f;
            zone.reflections = -900;
            zone.reflectionsDelay = 0.022f;
            zone.reverbDelay = 0.04f;
            zone.diffusion = 100f;
        }

        // --- Hilfen -------------------------------------------------------------

        static readonly Dictionary<Vector3, Mesh> plain = new Dictionary<Vector3, Mesh>();

        /// <summary>Schlichter Quader für Teile, die es hundertfach gibt. Geht im Verbund auf.</summary>
        static Mesh Plain(Vector3 size)
        {
            if (!plain.TryGetValue(size, out var mesh) || mesh == null) plain[size] = mesh = RawBox(size);
            return mesh;
        }

        static GameObject Bar(Transform parent, string name, Vector3 size, Vector3 position, Material material, Vector3 euler = default) => Part(parent, name, Plain(size), material, position, euler);

        /// <summary>Stab von Punkt zu Punkt.</summary>
        static GameObject Strut(Transform parent, string name, Vector3 from, Vector3 to, float width, float height, Material material)
        {
            var strut = Part(parent, name, MeshFactory.Box(new Vector3(width, height, Vector3.Distance(from, to)), 0.008f), material, (from + to) * 0.5f);
            strut.transform.localRotation = Quaternion.LookRotation(to - from);
            return strut;
        }

        /// <summary>Nur Kollision, die sichtbaren Teile liegen im Verbund.</summary>
        static Transform Hull(Transform parent, Vector3 size, Vector3 position, SurfaceKind kind, float turn = 0f)
        {
            var hull = Empty(parent, "Form", position);
            hull.localEulerAngles = new Vector3(0f, turn, 0f);
            hull.gameObject.AddComponent<BoxCollider>().size = size;
            hull.gameObject.AddComponent<Surface>().kind = kind;
            return hull;
        }

        static GameObject Metal(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.02f, Vector3 euler = default)
        {
            var part = Solid(parent, name, size, position, material, chamfer, euler);
            part.AddComponent<Surface>().kind = SurfaceKind.Metall;
            return part;
        }

        static readonly Dictionary<char, string> glyphs = new Dictionary<char, string>
        {
            ['A'] = "111101111101101", ['B'] = "110101110101110", ['C'] = "111100100100111", ['D'] = "110101101101110", ['E'] = "111100110100111", ['F'] = "111100110100100",
            ['G'] = "111100101101111", ['H'] = "101101111101101", ['L'] = "100100100100111", ['N'] = "111101101101101", ['R'] = "110101110101101", [' '] = "000000000000000",
            ['1'] = "010110010010111", ['2'] = "111001111100111", ['3'] = "111001111001111", ['7'] = "111001010010010"
        };

        /// <summary>Schrift aus Klötzchen, lesbar von -Z. Der Ursprung liegt in der Mitte.</summary>
        static void Lettering(Transform parent, string text, Vector3 position, float dot, Material material, float turn = 0f)
        {
            var root = Empty(parent, "Schrift", position);
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            float start = -(text.Length * 4 - 1) * dot * 0.5f;
            for (int i = 0; i < text.Length; i++)
                for (int d = 0; d < 15; d++)
                    if (glyphs[text[i]][d] == '1')
                        Bar(root, "Klotz", new Vector3(dot * 0.97f, dot * 0.97f, 0.012f), new Vector3(start + (i * 4 + d % 3 + 0.5f) * dot, (2 - d / 3) * dot, 0f), material);
        }

        // --- Außenwände ------------------------------------------------------------

        readonly struct Hole
        {
            public readonly float X0, X1, Y0, Y1;

            public Hole(float at, float width, float bottom, float top)
            {
                X0 = at - width * 0.5f;
                X1 = at + width * 0.5f;
                Y0 = bottom;
                Y1 = top;
            }
        }

        /// <summary>Zerlegt eine Wandfläche rund um beliebig verteilte Öffnungen: links, rechts, unten, oben.</summary>
        static void Carve(float start, float end, float low, float high, IEnumerable<Hole> holes, System.Action<float, float, float, float> piece)
        {
            var edges = holes.SelectMany(h => new[] { h.X0, h.X1 }).Append(start).Append(end).Where(x => x >= start && x <= end).Distinct().OrderBy(x => x).ToArray();
            for (int i = 1; i < edges.Length; i++)
            {
                float a = edges[i - 1], b = edges[i], at = low;
                if (b - a < 0.001f) continue;
                foreach (var hole in holes.Where(h => h.X0 < (a + b) * 0.5f && h.X1 > (a + b) * 0.5f).OrderBy(h => h.Y0))
                {
                    if (Mathf.Min(high, hole.Y0) > at + 0.001f) piece(a, b, at, Mathf.Min(high, hole.Y0));
                    at = Mathf.Max(at, hole.Y1);
                }
                if (at < high - 0.001f) piece(a, b, at, high);
            }
        }

        const float HighBottom = 4.1f, HighTop = 5.6f, HighWidth = 2.4f;

        static List<SunShafts.Opening> HallWalls(Transform shell)
        {
            const float x = HallWidth * 0.5f, z = HallDepth;
            var light = new List<SunShafts.Opening>();
            var alongShed = Enumerable.Range(0, 5).SelectMany(i => new[] { i * ShedWidth + 2.2f, i * ShedWidth + 5.8f }).ToArray();
            var none = new float[0];

            var south = HallWall(shell, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), alongShed, new[] { 20f }, none, light, new Hole(10.8f, 3f, 0f, GateHeight), new Hole(29f, 3.6f, 0f, GateHeight));
            RollGate(south, 10.8f, 3f, 1.35f, "1");
            RollGate(south, 29f, 3.6f, 0f, "2");
            var east = HallWall(shell, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), Enumerable.Range(0, 7).Select(i => 2f + i * 4f).ToArray(), none, none, light, new Hole(8f, 2.8f, 0f, GateHeight), new Hole(14f, 2.8f, 0f, GateHeight), new Hole(20f, 2.8f, 0f, GateHeight));
            RollGate(east, 8f, 2.8f, 0f, "A");
            RollGate(east, 14f, 2.8f, 2.55f, "B");
            RollGate(east, 20f, 2.8f, 0f, "C");
            HallWall(shell, "Nordwand", new Vector2(x, z), new Vector2(-x, z), alongShed.Select(a => HallWidth - a).ToArray(), new[] { 18.1f }, new[] { 25.9f, 29.4f, 37.4f }, light);
            HallWall(shell, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), new[] { 2.9f, 8.4f, 11.4f, 15f, 18.6f, 22.2f, 25.8f }, new[] { 3.5f }, new[] { 6f }, light);

            // Giebeldreiecke unter den Shedzähnen
            foreach (float side in new[] { 0f, z })
                for (int i = 0; i < 5; i++)
                {
                    var gable = Part(shell, "Shedgiebel", MeshFactory.Profile("Shedgiebel", new[] { new Vector2(0f, HallEaves), new Vector2(ShedWidth, HallEaves), new Vector2(0f, ShedTop) }, OuterWall, 0.004f), cladding, new Vector3(-x + i * ShedWidth, 0f, side), new Vector3(0f, 90f, 0f));
                    var shape = gable.AddComponent<MeshCollider>();
                    shape.sharedMesh = gable.GetComponent<MeshFilter>().sharedMesh;
                    shape.convex = true;
                    for (float at = 0.4f; at < ShedWidth - 0.4f; at += 0.4f)
                    {
                        float tall = (ShedTop - HallEaves) * (1f - at / ShedWidth);
                        foreach (int face in new[] { -1, 1 }) Bar(shell, "Trapez", new Vector3(0.1f, tall, 0.03f), new Vector3(-x + i * ShedWidth + at, HallEaves + tall * 0.5f, side + face * (OuterWall * 0.5f + 0.01f)), cladding);
                    }
                    Strut(shell, "Ortgang", new Vector3(-x + i * ShedWidth, ShedTop + 0.12f, side + (side < 1f ? -0.24f : 0.24f)), new Vector3(-x + (i + 1) * ShedWidth, HallEaves + 0.12f, side + (side < 1f ? -0.24f : 0.24f)), 0.12f, 0.24f, linen);
                }

            var sign = Empty(shell, "Schild", new Vector3(0f, 3.25f, -OuterWall * 0.5f - 0.05f));
            Block(sign, "Tafel", new Vector3(6.2f, 0.82f, 0.06f), Vector3.zero, navy, 0.02f);
            Lettering(sign, "HAFENLAGER 7", new Vector3(0f, 0f, -0.04f), 0.115f, Palette.Glow("Leuchtschrift", Palette.Hex("FFC25A"), 1.7f));
            return light;
        }

        /// <summary>Klinkerwand mit Sockel, Vorlagen und Gesims. high: hohe Fenster, doors: Türen, low: Fenster in Augenhöhe, sonst freie Öffnungen.</summary>
        static Transform HallWall(Transform shell, string name, Vector2 from, Vector2 to, float[] high, float[] doors, float[] low, List<SunShafts.Opening> light, params Hole[] gates)
        {
            var root = WallRoot(shell, name, from, to, out float length);
            const float half = OuterWall * 0.5f;
            var feet = doors.Select(d => new Hole(d, 1.18f, 0f, 2.18f)).Concat(gates).ToArray();
            var holes = high.Select(h => new Hole(h, HighWidth, HighBottom, HighTop)).Concat(low.Select(l => new Hole(l, 1.5f, 0.95f, 2.25f))).Concat(feet).ToArray();
            Carve(-half, length + half, 0f, HallEaves, holes, (a, b, bottom, top) => Solid(root, "Mauer", new Vector3(b - a, top - bottom, OuterWall), new Vector3((a + b) * 0.5f, (top + bottom) * 0.5f, 0f), brick, 0.003f));
            Carve(0f, length, 0f, 1.1f, holes, (a, b, bottom, top) => Bar(root, "Ölsockel", new Vector3(b - a, top - bottom, 0.012f), new Vector3((a + b) * 0.5f, (top + bottom) * 0.5f, half + 0.006f), sage));
            Carve(0f, length, 1.1f, 1.16f, holes, (a, b, bottom, top) => Bar(root, "Sockelstrich", new Vector3(b - a, 0.06f, 0.016f), new Vector3((a + b) * 0.5f, 1.13f, half + 0.007f), steel));
            Carve(-half, length + half, 0f, 0.45f, feet, (a, b, bottom, top) => Part(root, "Sockel", MeshFactory.Box(new Vector3(b - a, 0.45f, 0.08f), 0.015f), concreteDark, new Vector3((a + b) * 0.5f, 0.22f, -half - 0.03f)));

            bool Free(float at, float wide, float bottom, float top) => holes.All(h => at + wide < h.X0 || at - wide > h.X1 || top < h.Y0 || bottom > h.Y1);
            for (float at = 0f; at <= length + 0.01f; at += 4f)
            {
                if (!Free(at, 0.4f, 0f, HallEaves)) continue;
                Part(root, "Vorlage", MeshFactory.Box(new Vector3(0.62f, HallEaves - 0.3f, 0.16f), 0.02f), brickDark, new Vector3(at, HallEaves * 0.5f + 0.1f, -half - 0.07f));
                Part(root, "Kapitell", MeshFactory.Box(new Vector3(0.76f, 0.2f, 0.24f), 0.02f), linen, new Vector3(at, HallEaves - 0.35f, -half - 0.09f));
            }
            Part(root, "Gesims", MeshFactory.Box(new Vector3(length + 0.7f, 0.26f, 0.26f), 0.03f), linen, new Vector3(length * 0.5f, HallEaves - 0.1f, -half - 0.1f));
            Part(root, "Ringbalken", MeshFactory.Box(new Vector3(length, 0.22f, 0.12f), 0.015f), concreteLight, new Vector3(length * 0.5f, HallEaves - 0.13f, half + 0.05f));
            foreach (float at in high) Part(root, "Sturz", MeshFactory.Box(new Vector3(HighWidth + 0.4f, 0.24f, 0.1f), 0.02f), linen, new Vector3(at, HighTop + 0.1f, -half - 0.03f));

            // Einzelne Steine beleben die Fläche, außen und innen.
            var random = new System.Random(name.Length * 31 + (int)length);
            for (int i = 0; i < length * 13f; i++)
            {
                float at = 0.3f + (float)random.NextDouble() * (length - 0.6f), y = 0.55f + random.Next(66) * 0.08f;
                int side = i % 2 == 0 ? -1 : 1;
                if (side > 0 && y < 1.25f || !Free(at, 0.16f, y - 0.05f, y + 0.05f)) continue;
                Bar(root, "Klinker", new Vector3(0.25f, 0.07f, 0.02f), new Vector3(at, y, side * (half + 0.003f)), random.Next(3) == 0 ? brickDark : brickLight);
            }

            foreach (float at in high) light.Add(SteelWindow(root, at, HighBottom, HighTop, HighWidth, 4));
            foreach (float at in low) SteelWindow(root, at, 0.95f, 2.25f, 1.5f, 3);
            foreach (float at in doors)
            {
                MakeDoor(root, new Vector3(at, 0f, 0f), OuterWall);
                Part(root, "Türsturz", MeshFactory.Box(new Vector3(1.7f, 0.22f, 0.1f), 0.02f), linen, new Vector3(at, 2.32f, -half - 0.03f));
                Part(root, "Schwelle", MeshFactory.Box(new Vector3(1.5f, 0.04f, 0.9f), 0.01f), concreteLight, new Vector3(at, 0f, -half - 0.42f));
                Part(root, "Wandleuchte", MeshFactory.Cylinder(8, 0.13f, 0.06f, 0.14f), steel, new Vector3(at + 0.95f, 2.3f, -half - 0.16f));
                Part(root, "Leuchtmittel", MeshFactory.Ball(0.06f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), new Vector3(at + 0.95f, 2.22f, -half - 0.16f));
            }
            return root;
        }

        /// <summary>Stahlfenster mit Sprossen und zerbrechlicher Scheibe. Gibt die Öffnung für die Lichtbahnen zurück.</summary>
        static SunShafts.Opening SteelWindow(Transform wallRoot, float at, float bottom, float top, float width, int columns)
        {
            float height = top - bottom;
            var root = Empty(wallRoot, "Stahlfenster", new Vector3(at, (top + bottom) * 0.5f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Block(root, "Rahmen", new Vector3(0.06f, height, 0.09f), new Vector3(side * (width * 0.5f - 0.03f), 0f, 0f), steel);
                Block(root, "Rahmen quer", new Vector3(width, 0.06f, 0.09f), new Vector3(0f, side * (height * 0.5f - 0.03f), 0f), steel);
            }
            for (int i = 1; i < columns; i++) Bar(root, "Sprosse", new Vector3(0.03f, height, 0.04f), new Vector3(-width * 0.5f + i * width / columns, 0f, 0f), steel);
            for (int i = 1; i < 3; i++) Bar(root, "Sprosse quer", new Vector3(width, 0.03f, 0.04f), new Vector3(0f, -height * 0.5f + i * height / 3f, 0f), steel);
            Block(root, "Sohlbank", new Vector3(width + 0.12f, 0.05f, 0.16f), new Vector3(0f, -height * 0.5f - 0.01f, -OuterWall * 0.5f - 0.05f), concreteLight, 0.012f);
            Pane(root, width - 0.06f, height - 0.06f, Vector3.zero);
            return new SunShafts.Opening { center = root.position, across = root.right * (width * 0.5f - 0.05f), up = Vector3.up * (height * 0.5f - 0.05f) };
        }

        static void Pane(Transform parent, float width, float height, Vector3 position)
        {
            var pane = Part(parent, "Scheibe", MeshFactory.Box(new Vector3(width, height, 0.012f), 0.002f), windowGlass, position);
            pane.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pane.AddComponent<BoxCollider>().size = new Vector3(width, height, 0.02f);
            var breakable = pane.AddComponent<Breakable>();
            breakable.glass = true;
            breakable.returnDelay = 0f;
            breakable.shardColor = Palette.Hex("D6EDEE");
        }

        /// <summary>Rolltor in einer Öffnung. open: so hoch steht die Unterkante. Kasten und Schienen sitzen außen.</summary>
        static void RollGate(Transform wallRoot, float at, float width, float open, string label)
        {
            const float half = OuterWall * 0.5f;
            var gate = Empty(wallRoot, "Rolltor " + label, new Vector3(at, 0f, 0f));
            float height = GateHeight - open;
            Metal(gate, "Panzer", new Vector3(width, height, 0.06f), new Vector3(0f, open + height * 0.5f, -0.04f), teal, 0.004f);
            for (float y = open + 0.12f; y < GateHeight - 0.05f; y += 0.13f)
                foreach (int side in new[] { -1, 1 }) Bar(gate, "Lamelle", new Vector3(width - 0.1f, 0.05f, 0.02f), new Vector3(0f, y, -0.04f + side * 0.035f), teal);
            for (int i = 0; i < Mathf.RoundToInt(width / 0.3f); i++) Bar(gate, "Warnstreifen", new Vector3(0.15f, 0.09f, 0.075f), new Vector3(-width * 0.5f + 0.15f + i * 0.3f, open + 0.05f, -0.04f), i % 2 == 0 ? amber : black);
            Metal(gate, "Rollkasten", new Vector3(width + 0.5f, 0.5f, 0.46f), new Vector3(0f, GateHeight + 0.22f, -half - 0.22f), steel, 0.05f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(gate, "Schiene", new Vector3(0.1f, GateHeight, 0.4f), new Vector3(side * (width * 0.5f + 0.02f), GateHeight * 0.5f, 0f), steel, 0.01f);
                foreach (int face in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++) Bar(gate, "Anfahrschutz", new Vector3(0.13f, 0.25f, 0.13f), new Vector3(side * (width * 0.5f + 0.2f), 0.125f + i * 0.25f, face * (half + 0.12f)), i % 2 == 0 ? amber : black);
            }
            Block(gate, "Torschild", new Vector3(0.62f, 0.62f, 0.03f), new Vector3(width * 0.5f + 0.75f, 2.2f, -half - 0.02f), navy, 0.01f);
            Lettering(gate, label, new Vector3(width * 0.5f + 0.75f, 2.2f, -half - 0.045f), 0.085f, paintWhite);
            Block(gate, "Torschild innen", new Vector3(0.5f, 0.5f, 0.03f), new Vector3(width * 0.5f + 0.6f, 2.2f, half + 0.02f), navy, 0.01f);
            Lettering(gate, label, new Vector3(width * 0.5f + 0.6f, 2.2f, half + 0.045f), 0.07f, paintWhite, 180f);
        }

        // --- Dach und Tragwerk -------------------------------------------------------

        static readonly float[] ColumnRows = { 7f, 14f, 20.42f };

        static IEnumerable<SunShafts.Opening> HallRoof(Transform roof)
        {
            const float z = HallDepth * 0.5f, x = HallWidth * 0.5f, rise = ShedTop - HallEaves;
            float slope = -Mathf.Atan2(rise, ShedWidth) * Mathf.Rad2Deg, run = Mathf.Sqrt(rise * rise + ShedWidth * ShedWidth);
            var light = new List<SunShafts.Opening>();
            for (int i = 0; i < 5; i++)
            {
                float left = -x + i * ShedWidth;
                var face = Empty(roof, "Dachfläche", new Vector3(left + ShedWidth * 0.5f, HallEaves + rise * 0.5f + 0.12f, z));
                face.localEulerAngles = new Vector3(0f, 0f, slope);
                Metal(face, "Blech", new Vector3(run + 0.3f, 0.1f, HallDepth + 0.7f), Vector3.up * 0.06f, shedRoof, 0.01f);
                Part(face, "Schalung", MeshFactory.Box(new Vector3(run, 0.05f, HallDepth - 0.1f), 0.004f), linen, Vector3.down * 0.02f);
                for (int rib = 0; rib < 41; rib++) Bar(face, "Falz", new Vector3(run + 0.3f, 0.05f, 0.05f), new Vector3(0f, 0.13f, -HallDepth * 0.5f + rib * 0.7f), shedRoof);
                for (int rib = 0; rib < 29; rib++) Bar(face, "Brettfuge", new Vector3(run, 0.012f, 0.025f), new Vector3(0f, -0.047f, -HallDepth * 0.5f + rib), sand);
                for (int purlin = 0; purlin < 4; purlin++) Part(face, "Pfette", MeshFactory.Box(new Vector3(0.12f, 0.16f, HallDepth - 0.1f), 0.012f), darkWood, new Vector3(-run * 0.5f + 1f + purlin * 2.1f, -0.13f, 0f));

                // Glasband nach Westen
                Part(roof, "Aufkantung", MeshFactory.Box(new Vector3(0.2f, 0.4f, HallDepth + 0.3f), 0.015f), concreteLight, new Vector3(left, HallEaves + 0.12f, z));
                Part(roof, "Rinne", MeshFactory.Box(new Vector3(0.34f, 0.1f, HallDepth + 0.5f), 0.015f), shedRoof, new Vector3(left - 0.2f, HallEaves + 0.16f, z));
                Part(roof, "Obergurt", MeshFactory.Box(new Vector3(0.2f, 0.2f, HallDepth + 0.3f), 0.015f), steel, new Vector3(left, ShedTop, z));
                const float low = HallEaves + 0.32f, high = ShedTop - 0.1f, middle = (low + high) * 0.5f;
                for (int bay = 0; bay < 10; bay++)
                {
                    float at = (bay + 0.5f) * 2.8f;
                    var glazing = Empty(roof, "Shedfenster", new Vector3(left, middle, at));
                    glazing.localEulerAngles = new Vector3(0f, 90f, 0f);
                    Pane(glazing, 2.76f, high - low, Vector3.zero);
                    Block(glazing, "Pfosten", new Vector3(0.08f, high - low, 0.1f), new Vector3(-1.4f, 0f, 0f), steel);
                    for (int bar = 1; bar < 4; bar++) Bar(glazing, "Sprosse", new Vector3(0.03f, high - low, 0.04f), new Vector3(-1.4f + bar * 0.7f, 0f, 0f), steel);
                    foreach (int row in new[] { -1, 1 }) Bar(glazing, "Sprosse quer", new Vector3(2.8f, 0.03f, 0.04f), new Vector3(0f, row * 0.36f, 0f), steel);
                }
                // Zwischen den Bindern je eine Lichtbahn
                foreach (var (a, b) in new[] { (0.2f, 6.9f), (7.1f, 13.9f), (14.1f, 20.3f), (20.6f, 27.8f) })
                    light.Add(new SunShafts.Opening { center = new Vector3(left, middle, (a + b) * 0.5f), across = Vector3.back * ((b - a) * 0.5f), up = Vector3.up * ((high - low) * 0.5f) });

                foreach (float row in ColumnRows)
                {
                    float Under(float at) => ShedTop - rise * at / ShedWidth - 0.12f;
                    foreach (float at in new[] { 2.4f, 4.9f }) Strut(roof, "Binderstab", new Vector3(left + at, HallEaves - 0.05f, row), new Vector3(left + at, Under(at), row), 0.08f, 0.08f, steel);
                    Strut(roof, "Binderstab", new Vector3(left + 0.1f, HallEaves - 0.05f, row), new Vector3(left + 2.4f, Under(2.4f), row), 0.08f, 0.08f, steel);
                    Strut(roof, "Binderstab", new Vector3(left + 2.4f, HallEaves - 0.05f, row), new Vector3(left + 4.9f, Under(4.9f), row), 0.08f, 0.08f, steel);
                    Strut(roof, "Obergurt", new Vector3(left + 0.1f, Under(0.1f), row), new Vector3(left + ShedWidth, Under(ShedWidth) + 0.02f, row), 0.14f, 0.16f, steel);
                }
            }
            foreach (float row in ColumnRows) Strut(roof, "Untergurt", new Vector3(-x, HallEaves - 0.1f, row), new Vector3(x, HallEaves - 0.1f, row), 0.16f, 0.2f, steel);
            for (int i = 1; i < 5; i++)
            {
                float at = -x + i * ShedWidth;
                Strut(roof, "Längsträger", new Vector3(at, HallEaves - 0.28f, 0.1f), new Vector3(at, HallEaves - 0.28f, HallDepth - 0.1f), 0.2f, 0.26f, steel);
                foreach (float row in ColumnRows) Column(roof, at, row);
            }
            return light;
        }

        /// <summary>Doppel-T-Stütze mit Fußplatte und Anfahrschutz.</summary>
        static void Column(Transform parent, float x, float z)
        {
            var column = Empty(parent, "Stütze", new Vector3(x, 0f, z));
            const float height = HallEaves - 0.4f;
            Hull(column, new Vector3(0.28f, height, 0.28f), new Vector3(0f, height * 0.5f, 0f), SurfaceKind.Metall);
            foreach (int side in new[] { -1, 1 }) Block(column, "Flansch", new Vector3(0.28f, height, 0.035f), new Vector3(0f, height * 0.5f, side * 0.125f), steel, 0.008f);
            Block(column, "Steg", new Vector3(0.05f, height, 0.23f), new Vector3(0f, height * 0.5f, 0f), steel, 0.008f);
            Block(column, "Fußplatte", new Vector3(0.44f, 0.04f, 0.44f), new Vector3(0f, 0.02f, 0f), gunLight, 0.01f);
            for (int i = 0; i < 5; i++) Bar(column, "Warnfarbe", new Vector3(0.292f, 0.2f, 0.292f), new Vector3(0f, 0.14f + i * 0.2f, 0f), i % 2 == 0 ? amber : black);
        }

        static SunShafts Shafts(Transform lights, List<SunShafts.Opening> openings)
        {
            var root = Empty(lights, "Lichtbahnen");
            var shafts = root.gameObject.AddComponent<SunShafts>();
            shafts.openings = openings.ToArray();
            // Halle, untere Räume, Büro und Archiv: An deren Decken und Wänden enden die Bahnen.
            Bounds Box(float x0, float x1, float y0, float y1, float z0) => new Bounds(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + HallDepth) * 0.5f), new Vector3(x1 - x0, y1 - y0, HallDepth - z0));
            shafts.rooms = new[] { Box(-20f, 20f, 0f, 9f, 0f), Box(-20f, DeckEast, 0f, Storey, RoomsFront), Box(-20f, -11.5f, Storey, 5.8f, UpperFront), Box(-11.5f, -3.5f, Storey, 5.8f, UpperFront) };
            shafts.visual = root.gameObject.AddComponent<MeshFilter>();
            var visual = root.gameObject.AddComponent<MeshRenderer>();
            visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            visual.receiveShadows = false;
            // Additiv und beidseitig: Licht, das die Farbe dahinter nur aufhellt
            var beam = Palette.Particle("Lichtbahn", false);
            beam.SetFloat("_Surface", 1f);
            beam.SetFloat("_Blend", 2f);
            beam.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            beam.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            beam.SetFloat("_ZWrite", 0f);
            beam.SetFloat("_Cull", 0f);
            beam.SetOverrideTag("RenderType", "Transparent");
            beam.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            beam.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(beam);
            visual.sharedMaterial = beam;
            return shafts;
        }

        // --- Einbauten ------------------------------------------------------------

        static void HallRooms(Transform ground, Transform upper)
        {
            const float x = HallWidth * 0.5f, z = HallDepth;
            Inner(ground, "Räume Süd", new Vector2(-x, RoomsFront), new Vector2(0f, RoomsFront), cream, DoorAt(5.5f), DoorAt(12.5f), DoorAt(17.7f));
            Inner(ground, "Umkleide Ost", new Vector2(0f, RoomsFront), new Vector2(0f, z), cream);
            Inner(ground, "Werkstatt Ost", new Vector2(-11.5f, RoomsFront), new Vector2(-11.5f, z), mist, DoorAt(5f));
            Inner(ground, "Pausenraum Ost", new Vector2(-4f, RoomsFront), new Vector2(-4f, z), peach, DoorAt(2.4f));
            Slabs(ground, "Werkstatt", -x, -11.5f, RoomsFront, z, 1.7f, concreteDark, concrete);
            Tiles(ground, "Pausenraum", -11.5f, -4f, RoomsFront, z);
            Tiles(ground, "Umkleide", -4f, 0f, RoomsFront, z);
            Part(ground, "Decke", MeshFactory.Box(new Vector3(x, 0.1f, z - RoomsFront), 0.002f), linen, new Vector3(-x * 0.5f, RoomHeight + 0.05f, (RoomsFront + z) * 0.5f));

            Inner(upper, "Büro Süd", new Vector2(-x, UpperFront), new Vector2(-3.5f, UpperFront), sage, WindowAt(1.8f), WindowAt(4.4f), DoorAt(7f), WindowAt(10.8f), DoorAt(14f));
            Inner(upper, "Archiv Ost", new Vector2(-3.5f, UpperFront), new Vector2(-3.5f, z), sage, DoorAt(2.8f));
            Inner(upper, "Büro Ost", new Vector2(-11.5f, UpperFront), new Vector2(-11.5f, z), mist, DoorAt(3.3f));
            foreach (float at in new[] { 1.8f, 4.4f, 10.8f })
            {
                var frame = Empty(upper, "Bürofenster", new Vector3(-x + at, 1.6f, UpperFront));
                Pane(frame, 1.42f, 1.26f, Vector3.zero);
                Block(frame, "Sprosse", new Vector3(0.04f, 1.3f, 0.05f), Vector3.zero, darkWood);
            }
            Planks(upper, "Büro", -x, -11.5f, UpperFront, z, false);
            Planks(upper, "Archiv", -11.5f, -3.5f, UpperFront, z, true);
            Solid(upper, "Decke oben", new Vector3(16.7f, 0.12f, z - UpperFront + 0.12f), new Vector3(-11.75f, RoomHeight + 0.06f, (UpperFront + z) * 0.5f), linen, 0.01f);
            Grating(upper, "Galerie", -x, DeckEast, RoomsFront, UpperFront);
            Grating(upper, "Terrasse", -3.5f, DeckEast, UpperFront, z);

            // Träger unter der Empore
            Strut(upper, "Randträger", new Vector3(-x, -0.16f, RoomsFront - 0.06f), new Vector3(DeckEast, -0.16f, RoomsFront - 0.06f), 0.12f, 0.34f, steel);
            Strut(upper, "Randträger", new Vector3(DeckEast, -0.16f, RoomsFront), new Vector3(DeckEast, -0.16f, z), 0.12f, 0.34f, steel);
            for (float at = 22.4f; at < z; at += 1.9f) Strut(upper, "Querträger", new Vector3(0.1f, -0.22f, at), new Vector3(DeckEast, -0.22f, at), 0.1f, 0.16f, steel);
        }

        /// <summary>Betonboden aus gegossenen Feldern.</summary>
        static void Slabs(Transform parent, string name, float x0, float x1, float z0, float z1, float field, params Material[] tones)
        {
            var root = FloorBase(parent, name, x0, x1, z0, z1, SurfaceKind.Stein);
            int columns = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / field)), rows = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / field));
            float dx = (x1 - x0) / columns, dz = (z1 - z0) / rows;
            var random = new System.Random(name.Length + columns);
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    Bar(root, "Betonfeld", new Vector3(dx - 0.02f, 0.04f, dz - 0.02f), new Vector3(-(x1 - x0) * 0.5f + (x + 0.5f) * dx, -0.02f, -(z1 - z0) * 0.5f + (z + 0.5f) * dz), tones[random.Next(tones.Length)]);
        }

        static void HallFloor(Transform ground)
        {
            Slabs(ground, "Halle", -20.15f, 20.15f, -0.15f, RoomsFront, 2.05f, concrete, concrete, concreteLight, concreteDark);
            Slabs(ground, "Halle Nordost", 0f, 20.15f, RoomsFront, 28.15f, 2.05f, concrete, concreteLight, concrete);

            void Line(float x0, float z0, float x1, float z1, Material paint, float width = 0.1f)
            {
                bool wide = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
                Bar(ground, "Markierung", new Vector3(wide ? Mathf.Abs(x1 - x0) : width, 0.006f, wide ? width : Mathf.Abs(z1 - z0)), new Vector3((x0 + x1) * 0.5f, 0.002f, (z0 + z1) * 0.5f), paint);
            }
            // Fahrwege, Gehweg und Stellflächen
            foreach (float at in new[] { -17.6f, -16.2f, -13.4f, -10.6f, -7.95f, -6.55f }) { Line(at, 3.9f, at, 9.5f, amber); Line(at, 11.5f, at, 17.1f, amber); }
            Line(-6.2f, 0.4f, -6.2f, 19.8f, paintWhite);
            Line(-4.7f, 0.4f, -4.7f, 19.8f, paintWhite);
            for (float at = 1.4f; at < 19.5f; at += 3.6f)
            {
                Bar(ground, "Pfeil", new Vector3(0.1f, 0.006f, 0.8f), new Vector3(-5.45f, 0.002f, at), paintWhite);
                foreach (int side in new[] { -1, 1 }) Bar(ground, "Pfeil", new Vector3(0.1f, 0.006f, 0.42f), new Vector3(-5.45f + side * 0.12f, 0.002f, at + 0.32f), paintWhite, new Vector3(0f, side * -40f, 0f));
            }
            foreach (float gate in new[] { 8f, 14f, 20f })
            {
                Line(16.2f, gate - 1.6f, 19.9f, gate - 1.6f, amber);
                Line(16.2f, gate + 1.6f, 19.9f, gate + 1.6f, amber);
                for (int i = 0; i < 6; i++) Bar(ground, "Schraffur", new Vector3(0.12f, 0.006f, 0.9f), new Vector3(19.4f, 0.002f, gate - 1.25f + i * 0.5f), i % 2 == 0 ? amber : black, new Vector3(0f, 45f, 0f));
            }
            Line(6.2f, 11.2f, 16.2f, 11.2f, paintWhite);
            // Reifenspuren und Ölflecken
            foreach (float at in new[] { -0.3f, 0.65f }) Bar(ground, "Reifenspur", new Vector3(0.16f, 0.004f, 9f), new Vector3(at, 0.001f, 7.6f), concreteDark, new Vector3(0f, 4f, 0f));
            foreach (float at in new[] { 15.9f, 16.8f }) Bar(ground, "Reifenspur", new Vector3(6f, 0.004f, 0.16f), new Vector3(16.4f, 0.001f, at - 1.6f), concreteDark, new Vector3(0f, 5f, 0f));
            var stain = Palette.Lit("Ölfleck", Palette.Hex("6D6156"), 0.55f);
            foreach (var (x, z, size) in new[] { (2.6f, 12.4f, 1.3f), (-9.4f, 6.8f, 0.9f), (14.2f, 6.4f, 1.1f), (17.8f, 18.4f, 1.2f), (-14.6f, 13.2f, 0.8f), (8.4f, 20.2f, 1f) })
                Part(ground, "Fleck", MeshFactory.Splat((int)(x * 3f) & 7, true), stain, new Vector3(x, 0.006f, z), new Vector3(0f, x * 50f, 0f)).transform.localScale = Vector3.one * size;
            foreach (float at in new[] { 3f, 17.8f })
            {
                Bar(ground, "Ablaufrinne", new Vector3(0.2f, 0.01f, 3f), new Vector3(at, 0.001f, 18.8f), gun);
                for (int i = 0; i < 20; i++) Bar(ground, "Rost", new Vector3(0.18f, 0.012f, 0.05f), new Vector3(at, 0.004f, 17.4f + i * 0.15f), gunLight);
            }
        }

        // --- Laufsteg und Treppen ---------------------------------------------------

        /// <summary>Gitterrost auf Stahlrahmen, Oberkante auf Höhe 0.</summary>
        static void Grating(Transform parent, string name, float x0, float x1, float z0, float z1)
        {
            var root = Empty(parent, "Rost " + name, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f));
            float width = x1 - x0, depth = z1 - z0;
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.size = new Vector3(width, 0.14f, depth);
            shape.center = Vector3.down * 0.07f;
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Bar(root, "Blech", new Vector3(width, 0.05f, depth), Vector3.down * 0.045f, gun);
            bool wide = width > depth;
            float along = wide ? width : depth, across = wide ? depth : width;
            int bars = Mathf.RoundToInt(along / 0.11f);
            for (int i = 0; i < bars; i++)
            {
                float at = (i + 0.5f) * along / bars - along * 0.5f;
                Bar(root, "Roststab", wide ? new Vector3(0.05f, 0.02f, across) : new Vector3(across, 0.02f, 0.05f), new Vector3(wide ? at : 0f, -0.01f, wide ? 0f : at), gunLight);
            }
            for (int i = 0; i <= Mathf.FloorToInt(across / 0.5f); i++)
            {
                float at = -across * 0.5f + Mathf.Min(across - 0.03f, 0.03f + i * 0.5f);
                Bar(root, "Rostgurt", wide ? new Vector3(along, 0.024f, 0.04f) : new Vector3(0.04f, 0.024f, along), new Vector3(wide ? 0f : at, -0.012f, wide ? at : 0f), gunLight);
            }
        }

        static void Catwalk(Transform steg)
        {
            const float x = HallWidth * 0.5f, inner = x - StegWidth, z = HallDepth;
            Grating(steg, "West", -x, -inner, 0.15f, RoomsFront);
            Grating(steg, "Süd", -inner, inner, 0.15f, StegWidth);
            Grating(steg, "Ost", inner, x, 0.15f, z - 0.15f);
            Grating(steg, "Nord", DeckEast, inner, z - StegWidth, z - 0.15f);
            void Edge(float x0, float z0, float x1, float z1) => Strut(steg, "Randträger", new Vector3(x0, -0.12f, z0), new Vector3(x1, -0.12f, z1), 0.07f, 0.2f, steel);
            Edge(-inner, StegWidth, -inner, RoomsFront);
            Edge(-inner, StegWidth, inner, StegWidth);
            Edge(inner, StegWidth, inner, z - StegWidth);
            Edge(DeckEast, z - StegWidth, inner, z - StegWidth);
            // Konsolen tragen den Steg an der Wand
            void Bracket(Vector3 wall, Vector3 outward)
            {
                Strut(steg, "Konsole", wall + Vector3.down * 0.2f, wall + outward * StegWidth + Vector3.down * 0.2f, 0.07f, 0.1f, steel);
                Strut(steg, "Konsolstrebe", wall + Vector3.down * 1.05f, wall + outward * (StegWidth - 0.2f) + Vector3.down * 0.22f, 0.06f, 0.06f, steel);
            }
            foreach (float at in new[] { 2.4f, 5.4f, 11f, 17f, 23.6f, 25.6f }) Bracket(new Vector3(x - 0.15f, 0f, at), Vector3.left);
            for (float at = 2.4f; at < RoomsFront; at += 3f) Bracket(new Vector3(-x + 0.15f, 0f, at), Vector3.right);
            foreach (float at in new[] { -17f, -12.4f, -6f, -3f, 3f, 6f, 12f, 16f }) Bracket(new Vector3(at, 0f, 0.15f), Vector3.forward);
            foreach (float at in new[] { 5f, 8f, 11f, 14f, 17f }) Bracket(new Vector3(at, 0f, z - 0.15f), Vector3.back);

            void Rail(float x0, float z0, float x1, float z1) => SteelRailing(steg, new Vector2(x0, z0), new Vector2(x1, z1));
            Rail(-inner, StegWidth, -inner, RoomsFront);
            Rail(-inner, StegWidth, StairEast - 0.66f, StegWidth);
            Rail(StairEast + 0.66f, StegWidth, inner, StegWidth);
            Rail(inner, StegWidth, inner, z - StegWidth);
            Rail(DeckEast, z - StegWidth, inner, z - StegWidth);
            Rail(DeckEast, RoomsFront, DeckEast, z - StegWidth);
            Rail(-inner, RoomsFront, StairNorth - 0.66f, RoomsFront);
            Rail(StairNorth + 0.66f, RoomsFront, DeckEast, RoomsFront);

            SteelStairs(steg, new Vector3(StairNorth, -Storey, RoomsFront - StairLength), 0f);
            SteelStairs(steg, new Vector3(StairEast, -Storey, StegWidth + StairLength), South);
        }

        const float StairNorth = 1.6f, StairEast = 13.2f;

        static void SteelRailing(Transform parent, Vector2 from, Vector2 to)
        {
            float length = Vector2.Distance(from, to);
            var middle = (from + to) * 0.5f;
            var root = Empty(parent, "Geländer", new Vector3(middle.x, 0f, middle.y));
            root.localEulerAngles = new Vector3(0f, Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg, 0f);
            foreach (float y in new[] { 1.02f, 0.56f }) Part(root, "Holm", MeshFactory.Cylinder(6, 0.026f, 0.026f, length), amber, Vector3.up * y, new Vector3(90f, 0f, 0f));
            Bar(root, "Fußblech", new Vector3(0.012f, 0.12f, length), Vector3.up * 0.06f, amber);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
            for (int i = 0; i <= posts; i++) Part(root, "Pfosten", MeshFactory.Cylinder(6, 0.026f, 0.026f, 1.02f), amber, new Vector3(0f, 0.51f, i * length / posts - length * 0.5f));
            Barrier(root, new Vector3(0.06f, 1.05f, length), Vector3.up * 0.53f);
        }

        /// <summary>Metalltreppe entlang +Z bis zur Empore, Maße wie die Holztreppe im Hotel. Man läuft auf einer Schräge.</summary>
        static void SteelStairs(Transform parent, Vector3 position, float turn)
        {
            const float width = 1.24f, rise = Storey / StairSteps;
            var stairs = Empty(parent, "Stahltreppe", position);
            stairs.localEulerAngles = new Vector3(0f, turn, 0f);
            float slope = Mathf.Atan2(Storey, StairLength) * Mathf.Rad2Deg, run = Mathf.Sqrt(Storey * Storey + StairLength * StairLength);
            var tilt = new Vector3(-slope, 0f, 0f);
            var middle = new Vector3(0f, Storey * 0.5f, StairLength * 0.5f);
            var normal = Quaternion.Euler(tilt) * Vector3.up;
            for (int i = 0; i < StairSteps; i++)
            {
                var at = new Vector3(0f, (i + 1) * rise - 0.02f, (i + 0.5f) * StairRun);
                Bar(stairs, "Stufe", new Vector3(width, 0.035f, StairRun + 0.02f), at, gun);
                for (int bar = 0; bar < 5; bar++) Bar(stairs, "Rost", new Vector3(width - 0.04f, 0.012f, 0.028f), at + new Vector3(0f, 0.022f, -0.08f + bar * 0.055f), gunLight);
                Bar(stairs, "Trittkante", new Vector3(width, 0.045f, 0.03f), at + new Vector3(0f, 0.002f, -StairRun * 0.5f), amber);
            }
            var ramp = Empty(stairs, "Schräge", middle - normal * 0.06f);
            ramp.localEulerAngles = tilt;
            ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, 0.12f, run);
            ramp.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            foreach (int side in new[] { -1, 1 })
            {
                float at = side * (width * 0.5f + 0.03f);
                Part(stairs, "Wange", MeshFactory.Box(new Vector3(0.05f, 0.28f, run), 0.01f), steel, new Vector3(at, 0f, 0f) + middle - normal * 0.05f, tilt);
                foreach (float y in new[] { 1f, 0.55f }) Part(stairs, "Holm", MeshFactory.Cylinder(6, 0.026f, 0.026f, run), amber, new Vector3(at, y, 0f) + middle, new Vector3(90f - slope, 0f, 0f));
                for (int i = 0; i <= 4; i++) Part(stairs, "Pfosten", MeshFactory.Cylinder(6, 0.026f, 0.026f, 1f), amber, new Vector3(at, i * 0.25f * Storey + 0.5f, i * 0.25f * StairLength));
                Barrier(stairs, new Vector3(0.05f, 0.95f, run), new Vector3(at, 0.5f, 0f) + middle, tilt);
            }
        }
    }
}
