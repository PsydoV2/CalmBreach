using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Einrichtung des Hotels, dazu die Posten der Gegner und die möglichen Verstecke der Geiseln.</summary>
    public static partial class RangeBuilder
    {
        /// <summary>Ein Gästezimmer. Der Ursprung liegt in der Mitte, die Tür bei -Z, die Fenster bei +Z.</summary>
        static Transform GuestRoom(Transform floor, Transform lights, string name, float x, float z, float turn, bool mirror, Material rug, Material accent, bool barricade)
        {
            var room = Furniture(floor, name, x, z, turn);
            float m = mirror ? -1f : 1f, toMiddle = mirror ? East : West, toWall = mirror ? West : East;
            Rug(room, -0.6f * m, 0.9f, 2f, 2.6f, 0f, rug, accent);
            Bed(Furniture(room, "Bettplatz", 1.82f * m, 0.9f, toWall), 0f, 0f);
            Cabinet(room, "Nachttisch", 2.7f * m, 2.12f, toMiddle, new Vector3(0.45f, 0.5f, 0.4f), wood, 1, 2);
            TableLamp(room, new Vector3(2.7f * m, 0.5f, 2.12f));
            Cabinet(room, "Schrank", -2.63f * m, 1.5f, toWall, new Vector3(1.7f, 2.1f, 0.58f), wood, 3, 1);
            Cabinet(room, "Kommode", -2.74f * m, -1.1f, toWall, new Vector3(1.4f, 0.8f, 0.36f), accent, 3, 2);
            Television(room, -2.78f * m, 0.8f, -1.1f, toWall);
            Sofa(room, 2.35f * m, -2.4f, toMiddle, 0.95f, accent);
            Picture(room, new Vector3(2.9f * m, 1.65f, 0.9f), toMiddle, 1.1f, 0.7f, rug);
            Plant(room, -2.6f * m, 3f, 0.9f);
            Pendant(room, lights, -0.2f * m, 0f, 6.5f, 12f);
            if (barricade) TippedTable(room, -0.5f * m, -0.55f, South);
            return room;
        }

        static void Corridor(Transform floor, Transform lights, Material rug, Material accent)
        {
            foreach (float x in new[] { -10f, 0f, 10f }) Rug(floor, x, 8.2f, 8f, 0.95f, 0f, rug, accent);
            foreach (float x in new[] { -12.4f, -7.6f, 0f, 7.6f, 12.4f }) Pendant(floor, lights, x, 8.2f, 5.5f, 9f);
            foreach (float x in new[] { -9f, 8.65f })
            {
                Cabinet(floor, "Kommode", x, 8.95f, South, new Vector3(1.1f, 0.85f, 0.34f), x < 0f ? teal : wood, 2, 2);
                Vase(floor, new Vector3(x - 0.25f, 0.88f, 8.95f), 1);
                Vase(floor, new Vector3(x + 0.25f, 0.88f, 8.95f), 2);
            }
        }

        static void FurnishGround(Transform floor, Transform lights)
        {
            Corridor(floor, lights, coral, cream);
            for (int i = 0; i < 4; i++) Picture(floor, new Vector3(new[] { -13.4f, -8.2f, 8f, 12.6f }[i], 1.65f, 7.29f), 0f, 0.55f, 0.7f, new[] { teal, amber, coral, navy }[i]);

            // Empfangshalle
            Rug(floor, 0f, 2.7f, 2.2f, 4.2f, 0f, coral, amber);
            var desk = Cabinet(floor, "Empfang", 0f, 5.75f, South, new Vector3(3.2f, 1.12f, 0.6f), wood, 6, 1);
            Block(desk, "Tresenplatte", new Vector3(3.36f, 0.05f, 0.76f), new Vector3(0f, 1.13f, 0.02f), darkWood, 0.012f);
            Part(desk, "Klingel", MeshFactory.Cylinder(10, 0.05f, 0.02f, 0.04f), brass, new Vector3(-0.5f, 1.18f, 0.15f));
            Block(desk, "Gästebuch", new Vector3(0.34f, 0.035f, 0.25f), new Vector3(0.3f, 1.175f, 0.1f), linen, 0.006f, 8f);
            Vase(desk, new Vector3(1.2f, 1.155f, 0f), 1);
            var keys = Furniture(floor, "Schlüsselbrett", 0f, 7.11f, South, 1.6f);
            Block(keys, "Brett", new Vector3(1.4f, 0.8f, 0.04f), Vector3.zero, darkWood);
            for (int i = 0; i < 15; i++)
            {
                var at = new Vector3(-0.56f + i % 5 * 0.28f, 0.27f - i / 5 * 0.25f, 0.03f);
                Block(keys, "Haken", new Vector3(0.015f, 0.03f, 0.03f), at, brass, 0.003f);
                if (i % 4 != 2) Block(keys, "Anhänger", new Vector3(0.05f, 0.09f, 0.012f), at + new Vector3(0f, -0.06f, 0.012f), i % 3 == 0 ? coral : amber, 0.004f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Sofa(floor, side * 4.45f, 1.5f, side < 0 ? East : West, 1.7f, side < 0 ? teal : leather);
                Solid(floor, "Säule", new Vector3(0.3f, RoomHeight, 0.3f), new Vector3(side * 2.4f, RoomHeight * 0.5f, 4.1f), wood, 0.04f).AddComponent<Surface>().kind = SurfaceKind.Holz;
                Plant(floor, side * 4.5f, 6.6f, 1.15f);
                Pendant(floor, lights, side * 2.8f, 2.6f, 6.5f, 13f);
            }
            CoffeeTable(floor, -3.2f, 1.5f);
            Pendant(floor, lights, 0f, 5.2f, 6f, 12f);
            Clock(floor, new Vector3(-1.2f, 2.2f, 7.12f), South);
            Cushion(floor, "Koffer", new Vector3(0.62f, 0.5f, 0.28f), new Vector3(3.05f, 0.25f, 1.1f), leather, 0.04f, new Vector3(0f, 24f, 0f));
            Cushion(floor, "Koffer", new Vector3(0.5f, 0.66f, 0.26f), new Vector3(3.1f, 0.33f, 1.6f), navy, 0.04f, new Vector3(0f, -12f, 0f));

            // Speisesaal
            foreach (var (x, z) in new[] { (-12.6f, 1.95f), (-8.5f, 1.95f), (-12.6f, 5f) })
            {
                Rug(floor, x, z, 3f, 2.2f, 0f, peach, teal);
                DiningTable(floor, x, z);
            }
            TippedTable(floor, -8.6f, 4.8f, 0f);
            Cabinet(floor, "Buffet", -7.95f, 6.9f, South, new Vector3(1.7f, 0.9f, 0.42f), darkWood, 4, 1);
            Vase(floor, new Vector3(-8.5f, 0.93f, 6.9f), 0);
            Vase(floor, new Vector3(-7.5f, 0.93f, 6.9f), 3);
            Plant(floor, -14.4f, 6.7f, 1.2f);
            Plant(floor, -5.6f, 0.6f, 1.1f);
            Picture(floor, new Vector3(-5.08f, 1.6f, 1.6f), West, 1.2f, 0.8f, coral);
            Pendant(floor, lights, -12.6f, 3.5f, 7.5f, 15f);
            Pendant(floor, lights, -8.2f, 3.5f, 7.5f, 15f);

            // Salon mit Kamin und Billard
            Fireplace(floor, lights, 14.6f, 3.7f, West);
            Rug(floor, 12.4f, 3.7f, 2.8f, 2.6f, 0f, navy, amber);
            Sofa(floor, 11f, 3.7f, East, 2.2f, leather);
            Sofa(floor, 13.1f, 1.35f, 0f, 0.95f, teal);
            Sofa(floor, 13.1f, 6f, South, 0.95f, teal);
            Billiards(floor, 7.9f, 3f);
            Shelf(floor, 7.6f, 6.98f, South, 2.2f, 2.1f, 5, 8);
            Shelf(floor, 12.4f, 6.98f, South, 1.6f, 2.1f, 5, 9);
            Plant(floor, 5.55f, 0.6f, 1.1f);
            FloorLamp(floor, lights, 14.5f, 6.75f);
            Picture(floor, new Vector3(5.08f, 1.6f, 6f), East, 0.9f, 1.1f, teal);
            Pendant(floor, lights, 7.9f, 3f, 7f, 14f);
            Pendant(floor, lights, 11.9f, 3.7f, 7f, 13f);

            // Küche: die Zeile des Wohnhauses, um 180 Grad gedreht
            Kitchen(Furniture(floor, "Küche", -7f, 14.29f, South));
            Clock(floor, new Vector3(-8.08f, 2f, 10.6f), West);
            Pendant(floor, lights, -11.6f, 11.6f, 7f, 15f);

            // Lager
            Crate(floor, new Vector3(-13.9f, 0f, 14.95f), 0.95f, 6f);
            Crate(floor, new Vector3(-13.8f, 0.95f, 15f), 0.6f, -14f);
            Crate(floor, new Vector3(-11.4f, 0f, 16f), 1.05f, 18f);
            Crate(floor, new Vector3(-14.1f, 0f, 17.2f), 0.9f, -4f);
            Barrel(floor, new Vector3(-12.6f, 0f, 17.4f), teal);
            Barrel(floor, new Vector3(-9.2f, 0f, 17.4f), coral);
            Shelf(floor, -8.24f, 16f, West, 1.8f, 2.1f, 5, 12);
            Pendant(floor, lights, -11.5f, 15.6f, 6.5f, 11f);

            // Personalraum
            Cabinet(floor, "Spinde", -2.82f, 11.3f, West, new Vector3(2.4f, 1.9f, 0.45f), gunLight, 6, 1, true);
            Rug(floor, -5.3f, 14.4f, 3f, 2.2f, 0f, sage, cream);
            DiningTable(floor, -5.3f, 14.4f);
            Sofa(floor, -5.25f, 17.2f, South, 1.9f, teal);
            Cabinet(floor, "Lowboard", -7.7f, 15.9f, East, new Vector3(1.6f, 0.5f, 0.42f), wood, 4, 1);
            Television(floor, -7.74f, 0.5f, 15.9f, East);
            Bench(floor, -2.8f, 13.6f, West);
            Plant(floor, -3.05f, 17.3f, 1f);
            Pendant(floor, lights, -5.2f, 11.4f, 6.5f, 11f);
            Pendant(floor, lights, -5.2f, 15.2f, 6.5f, 12f);

            // Treppenhaus
            Bench(floor, -2.2f, 12.2f, East);
            Plant(floor, 2f, 17.3f, 1.1f);
            Cabinet(floor, "Kommode", -1.5f, 17.55f, South, new Vector3(1.2f, 0.85f, 0.36f), teal, 3, 2);
            for (int i = 0; i < 3; i++) Picture(floor, new Vector3(2.42f, 1.6f, 11.2f + i * 1.5f), West, 0.6f, 0.75f, new[] { amber, coral, teal }[i]);
            Pendant(floor, lights, -1.7f, 14.4f, 6f, 9f);
            Pendant(floor, lights, 1.2f, 16.8f, 6f, 9f);

            // Büro und Sicherheitsraum
            Rug(floor, 4.6f, 11.4f, 3f, 2.2f, 0f, navy, amber);
            Desk(floor, 4.9f, 11.6f);
            Cabinet(floor, "Aktenschrank", 2.82f, 10.3f, East, new Vector3(1.3f, 1.25f, 0.45f), gunLight, 3, 4, true);
            Shelf(floor, 4.6f, 13.38f, South, 1.9f, 2.1f, 5, 11);
            Plant(floor, 8.2f, 12.2f, 1f);
            Picture(floor, new Vector3(8.52f, 1.65f, 10.6f), West, 0.7f, 0.9f, teal);
            Pendant(floor, lights, 5.4f, 11.2f, 6.5f, 12f);
            Desk(floor, 4.5f, 15.4f);
            var safe = Furniture(floor, "Tresor", 3.05f, 17.35f, South);
            Solid(safe, "Korpus", new Vector3(0.95f, 1.35f, 0.75f), new Vector3(0f, 0.68f, 0f), gun, 0.03f).AddComponent<Surface>().kind = SurfaceKind.Metall;
            Block(safe, "Tür", new Vector3(0.8f, 1.18f, 0.05f), new Vector3(0f, 0.68f, 0.38f), gunLight, 0.02f);
            Part(safe, "Rad", MeshFactory.Ring(14, 0.13f, 0.095f, 0.03f), brass, new Vector3(-0.1f, 0.78f, 0.43f));
            Part(safe, "Zahlenschloss", MeshFactory.Cylinder(12, 0.05f, 0.05f, 0.04f), brass, new Vector3(0.2f, 0.95f, 0.42f), new Vector3(90f, 0f, 0f));
            Cabinet(floor, "Waffenschrank", 6f, 17.6f, South, new Vector3(2.2f, 1.9f, 0.45f), gunLight, 5, 1, true);
            for (int i = 0; i < 3; i++) Crate(floor, new Vector3(8f - i % 2 * 0.05f, i == 2 ? 0.55f : 0f, 17.3f - i % 2 * 0.65f), i == 2 ? 0.42f : 0.55f, 4f + i * 9f);
            Pendant(floor, lights, 5.4f, 15.8f, 6.5f, 11f);

            // Bad und Wäscherei
            Bathroom(Furniture(floor, "Bad", 11f, -0.2f, 0f));
            Pendant(floor, lights, 10.3f, 11.4f, 5.5f, 10f);
            for (int i = 0; i < 4; i++)
            {
                var washer = Furniture(floor, "Waschmaschine", 8.99f, 14.35f + i * 0.7f, East);
                Solid(washer, "Korpus", new Vector3(0.62f, 0.88f, 0.6f), new Vector3(0f, 0.44f, 0f), linen, 0.03f).AddComponent<Surface>().kind = SurfaceKind.Metall;
                Part(washer, "Tür", MeshFactory.Ring(16, 0.2f, 0.15f, 0.04f), gunLight, new Vector3(0f, 0.44f, 0.31f));
                Part(washer, "Glas", MeshFactory.Cylinder(16, 0.155f, 0.155f, 0.02f), glass, new Vector3(0f, 0.44f, 0.31f), new Vector3(90f, 0f, 0f));
                Block(washer, "Blende", new Vector3(0.54f, 0.1f, 0.02f), new Vector3(0f, 0.79f, 0.305f), i % 2 == 0 ? teal : coral, 0.005f);
            }
            Cabinet(floor, "Falttisch", 10.7f, 17.5f, South, new Vector3(1.8f, 0.85f, 0.5f), wood, 3, 1);
            Cushion(floor, "Wäschestapel", new Vector3(0.45f, 0.24f, 0.32f), new Vector3(10.3f, 0.99f, 17.5f), peach, 0.04f);
            Cushion(floor, "Wäschekorb", new Vector3(0.5f, 0.6f, 0.5f), new Vector3(11.55f, 0.3f, 14.3f), rawWood, 0.05f);
            Pendant(floor, lights, 10.5f, 15.8f, 6f, 11f);

            // Hintertreppe
            CoatRack(floor, 12.09f, 11.3f, East);
            Barrel(floor, new Vector3(12.5f, 0f, 17.4f), teal);
            Pendant(floor, lights, 12.9f, 11f, 6f, 10f);
            Pendant(floor, lights, 12.75f, 16.4f, 5f, 8f);
        }

        /// <summary>Gibt die Räume mit eigenem Koordinatensystem zurück, damit Posten darin platziert werden können.</summary>
        static Dictionary<string, Transform> FurnishUpper(Transform floor, Transform lights)
        {
            Corridor(floor, lights, teal, amber);
            for (int i = 0; i < 4; i++) Picture(floor, new Vector3(new[] { -9f, -2.4f, 2.4f, 9f }[i], 1.65f, 7.29f), 0f, 0.7f, 0.55f, new[] { coral, navy, amber, teal }[i]);

            var rugs = new[] { teal, coral, navy, amber, coral };
            var accents = new[] { amber, teal, peach, teal, sage };
            var rooms = new Dictionary<string, Transform>();
            for (int i = 0; i < 5; i++)
                rooms["Zimmer " + (i + 1)] = GuestRoom(floor, lights, "Zimmer " + (i + 1), -12f + i * 6f, 3.6f, South, i % 2 == 1, rugs[i], accents[i], i == 0 || i == 3);
            rooms["Zimmer 6"] = GuestRoom(floor, lights, "Zimmer 6", -5.5f, 13.4f, 0f, true, sage, coral, true);
            Sofa(floor, -5.5f, 17.2f, South, 1.6f, teal);

            // Suite
            Rug(floor, -12.4f, 13.5f, 2.6f, 3f, 0f, coral, amber);
            Bed(Furniture(floor, "Bettplatz", -13.72f, 13.5f, West), 0f, 0f);
            Cabinet(floor, "Nachttisch", -14.6f, 14.72f, East, new Vector3(0.45f, 0.5f, 0.4f), wood, 1, 2);
            TableLamp(floor, new Vector3(-14.6f, 0.5f, 14.72f));
            Cabinet(floor, "Schrank", -8.87f, 11.8f, West, new Vector3(2f, 2.1f, 0.58f), wood, 4, 1);
            Sofa(floor, -9.05f, 15.6f, West, 2f, leather);
            CoffeeTable(floor, -10.6f, 15.6f);
            Desk(floor, -13.2f, 16.5f);
            TippedTable(floor, -11.3f, 11.9f, South);
            Plant(floor, -14.4f, 17.3f, 1.1f);
            Picture(floor, new Vector3(-14.82f, 1.75f, 13.5f), East, 1.3f, 0.8f, teal);
            Pendant(floor, lights, -11.7f, 11.2f, 6.5f, 12f);
            Pendant(floor, lights, -11.5f, 15.4f, 6.5f, 12f);

            // Oberes Treppenhaus
            Cabinet(floor, "Kommode", 0f, 17.55f, South, new Vector3(1.4f, 0.85f, 0.36f), teal, 3, 2);
            Vase(floor, new Vector3(-0.3f, 0.88f, 17.55f), 0);
            Vase(floor, new Vector3(0.35f, 0.88f, 17.55f), 3);
            Plant(floor, -2f, 17.3f, 1.1f);
            for (int i = 0; i < 3; i++) Picture(floor, new Vector3(-2.42f, 1.6f, 11.2f + i * 1.5f), East, 0.6f, 0.75f, new[] { teal, amber, navy }[i]);
            Pendant(floor, lights, 0f, 12.4f, 8f, 12f);
            Pendant(floor, lights, 0f, 16.6f, 6f, 10f);

            // Konferenzraum
            Rug(floor, 5.5f, 13.7f, 3f, 5f, 0f, navy, cream);
            var table = Furniture(floor, "Konferenztisch", 5.5f, 13.7f, 0f);
            Timber(table, "Platte", new Vector3(1.25f, 0.06f, 4f), new Vector3(0f, 0.75f, 0f), wood);
            foreach (int end in new[] { -1, 1 }) Timber(table, "Fuß", new Vector3(0.8f, 0.72f, 0.1f), new Vector3(0f, 0.36f, end * 1.5f), darkWood);
            Block(table, "Läufer", new Vector3(0.3f, 0.008f, 3.2f), new Vector3(0f, 0.785f, 0f), teal, 0.002f);
            for (int i = 0; i < 4; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    Chair(floor, 5.5f + side * (0.85f + (i + side) % 3 * 0.06f), 12.2f + i, side < 0 ? East : West);
                    Block(table, "Akte", new Vector3(0.21f, 0.015f, 0.3f), new Vector3(side * 0.4f, 0.79f, -1.5f + i), i % 2 == 0 ? linen : amber, 0.003f, side * 90f + i * 5f);
                }
            Picture(floor, new Vector3(2.58f, 1.65f, 13.7f), East, 2f, 1.15f, coral);
            Cabinet(floor, "Kommode", 5.5f, 17.55f, South, new Vector3(1.1f, 1.15f, 0.42f), darkWood, 2, 3);
            Plant(floor, 8.1f, 17.3f, 1.1f);
            Plant(floor, 3f, 9.75f, 1f);
            TippedTable(floor, 4.2f, 10.6f, South);
            Pendant(floor, lights, 5.5f, 11.8f, 6.5f, 12f);
            Pendant(floor, lights, 5.5f, 15.4f, 6.5f, 12f);

            Bathroom(Furniture(floor, "Bad", 11f, -0.2f, 0f));
            Pendant(floor, lights, 10.3f, 11.4f, 5.5f, 10f);

            // Archiv
            Shelf(floor, 8.84f, 15.2f, East, 2f, 2.1f, 5, 3);
            Shelf(floor, 10.7f, 14.03f, 0f, 2f, 2.1f, 5, 6);
            Cabinet(floor, "Aktenschrank", 9.35f, 17.55f, South, new Vector3(1.3f, 0.9f, 0.45f), gunLight, 3, 3, true);
            Crate(floor, new Vector3(10.4f, 0f, 16.2f), 0.55f, 14f);
            Pendant(floor, lights, 10.5f, 15.6f, 6f, 10f);

            Bench(floor, 12.35f, 13.4f, East);
            Pendant(floor, lights, 12.8f, 10.4f, 6f, 10f);
            Pendant(floor, lights, 13.2f, 16.9f, 6f, 10f);
            return rooms;
        }

        // --- Möbel nur für das Hotel --------------------------------------------------

        static void Fireplace(Transform parent, Transform lights, float x, float z, float turn)
        {
            var fire = Furniture(parent, "Kamin", x, z, turn);
            foreach (int side in new[] { -1, 1 }) Solid(fire, "Pfeiler", new Vector3(0.42f, 1.15f, 0.5f), new Vector3(side * 0.74f, 0.58f, 0f), stone, 0.03f);
            Solid(fire, "Kaminzug", new Vector3(1.9f, RoomHeight - 1.15f, 0.4f), new Vector3(0f, 1.15f + (RoomHeight - 1.15f) * 0.5f, -0.05f), stone, 0.03f);
            Block(fire, "Sims", new Vector3(2.1f, 0.09f, 0.62f), new Vector3(0f, 1.17f, 0.02f), darkWood, 0.02f);
            Block(fire, "Rückwand", new Vector3(1.1f, 1.1f, 0.05f), new Vector3(0f, 0.55f, -0.2f), black);
            Block(fire, "Rost", new Vector3(0.95f, 0.05f, 0.36f), new Vector3(0f, 0.1f, 0.02f), black);
            for (int i = 0; i < 3; i++) Part(fire, "Scheit", MeshFactory.Cylinder(7, 0.055f, 0.055f, 0.62f), darkWood, new Vector3(0f, 0.17f + i / 2 * 0.09f, -0.08f + i % 2 * 0.13f), new Vector3(0f, i * 13f - 12f, 90f));
            var flame = Palette.Glow("Kaminfeuer", Palette.Hex("FF9A3C"), 2.6f);
            for (int i = 0; i < 5; i++) Part(fire, "Flamme", MeshFactory.Diamond(new Vector3(0.09f, 0.2f + i % 2 * 0.09f, 0.05f)), flame, new Vector3(-0.22f + i * 0.11f, 0.36f + i % 2 * 0.05f, -0.02f), new Vector3(0f, i * 30f, 0f));
            Vase(fire, new Vector3(-0.7f, 1.215f, 0.05f), 1);
            Vase(fire, new Vector3(0.75f, 1.215f, 0.05f), 2);
            Picture(fire, new Vector3(0f, 1.8f, 0.17f), 0f, 0.9f, 0.7f, teal);
            Glimmer(lights, fire.TransformPoint(new Vector3(0f, 0.6f, 0.6f)), 5f, 5f, "Feuerschein");
        }

        /// <summary>Billardtisch, hoch und massiv genug, um dahinter in Deckung zu gehen.</summary>
        static void Billiards(Transform parent, float x, float z)
        {
            var table = Furniture(parent, "Billardtisch", x, z, 0f);
            Solid(table, "Kasten", new Vector3(1.35f, 0.5f, 2.4f), new Vector3(0f, 0.6f, 0f), darkWood, 0.04f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(table, "Bein", new Vector3(0.16f, 0.4f, 0.16f), new Vector3(a * 0.52f, 0.2f, b * 1f), darkWood, 0.03f);
            Block(table, "Tuch", new Vector3(1.16f, 0.02f, 2.2f), new Vector3(0f, 0.855f, 0f), teal, 0.004f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(table, "Bande", new Vector3(0.1f, 0.07f, 2.4f), new Vector3(side * 0.63f, 0.875f, 0f), wood, 0.015f);
                Block(table, "Bande", new Vector3(1.35f, 0.07f, 0.1f), new Vector3(0f, 0.875f, side * 1.15f), wood, 0.015f);
                foreach (int end in new[] { -1, 0, 1 }) Part(table, "Tasche", MeshFactory.Cylinder(10, 0.055f, 0.055f, 0.02f), black, new Vector3(side * 0.57f, 0.872f, end * 1.08f));
            }
            var colors = new[] { amber, coral, navy, linen, leaf, leather };
            for (int i = 0; i < 9; i++) Part(table, "Kugel", MeshFactory.Ball(0.032f), colors[i % 6], new Vector3(Mathf.Sin(i * 2.4f) * 0.4f, 0.897f, Mathf.Cos(i * 1.7f) * 0.8f));
            Part(table, "Queue", MeshFactory.Cylinder(6, 0.014f, 0.006f, 1.4f), wood, new Vector3(0.1f, 0.925f, 0.15f), new Vector3(87f, 28f, 0f));
        }

        // --- Posten ---------------------------------------------------------------

        static Enemy[] HotelEnemies(Transform posts, Dictionary<string, Transform> rooms)
        {
            Enemy rifle = Prefab<Enemy>("Gegner Gewehr"), pistol = Prefab<Enemy>("Gegner Pistole"), armored = Prefab<Enemy>("Gegner Gepanzert");
            var ground = Empty(posts, "Unten");
            var upper = Empty(posts, "Oben", Vector3.up * Storey);
            var none = new (float, float)[0];

            Transform Room(string name)
            {
                var frame = Empty(posts, name);
                frame.SetPositionAndRotation(rooms[name].position, rooms[name].rotation);
                return frame;
            }

            return new[]
            {
                // Erdgeschoss
                Post(ground, "Empfang", pistol, new[] { (-0.8f, 6.55f, 180f), (0.7f, 6.6f, 190f) }, new[] { (0f, 6.5f), (1f, 6.5f) }),
                Post(ground, "Halle", rifle, new[] { (-3.4f, 5.6f, 150f), (3.6f, 5.7f, 215f), (2.6f, 4.7f, 200f) }, new[] { (0.9f, 6.5f), (-1.2f, 6.5f) }),
                Post(ground, "Speisesaal 1", rifle, new[] { (-14.2f, 3.5f, 90f), (-10.5f, 6.4f, 150f) }, new[] { (-9f, 4.4f), (-8.2f, 4.4f) }),
                Post(ground, "Speisesaal 2", pistol, new[] { (-6f, 6.2f, 200f), (-6.3f, 3f, 350f) }, new[] { (-8.6f, 4.35f) }),
                Post(ground, "Salon 1", armored, new[] { (12.6f, 3.6f, 270f), (10f, 1.2f, 300f) }, new[] { (12.2f, 3.4f), (9.1f, 3.4f) }),
                Post(ground, "Salon 2", pistol, new[] { (7f, 5.6f, 230f), (9.4f, 5.9f, 250f) }, new[] { (9.05f, 2.4f), (12.2f, 4.2f) }),
                Post(ground, "Flur West", Prefab<Enemy>("Gegner Schild"), new[] { (-13.6f, 8.2f, 90f) }, none, (-13.8f, 8.2f), (-6.4f, 8.2f)),
                Post(ground, "Küche", pistol, new[] { (-13.6f, 10.4f, 70f), (-11.8f, 12.75f, 180f), (-9f, 10.2f, 260f) }, new[] { (-11.4f, 12.75f), (-12.3f, 12.75f) }),
                Post(ground, "Personalraum", rifle, new[] { (-4f, 12.2f, 200f), (-3.6f, 16.1f, 230f), (-7f, 12.7f, 170f) }, none, (-3.7f, 12.3f), (-3.5f, 15.9f)),
                Post(ground, "Büro", rifle, new[] { (4.6f, 12.7f, 150f), (7.6f, 12.3f, 200f) }, new[] { (4.9f, 12.6f), (5.6f, 12.6f) }),
                Post(ground, "Sicherheitsraum", armored, new[] { (4.4f, 16.5f, 130f), (7f, 16.2f, 190f) }, new[] { (4.6f, 16.4f), (5.2f, 16.4f) }),
                Post(ground, "Hintertreppe", pistol, new[] { (12.7f, 16.4f, 180f), (13.2f, 17.2f, 200f) }, none, (12.75f, 16.6f), (12.75f, 12.8f)),

                // Obergeschoss
                Post(upper, "Treppenabsatz", rifle, new[] { (-1.6f, 16.3f, 170f), (1.6f, 16.2f, 190f) }, none, (-1.7f, 16.2f), (-1.7f, 10.6f)),
                Post(upper, "Flur oben West", pistol, new[] { (-13.6f, 8.2f, 90f) }, none, (-13.8f, 8.2f), (-6.4f, 8.2f)),
                Post(upper, "Flur oben Ost", rifle, new[] { (13.8f, 8.2f, 270f) }, none, (13.8f, 8.2f), (6.4f, 8.2f)),
                Post(Room("Zimmer 1"), "Zimmer 1", rifle, new[] { (-0.4f, 2.6f, 180f), (0.4f, -1.4f, 190f) }, new[] { (-0.5f, 0f), (-0.9f, 0f) }),
                Post(Room("Zimmer 3"), "Zimmer 3", pistol, new[] { (-0.6f, 2.4f, 175f), (0.3f, -0.6f, 180f) }, none),
                Post(Room("Zimmer 4"), "Zimmer 4", armored, new[] { (0.5f, 2.4f, 180f), (-0.3f, 1.4f, 185f) }, new[] { (0.5f, 0f), (0.9f, 0f) }),
                Post(Room("Zimmer 6"), "Zimmer 6", rifle, new[] { (0.4f, 2.6f, 190f), (-0.6f, -1.6f, 200f) }, new[] { (0.5f, 0f), (0.2f, 0f) }),
                Post(upper, "Suite 1", armored, new[] { (-12f, 11.6f, 160f), (-10.3f, 13.4f, 180f) }, new[] { (-11.3f, 12.45f), (-11.7f, 12.45f) }),
                Post(upper, "Suite 2", pistol, new[] { (-10.4f, 16.6f, 190f), (-13.6f, 15.4f, 150f) }, new[] { (-12.6f, 17.4f) }),
                Post(upper, "Konferenzraum 1", rifle, new[] { (4f, 16.4f, 150f), (7.4f, 16.6f, 200f) }, new[] { (4.2f, 11.15f) }),
                Post(upper, "Konferenzraum 2", pistol, new[] { (3.4f, 12.8f, 120f), (7.7f, 12.6f, 190f) }, new[] { (3.8f, 11.15f) }),
                Post(upper, "Archiv", pistol, new[] { (11.2f, 16.8f, 90f), (10f, 15.2f, 60f) }, none)
            };
        }

        /// <summary>Mehr Verstecke als Geiseln, bei jedem Anlauf werden sie neu verteilt.</summary>
        static Transform[] HostageSpots(Transform posts, Dictionary<string, Transform> rooms)
        {
            var ground = Empty(posts, "Verstecke unten");
            var upper = Empty(posts, "Verstecke oben", Vector3.up * Storey);
            Transform In(string room, float x, float z, float yaw)
            {
                var frame = Empty(upper, "Versteck " + room);
                frame.SetPositionAndRotation(rooms[room].position, rooms[room].rotation);
                return Place(frame, "Platz", x, z, yaw);
            }
            return new[]
            {
                Place(ground, "Lager", -12.6f, 15.9f, 80f), Place(upper, "Suite", -9.6f, 13.7f, 230f), Place(ground, "Sicherheitsraum", 3.2f, 14.4f, 120f), In("Zimmer 5", -0.4f, 2.7f, 180f),
                In("Zimmer 2", 0.6f, 2.6f, 180f), Place(ground, "Wäscherei", 10.4f, 16.5f, 130f), Place(upper, "Archiv", 9.7f, 15.5f, 90f), Place(upper, "Bad", 10.4f, 12.9f, 180f)
            };
        }
    }
}
