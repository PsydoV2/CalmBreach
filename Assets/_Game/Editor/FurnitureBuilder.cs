using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Möbel, Lampen und die Plätze von Gegnern und Geiseln. Die Vorderseite jedes Möbels zeigt ohne Drehung nach Norden (+Z).</summary>
    public static partial class RangeBuilder
    {
        const float South = 180f, East = 90f, West = -90f;

        static void Furnish(Transform root, Transform lights)
        {
            // Diele
            Rug(root, 0f, 2.9f, 1.3f, 3.8f, 0f, coral, amber);
            CoatRack(root, -1.53f, 0.95f, East);
            Bench(root, -1.3f, 4.1f, East);
            Cabinet(root, "Kommode", 1.32f, 3.7f, West, new Vector3(1.2f, 0.85f, 0.36f), teal, 3, 2);
            Vase(root, new Vector3(1.32f, 0.88f, 3.35f), 1);
            Vase(root, new Vector3(1.32f, 0.88f, 4.05f), 2);
            TippedTable(root, 0.55f, 5.2f, South);
            Picture(root, new Vector3(-1.53f, 1.6f, 5.9f), East, 0.7f, 0.9f, teal);
            Pendant(root, lights, 0f, 2.6f, 5.5f, 9f);
            Pendant(root, lights, 0f, 6.1f, 5.5f, 9f);

            // Wohnzimmer
            Rug(root, -4.7f, 4.4f, 3.4f, 2.5f, 0f, teal, cream);
            Sofa(root, -4.4f, 2.75f, 0f, 2.2f, leather);
            Sofa(root, -6.35f, 4.5f, East, 0.95f, teal);
            CoffeeTable(root, -4.5f, 4.45f);
            Cabinet(root, "Lowboard", -3.4f, 7.3f, South, new Vector3(1.9f, 0.5f, 0.42f), wood, 4, 1);
            Television(root, -3.4f, 0.5f, 7.36f, South);
            Shelf(root, -6.6f, 0.36f, 0f, 1.8f, 2.1f, 5, 1);
            Shelf(root, -2.95f, 4.85f, East, 1.6f, 1.2f, 3, 2);
            Plant(root, -7.45f, 7f, 1.2f);
            Plant(root, -2.1f, 0.55f, 0.95f);
            Picture(root, new Vector3(-1.68f, 1.65f, 5.6f), West, 1.1f, 0.75f, coral);
            Pendant(root, lights, -4.7f, 4.3f, 7f, 15f);
            FloorLamp(root, lights, -7.4f, 0.9f);

            // Küche
            Kitchen(root);
            Pendant(root, lights, 4.9f, 2.3f, 6.5f, 13f);
            Clock(root, new Vector3(1.69f, 2f, 3.2f), East);

            // Esszimmer
            Rug(root, 5.4f, 5.95f, 3.2f, 2.1f, 0f, peach, teal);
            DiningTable(root, 5.4f, 5.95f);
            Cabinet(root, "Geschirrschrank", 3.3f, 7.3f, South, new Vector3(1.3f, 0.9f, 0.42f), darkWood, 3, 1);
            Shelf(root, 3.3f, 7.36f, South, 1.3f, 0.95f, 2, 3, 0.95f);
            Plant(root, 7.5f, 7.1f, 1.15f);
            Picture(root, new Vector3(1.69f, 1.6f, 4.65f), East, 0.6f, 0.8f, amber);
            Pendant(root, lights, 5.4f, 5.9f, 6.5f, 13f);

            // Flur
            Rug(root, -4f, 8.5f, 5f, 0.95f, 0f, coral, cream);
            Rug(root, 4f, 8.5f, 5f, 0.95f, 0f, coral, cream);
            Cabinet(root, "Kommode", 2.6f, 9.14f, South, new Vector3(1f, 0.85f, 0.34f), wood, 2, 2);
            Vase(root, new Vector3(2.35f, 0.88f, 9.14f), 0);
            Vase(root, new Vector3(2.8f, 0.88f, 9.14f), 3);
            Cabinet(root, "Kommode", -3f, 9.14f, South, new Vector3(1f, 0.85f, 0.34f), teal, 2, 2);
            Vase(root, new Vector3(-3.1f, 0.88f, 9.14f), 2);
            for (int i = 0; i < 4; i++) Picture(root, new Vector3(-3.4f + i * 2.1f + (i > 1 ? 1.2f : 0f), 1.65f, 7.69f), 0f, 0.55f, 0.7f, new[] { teal, amber, coral, navy }[i]);
            foreach (float x in new[] { -5.2f, 0f, 5.2f }) Pendant(root, lights, x, 8.5f, 5f, 8f);

            // Schlafzimmer
            Rug(root, -5.2f, 10.9f, 2.6f, 1.7f, 0f, amber, coral);
            Bed(root, -6.75f, 12.75f);
            Cabinet(root, "Nachttisch", -5.55f, 13.62f, South, new Vector3(0.45f, 0.5f, 0.4f), wood, 1, 2);
            TableLamp(root, new Vector3(-5.55f, 0.5f, 13.62f));
            Cabinet(root, "Schrank", -2.8f, 12.75f, West, new Vector3(1.7f, 2.1f, 0.58f), wood, 3, 1);
            Cabinet(root, "Truhe", -4.05f, 11.5f, South, new Vector3(1.4f, 1.15f, 0.45f), darkWood, 3, 4);
            Plant(root, -7.5f, 9.95f, 0.95f);
            Picture(root, new Vector3(-6.75f, 1.75f, 13.83f), South, 1.2f, 0.7f, teal);
            Pendant(root, lights, -5.2f, 11.4f, 6.5f, 11f);

            Bathroom(root);
            Pendant(root, lights, -0.7f, 11.6f, 5.5f, 10f);

            // Büro
            Rug(root, 5.3f, 11.7f, 3f, 2.2f, 0f, navy, amber);
            Desk(root, 5.5f, 12.1f);
            Cabinet(root, "Aktenschrank", 2.95f, 11.3f, South, new Vector3(1.3f, 1.25f, 0.45f), gunLight, 3, 4, true);
            Shelf(root, 2.55f, 13.66f, South, 1.5f, 2.1f, 5, 4);
            Shelf(root, 1.24f, 12.6f, East, 1.6f, 2.1f, 5, 5);
            Plant(root, 7.5f, 9.95f, 1.1f);
            Picture(root, new Vector3(7.83f, 1.7f, 10.35f), West, 0.7f, 0.5f, amber);
            for (int i = 0; i < 3; i++) Crate(root, new Vector3(1.55f + i % 2 * 0.55f, i == 2 ? 0.45f : 0f, 9.95f), i == 2 ? 0.38f : 0.45f, 5f + i * 11f);
            Pendant(root, lights, 4.6f, 11.6f, 7f, 14f);
        }

        // --- Plätze ------------------------------------------------------------------

        static Transform Place(Transform parent, string name, float x, float z, float yaw = 0f)
        {
            var place = Empty(parent, name, new Vector3(x, 0f, z));
            place.localEulerAngles = new Vector3(0f, yaw, 0f);
            return place;
        }

        /// <summary>
        /// Ein Gegner mit seinen Plätzen. places: x, z, Blickrichtung. covers und patrol: x, z.
        /// Alles gilt im Koordinatensystem von frame, also der Etage oder des Zimmers.
        /// </summary>
        static Enemy Post(Transform frame, string room, Enemy prefab, (float x, float z, float yaw)[] places, (float x, float z)[] covers, params (float x, float z)[] patrol)
        {
            var root = Empty(frame, "Posten " + room);
            var enemy = (Enemy)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = "Gegner " + room;
            enemy.places = places.Select(p => Place(root, "Platz", p.x, p.z, p.yaw)).ToArray();
            enemy.covers = covers.Select(c => Place(root, "Deckung", c.x, c.z)).ToArray();
            enemy.patrol = patrol.Select(p => Place(root, "Runde", p.x, p.z)).ToArray();
            enemy.transform.SetPositionAndRotation(enemy.places[0].position, enemy.places[0].rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);
            return enemy;
        }

        static Enemy[] PlaceEnemies(Transform posts, Enemy rifle, Enemy pistol)
        {
            var all = new List<Enemy>();
            void Post(string room, Enemy prefab, (float x, float z, float yaw)[] places, (float x, float z)[] covers, params (float x, float z)[] patrol) =>
                all.Add(RangeBuilder.Post(posts, room, prefab, places, covers, patrol));

            Post("Diele", pistol, new[] { (0.5f, 6.5f, 200f), (-0.8f, 6.2f, 150f), (0.7f, 6.9f, 270f) }, new[] { (0.55f, 5.85f) });
            Post("Wohnzimmer 1", rifle, new[] { (-6f, 6.2f, 130f), (-7.2f, 2.6f, 60f), (-5.2f, 6.3f, 200f) }, new[] { (-3.6f, 4.9f), (-7.3f, 4.5f), (-3.55f, 5.4f) });
            Post("Wohnzimmer 2", pistol, new[] { (-2.4f, 6.2f, 270f) }, new[] { (-3.55f, 4.5f), (-7.3f, 4.9f) }, (-2.4f, 6.3f), (-5.4f, 6.5f), (-6f, 6f));
            Post("Küche", pistol, new[] { (6.8f, 1.6f, 300f), (6.5f, 3f, 220f), (3.4f, 3.3f, 20f) }, new[] { (6.15f, 2.5f), (6.15f, 2.1f) });
            Post("Esszimmer", Prefab<Enemy>("Gegner Schild"), new[] { (7.3f, 5f, 320f), (7.2f, 6.9f, 230f), (3f, 4.7f, 60f) }, new (float, float)[0]);
            Post("Flur", rifle, new[] { (6f, 8.5f, 270f), (-6.6f, 8.5f, 90f) }, new (float, float)[0], (6.4f, 8.5f), (-6.8f, 8.5f));
            Post("Schlafzimmer 1", pistol, new[] { (-7.1f, 10.7f, 120f), (-3.2f, 10.4f, 270f) }, new[] { (-4.3f, 12.1f) });
            Post("Schlafzimmer 2", rifle, new[] { (-3.6f, 12.4f, 200f), (-5f, 12.2f, 160f) }, new[] { (-3.85f, 12.1f) });
            Post("Büro 1", rifle, new[] { (2.4f, 12.4f, 150f), (3.1f, 12.9f, 170f) }, new[] { (2.75f, 11.95f), (3.15f, 11.95f) });
            Post("Büro 2", pistol, new[] { (7f, 11.1f, 230f), (6.6f, 10.4f, 260f), (5.5f, 13.1f, 190f) }, new[] { (5.6f, 13f) });
            return all.ToArray();
        }

        static Hostage PlaceHostage(Hostage prefab, float x, float z, float yaw)
        {
            var hostage = (Hostage)PrefabUtility.InstantiatePrefab(prefab);
            hostage.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(hostage.transform);
            return hostage;
        }

        // --- Möbel ---------------------------------------------------------------------

        static Transform Furniture(Transform parent, string name, float x, float z, float turn, float y = 0f)
        {
            var root = Empty(parent, name, new Vector3(x, y, z));
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            Fracture.Mark(root);
            return root;
        }

        /// <summary>Festes Holzteil. Bis 40 cm Dicke gehen Kugeln hindurch.</summary>
        static GameObject Timber(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.015f, Vector3 euler = default)
        {
            var part = Solid(parent, name, size, position, material, chamfer, euler);
            part.AddComponent<Surface>().kind = SurfaceKind.Holz;
            if (Mathf.Min(size.x, size.z) <= 0.15f || size.y <= 0.15f) part.AddComponent<Penetrable>();
            return part;
        }

        /// <summary>Polster und Stoff: klingt weich und dämpft.</summary>
        static GameObject Cushion(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.05f, Vector3 euler = default)
        {
            var part = Solid(parent, name, size, position, material, chamfer, euler);
            part.AddComponent<Surface>().kind = SurfaceKind.Teppich;
            return part;
        }

        static void Block(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer, float turn) => Block(parent, name, size, position, material, chamfer, new Vector3(0f, turn, 0f));

        /// <summary>Korpus mit Türen oder Schubladen an der Vorderseite: Kommode, Schrank, Küchenzeile, Aktenschrank.</summary>
        static Transform Cabinet(Transform parent, string name, float x, float z, float turn, Vector3 size, Material material, int columns, int rows, bool metal = false)
        {
            var root = Furniture(parent, name, x, z, turn);
            var body = Solid(root, "Korpus", size - Vector3.up * 0.06f, new Vector3(0f, size.y * 0.5f + 0.0f, 0f), material, 0.012f);
            body.AddComponent<Surface>().kind = metal ? SurfaceKind.Metall : SurfaceKind.Holz;
            Block(root, "Platte", new Vector3(size.x + 0.05f, 0.035f, size.z + 0.03f), new Vector3(0f, size.y - 0.015f, 0.005f), metal ? material : material == wood ? darkWood : wood, 0.01f);
            Block(root, "Sockel", new Vector3(size.x - 0.08f, 0.06f, size.z - 0.06f), new Vector3(0f, 0.03f, 0f), black, 0.005f);
            float w = (size.x - 0.04f) / columns, h = (size.y - 0.12f) / rows;
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    var at = new Vector3(-size.x * 0.5f + 0.02f + (c + 0.5f) * w, 0.07f + (r + 0.5f) * h, size.z * 0.5f + 0.008f);
                    Block(root, "Front", new Vector3(w - 0.018f, h - 0.018f, 0.022f), at, material, 0.008f);
                    bool drawer = w > h;
                    var pull = drawer ? new Vector3(Mathf.Min(0.16f, w * 0.5f), 0.018f, 0.025f) : new Vector3(0.018f, Mathf.Min(0.2f, h * 0.4f), 0.025f);
                    Block(root, "Griff", pull, at + new Vector3(drawer ? 0f : (c % 2 == 0 ? 1f : -1f) * (w * 0.5f - 0.06f), drawer ? h * 0.2f : 0f, 0.022f), brass, 0.005f);
                }
            return root;
        }

        /// <summary>Offenes Regal mit Büchern und zerbrechlicher Deko.</summary>
        static void Shelf(Transform parent, float x, float z, float turn, float width, float height, int boards, int seed, float y = 0f)
        {
            const float depth = 0.32f;
            var root = Furniture(parent, "Regal", x, z, turn, y);
            foreach (int side in new[] { -1, 1 }) Timber(root, "Wange", new Vector3(0.04f, height, depth), new Vector3(side * (width * 0.5f - 0.02f), height * 0.5f, 0f), darkWood);
            Timber(root, "Rückwand", new Vector3(width - 0.06f, height - 0.02f, 0.02f), new Vector3(0f, height * 0.5f, -depth * 0.5f + 0.01f), wood, 0.004f);
            var random = new System.Random(seed);
            var covers = new[] { teal, coral, navy, amber, linen, leather, sage, roofTile };
            float gap = (height - 0.04f) / (boards - 1);
            for (int b = 0; b < boards; b++)
            {
                float level = 0.02f + b * gap;
                Timber(root, "Brett", new Vector3(width - 0.08f, 0.035f, depth - 0.02f), new Vector3(0f, level, 0f), darkWood, 0.008f);
                if (b == boards - 1 && height > 1.5f) continue;
                float at = -width * 0.5f + 0.08f;
                float room = b == boards - 1 ? 0.3f : gap;
                while (at < width * 0.5f - 0.12f)
                {
                    if (random.Next(7) == 0)
                    {
                        Vase(root, new Vector3(at + 0.1f, level + 0.018f, 0.02f), random.Next(4));
                        at += 0.24f;
                        continue;
                    }
                    if (random.Next(9) == 0) { at += 0.14f; continue; }
                    float thick = 0.025f + (float)random.NextDouble() * 0.035f, tall = Mathf.Min(room - 0.07f, 0.19f + (float)random.NextDouble() * 0.1f);
                    Block(root, "Buch", new Vector3(thick, tall, 0.19f), new Vector3(at + thick * 0.5f, level + 0.018f + tall * 0.5f, 0f), covers[random.Next(covers.Length)], 0.005f);
                    at += thick + 0.003f;
                }
            }
        }

        static void Rug(Transform parent, float x, float z, float width, float depth, float turn, Material material, Material accent)
        {
            var rug = Furniture(parent, "Teppich", x, z, turn);
            Solid(rug, "Fläche", new Vector3(width, 0.024f, depth), new Vector3(0f, 0.008f, 0f), material, 0.006f).AddComponent<Surface>().kind = SurfaceKind.Teppich;
            foreach (int side in new[] { -1, 1 })
            {
                Block(rug, "Streifen", new Vector3(width - 0.3f, 0.005f, 0.07f), new Vector3(0f, 0.021f, side * (depth * 0.5f - 0.14f)), accent, 0.002f);
                Block(rug, "Streifen", new Vector3(0.07f, 0.005f, depth - 0.3f), new Vector3(side * (width * 0.5f - 0.14f), 0.021f, 0f), accent, 0.002f);
            }
            bool wide = width > depth;
            int count = Mathf.FloorToInt((Mathf.Max(width, depth) - 0.8f) / 0.55f);
            for (int i = 0; i < count; i++)
            {
                float at = (i - (count - 1) * 0.5f) * 0.55f;
                Block(rug, "Raute", new Vector3(0.24f, 0.005f, 0.24f), new Vector3(wide ? at : 0f, 0.021f, wide ? 0f : at), accent, 0.002f, 45f);
            }
        }

        static void Sofa(Transform parent, float x, float z, float turn, float width, Material fabric)
        {
            var sofa = Furniture(parent, "Sofa", x, z, turn);
            Cushion(sofa, "Sitz", new Vector3(width, 0.3f, 0.82f), new Vector3(0f, 0.27f, 0.02f), fabric);
            Cushion(sofa, "Lehne", new Vector3(width, 0.72f, 0.24f), new Vector3(0f, 0.72f, -0.34f), fabric, 0.07f, new Vector3(-6f, 0f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Cushion(sofa, "Armlehne", new Vector3(0.2f, 0.5f, 0.86f), new Vector3(side * (width * 0.5f + 0.02f), 0.4f, 0.02f), fabric, 0.06f);
                foreach (int end in new[] { -1, 1 }) Part(sofa, "Fuß", MeshFactory.Cylinder(6, 0.022f, 0.035f, 0.14f), darkWood, new Vector3(side * (width * 0.5f - 0.05f), 0.07f, end * 0.32f));
            }
            int seats = width > 1.5f ? 2 : 1;
            for (int i = 0; i < seats; i++)
            {
                float seat = (width - 0.22f) / seats, at = (i - (seats - 1) * 0.5f) * seat;
                Block(sofa, "Polster", new Vector3(seat - 0.02f, 0.13f, 0.66f), new Vector3(at, 0.46f, 0.08f), fabric, 0.045f);
                Block(sofa, "Kissen", new Vector3(0.42f, 0.36f, 0.12f), new Vector3(at + (i == 0 ? -0.12f : 0.16f), 0.68f, -0.14f), i == 0 ? amber : peach, 0.05f, new Vector3(-18f, 0f, i == 0 ? 9f : -7f));
            }
        }

        static void CoffeeTable(Transform parent, float x, float z)
        {
            var table = Furniture(parent, "Couchtisch", x, z, 0f);
            Timber(table, "Platte", new Vector3(1.15f, 0.05f, 0.62f), new Vector3(0f, 0.4f, 0f), wood);
            Block(table, "Ablage", new Vector3(1f, 0.03f, 0.5f), new Vector3(0f, 0.16f, 0f), wood);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(table, "Bein", new Vector3(0.05f, 0.38f, 0.05f), new Vector3(a * 0.5f, 0.19f, b * 0.25f), darkWood);
            Block(table, "Magazin", new Vector3(0.21f, 0.012f, 0.28f), new Vector3(-0.3f, 0.431f, 0.05f), coral, 0.003f, 14f);
            Block(table, "Magazin", new Vector3(0.21f, 0.012f, 0.28f), new Vector3(-0.27f, 0.443f, 0.03f), linen, 0.003f, -8f);
            Vase(table, new Vector3(0.3f, 0.425f, -0.05f), 1);
            Part(table, "Becher", MeshFactory.Cylinder(10, 0.035f, 0.042f, 0.1f), amber, new Vector3(0.05f, 0.475f, 0.14f));
        }

        /// <summary>Umgekippter Esstisch als Barrikade. Die Platte steht vorn.</summary>
        static void TippedTable(Transform parent, float x, float z, float turn)
        {
            var table = Furniture(parent, "Umgekippter Tisch", x, z, turn);
            Timber(table, "Platte", new Vector3(1.7f, 1.15f, 0.07f), new Vector3(0f, 0.575f, 0.05f), wood);
            for (int i = 0; i < 4; i++) Block(table, "Brettfuge", new Vector3(1.68f, 0.01f, 0.004f), new Vector3(0f, 0.23f + i * 0.23f, 0.086f), darkWood, 0.001f);
            foreach (int a in new[] { -1, 1 })
                foreach (float y in new[] { 0.1f, 1.02f }) Block(table, "Bein", new Vector3(0.07f, 0.07f, 0.62f), new Vector3(a * 0.76f, y, -0.3f), darkWood);
        }

        static void Television(Transform parent, float x, float y, float z, float turn)
        {
            var set = Furniture(parent, "Fernseher", x, z, turn, y);
            Solid(set, "Bildschirm", new Vector3(1.3f, 0.76f, 0.05f), new Vector3(0f, 0.5f, 0f), black, 0.012f).AddComponent<Surface>();
            Block(set, "Scheibe", new Vector3(1.24f, 0.7f, 0.006f), new Vector3(0f, 0.5f, 0.027f), glass, 0.002f);
            Block(set, "Fuß", new Vector3(0.4f, 0.03f, 0.2f), new Vector3(0f, 0.015f, 0f), black);
            Block(set, "Hals", new Vector3(0.06f, 0.14f, 0.03f), new Vector3(0f, 0.08f, -0.02f), black);
        }

        static void Plant(Transform parent, float x, float z, float size)
        {
            var plant = Furniture(parent, "Pflanze", x, z, x * 40f);
            plant.localScale = Vector3.one * size;
            Solid(plant, "Topf", new Vector3(0.4f, 0.38f, 0.4f), new Vector3(0f, 0.19f, 0f), coral, 0.05f);
            Part(plant, "Erde", MeshFactory.Box(new Vector3(0.32f, 0.04f, 0.32f), 0.01f), darkWood, new Vector3(0f, 0.375f, 0f));
            for (int i = 0; i < 13; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(12f + i % 5 * 11f, 0f, 0f);
                var frond = Part(plant, "Blatt", MeshFactory.Diamond(new Vector3(0.085f, 0.5f, 0.012f)), i % 3 == 0 ? leaf : hedge, new Vector3(0f, 0.38f, 0f) + rotation * Vector3.up * 0.46f);
                frond.transform.localRotation = rotation;
            }
        }

        static void Picture(Transform parent, Vector3 position, float turn, float width, float height, Material motif)
        {
            var picture = Furniture(parent, "Bild", position.x, position.z, turn, position.y);
            Block(picture, "Rahmen", new Vector3(width, height, 0.035f), Vector3.zero, darkWood, 0.008f);
            Block(picture, "Papier", new Vector3(width - 0.09f, height - 0.09f, 0.01f), new Vector3(0f, 0f, 0.017f), linen, 0.002f);
            Part(picture, "Sonne", MeshFactory.Cylinder(12, height * 0.13f, height * 0.13f, 0.008f), amber, new Vector3(width * 0.16f, height * 0.16f, 0.022f), new Vector3(90f, 0f, 0f));
            Block(picture, "Berg", new Vector3(width - 0.12f, height * 0.26f, 0.006f), new Vector3(0f, -height * 0.23f, 0.022f), motif, 0.002f);
            Block(picture, "Hügel", new Vector3(width * 0.5f, height * 0.16f, 0.006f), new Vector3(-width * 0.12f, -height * 0.08f, 0.021f), sage, 0.002f, new Vector3(0f, 0f, 14f));
        }

        static void Clock(Transform parent, Vector3 position, float turn)
        {
            var clock = Furniture(parent, "Uhr", position.x, position.z, turn, position.y);
            Part(clock, "Gehäuse", MeshFactory.Cylinder(16, 0.17f, 0.17f, 0.04f), teal, Vector3.zero, new Vector3(90f, 0f, 0f));
            Part(clock, "Blatt", MeshFactory.Cylinder(16, 0.145f, 0.145f, 0.01f), linen, new Vector3(0f, 0f, 0.02f), new Vector3(90f, 0f, 0f));
            Block(clock, "Zeiger", new Vector3(0.012f, 0.11f, 0.006f), new Vector3(0.02f, 0.045f, 0.028f), black, 0.001f, new Vector3(0f, 0f, -25f));
            Block(clock, "Zeiger", new Vector3(0.014f, 0.08f, 0.006f), new Vector3(-0.03f, 0.01f, 0.028f), black, 0.001f, new Vector3(0f, 0f, 70f));
        }

        static void CoatRack(Transform parent, float x, float z, float turn)
        {
            var rack = Furniture(parent, "Garderobe", x, z, turn);
            Block(rack, "Leiste", new Vector3(1.1f, 0.13f, 0.03f), new Vector3(0f, 1.72f, 0f), wood);
            var coats = new[] { navy, coral, null, leather };
            for (int i = 0; i < 4; i++)
            {
                float at = -0.42f + i * 0.28f;
                Block(rack, "Haken", new Vector3(0.02f, 0.05f, 0.09f), new Vector3(at, 1.7f, 0.05f), brass);
                if (coats[i] == null) continue;
                Block(rack, "Mantel", new Vector3(0.26f, 0.82f, 0.11f), new Vector3(at, 1.28f, 0.08f), coats[i], 0.05f);
                Block(rack, "Kragen", new Vector3(0.14f, 0.07f, 0.12f), new Vector3(at, 1.68f, 0.08f), coats[i], 0.03f);
            }
        }

        static void Bench(Transform parent, float x, float z, float turn)
        {
            var bench = Furniture(parent, "Schuhbank", x, z, turn);
            Timber(bench, "Sitz", new Vector3(1.1f, 0.05f, 0.34f), new Vector3(0f, 0.44f, 0f), wood);
            Block(bench, "Ablage", new Vector3(1f, 0.03f, 0.3f), new Vector3(0f, 0.13f, 0f), wood);
            foreach (int side in new[] { -1, 1 }) Block(bench, "Wange", new Vector3(0.05f, 0.44f, 0.32f), new Vector3(side * 0.5f, 0.22f, 0f), darkWood);
            for (int i = 0; i < 6; i++) Block(bench, "Schuh", new Vector3(0.09f, 0.08f, 0.24f), new Vector3(-0.38f + i * 0.13f + i / 2 * 0.05f, 0.19f, 0f), i / 2 == 1 ? coral : leather, 0.03f);
        }

        static void Pendant(Transform parent, Transform lights, float x, float z, float range, float intensity)
        {
            var pendant = Furniture(parent, "Hängelampe", x, z, 0f, RoomHeight);
            Part(pendant, "Kabel", MeshFactory.Cylinder(6, 0.008f, 0.008f, 0.3f), black, Vector3.down * 0.15f);
            Part(pendant, "Schirm", MeshFactory.Cylinder(10, 0.24f, 0.09f, 0.17f), teal, Vector3.down * 0.37f);
            Part(pendant, "Rand", MeshFactory.Cylinder(10, 0.25f, 0.25f, 0.016f), brass, Vector3.down * 0.455f);
            Part(pendant, "Leuchtmittel", MeshFactory.Ball(0.07f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), Vector3.down * 0.45f);
            foreach (var visual in pendant.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Lamp(lights, pendant.position + Vector3.down * 0.42f, range, intensity);
        }

        static void Glimmer(Transform lights, Vector3 position, float range, float intensity, string name = "Schein")
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(lights);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = Palette.Lamp;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static void FloorLamp(Transform parent, Transform lights, float x, float z)
        {
            var lamp = Furniture(parent, "Stehlampe", x, z, 0f);
            Part(lamp, "Fuß", MeshFactory.Cylinder(10, 0.16f, 0.13f, 0.04f), black, Vector3.up * 0.02f);
            Part(lamp, "Stange", MeshFactory.Cylinder(6, 0.014f, 0.014f, 1.45f), brass, Vector3.up * 0.75f);
            Part(lamp, "Schirm", MeshFactory.Cylinder(10, 0.22f, 0.15f, 0.28f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), Vector3.up * 1.55f);
            Glimmer(lights, lamp.position + new Vector3(0.1f, 1.5f, 0.1f), 3.5f, 2.2f);
        }

        static void TableLamp(Transform parent, Vector3 position)
        {
            var lamp = Empty(parent, "Nachttischlampe", position);
            Fracture.Mark(lamp);
            Part(lamp, "Fuß", MeshFactory.Cylinder(8, 0.07f, 0.05f, 0.14f), teal, Vector3.up * 0.07f);
            Part(lamp, "Schirm", MeshFactory.Cylinder(8, 0.13f, 0.08f, 0.16f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), Vector3.up * 0.23f);
        }

        static void Kitchen(Transform root)
        {
            var line = Furniture(root, "Küchenzeile", 5.55f, 0.47f, 0f);
            Cabinet(line, "Unterschränke", 0f, 0f, 0f, new Vector3(4.4f, 0.9f, 0.6f), teal, 7, 1);
            Block(line, "Arbeitsplatte", new Vector3(4.46f, 0.04f, 0.65f), new Vector3(0f, 0.915f, 0.01f), linen, 0.01f);
            Block(line, "Spüle", new Vector3(0.6f, 0.02f, 0.42f), new Vector3(-0.15f, 0.932f, 0f), gunLight, 0.006f);
            Block(line, "Becken", new Vector3(0.5f, 0.012f, 0.33f), new Vector3(-0.15f, 0.94f, 0f), gun, 0.004f);
            Part(line, "Hahn", MeshFactory.Cylinder(6, 0.014f, 0.014f, 0.24f), brass, new Vector3(-0.15f, 1.05f, -0.2f));
            Block(line, "Auslauf", new Vector3(0.022f, 0.022f, 0.16f), new Vector3(-0.15f, 1.17f, -0.13f), brass);
            Block(line, "Herd", new Vector3(0.58f, 0.012f, 0.5f), new Vector3(1.25f, 0.94f, 0.01f), black, 0.004f);
            for (int i = 0; i < 4; i++) Part(line, "Platte", MeshFactory.Cylinder(12, 0.08f, 0.08f, 0.006f), gunLight, new Vector3(1.11f + i % 2 * 0.28f, 0.948f, -0.12f + i / 2 * 0.25f));
            Part(line, "Topf", MeshFactory.Cylinder(12, 0.1f, 0.1f, 0.13f), coral, new Vector3(1.39f, 1.01f, -0.12f));
            Part(line, "Deckel", MeshFactory.Cylinder(12, 0.105f, 0.03f, 0.03f), coral, new Vector3(1.39f, 1.09f, -0.12f));
            for (int i = 0; i < 3; i++) Vase(line, new Vector3(-1.9f + i * 0.24f, 0.935f, -0.1f), i);
            Block(line, "Messerblock", new Vector3(0.1f, 0.2f, 0.13f), new Vector3(0.6f, 1.03f, -0.15f), wood, 0.01f, new Vector3(-14f, 0f, 0f));
            Cabinet(root, "Hängeschrank", 3.75f, 0.33f, 0f, new Vector3(0.9f, 0.7f, 0.32f), teal, 2, 1).localPosition += Vector3.up * 1.55f;

            // Kühlschrank
            var fridge = Furniture(root, "Kühlschrank", 7.5f, 3.4f, West);
            Solid(fridge, "Korpus", new Vector3(0.72f, 1.85f, 0.66f), new Vector3(0f, 0.93f, 0f), linen, 0.04f).AddComponent<Surface>();
            Block(fridge, "Tür unten", new Vector3(0.68f, 1.1f, 0.03f), new Vector3(0f, 0.6f, 0.335f), linen, 0.015f);
            Block(fridge, "Tür oben", new Vector3(0.68f, 0.62f, 0.03f), new Vector3(0f, 1.49f, 0.335f), linen, 0.015f);
            foreach (float y in new[] { 0.95f, 1.35f }) Block(fridge, "Griff", new Vector3(0.022f, 0.26f, 0.03f), new Vector3(-0.27f, y, 0.365f), brass);
            for (int i = 0; i < 4; i++) Block(fridge, "Zettel", new Vector3(0.09f, 0.11f, 0.004f), new Vector3(0.02f + i % 2 * 0.14f, 1.4f + i / 2 * 0.17f, 0.352f), new[] { amber, peach, sage, coral }[i], 0.001f, new Vector3(0f, 0f, i * 7f - 10f));

            // Kochinsel, groß genug zum Hocken dahinter
            var island = Cabinet(root, "Kochinsel", 4.9f, 2.35f, 0f, new Vector3(1.9f, 1.12f, 0.75f), sage, 4, 2);
            Block(island, "Holzplatte", new Vector3(2.04f, 0.05f, 0.88f), new Vector3(0f, 1.13f, 0f), wood, 0.012f);
            Block(island, "Brett", new Vector3(0.4f, 0.025f, 0.26f), new Vector3(-0.5f, 1.167f, 0.05f), darkWood, 0.008f, 12f);
            Part(island, "Brot", MeshFactory.Ball(0.1f), rawWood, new Vector3(-0.5f, 1.22f, 0.05f)).transform.localScale = new Vector3(1.4f, 0.7f, 0.9f);
            Part(island, "Schale", MeshFactory.Cylinder(12, 0.09f, 0.17f, 0.08f), linen, new Vector3(0.45f, 1.195f, 0f));
            for (int i = 0; i < 4; i++) Part(island, "Orange", MeshFactory.Ball(0.05f), i == 3 ? leaf : amber, new Vector3(0.4f + i % 2 * 0.1f, 1.25f, -0.04f + i / 2 * 0.09f));
        }

        static void DiningTable(Transform parent, float x, float z)
        {
            var table = Furniture(parent, "Esstisch", x, z, 0f);
            Timber(table, "Platte", new Vector3(2f, 0.055f, 0.95f), new Vector3(0f, 0.75f, 0f), wood);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Timber(table, "Bein", new Vector3(0.08f, 0.72f, 0.08f), new Vector3(a * 0.9f, 0.36f, b * 0.38f), darkWood);
            Block(table, "Läufer", new Vector3(1.5f, 0.008f, 0.3f), new Vector3(0f, 0.782f, 0f), coral, 0.002f);
            Vase(table, new Vector3(0f, 0.79f, 0f), 1);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 })
                {
                    Part(table, "Teller", MeshFactory.Cylinder(14, 0.08f, 0.13f, 0.018f), linen, new Vector3(a * 0.48f, 0.79f, b * 0.31f));
                    Vase(table, new Vector3(a * 0.48f + 0.21f, 0.779f, b * 0.24f), 2);
                    Chair(parent, x + a * 0.48f, z + b * (0.66f + (a > 0 ? 0.12f : 0f)), b > 0 ? South : 0f);
                }
        }

        static void Chair(Transform parent, float x, float z, float turn)
        {
            var chair = Furniture(parent, "Stuhl", x, z, turn);
            Timber(chair, "Sitz", new Vector3(0.44f, 0.05f, 0.42f), new Vector3(0f, 0.46f, 0f), teal, 0.02f);
            Timber(chair, "Lehne", new Vector3(0.42f, 0.24f, 0.03f), new Vector3(0f, 0.84f, -0.21f), wood, 0.012f, new Vector3(-6f, 0f, 0f));
            foreach (int a in new[] { -1, 1 })
            {
                Block(chair, "Bein vorn", new Vector3(0.04f, 0.45f, 0.04f), new Vector3(a * 0.18f, 0.225f, 0.17f), darkWood);
                Block(chair, "Bein hinten", new Vector3(0.04f, 0.96f, 0.04f), new Vector3(a * 0.18f, 0.48f, -0.19f), darkWood, 0.006f, new Vector3(-4f, 0f, 0f));
            }
        }

        static void Bed(Transform parent, float x, float z)
        {
            var bed = Furniture(parent, "Bett", x, z, South);
            Timber(bed, "Rahmen", new Vector3(1.75f, 0.24f, 2.1f), new Vector3(0f, 0.24f, 0f), darkWood, 0.03f);
            Timber(bed, "Kopfteil", new Vector3(1.8f, 0.85f, 0.08f), new Vector3(0f, 0.62f, -1.06f), darkWood, 0.03f);
            Cushion(bed, "Matratze", new Vector3(1.66f, 0.2f, 2f), new Vector3(0f, 0.45f, 0f), linen, 0.05f);
            Block(bed, "Decke", new Vector3(1.74f, 0.1f, 1.35f), new Vector3(0f, 0.54f, 0.34f), sage, 0.04f);
            Block(bed, "Überschlag", new Vector3(1.75f, 0.06f, 0.28f), new Vector3(0f, 0.6f, -0.36f), peach, 0.025f);
            foreach (int side in new[] { -1, 1 }) Block(bed, "Kissen", new Vector3(0.68f, 0.15f, 0.42f), new Vector3(side * 0.4f, 0.62f, -0.75f), linen, 0.06f, new Vector3(-8f, side * 4f, 0f));
        }

        static void Bathroom(Transform root)
        {
            var tub = Furniture(root, "Badewanne", -1.93f, 12.7f, 0f);
            Solid(tub, "Wanne", new Vector3(0.76f, 0.56f, 1.75f), new Vector3(0f, 0.28f, 0f), linen, 0.06f);
            Block(tub, "Wasser", new Vector3(0.58f, 0.012f, 1.52f), new Vector3(0f, 0.56f, 0f), glass, 0.005f);
            Part(tub, "Hahn", MeshFactory.Cylinder(6, 0.018f, 0.018f, 0.2f), brass, new Vector3(0f, 0.68f, 0.78f));
            Part(tub, "Ente", MeshFactory.Ball(0.045f), amber, new Vector3(0.08f, 0.6f, -0.3f));

            var sink = Cabinet(root, "Waschtisch", 0.66f, 12.6f, West, new Vector3(1f, 0.82f, 0.46f), wood, 2, 1);
            Part(sink, "Becken", MeshFactory.Cylinder(14, 0.13f, 0.2f, 0.12f), linen, new Vector3(0f, 0.88f, 0.02f));
            Part(sink, "Hahn", MeshFactory.Cylinder(6, 0.013f, 0.013f, 0.22f), brass, new Vector3(0f, 0.94f, -0.18f));
            Block(sink, "Spiegel", new Vector3(0.9f, 0.85f, 0.03f), new Vector3(0f, 1.6f, -0.2f), Palette.Lit("Spiegel", Palette.Hex("DCE6E4"), 0.92f, 1f), 0.01f);
            Block(sink, "Spiegelrahmen", new Vector3(0.98f, 0.93f, 0.02f), new Vector3(0f, 1.6f, -0.21f), darkWood, 0.01f);
            Vase(sink, new Vector3(0.36f, 0.83f, 0f), 2);

            var toilet = Furniture(root, "Toilette", 0.55f, 11.1f, West);
            Solid(toilet, "Fuß", new Vector3(0.3f, 0.4f, 0.5f), new Vector3(0f, 0.2f, 0.05f), linen, 0.06f);
            Block(toilet, "Brille", new Vector3(0.38f, 0.05f, 0.46f), new Vector3(0f, 0.42f, 0.09f), wood, 0.02f);
            Solid(toilet, "Kasten", new Vector3(0.4f, 0.36f, 0.17f), new Vector3(0f, 0.6f, -0.24f), linen, 0.03f);

            Rug(root, -0.95f, 12.6f, 0.75f, 1.2f, 0f, sage, linen);
            Cushion(root, "Wäschekorb", new Vector3(0.42f, 0.6f, 0.42f), new Vector3(-1.98f, 0.3f, 10.1f), rawWood, 0.05f);
            var rail = Furniture(root, "Handtuchhalter", -2.3f, 11.2f, East);
            Part(rail, "Stange", MeshFactory.Cylinder(6, 0.012f, 0.012f, 0.8f), brass, new Vector3(0f, 1.35f, 0.07f), new Vector3(0f, 0f, 90f));
            foreach (int side in new[] { -1, 1 }) Block(rail, "Handtuch", new Vector3(0.3f, 0.6f, 0.05f), new Vector3(side * 0.19f, 1.06f, 0.07f), side < 0 ? coral : teal, 0.02f);
        }

        static void Desk(Transform parent, float x, float z)
        {
            var desk = Furniture(parent, "Schreibtisch", x, z, South);
            Timber(desk, "Platte", new Vector3(1.9f, 0.05f, 0.8f), new Vector3(0f, 0.75f, 0f), wood);
            Timber(desk, "Blende", new Vector3(1.7f, 0.5f, 0.03f), new Vector3(0f, 0.48f, 0.3f), darkWood);
            foreach (int side in new[] { -1, 1 })
            {
                Cabinet(desk, "Rollcontainer", side * 0.68f, -0.03f, South, new Vector3(0.42f, 0.72f, 0.6f), darkWood, 1, 3);
                Block(desk, "Bildschirm", new Vector3(0.58f, 0.35f, 0.03f), new Vector3(side * 0.32f, 1.05f, 0.12f), black, 0.01f, new Vector3(0f, side * -12f, 0f));
                Block(desk, "Anzeige", new Vector3(0.54f, 0.31f, 0.006f), new Vector3(side * 0.317f, 1.05f, 0.102f), Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f), 0.002f, new Vector3(0f, side * -12f, 0f));
                Block(desk, "Ständer", new Vector3(0.05f, 0.14f, 0.05f), new Vector3(side * 0.32f, 0.84f, 0.14f), black);
            }
            Block(desk, "Tastatur", new Vector3(0.42f, 0.018f, 0.14f), new Vector3(0f, 0.785f, -0.17f), black, 0.005f);
            Part(desk, "Becher", MeshFactory.Cylinder(10, 0.035f, 0.042f, 0.1f), coral, new Vector3(0.75f, 0.83f, -0.15f));
            for (int i = 0; i < 4; i++) Block(desk, "Akte", new Vector3(0.23f, 0.02f, 0.31f), new Vector3(-0.74f, 0.787f + i * 0.021f, -0.1f), i % 2 == 0 ? linen : amber, 0.003f, i * 9f - 12f);

            var chair = Furniture(parent, "Bürostuhl", x - 1.45f, z + 0.55f, South + 60f);
            Cushion(chair, "Sitz", new Vector3(0.5f, 0.1f, 0.48f), new Vector3(0f, 0.48f, 0f), navy, 0.04f);
            Cushion(chair, "Lehne", new Vector3(0.46f, 0.6f, 0.08f), new Vector3(0f, 0.88f, -0.23f), navy, 0.035f, new Vector3(-8f, 0f, 0f));
            Part(chair, "Säule", MeshFactory.Cylinder(8, 0.03f, 0.03f, 0.36f), gunLight, Vector3.up * 0.25f);
            for (int i = 0; i < 5; i++) Block(chair, "Ausleger", new Vector3(0.05f, 0.035f, 0.3f), Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.07f, 0.14f), black, 0.01f, i * 72f);
        }
    }
}
