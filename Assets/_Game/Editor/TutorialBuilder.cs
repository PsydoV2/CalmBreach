using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach.EditorTools
{
    /// <summary>Das Übungshaus der Einweisung: sieben Räume als Rundgang, im Westen nach Norden, im Osten zurück in den Hof. Jeder Raum lehrt etwas, erst dann öffnet sich das nächste Tor.</summary>
    public static partial class RangeBuilder
    {
        public const string TutorialPath = "Assets/_Game/Scenes/Uebungshaus.unity";
        const float TrainingHalf = 7f, TrainingDepth = 26f;

        static void BuildTutorial()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lights = BuildMood("Stimmung Haus");
            const float half = TrainingHalf, depth = TrainingDepth;

            var house = Empty(null, "Haus");
            Outer(house, "Südwand", new Vector2(-half, 0f), new Vector2(0f, 0f), WindowAt(1.5f), DoorAt(3.5f), WindowAt(5.85f));
            Masonry(house, "Ausgang", new Vector2(0f, 0f), new Vector2(half, 0f), true, ArchAt(3.5f));
            Outer(house, "Ostwand", new Vector2(half, 0f), new Vector2(half, depth));
            Outer(house, "Nordwand", new Vector2(half, depth), new Vector2(-half, depth));
            Outer(house, "Westwand", new Vector2(-half, depth), new Vector2(-half, 0f), WindowAt(3.6f), WindowAt(20.6f), WindowAt(23.4f));
            Masonry(house, "Mittelwand", new Vector2(0f, 0f), new Vector2(0f, depth), false, ArchAt(23f));
            Masonry(house, "West 1", new Vector2(-half, 9f), new Vector2(0f, 9f), false, ArchAt(5.5f));
            Inner(house, "West 2", new Vector2(-half, 13f), new Vector2(0f, 13f), sage, DoorAt(3.5f));
            Masonry(house, "West 3", new Vector2(-half, 17f), new Vector2(0f, 17f), false, ArchAt(1.8f));
            Masonry(house, "Ost 1", new Vector2(0f, 20f), new Vector2(half, 20f), false, ArchAt(5.2f));
            Masonry(house, "Ost 2", new Vector2(0f, 13f), new Vector2(half, 13f), false, ArchAt(1.8f));
            Masonry(house, "Ost 3", new Vector2(0f, 7f), new Vector2(half, 7f), false, DoorAt(2f));

            Planks(house, "Schießbahn", -half, 0f, 0f, 9f, true);
            Tiles(house, "Türen", -half, 0f, 9f, 17f);
            Planks(house, "Granaten", -half, 0f, 17f, depth, false);
            Tiles(house, "Dunkel", 0f, half, 20f, depth);
            Planks(house, "Festnahme", 0f, half, 13f, 20f, true);
            Planks(house, "Geisel", 0f, half, 7f, 13f, false);
            Tiles(house, "Zugriff", 0f, half, 0f, 7f);
            FlatRoof(house);

            var garden = Empty(null, "Garten");
            Grounds(garden, 14f, -10.5f, 31f, Rect.MinMaxRect(-half - 1f, -1.6f, half + 1f, depth + 1f));
            Porch(garden, new Vector3(-3.5f, 0f, -0.15f), 0f);
            // Zum Klettern: kniehoch genug, um im Weg zu sein, und breit genug, um nicht einfach vorbeizugehen
            Solid(garden, "Gartenmauer", new Vector3(3.2f, 0.78f, 0.34f), new Vector3(1.2f, 0.39f, -4.6f), stone, 0.03f);
            Solid(garden, "Mauerkrone", new Vector3(3.3f, 0.07f, 0.44f), new Vector3(1.2f, 0.815f, -4.6f), roofTile, 0.015f);
            Van(garden, new Vector3(-8.6f, 0f, -6.4f), 35f);

            var furniture = Empty(null, "Einrichtung");
            FurnishTraining(furniture, lights);

            var inside = new Bounds(new Vector3(0f, RoomHeight * 0.5f, depth * 0.5f), new Vector3(half * 2f, RoomHeight, depth));
            BuildNavigation("Wegenetz Uebungshaus", inside, house, furniture);
            BuildFuseBox(new Vector3(4.4f, 1.35f, 24.4f), Vector3.forward);

            var posts = Empty(null, "Posten");
            var enemies = new[]
            {
                Post(posts, "Festnahme", Prefab<Enemy>("Gegner Pistole"), new[] { (3.4f, 14.7f, 15f) }, new (float, float)[0]),
                Post(posts, "Zugriff", Prefab<Enemy>("Gegner Gewehr"), new[] { (5.4f, 1.7f, 325f) }, new[] { (4.6f, 1.6f) }),
                Post(posts, "Zugriff Schild", Prefab<Enemy>("Gegner Schild"), new[] { (2.3f, 1.5f, 0f) }, new (float, float)[0])
            };
            foreach (var enemy in enemies)
            {
                enemy.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.gameObject);
            }
            // Beim Üben überlebt die Geisel jeden Fehlschuss.
            var hostage = PlaceHostage(Prefab<Hostage>("Geisel Petrol"), 5.2f, 9.3f, 330f);
            hostage.dummy.maxHealth = 1e6f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hostage.dummy);

            var evidence = Empty(null, "Beweise").gameObject.AddComponent<EvidenceGoal>();
            evidence.items = new[] { LaptopEvidence(evidence.transform) };
            evidence.spots = new[] { Raised(posts, "Beweisplatz", 0.72f, 3.2f, 0.785f, 80f) };
            BuildBomb(new[] { Raised(posts, "Bombenplatz", 6.2f, 5.6f, 0.7f, 250f) });

            Describe("Einsatz Uebungshaus", "Übungshaus", Game.TutorialScene, "Wohnhaus", "Hier lernst du alles, was du im Einsatz brauchst.");
            FinishMission("Einsatz Uebungshaus", 7, 1, new Vector3(-3.5f, 0.05f, -6f), inside, enemies, new[] { hostage }, new Transform[0], BuildSky(lights, inside, Rect.MinMaxRect(-14f, -10.5f, 14f, 31f)));

            // Erst jetzt, sonst hätte das Wegenetz an den Toren Lücken.
            var gates = Empty(null, "Tore");
            var dummies = Empty(null, "Ziele");
            var mission = Object.FindAnyObjectByType<Mission>();
            var doors = house.GetComponentsInChildren<Door>();
            Door Nearest(float x, float z) => doors.OrderBy(d => (d.transform.position - new Vector3(x, 0f, z)).sqrMagnitude).First();
            var tutorial = Empty(null, "Einweisung").gameObject.AddComponent<Tutorial>();
            mission.tutorial = tutorial;
            tutorial.mission = mission;
            tutorial.front = Nearest(-3.5f, 0f);
            tutorial.inner = Nearest(-3.5f, 13f);
            tutorial.lane = Dummies(dummies, "Schießbahn", (-5.7f, 7.3f, 165f), (-4f, 8f, 180f), (-2.7f, 6.5f, 190f));
            tutorial.behind = Dummies(dummies, "Hinter der Wand", (-3.4f, 15f, 180f), (-5.6f, 15.4f, 160f), (-1.5f, 14.8f, 205f));
            Dummies(dummies, "Granaten", (-5.7f, 23.6f, 170f), (-4.3f, 24.7f, 180f), (-2.6f, 22.9f, 195f));
            tutorial.rooms = new[]
            {
                Rect.MinMaxRect(-half, 0.2f, 0f, 9f), Rect.MinMaxRect(-half, 9.3f, 0f, 13f), Rect.MinMaxRect(-half, 17.3f, 0f, depth), Rect.MinMaxRect(0.3f, 20f, half, depth),
                Rect.MinMaxRect(0f, 13f, half, 19.7f), Rect.MinMaxRect(0f, 7f, half, 12.7f), Rect.MinMaxRect(0f, 0f, half, 6.8f)
            };
            tutorial.gates = new[]
            {
                Gate(gates, -1.5f, 9f, 0f), Gate(gates, -5.2f, 17f, 0f), Gate(gates, 0f, 23f, 90f), Gate(gates, 5.2f, 20f, 0f),
                Gate(gates, 1.8f, 13f, 0f), Gate(gates, 2f, 7.28f, 0f, true), Gate(gates, 3.5f, 0f, 0f)
            };

            Flicker.Settle(house, garden, furniture);
            foreach (var root in new[] { house, garden, furniture }) MeshMerger.Merge(root.gameObject, "Uebungshaus " + root.name);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, TutorialPath);
        }

        static Transform Raised(Transform parent, string name, float x, float z, float y, float yaw)
        {
            var spot = Place(parent, name, x, z, yaw);
            spot.localPosition += Vector3.up * y;
            return spot;
        }

        static TargetGroup Dummies(Transform parent, string name, params (float x, float z, float yaw)[] places)
        {
            var group = Empty(parent, name).gameObject.AddComponent<TargetGroup>();
            var prefab = Prefab<TargetDummy>("Zielpuppe");
            group.members = places.Select((p, i) =>
            {
                var dummy = (TargetDummy)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                dummy.name = $"{name} {i + 1}";
                // Die Figur schaut nach -Z.
                dummy.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.z), Quaternion.Euler(0f, p.yaw + 180f, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(dummy.transform);
                return dummy;
            }).ToArray();
            return group;
        }

        /// <summary>Gemauerte Wand zwischen zwei Räumen: Anders als Trockenbau hält sie Kugeln und Splitter auf.</summary>
        static void Masonry(Transform house, string name, Vector2 from, Vector2 to, bool outside, params Gap[] gaps)
        {
            var root = WallRoot(house, name, from, to, out float length);
            const float half = OuterWall * 0.5f;
            Split(0f, length, gaps, (a, b, low, high) =>
            {
                float middle = (a + b) * 0.5f, width = b - a;
                Solid(root, "Mauer", new Vector3(width, high - low, OuterWall), new Vector3(middle, (low + high) * 0.5f, 0f), facade, 0.004f);
                if (low > 0f) return;
                Part(root, "Fußleiste", MeshFactory.Box(new Vector3(width, 0.12f, 0.03f), 0.008f), darkWood, new Vector3(middle, 0.06f, half + 0.01f));
                if (outside) Part(root, "Sockel", MeshFactory.Box(new Vector3(width, 0.42f, 0.05f), 0.012f), stone, new Vector3(middle, 0.2f, -half - 0.015f));
                else Part(root, "Fußleiste", MeshFactory.Box(new Vector3(width, 0.12f, 0.03f), 0.008f), darkWood, new Vector3(middle, 0.06f, -half - 0.01f));
            });
            foreach (var gap in gaps)
            {
                if (gap.Kind == GapKind.Tür)
                {
                    MakeDoor(root, new Vector3(gap.At, 0f, 0f), OuterWall);
                    continue;
                }
                foreach (int side in new[] { -1, 1 })
                    Part(root, "Laibung", MeshFactory.Box(new Vector3(0.08f, gap.Top, OuterWall + 0.08f), 0.01f), darkWood, new Vector3(gap.At + side * (gap.Width * 0.5f - 0.03f), gap.Top * 0.5f, 0f));
                Part(root, "Laibung oben", MeshFactory.Box(new Vector3(gap.Width + 0.02f, 0.09f, OuterWall + 0.08f), 0.01f), darkWood, new Vector3(gap.At, gap.Top - 0.03f, 0f));
            }
        }

        /// <summary>Stahltor in einem Durchgang. before = es steht frei vor einer Tür.</summary>
        static SinkingGate Gate(Transform parent, float x, float z, float turn, bool before = false)
        {
            float width = before ? 1.3f : 1.58f;
            const float height = 2.24f, thick = 0.09f;
            var root = Empty(parent, "Tor", new Vector3(x, 0f, z));
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            var gate = root.gameObject.AddComponent<SinkingGate>();
            gate.leaf = Empty(root, "Blatt");
            // Beweglich, darum ohne die Kennzeichnung für statische Teile.
            var plate = Part(gate.leaf, "Platte", MeshFactory.Box(new Vector3(width, height, thick), 0.01f), navy, Vector3.up * height * 0.5f);
            plate.AddComponent<BoxCollider>().size = new Vector3(width, height, thick);
            plate.AddComponent<Surface>().kind = SurfaceKind.Metall;
            foreach (float y in new[] { 0.35f, 0.85f, 1.65f, 2.1f }) Part(gate.leaf, "Rippe", MeshFactory.Box(new Vector3(width - 0.06f, 0.07f, thick + 0.04f), 0.012f), gunLight, Vector3.up * y);
            Part(gate.leaf, "Streifen", MeshFactory.Box(new Vector3(width - 0.02f, 0.16f, thick + 0.012f), 0.004f), amber, Vector3.up * 1.25f);

            float face = before ? 0.09f : OuterWall * 0.5f + 0.06f;
            if (before)
                foreach (int side in new[] { -1, 1 }) Solid(root, "Führung", new Vector3(0.08f, height + 0.1f, 0.15f), new Vector3(side * (width * 0.5f + 0.03f), (height + 0.1f) * 0.5f, 0f), gunLight, 0.01f);
            foreach (int side in before ? new[] { 1 } : new[] { -1, 1 })
                Part(root, "Leuchte", MeshFactory.Box(new Vector3(0.5f, 0.09f, 0.05f), 0.015f), black, new Vector3(0f, 2.42f, side * face));
            var glow = Empty(root, "Leuchte offen", Vector3.up * 2.42f);
            foreach (int side in before ? new[] { 1 } : new[] { -1, 1 })
                Part(glow, "Licht", MeshFactory.Box(new Vector3(0.44f, 0.05f, 0.055f), 0.01f), Palette.Glow("Torlicht", Palette.Hex("63D6C8"), 1.6f), new Vector3(0f, 0f, side * (face + 0.004f)));
            gate.openLight = glow.gameObject;

            gate.obstacle = root.gameObject.AddComponent<NavMeshObstacle>();
            gate.obstacle.shape = NavMeshObstacleShape.Box;
            gate.obstacle.center = Vector3.up;
            gate.obstacle.size = new Vector3(width, 2f, 0.3f);
            gate.obstacle.carving = true;
            return gate;
        }

        /// <summary>Flachdach mit Brüstung.</summary>
        static void FlatRoof(Transform house)
        {
            const float half = TrainingHalf + OuterWall * 0.5f, top = RoomHeight + 0.2f, rim = 0.55f;
            Solid(house, "Decke", new Vector3(half * 2f, 0.2f, TrainingDepth + OuterWall), new Vector3(0f, RoomHeight + 0.1f, TrainingDepth * 0.5f), linen, 0.01f);
            var roof = Empty(house, "Dach");
            void Rim(Vector3 size, Vector3 at)
            {
                Part(roof, "Brüstung", MeshFactory.Box(size, 0.01f), facade, at + Vector3.up * (top + rim * 0.5f - 0.02f));
                Part(roof, "Abdeckung", MeshFactory.Box(new Vector3(size.x + 0.1f, 0.07f, size.z + 0.1f), 0.015f), roofTile, at + Vector3.up * (top + rim));
            }
            foreach (int side in new[] { -1, 1 })
            {
                Rim(new Vector3(0.22f, rim, TrainingDepth + OuterWall), new Vector3(side * (half - 0.11f), 0f, TrainingDepth * 0.5f));
                Rim(new Vector3(half * 2f, rim, 0.22f), new Vector3(0f, 0f, TrainingDepth * 0.5f + side * ((TrainingDepth + OuterWall) * 0.5f - 0.11f)));
            }
        }

        static void FurnishTraining(Transform root, Transform lights)
        {
            // Schießbahn: Tresen links, rechts geht es vorbei
            Timber(root, "Tresen", new Vector3(3.3f, 0.95f, 0.4f), new Vector3(-5.15f, 0.475f, 3.3f), wood);
            Timber(root, "Platte", new Vector3(3.45f, 0.05f, 0.55f), new Vector3(-5.15f, 0.975f, 3.3f), darkWood);
            Crate(root, new Vector3(-0.75f, 0f, 1f), 0.8f, 8f);
            Crate(root, new Vector3(-6.3f, 0f, 8.3f), 0.7f, -12f);
            StripLamp(root, lights, -3.5f, 2.2f, 1.6f, 90f, 7f, 10f);
            StripLamp(root, lights, -3.5f, 6.6f, 1.6f, 90f, 7f, 10f);
            // Türen
            Crate(root, new Vector3(-6.35f, 0f, 9.75f), 0.75f, 5f);
            Plant(root, -0.6f, 12.4f, 0.9f);
            Crate(root, new Vector3(-0.8f, 0f, 16.3f), 0.8f, -9f);
            StripLamp(root, lights, -3.5f, 11f, 1.4f, 90f, 6f, 9f);
            StripLamp(root, lights, -3.5f, 15f, 1.4f, 90f, 6f, 8f);
            // Granaten: Trockenbau zum Aufreißen, dahinter Puppen
            var screen = Empty(root, "Zwischenwand", new Vector3(-5.35f, 0f, 21.6f));
            Panel(screen, "Trockenbau", new Vector3(3f, RoomHeight, InnerWall), new Vector3(0f, RoomHeight * 0.5f, 0f), peach, plaster, false);
            Trim(screen, "Fußleiste", new Vector3(3f, 0.12f, InnerWall + 0.05f), new Vector3(0f, 0.06f, 0f), darkWood);
            Crate(root, new Vector3(-1f, 0f, 18.1f), 0.95f, 14f);
            StripLamp(root, lights, -3.5f, 19.2f, 1.6f, 90f, 7f, 9f);
            StripLamp(root, lights, -2.6f, 23.6f, 1.6f, 90f, 7f, 9f);
            // Dunkel
            Crate(root, new Vector3(1f, 0f, 25.2f), 0.95f, 10f);
            Crate(root, new Vector3(2f, 0f, 25.3f), 0.7f, -15f);
            Shelf(root, 6.7f, 23.6f, West, 1.8f, 1.9f, 5, 11);
            Barrel(root, new Vector3(0.7f, 0f, 20.75f), teal);
            StripLamp(root, lights, 3.5f, 23f, 1.6f, 90f, 7f, 9f);
            // Festnahme
            CoffeeTable(root, 5.4f, 16.4f);
            Rug(root, 3.4f, 16.6f, 2.4f, 3.2f, 0f, teal, cream);
            Picture(root, new Vector3(6.82f, 1.6f, 16.6f), West, 1f, 0.7f, teal);
            StripLamp(root, lights, 3.5f, 16.6f, 1.6f, 90f, 7f, 9f);
            // Geisel
            Sofa(root, 6.3f, 11.2f, West, 1.7f, teal);
            Plant(root, 0.65f, 7.7f, 0.9f);
            StripLamp(root, lights, 3.6f, 10f, 1.6f, 90f, 7f, 9f);
            // Zugriff: Deckung für beide Seiten
            TippedTable(root, 4.7f, 2.6f, 340f);
            Crate(root, new Vector3(6.2f, 0f, 5.6f), 0.7f, 0f);
            Timber(root, "Tischplatte", new Vector3(0.7f, 0.05f, 1.4f), new Vector3(0.62f, 0.75f, 3.2f), wood);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 }) Timber(root, "Tischbein", new Vector3(0.06f, 0.73f, 0.06f), new Vector3(0.62f + a * 0.28f, 0.365f, 3.2f + b * 0.62f), darkWood);
            StripLamp(root, lights, 3.5f, 3.6f, 1.6f, 90f, 7f, 10f);
        }
    }
}
