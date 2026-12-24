using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Rund um die Lagerhalle: Verladerampe mit Grube und Lastzügen, der Hof mit Containern und Portalkran, die Kaimauer und dahinter
    /// Wasser, Schiff und Stadt. Das Wasser liegt im Süden und Westen, dort kommt auch der Heli herein.
    /// </summary>
    public static partial class RangeBuilder
    {
        const float QuaySouth = -20f, QuayWest = -37f, YardEast = 44f, YardNorth = 34f, PitEast = 33.5f, PitRamp = 38f, PitSouth = 4f, PitNorth = 24f, WaterLevel = -1.75f;

        // --- Verladerampe --------------------------------------------------------------

        static void HallDock(Transform dock)
        {
            const float middle = (PitSouth + PitNorth) * 0.5f, depth = PitNorth - PitSouth, wall = 20.15f;
            Solid(dock, "Rampe", new Vector3(DockEdge - wall, 1.4f, depth), new Vector3((DockEdge + wall) * 0.5f, -0.7f, middle), concreteLight, 0.01f);
            for (int i = 0; i < 40; i++) Bar(dock, "Kantenschutz", new Vector3(0.12f, 0.1f, depth / 40f), new Vector3(DockEdge - 0.05f, -0.045f, PitSouth + (i + 0.5f) * depth / 40f), i % 2 == 0 ? amber : black);
            Solid(dock, "Grube", new Vector3(PitEast - DockEdge, 0.3f, depth), new Vector3((PitEast + DockEdge) * 0.5f, -PitDepth - 0.15f, middle), yardAsphalt, 0.005f);
            float run = PitRamp - PitEast, slope = Mathf.Atan2(PitDepth, run) * Mathf.Rad2Deg;
            Solid(dock, "Auffahrt", new Vector3(Mathf.Sqrt(run * run + PitDepth * PitDepth), 0.3f, depth), new Vector3((PitEast + PitRamp) * 0.5f, -PitDepth * 0.5f - 0.15f, middle), yardAsphalt, 0.005f, new Vector3(0f, 0f, slope));
            foreach (float z in new[] { PitSouth + 0.1f, PitNorth - 0.1f })
            {
                Solid(dock, "Stützmauer", new Vector3(PitRamp - DockEdge, 1.4f, 0.2f), new Vector3((PitRamp + DockEdge) * 0.5f, -0.62f, z), concreteLight, 0.015f);
                for (int i = 0; i < 7; i++) Block(dock, "Poller", new Vector3(0.14f, 0.7f, 0.14f), new Vector3(DockEdge + 1.6f + i * 2.2f, 0.4f, z), i % 2 == 0 ? amber : black, 0.02f);
                Bar(dock, "Kette", new Vector3(13.2f, 0.03f, 0.03f), new Vector3(DockEdge + 8.2f, 0.62f, z), gunLight);
            }
            foreach (float gate in new[] { 8f, 14f, 20f })
            {
                Block(dock, "Überladebrücke", new Vector3(1.8f, 0.02f, 2.2f), new Vector3(DockEdge - 0.92f, 0.004f, gate), gunLight, 0.004f);
                for (int i = 0; i < 9; i++) Bar(dock, "Riffelung", new Vector3(1.7f, 0.006f, 0.03f), new Vector3(DockEdge - 0.92f, 0.016f, gate - 1f + i * 0.25f), gun);
                foreach (int side in new[] { -1, 1 })
                {
                    Block(dock, "Rammpuffer", new Vector3(0.16f, 0.5f, 0.26f), new Vector3(DockEdge + 0.08f, -0.35f, gate + side * 1.05f), black, 0.03f);
                    Bar(dock, "Fahrspur", new Vector3(10.6f, 0.008f, 0.12f), new Vector3(DockEdge + 5.6f, -PitDepth + 0.003f, gate + side * 1.65f), paintWhite);
                }
            }
            // Vordach auf Kragarmen, darunter bleibt es trocken
            Metal(dock, "Vordach", new Vector3(5.4f, 0.1f, depth + 0.6f), new Vector3(wall + 2.6f, 3.78f, middle), shedRoof, 0.01f, new Vector3(0f, 0f, 2.5f));
            Block(dock, "Dachkante", new Vector3(0.12f, 0.3f, depth + 0.7f), new Vector3(wall + 5.3f, 3.86f, middle), linen, 0.02f);
            for (float z = PitSouth + 1f; z < PitNorth; z += 3f)
            {
                Strut(dock, "Kragarm", new Vector3(wall, 3.55f, z), new Vector3(wall + 5.2f, 3.78f, z), 0.12f, 0.2f, steel);
                Strut(dock, "Strebe", new Vector3(wall, 2.95f, z), new Vector3(wall + 1.9f, 3.58f, z), 0.08f, 0.08f, steel);
            }
            foreach (float z in new[] { 11f, 17f })
            {
                Part(dock, "Rampenleuchte", MeshFactory.Cylinder(8, 0.15f, 0.08f, 0.14f), steel, new Vector3(wall + 2.2f, 3.5f, z));
                Part(dock, "Leuchtmittel", MeshFactory.Ball(0.07f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), new Vector3(wall + 2.2f, 3.42f, z));
            }
            Truck(dock, new Vector3(DockEdge + 0.2f, -PitDepth, 8f), roofTile);
            Truck(dock, new Vector3(DockEdge + 0.2f, -PitDepth, 20f), teal);
            Stack(dock, 20.75f, 11f, 0f, 71, 0);
            EmptyPallets(dock, 20.8f, 16.9f, 0f, 6);
            Barrel(dock, new Vector3(20.6f, 0f, 23.4f), amber);
            Barrel(dock, new Vector3(20.6f, 0f, 22.7f), teal);
        }

        /// <summary>Lastzug, mit dem Heck zur Rampe. Der Ursprung liegt hinten unten, vorn ist +X.</summary>
        static void Truck(Transform parent, Vector3 position, Material paint)
        {
            const float length = 7.6f, deck = 1.08f, tall = 2.55f;
            var root = Empty(parent, "Lastzug", position);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(length, tall, 2.46f), new Vector3(length * 0.5f, deck + tall * 0.5f, 0f));
            Shape(root, new Vector3(length + 2.4f, 0.5f, 2.1f), new Vector3(length * 0.5f + 1.2f, 0.75f, 0f));
            Shape(root, new Vector3(2f, 2.3f, 2.3f), new Vector3(length + 1.45f, 1.7f, 0f));
            Block(root, "Koffer", new Vector3(length, tall, 2.4f), new Vector3(length * 0.5f, deck + tall * 0.5f, 0f), paint, 0.03f);
            for (int i = 0; i < 19; i++)
                foreach (int side in new[] { -1, 1 }) Bar(root, "Planenfalte", new Vector3(0.14f, tall - 0.3f, 0.03f), new Vector3(0.35f + i * 0.384f, deck + tall * 0.5f, side * 1.205f), paint);
            foreach (int side in new[] { -1, 1 })
            {
                Bar(root, "Streifen", new Vector3(length - 0.3f, 0.4f, 0.02f), new Vector3(length * 0.5f, deck + 1.55f, side * 1.222f), linen);
                Block(root, "Rahmen", new Vector3(length + 2.6f, 0.2f, 0.12f), new Vector3(length * 0.5f + 1.3f, 0.86f, side * 0.45f), gun, 0.02f);
                foreach (float x in new[] { 1.1f, 2.2f, length + 0.1f, length + 1.75f })
                {
                    Part(root, "Reifen", MeshFactory.Cylinder(14, 0.48f, 0.48f, 0.34f), black, new Vector3(x, 0.48f, side * 0.98f), new Vector3(90f, 0f, 0f));
                    Part(root, "Felge", MeshFactory.Cylinder(8, 0.25f, 0.25f, 0.36f), gunLight, new Vector3(x, 0.48f, side * 0.985f), new Vector3(90f, 0f, 0f));
                }
                Block(root, "Seitenscheibe", new Vector3(0.75f, 0.62f, 0.03f), new Vector3(length + 1.75f, 2.2f, side * 1.14f), glass, 0.02f);
                Block(root, "Spiegel", new Vector3(0.08f, 0.45f, 0.18f), new Vector3(length + 2.35f, 2.2f, side * 1.32f), black, 0.02f);
                Part(root, "Scheinwerfer", MeshFactory.Cylinder(8, 0.13f, 0.13f, 0.05f), linen, new Vector3(length + 2.47f, 0.95f, side * 0.8f), new Vector3(0f, 0f, 90f));
                Block(root, "Rücklicht", new Vector3(0.05f, 0.12f, 0.3f), new Vector3(0.02f, 0.86f, side * 0.95f), coral, 0.01f);
            }
            Block(root, "Fahrerhaus", new Vector3(2f, 2.15f, 2.24f), new Vector3(length + 1.45f, 1.78f, 0f), linen, 0.12f);
            Block(root, "Dachspoiler", new Vector3(1.2f, 0.5f, 2f), new Vector3(length + 1.1f, 3f, 0f), linen, 0.12f, new Vector3(0f, 0f, -14f));
            Block(root, "Frontscheibe", new Vector3(0.05f, 0.75f, 1.96f), new Vector3(length + 2.44f, 2.2f, 0f), glass, 0.02f);
            Block(root, "Kühlergrill", new Vector3(0.05f, 0.5f, 1.3f), new Vector3(length + 2.45f, 1.35f, 0f), black, 0.02f);
            Block(root, "Stoßstange", new Vector3(0.22f, 0.34f, 2.3f), new Vector3(length + 2.42f, 0.72f, 0f), gun, 0.05f);
        }

        // --- Hof -------------------------------------------------------------------------

        static void HarborYard(Transform yard)
        {
            // Asphalt in Stücken rund um Halle und Grube
            var holes = new[] { new Hole(0f, 40.3f, -0.15f, 28.15f), new Hole((20.15f + PitRamp) * 0.5f, PitRamp - 20.15f, PitSouth, PitNorth) };
            Carve(QuayWest, YardEast, QuaySouth, YardNorth, holes, (a, b, south, north) => Solid(yard, "Asphalt", new Vector3(b - a, 0.4f, north - south), new Vector3((a + b) * 0.5f, -0.2f, (south + north) * 0.5f), yardAsphalt, 0.001f));
            var random = new System.Random(12);
            var patch = Palette.Lit("Asphalt geflickt", Palette.Hex("625C57"), 0.04f);
            var worn = Palette.Lit("Asphalt hell", Palette.Hex("7B736B"), 0.05f);
            bool Open(float x, float z, float reach) => holes.All(h => x + reach < h.X0 || x - reach > h.X1 || z + reach < h.Y0 || z - reach > h.Y1);
            for (int i = 0; i < 90; i++)
            {
                float x = QuayWest + 2f + (float)random.NextDouble() * 76f, z = QuaySouth + 2f + (float)random.NextDouble() * 50f;
                if (!Open(x, z, 1.6f)) continue;
                if (i % 3 == 0) Part(yard, "Fleck", MeshFactory.Splat(i % 8, true), patch, new Vector3(x, 0.004f, z), new Vector3(0f, i * 37f, 0f)).transform.localScale = Vector3.one * (1f + i % 4 * 0.4f);
                else Bar(yard, "Flicken", new Vector3(0.7f + random.Next(5) * 0.4f, 0.004f, 0.7f + random.Next(4) * 0.4f), new Vector3(x, 0.001f, z), i % 2 == 0 ? patch : worn, new Vector3(0f, random.Next(-6, 7), 0f));
            }
            // Gehweg und Zebrastreifen vor dem Eingang, Stellplätze, Kranbahn
            Bar(yard, "Gehweg", new Vector3(3.2f, 0.02f, 1.7f), new Vector3(0f, 0f, -1f), concreteLight);
            for (int i = 0; i < 7; i++) Bar(yard, "Zebrastreifen", new Vector3(2.2f, 0.008f, 0.42f), new Vector3(0f, 0.001f, -2.6f - i * 0.85f), paintWhite);
            for (int i = 0; i < 6; i++) Bar(yard, "Stellplatz", new Vector3(0.1f, 0.008f, 4.6f), new Vector3(9f + i * 2.8f, 0.001f, -4.6f), paintWhite);
            Bar(yard, "Stellplatzlinie", new Vector3(14.1f, 0.008f, 0.1f), new Vector3(16f, 0.001f, -2.3f), paintWhite);
            for (int i = 0; i < 19; i++) Bar(yard, "Fahrbahnlinie", new Vector3(2f, 0.008f, 0.14f), new Vector3(QuayWest + 6f + i * 4f, 0.001f, -14.8f), paintWhite);
            foreach (float x in new[] { -35.4f, -27.4f })
            {
                Bar(yard, "Kranschiene", new Vector3(0.12f, 0.03f, YardNorth - QuaySouth - 1f), new Vector3(x, 0f, (YardNorth + QuaySouth) * 0.5f), gunLight);
                foreach (int side in new[] { -1, 1 }) Bar(yard, "Schienenrille", new Vector3(0.07f, 0.008f, YardNorth - QuaySouth - 1f), new Vector3(x + side * 0.12f, 0.001f, (YardNorth + QuaySouth) * 0.5f), black);
            }
            foreach (var (x, z) in new[] { (-4f, -9.6f), (13f, -11f), (-24f, 6f), (30f, 29f) })
            {
                Part(yard, "Schachtdeckel", MeshFactory.Cylinder(14, 0.36f, 0.36f, 0.02f), gun, new Vector3(x, 0.002f, z));
                Part(yard, "Schachtring", MeshFactory.Cylinder(14, 0.44f, 0.44f, 0.012f), concreteDark, new Vector3(x, 0.001f, z));
            }

            // Kaimauer mit Pollern und Reifen. Ins Wasser fällt niemand.
            Quay(yard, new Vector2(QuayWest, QuaySouth), new Vector2(YardEast, QuaySouth));
            Quay(yard, new Vector2(QuayWest, YardNorth), new Vector2(QuayWest, QuaySouth));
            Fence(yard, new Vector2(YardEast, QuaySouth), new Vector2(YardEast, YardNorth));
            Fence(yard, new Vector2(YardEast, YardNorth), new Vector2(QuayWest, YardNorth));

            // Containerreihen im Westen und Nordosten
            var paints = new[] { roofTile, teal, amber, navy, sage, coral, steel };
            int next = 0;
            void Row(float x, float z, float turn, int levels)
            {
                for (int level = 0; level < levels; level++) Container(yard, new Vector3(x + level % 2 * 0.05f, level * 2.61f, z), turn + (level == 1 ? 180f : 0f), paints[next++ % paints.Length]);
            }
            Row(-24.6f, 2.6f, 0f, 2);
            Row(-24.6f, 9f, 0f, 3);
            Row(-24.7f, 15.4f, 180f, 2);
            Row(-24.6f, 30.4f, 0f, 3);
            Row(-31.4f, 30.2f, 0f, 2);
            Row(-14f, 31.8f, East, 2);
            Row(-7.4f, 31.9f, East, 3);
            Row(8f, 31.8f, West, 2);
            Row(26.5f, 31.6f, East, 2);
            Row(33f, 31.7f, East, 3);
            Row(41.6f, 8f, 0f, 2);
            Row(41.6f, 14.5f, 0f, 3);
            Row(41.6f, 21f, 180f, 2);
            Row(41.4f, -8f, 0f, 2);
            Row(37.6f, -16.8f, East, 2);
            Row(30.8f, -16.9f, East, 1);

            PortalCrane(yard, new Vector3(-31.4f, 0f, 17f));
            Van(yard, new Vector3(6.2f, 0f, -13.6f), 62f);
            Van(yard, new Vector3(-6.4f, 0f, -14f), -58f);
            Forklift(yard, 14.4f, -5f, 160f, amber, 0.1f, 3);
            foreach (var (x, z, turn) in new[] { (-18.4f, -8.5f, 90f), (26f, -7f, -90f), (-12f, -17.6f, 0f), (12f, -17.6f, 0f), (34f, -12f, -90f), (-22f, 25f, 90f) }) LampPost(yard, x, z, turn);

            // Kleinkram an der Südwand
            Stack(yard, -4.9f, -1.2f, 90f, 81, 4);
            Stack(yard, -13f, -1.3f, 90f, 82, 0);
            EmptyPallets(yard, -14.7f, -1.3f, 87f, 7);
            CableDrum(yard, -17.4f, -1.6f, 12f, 0.8f);
            CableDrum(yard, -16.2f, -3.2f, 60f, 0.55f);
            Barrel(yard, new Vector3(4.2f, 0f, -0.75f), teal);
            Barrel(yard, new Vector3(4.9f, 0f, -0.8f), coral);
            Crate(yard, new Vector3(6f, 0f, -1.2f), 0.95f, 9f);
            Crate(yard, new Vector3(13f, 0f, -1.2f), 1.1f, -7f);
            Crate(yard, new Vector3(13.05f, 1.1f, -1.2f), 0.7f, 18f);
            var bench = Furniture(yard, "Pausenbank", 2.6f, -0.75f, South);
            Timber(bench, "Sitz", new Vector3(1.6f, 0.06f, 0.36f), new Vector3(0f, 0.45f, 0f), wood);
            foreach (int side in new[] { -1, 1 }) Block(bench, "Fuß", new Vector3(0.08f, 0.42f, 0.3f), new Vector3(side * 0.6f, 0.21f, 0f), concreteDark, 0.02f);
            // Betonleitwände als erste Deckung im Hof
            foreach (var (x, z, turn) in new[] { (-4.6f, -7.4f, 12f), (4.4f, -6.6f, -8f), (18f, -9.4f, 4f), (-13.4f, -8.6f, -5f) })
            {
                var block = Empty(yard, "Leitwand", new Vector3(x, 0f, z));
                block.localEulerAngles = new Vector3(0f, turn, 0f);
                Solid(block, "Fuß", new Vector3(2.4f, 0.28f, 0.56f), Vector3.up * 0.14f, concreteLight, 0.05f);
                Solid(block, "Wand", new Vector3(2.4f, 0.62f, 0.26f), Vector3.up * 0.55f, concreteLight, 0.04f);
                for (int i = 0; i < 4; i++) Bar(block, "Warnfeld", new Vector3(0.3f, 0.16f, 0.27f), new Vector3(-0.9f + i * 0.6f, 0.68f, 0f), i % 2 == 0 ? amber : black);
            }
        }

        static void Quay(Transform parent, Vector2 from, Vector2 to)
        {
            var root = WallRoot(parent, "Kaimauer", from, to, out float length);
            Part(root, "Mauer", MeshFactory.Box(new Vector3(length + 0.6f, 3f, 0.5f), 0.02f), concreteDark, new Vector3(length * 0.5f, -1.5f, -0.05f));
            for (int i = 0; i < Mathf.RoundToInt(length / 4f); i++)
            {
                float at = (i + 0.5f) * length / Mathf.RoundToInt(length / 4f);
                Part(root, "Deckstein", MeshFactory.Box(new Vector3(length / Mathf.RoundToInt(length / 4f) - 0.03f, 0.2f, 0.9f), 0.03f), concreteLight, new Vector3(at, -0.04f, 0.15f));
                Part(root, "Fender", MeshFactory.Ring(12, 0.48f, 0.24f, 0.24f), black, new Vector3(at, -0.75f, -0.42f));
                if (i % 2 == 1) continue;
                Part(root, "Poller", MeshFactory.Cylinder(10, 0.17f, 0.14f, 0.42f), gun, new Vector3(at, 0.25f, 0.3f));
                Part(root, "Pollerkopf", MeshFactory.Cylinder(10, 0.2f, 0.25f, 0.12f), gun, new Vector3(at, 0.5f, 0.3f));
            }
            Barrier(root, new Vector3(length, 4f, 0.3f), new Vector3(length * 0.5f, 2f, 0.1f));
        }

        static void Fence(Transform parent, Vector2 from, Vector2 to)
        {
            var root = WallRoot(parent, "Zaun", from, to, out float length);
            Part(root, "Sockel", MeshFactory.Box(new Vector3(length, 0.5f, 0.25f), 0.02f), concreteLight, new Vector3(length * 0.5f, 0.2f, 0f));
            int posts = Mathf.RoundToInt(length / 2.6f);
            for (int i = 0; i <= posts; i++) Bar(root, "Zaunpfahl", new Vector3(0.08f, 2.2f, 0.08f), new Vector3(i * length / posts, 1.3f, 0f), steel);
            foreach (float y in new[] { 0.6f, 2.3f }) Bar(root, "Zaunholm", new Vector3(length, 0.05f, 0.05f), new Vector3(length * 0.5f, y, 0f), steel);
            int bars = Mathf.RoundToInt(length / 0.32f);
            for (int i = 0; i < bars; i++) Bar(root, "Zaunstab", new Vector3(0.025f, 1.75f, 0.025f), new Vector3((i + 0.5f) * length / bars, 1.45f, 0f), steel);
            Barrier(root, new Vector3(length, 4f, 0.3f), new Vector3(length * 0.5f, 2f, 0f));
        }

        static void LampPost(Transform parent, float x, float z, float turn)
        {
            var root = Furniture(parent, "Hofleuchte", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(0.2f, 6f, 0.2f), Vector3.up * 3f);
            Part(root, "Fundament", MeshFactory.Cylinder(8, 0.3f, 0.26f, 0.3f), concreteLight, Vector3.up * 0.14f);
            Part(root, "Mast", MeshFactory.Cylinder(8, 0.09f, 0.055f, 6f), steel, Vector3.up * 3f);
            Strut(root, "Ausleger", new Vector3(0f, 5.9f, 0f), new Vector3(0f, 6.2f, 1.1f), 0.07f, 0.07f, steel);
            Block(root, "Leuchtenkopf", new Vector3(0.26f, 0.12f, 0.6f), new Vector3(0f, 6.2f, 1.3f), gun, 0.03f);
            Block(root, "Leuchtmittel", new Vector3(0.2f, 0.03f, 0.5f), new Vector3(0f, 6.13f, 1.3f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), 0.008f);
        }

        /// <summary>Portalkran auf den Schienen am Westkai, der Ausleger ragt über das Schiff.</summary>
        static void PortalCrane(Transform parent, Vector3 position)
        {
            var root = Empty(parent, "Portalkran", position);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    var foot = new Vector3(x * 4f, 0f, z * 4f);
                    Strut(root, "Bein", foot + Vector3.up * 0.9f, new Vector3(x * 3.2f, 13f, z * 2.2f), 0.55f, 0.55f, amber);
                    Metal(root, "Fahrwerk", new Vector3(0.7f, 0.8f, 2f), foot + Vector3.up * 0.5f, gun, 0.08f);
                    foreach (float at in new[] { -0.6f, 0.6f }) Part(root, "Laufrad", MeshFactory.Cylinder(10, 0.26f, 0.26f, 0.3f), gunLight, foot + new Vector3(0f, 0.26f, at), new Vector3(0f, 0f, 90f));
                }
                Strut(root, "Verband", new Vector3(x * 3.75f, 4f, -3.45f), new Vector3(x * 3.4f, 10f, 2.6f), 0.22f, 0.22f, amber);
                Strut(root, "Verband", new Vector3(x * 3.75f, 4f, 3.45f), new Vector3(x * 3.4f, 10f, -2.6f), 0.22f, 0.22f, amber);
                Strut(root, "Riegel", new Vector3(x * 3.2f, 13f, -2.6f), new Vector3(x * 3.2f, 13f, 2.6f), 0.5f, 0.7f, amber);
            }
            foreach (int z in new[] { -1, 1 })
            {
                Strut(root, "Ausleger", new Vector3(5f, 13.6f, z * 1.3f), new Vector3(-24f, 13.6f, z * 1.3f), 0.35f, 0.8f, amber);
                Strut(root, "Portalriegel", new Vector3(-3.3f, 12.6f, z * 2.3f), new Vector3(3.3f, 12.6f, z * 2.3f), 0.4f, 0.6f, amber);
                Strut(root, "Mastbein", new Vector3(1.5f, 13.9f, z * 1.3f), new Vector3(0f, 20f, 0f), 0.35f, 0.35f, amber);
                Strut(root, "Abspannung", new Vector3(0f, 20f, 0f), new Vector3(-20f, 14f, z * 1.2f), 0.1f, 0.1f, gun);
                Strut(root, "Abspannung", new Vector3(0f, 20f, 0f), new Vector3(4.6f, 14f, z * 1.2f), 0.1f, 0.1f, gun);
            }
            for (int i = 0; i < 14; i++) Bar(root, "Auslegersprosse", new Vector3(0.18f, 0.18f, 2.6f), new Vector3(4.4f - i * 2.1f, 13.7f, 0f), amber);
            Block(root, "Katze", new Vector3(2f, 0.8f, 2.2f), new Vector3(-13f, 13f, 0f), gun, 0.08f);
            Block(root, "Kabine", new Vector3(1.7f, 1.8f, 1.6f), new Vector3(-10.6f, 11.9f, 0.6f), linen, 0.08f);
            Block(root, "Kabinenfenster", new Vector3(1.74f, 0.9f, 1.64f), new Vector3(-10.6f, 12.1f, 0.6f), glass, 0.05f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) Bar(root, "Seil", new Vector3(0.05f, 6f, 0.05f), new Vector3(-13f + x * 0.8f, 9.6f, z * 0.8f), black);
            Block(root, "Greifrahmen", new Vector3(2.3f, 0.35f, 5.6f), new Vector3(-13f, 6.6f, 0f), coral, 0.06f);
        }

        // --- Ferne ---------------------------------------------------------------------------

        static void HarborDistance(Transform far)
        {
            var water = Palette.Lit("Hafenwasser", Palette.Hex("4F7F86"), 0.82f);
            var ripple = Palette.Lit("Wellenkamm", Palette.Hex("6E9A9C"), 0.7f);
            var shore = Palette.Lit("Fernes Ufer", Palette.Hex("8D8A78"), 0f);
            var town = Palette.Lit("Ferne Häuser", Palette.Hex("B99C84"), 0f);
            var townDark = Palette.Lit("Ferne Dächer", Palette.Hex("8F6C5E"), 0f);
            Bar(far, "Wasser", new Vector3(360f, 0.1f, 300f), new Vector3(-40f, WaterLevel - 0.05f, -10f), water);
            Bar(far, "Festland", new Vector3(140f, 1f, 260f), new Vector3(YardEast + 70f, -0.55f, 40f), shore);
            Bar(far, "Festland Nord", new Vector3(84f, 1f, 120f), new Vector3(3f, -0.55f, YardNorth + 60f), shore);
            var random = new System.Random(8);
            for (int i = 0; i < 260; i++)
            {
                bool south = i % 3 > 0;
                float x = south ? -90f + (float)random.NextDouble() * 170f : QuayWest - 3f - (float)random.NextDouble() * 60f, z = south ? QuaySouth - 2f - (float)random.NextDouble() * 55f : -20f + (float)random.NextDouble() * 80f;
                Part(far, "Welle", MeshFactory.Box(new Vector3(1.2f + random.Next(4) * 0.7f, 0.04f, 0.16f), 0.01f), ripple, new Vector3(x, WaterLevel + 0.01f, z), new Vector3(0f, random.Next(-14, 15), 0f));
            }

            // Frachter am Westkai
            var ship = Empty(far, "Frachter", new Vector3(-46.5f, WaterLevel, 14f));
            Part(ship, "Rumpf", MeshFactory.Profile("Schiffsrumpf", new[] { new Vector2(-27f, -1f), new Vector2(24f, -1f), new Vector2(31f, 5.6f), new Vector2(-28f, 5f) }, 11f, 0.1f), navy, Vector3.zero);
            Part(ship, "Wasserpass", MeshFactory.Box(new Vector3(11.2f, 0.9f, 51f), 0.05f), roofTile, new Vector3(0f, 0.35f, -1.4f));
            Part(ship, "Schanzkleid", MeshFactory.Box(new Vector3(11.3f, 0.35f, 57f), 0.05f), linen, new Vector3(0f, 5f, 0.6f));
            Block(ship, "Aufbauten", new Vector3(9f, 8f, 7f), new Vector3(0f, 9f, -21f), linen, 0.2f);
            Block(ship, "Brücke", new Vector3(11f, 2.2f, 4.5f), new Vector3(0f, 14f, -20.4f), linen, 0.2f);
            Block(ship, "Brückenfenster", new Vector3(11.1f, 0.8f, 4.6f), new Vector3(0f, 14.3f, -20.4f), black, 0.05f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++) foreach (int side in new[] { -1, 1 }) Bar(ship, "Bullauge", new Vector3(0.06f, 0.7f, 0.7f), new Vector3(side * 4.51f, 7f + row * 2f, -23.4f + i * 1.6f), black);
            Part(ship, "Schornstein", MeshFactory.Cylinder(10, 1.1f, 0.95f, 3.6f), coral, new Vector3(0f, 15.6f, -24f));
            var paints = new[] { roofTile, teal, amber, sage, navy, coral };
            for (int z = 0; z < 6; z++)
                for (int x = 0; x < 4; x++)
                {
                    int levels = 1 + random.Next(3);
                    for (int level = 0; level < levels; level++) Block(ship, "Decksladung", new Vector3(2.44f, 2.55f, 6f), new Vector3(-3.75f + x * 2.5f, 6.5f + level * 2.6f, -12f + z * 6.3f), paints[random.Next(paints.Length)], 0.05f);
                }

            // Gegenüberliegendes Ufer mit Speichern und Hügeln, im Norden und Osten die Stadt
            for (int i = 0; i < 22; i++)
            {
                float x = -120f + i * 11f, tall = 5f + random.Next(6) * 1.5f, wide = 8f + random.Next(4) * 1.2f;
                Part(far, "Ufer", MeshFactory.Box(new Vector3(12f, 2.4f, 12f), 0.3f), shore, new Vector3(x, WaterLevel + 1f, -86f));
                SkylineHouse(far, new Vector3(x, 0f, -86f), wide, tall, i % 3, town, townDark);
            }
            for (int i = 0; i < 12; i++) Part(far, "Hügel", MeshFactory.Cylinder(9, 26f, 9f, 9f + i % 4 * 3f), hedge, new Vector3(-150f + i * 27f, 1f, -120f - i % 3 * 6f), new Vector3(0f, i * 31f, 0f));
            for (int i = 0; i < 13; i++) SkylineHouse(far, new Vector3(-34f + i * 13f, 0f, 56f + i % 3 * 7f), 9f + i % 2 * 2f, 7f + random.Next(6) * 1.6f, i % 3, town, townDark);
            for (int i = 0; i < 9; i++) SkylineHouse(far, new Vector3(62f + i % 3 * 8f, 0f, -14f + i * 11f), 9f, 6f + random.Next(6) * 1.6f, i % 3, town, townDark);
            foreach (var (x, z) in new[] { (50f, -14f), (52f, 2f), (49f, 18f), (51f, 30f), (-20f, 41f), (-2f, 42f), (16f, 40f), (35f, 43f) }) Tree(far, new Vector3(x, 0f, z), 1.6f + x % 3f * 0.2f, x * 13f, true);
            // Leuchtturm auf der Mole
            var tower = Empty(far, "Leuchtturm", new Vector3(-62f, WaterLevel, -58f));
            Part(tower, "Mole", MeshFactory.Box(new Vector3(26f, 3f, 5f), 0.3f), concreteDark, new Vector3(-8f, 0.8f, 0f));
            for (int i = 0; i < 5; i++) Part(tower, "Turm", MeshFactory.Cylinder(10, 2f - i * 0.22f, 1.78f - i * 0.22f, 2.8f), i % 2 == 0 ? linen : coral, new Vector3(0f, 3.6f + i * 2.8f, 0f));
            Part(tower, "Laterne", MeshFactory.Cylinder(10, 0.8f, 0.8f, 1.4f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), new Vector3(0f, 16.9f, 0f));
            Part(tower, "Haube", MeshFactory.Cylinder(10, 1.2f, 0.1f, 1.1f), coral, new Vector3(0f, 18.1f, 0f));
        }

        /// <summary>Haus der fernen Kulisse: Speicher mit Satteldach, Flachbau oder Halle mit Schornstein.</summary>
        static void SkylineHouse(Transform parent, Vector3 position, float width, float height, int kind, Material wall, Material roof)
        {
            var root = Empty(parent, "Kulisse", position);
            Part(root, "Haus", MeshFactory.Box(new Vector3(width, height, 8f), 0.05f), wall, Vector3.up * (height * 0.5f));
            if (kind == 1) Part(root, "Dach", MeshFactory.Box(new Vector3(width + 0.5f, 0.5f, 8.5f), 0.05f), roof, Vector3.up * (height + 0.2f));
            else Part(root, "Dach", MeshFactory.Profile($"Kulissendach {width:0.0}", new[] { new Vector2(-4.4f, 0f), new Vector2(4.4f, 0f), new Vector2(0f, 3f) }, width + 0.5f, 0.02f), roof, Vector3.up * height);
            if (kind == 2) Part(root, "Schornstein", MeshFactory.Cylinder(8, 0.7f, 0.5f, 8f), roof, new Vector3(width * 0.3f, height + 3f, 2f));
            for (float y = 1.6f; y < height - 1f; y += 2f)
                for (float x = -width * 0.5f + 1.2f; x < width * 0.5f - 0.6f; x += 1.7f)
                    foreach (int side in new[] { -1, 1 }) Bar(root, "Fenster", new Vector3(0.7f, 1f, 0.1f), new Vector3(x, y, side * 4f), roof);
        }
    }
}
