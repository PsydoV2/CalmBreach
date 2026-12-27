using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Alles im Schießstand, was mit der Laufbahn wächst: Erinnerungswand, Einrichtung und der Taster für den Parcours.</summary>
    public static partial class RangeBuilder
    {
        const float BackWall = -4f;

        static void BuildExtras(TargetGroup[] groups)
        {
            var root = Empty(null, "Laufbahn");
            Memories(root);
            Buzzer(root, new Vector3(2.7f, 0f, 1.95f), groups);

            Comfort(root, "Zimmerpflanzen", plants =>
            {
                Potted(plants, new Vector3(-3.35f, 0f, -3.45f), 1.25f, 3);
                Potted(plants, new Vector3(3.2f, 0f, -3.45f), 1.05f, 8);
                Potted(plants, new Vector3(6.35f, 0f, -0.6f), 1.4f, 14);
            });
            Comfort(root, "Lichterkette", lights =>
            {
                var glow = Palette.Glow("Leuchtmittel", Palette.Lamp, 3f);
                const int spans = 4, each = 9;
                var last = Vector3.zero;
                for (int i = 0; i <= spans * each; i++)
                {
                    float at = (float)i / each, sag = at % 1f;
                    var point = new Vector3(-6.4f + 12.8f * at / spans, 4.05f - 0.42f * 4f * sag * (1f - sag), BackWall + 0.12f);
                    if (i > 0)
                    {
                        var way = point - last;
                        Part(lights, "Kabel", MeshFactory.Cylinder(5, 0.006f, 0.006f, 1f), black, (point + last) * 0.5f, new Vector3(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f)).transform.localScale = new Vector3(1f, way.magnitude, 1f);
                    }
                    if (i % each != 0) Part(lights, "Lämpchen", MeshFactory.Ball(0.032f), glow, point + Vector3.down * 0.05f);
                    last = point;
                }
            });
            Comfort(root, "Runder Teppich", rug =>
            {
                var at = new Vector3(-4.7f, 0f, -1.9f);
                for (int i = 0; i < 4; i++) Part(rug, "Ring", MeshFactory.Cylinder(28, 1.55f - i * 0.38f, 1.55f - i * 0.38f, 0.012f + i * 0.004f), new[] { teal, cream, coral, cream }[i], at + Vector3.up * (0.006f + i * 0.002f));
            });
            Comfort(root, "Kaffeeecke", corner =>
            {
                var bar = Empty(corner, "Schrank", new Vector3(1.55f, 0f, -3.62f));
                Solid(bar, "Korpus", new Vector3(1.5f, 0.84f, 0.6f), new Vector3(0f, 0.42f, 0f), teal, 0.02f);
                Solid(bar, "Platte", new Vector3(1.6f, 0.05f, 0.68f), new Vector3(0f, 0.87f, 0f), wood, 0.012f);
                foreach (int side in new[] { -1, 1 })
                {
                    Part(bar, "Tür", MeshFactory.Box(new Vector3(0.7f, 0.7f, 0.02f), 0.01f), teal, new Vector3(side * 0.37f, 0.44f, 0.31f));
                    Part(bar, "Griff", MeshFactory.Box(new Vector3(0.02f, 0.16f, 0.025f), 0.006f), brass, new Vector3(side * 0.07f, 0.52f, 0.33f));
                }
                var machine = Empty(bar, "Kaffeemaschine", new Vector3(-0.32f, 0.895f, -0.04f));
                Solid(machine, "Rücken", new Vector3(0.36f, 0.4f, 0.16f), new Vector3(0f, 0.2f, -0.12f), gunLight, 0.03f);
                Solid(machine, "Kopf", new Vector3(0.36f, 0.12f, 0.36f), new Vector3(0f, 0.36f, 0f), gunLight, 0.03f);
                Part(machine, "Schale", MeshFactory.Box(new Vector3(0.34f, 0.04f, 0.34f), 0.01f), black, new Vector3(0f, 0.02f, 0f));
                Part(machine, "Siebträger", MeshFactory.Cylinder(12, 0.04f, 0.045f, 0.05f), brass, new Vector3(0f, 0.275f, 0.06f));
                Part(machine, "Hebel", MeshFactory.Cylinder(8, 0.012f, 0.014f, 0.16f), darkWood, new Vector3(0f, 0.27f, 0.17f), new Vector3(90f, 0f, 0f));
                Part(machine, "Lämpchen", MeshFactory.Ball(0.012f), Palette.Glow("Skala", Palette.Amber, 1f), new Vector3(0.12f, 0.37f, 0.182f));
                foreach (var (x, z, paint) in new[] { (0f, 0.06f, cream), (0.16f, 0.12f, coral), (0.3f, -0.06f, cream) })
                {
                    Part(bar, "Becher", MeshFactory.Cylinder(12, 0.034f, 0.042f, 0.09f), paint, new Vector3(x - (x < 0.1f ? 0.32f : 0f), x < 0.1f ? 0.98f : 0.94f, z));
                }
                var jar = Empty(bar, "Bohnen", new Vector3(0.55f, 0.895f, -0.08f));
                Part(jar, "Bohnen", MeshFactory.Cylinder(14, 0.075f, 0.075f, 0.15f), leather, Vector3.up * 0.08f);
                Part(jar, "Glas", MeshFactory.Cylinder(14, 0.085f, 0.085f, 0.22f), Palette.Glass("Vorratsglas", Palette.Hex("CFE6E8"), 0.05f), Vector3.up * 0.11f);
                Part(jar, "Deckel", MeshFactory.Cylinder(14, 0.088f, 0.088f, 0.03f), wood, Vector3.up * 0.235f);
            });
            Comfort(root, "Plattenspieler", music =>
            {
                var board = Empty(music, "Sideboard", new Vector3(-1.5f, 0f, -3.66f));
                Solid(board, "Korpus", new Vector3(1.9f, 0.42f, 0.5f), new Vector3(0f, 0.44f, 0f), wood, 0.02f);
                foreach (int x in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 }) Part(board, "Bein", MeshFactory.Cylinder(8, 0.016f, 0.026f, 0.24f), darkWood, new Vector3(x * 0.84f, 0.12f, z * 0.18f));
                for (int i = 0; i < 26; i++) Part(board, "Platte im Fach", MeshFactory.Box(new Vector3(0.012f, 0.3f, 0.3f), 0.002f), new[] { coral, cream, teal, amber, navy }[i * 7 % 5], new Vector3(-0.62f + i * 0.028f, 0.44f, 0.11f), new Vector3(0f, 0f, i % 5 == 0 ? 3f : 0f));
                var player = Empty(board, "Plattenspieler", new Vector3(0.45f, 0.65f, 0f));
                Solid(player, "Zarge", new Vector3(0.5f, 0.1f, 0.4f), new Vector3(0f, 0.05f, 0f), leather, 0.015f);
                Part(player, "Teller", MeshFactory.Cylinder(24, 0.16f, 0.16f, 0.02f), gunLight, new Vector3(-0.06f, 0.11f, 0f));
                var disc = Empty(player, "Schallplatte", new Vector3(-0.06f, 0.123f, 0f));
                disc.gameObject.AddComponent<Drift>().speed = 200f; // 33⅓ Umdrehungen je Minute
                Part(disc, "Vinyl", MeshFactory.Cylinder(24, 0.152f, 0.152f, 0.006f), black, Vector3.zero);
                Part(disc, "Etikett", MeshFactory.Cylinder(16, 0.052f, 0.052f, 0.008f), coral, Vector3.zero);
                Part(disc, "Aufdruck", MeshFactory.Box(new Vector3(0.05f, 0.002f, 0.012f), 0.0005f), cream, new Vector3(0.018f, 0.005f, 0f));
                Part(player, "Lager", MeshFactory.Cylinder(10, 0.022f, 0.022f, 0.05f), brass, new Vector3(0.18f, 0.12f, -0.12f));
                Part(player, "Tonarm", MeshFactory.Box(new Vector3(0.012f, 0.01f, 0.24f), 0.003f), gunLight, new Vector3(0.135f, 0.15f, -0.01f), new Vector3(0f, -24f, 0f));
                var sleeveAt = Empty(board, "Hülle", new Vector3(-0.5f, 0.81f, -0.1f));
                sleeveAt.localEulerAngles = new Vector3(-12f, 0f, 0f);
                Part(sleeveAt, "Pappe", MeshFactory.Box(new Vector3(0.31f, 0.31f, 0.006f), 0.001f), teal, Vector3.zero);
                Part(sleeveAt, "Sonne", MeshFactory.Cylinder(20, 0.08f, 0.08f, 0.004f), amber, new Vector3(0f, 0.02f, 0.004f), new Vector3(90f, 0f, 0f));
            });
            Comfort(root, "Aquarium", sea =>
            {
                var tank = Empty(sea, "Becken", new Vector3(-6.35f, 0f, -0.75f));
                tank.localEulerAngles = new Vector3(0f, 90f, 0f);
                Solid(tank, "Unterschrank", new Vector3(1.3f, 0.7f, 0.5f), new Vector3(0f, 0.35f, 0f), darkWood, 0.015f);
                Solid(tank, "Kies", new Vector3(1.2f, 0.06f, 0.42f), new Vector3(0f, 0.74f, 0f), sand, 0.01f);
                Solid(tank, "Wasser", new Vector3(1.22f, 0.5f, 0.44f), new Vector3(0f, 0.97f, 0f), Palette.Glass("Aquarium", Palette.Hex("7FD0D6"), 0.07f), 0.005f);
                // Verdeckt den Heizkörper dahinter und lässt die Fische leuchten.
                Part(tank, "Rückwand", MeshFactory.Box(new Vector3(1.22f, 0.5f, 0.015f), 0.002f), Palette.Lit("Aquarium Rückwand", Palette.Hex("1F5F6B"), 0.1f), new Vector3(0f, 0.97f, -0.228f));
                Solid(tank, "Abdeckung", new Vector3(1.28f, 0.06f, 0.5f), new Vector3(0f, 1.25f, 0f), black, 0.01f);
                Part(tank, "Leuchte", MeshFactory.Box(new Vector3(1.1f, 0.01f, 0.1f), 0.002f), Palette.Glow("Aquariumlicht", Palette.Hex("BFEFF0"), 1.6f), new Vector3(0f, 1.214f, 0f));
                for (int i = 0; i < 9; i++)
                {
                    var weed = Part(tank, "Wasserpflanze", MeshFactory.Diamond(new Vector3(0.035f, 0.2f + i % 3 * 0.05f, 0.01f)), i % 2 == 0 ? leaf : teal, new Vector3(-0.52f + i * 0.13f, 0.86f, -0.1f + i % 2 * 0.12f), new Vector3(0f, i * 50f, i % 3 * 6f - 6f));
                    weed.name = "Wasserpflanze";
                }
                for (int i = 0; i < 6; i++)
                {
                    var fish = Empty(tank, "Fisch", new Vector3(0f, 0.9f + i * 0.05f, 0f));
                    var paint = new[] { amber, coral, cream }[i % 3];
                    Part(fish, "Leib", MeshFactory.Diamond(new Vector3(0.022f, 0.05f, 0.07f)), paint, Vector3.zero);
                    Part(fish, "Schwanz", MeshFactory.Diamond(new Vector3(0.006f, 0.04f, 0.03f)), paint, new Vector3(0f, 0f, 0.045f));
                    var way = fish.gameObject.AddComponent<Drift>();
                    way.path = new Vector3(0.5f - i * 0.04f, 0.03f, 0.13f - i % 3 * 0.02f);
                    way.speed = 17f + i * 4f;
                    way.phase = i * 60f;
                }
            });
        }

        static void Comfort(Transform root, string item, System.Action<Transform> build)
        {
            var place = Empty(root, item);
            var content = Empty(place, "Inhalt");
            build(content);
            Flicker.Settle(content);
            MeshMerger.Merge(content.gameObject, "Einrichtung " + item);
            var comfort = place.gameObject.AddComponent<Comfort>();
            comfort.item = item;
            comfort.content = content.gameObject;
        }

        static void Potted(Transform parent, Vector3 at, float size, int seed)
        {
            var plant = Empty(parent, "Pflanze", at);
            plant.localScale = Vector3.one * size;
            Solid(plant, "Topf", new Vector3(0.38f, 0.38f, 0.38f), new Vector3(0f, 0.19f, 0f), seed % 2 == 0 ? cream : teal, 0.05f);
            Part(plant, "Erde", MeshFactory.Box(new Vector3(0.31f, 0.04f, 0.31f), 0.01f), darkWood, new Vector3(0f, 0.375f, 0f));
            for (int i = 0; i < 13; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 137f + seed * 20f, 0f) * Quaternion.Euler(12f + (i + seed) % 5 * 11f, 0f, 0f);
                float length = 0.4f + (i * seed) % 4 * 0.06f;
                Part(plant, "Blatt", MeshFactory.Diamond(new Vector3(0.09f, length, 0.012f)), i % 4 == 0 ? hedgeLeaf : leaf, new Vector3(0f, 0.39f, 0f) + rotation * Vector3.up * length * 0.9f).transform.localRotation = rotation;
            }
        }

        static Material hedgeLeaf => Palette.Lit("Hecke", Palette.Hex("5F7F45"), 0f);

        /// <summary>Fünf Rahmen an der Rückwand. Leer, bis der Einsatz geschafft ist.</summary>
        static void Memories(Transform root)
        {
            var wallRoot = Empty(root, "Erinnerungswand", new Vector3(0f, 2.35f, BackWall + 0.03f));
            var memory = wallRoot.gameObject.AddComponent<MemoryWall>();
            memory.ranks = new[] { wood, gunLight, brass };
            string[] scenes = { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene };
            memory.places = scenes.Select((scene, i) =>
            {
                var place = Empty(wallRoot, "Rahmen " + Pictures[i], new Vector3(-2.7f + i * 1.35f, 0f, 0f));
                Part(place, "Rücken", MeshFactory.Box(new Vector3(1.12f, 0.68f, 0.02f), 0.004f), navy, Vector3.zero);
                var frame = new[] { (new Vector3(1.2f, 0.05f, 0.05f), new Vector3(0f, 0.34f, 0.01f)), (new Vector3(1.2f, 0.05f, 0.05f), new Vector3(0f, -0.34f, 0.01f)), (new Vector3(0.05f, 0.64f, 0.05f), new Vector3(-0.575f, 0f, 0.01f)), (new Vector3(0.05f, 0.64f, 0.05f), new Vector3(0.575f, 0f, 0.01f)) }
                    .Select(b => Part(place, "Leiste", MeshFactory.Box(b.Item1, 0.01f), darkWood, b.Item2).GetComponent<Renderer>()).ToArray();
                var photo = Empty(place, "Foto");
                photo.localEulerAngles = new Vector3(0f, 180f, 0f);
                Quad(photo, Pictures[i], new Vector3(0f, 0f, -0.014f), new Vector2(1.08f, 0.6075f));
                return new MemoryWall.Place { scene = scene, photo = photo.gameObject, frame = frame };
            }).ToArray();
        }

        /// <summary>Pult mit großem Taster und Stoppuhr an der Startlinie.</summary>
        static void Buzzer(Transform root, Vector3 at, TargetGroup[] groups)
        {
            var desk = Empty(root, "Parcours", at);
            desk.localEulerAngles = new Vector3(0f, 180f, 0f);
            Solid(desk, "Fuß", new Vector3(0.42f, 0.05f, 0.42f), new Vector3(0f, 0.025f, 0f), darkWood, 0.015f);
            Solid(desk, "Säule", new Vector3(0.12f, 0.95f, 0.12f), new Vector3(0f, 0.5f, 0f), teal, 0.02f);
            var top = Empty(desk, "Pult", new Vector3(0f, 1.02f, 0f));
            top.localEulerAngles = new Vector3(24f, 0f, 0f);
            Solid(top, "Platte", new Vector3(0.44f, 0.06f, 0.32f), Vector3.zero, navy, 0.015f);
            Part(top, "Kragen", MeshFactory.Cylinder(20, 0.075f, 0.07f, 0.03f), brass, new Vector3(-0.09f, 0.04f, 0f));
            var dark = Palette.Lit("Taster aus", Palette.Hex("B8492C"), 0.35f);
            var lamp = Part(top, "Taster", MeshFactory.Cylinder(20, 0.06f, 0.05f, 0.045f), dark, new Vector3(-0.09f, 0.07f, 0f));
            Part(top, "Zifferblatt", MeshFactory.Cylinder(20, 0.06f, 0.06f, 0.02f), cream, new Vector3(0.11f, 0.04f, 0f));
            Part(top, "Rand", MeshFactory.Cylinder(20, 0.068f, 0.068f, 0.014f), brass, new Vector3(0.11f, 0.036f, 0f));
            Part(top, "Zeiger", MeshFactory.Box(new Vector3(0.008f, 0.004f, 0.045f), 0.001f), black, new Vector3(0.11f, 0.052f, 0.018f));
            var course = desk.gameObject.AddComponent<Course>();
            course.groups = groups;
            course.lamp = lamp.GetComponent<Renderer>();
            course.on = Palette.Glow("Taster an", Palette.Amber, 2.2f);
            course.off = dark;
        }
    }
}
