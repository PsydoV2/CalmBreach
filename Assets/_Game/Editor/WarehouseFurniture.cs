using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Inhalt der Lagerhalle: Hochregale, Waren als Deckung, Fahrzeuge, Werkstatt und Büros, dazu Posten, Verstecke und die Bombe.
    /// Waren im Regal teilen sich je Zeile ein Objekt mit vielen Kollisionsformen, so bleiben es wenige Zeichenaufrufe.
    /// </summary>
    public static partial class RangeBuilder
    {
        const float RackDepth = 1.1f, Bay = 2.7f;
        static readonly float[] RackLevels = { 0f, 1.7f, 3.4f };

        // --- Regale -----------------------------------------------------------------

        static void HallRacks(Transform racks)
        {
            int seed = 3;
            foreach (float x in new[] { -16.9f, -12.7f, -11.3f, -7.25f })
                foreach (float z in new[] { 4f, 11.6f }) Rack(racks, x, z, seed++);
        }

        /// <summary>Palettenregal mit zwei Feldern entlang Z. Einzelne Felder am Boden bleiben leer, dort kommt man geduckt hindurch.</summary>
        static void Rack(Transform parent, float x, float z, int seed)
        {
            var random = new System.Random(seed);
            var frame = Empty(parent, "Regalgestell", new Vector3(x, 0f, z));
            frame.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            var stock = Empty(parent, "Regalware", new Vector3(x, 0f, z));
            stock.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;
            const float height = 4.75f, half = RackDepth * 0.5f - 0.04f;
            for (int i = 0; i < 3; i++)
            {
                float at = i * Bay;
                foreach (int side in new[] { -1, 1 })
                {
                    Bar(frame, "Ständer", new Vector3(0.08f, height, 0.09f), new Vector3(side * half, height * 0.5f, at), teal);
                    Shape(frame, new Vector3(0.09f, height, 0.1f), new Vector3(side * half, height * 0.5f, at));
                    Bar(frame, "Fuß", new Vector3(0.15f, 0.02f, 0.15f), new Vector3(side * half, 0.01f, at), gunLight);
                }
                for (int brace = 0; brace < 5; brace++)
                {
                    float y = 0.3f + brace * 0.9f, lean = brace % 2 == 0 ? 1f : -1f;
                    Strut(frame, "Strebe", new Vector3(-half * lean, y, at), new Vector3(half * lean, y + 0.85f, at), 0.035f, 0.035f, teal);
                }
            }
            for (int level = 1; level < RackLevels.Length; level++)
            {
                float y = RackLevels[level];
                foreach (int side in new[] { -1, 1 })
                {
                    Bar(frame, "Holm", new Vector3(0.05f, 0.13f, Bay * 2f), new Vector3(side * half, y - 0.085f, Bay), coral);
                    Shape(frame, new Vector3(0.06f, 0.13f, Bay * 2f), new Vector3(side * half, y - 0.085f, Bay));
                    for (int bay = 0; bay < 2; bay++) Bar(frame, "Etikett", new Vector3(0.055f, 0.07f, 0.16f), new Vector3(side * half, y - 0.085f, (bay + 0.5f) * Bay), linen);
                }
                for (int board = 0; board < 18; board++) Bar(stock, "Regalbrett", new Vector3(RackDepth - 0.1f, 0.025f, 0.2f), new Vector3(0f, y - 0.0125f, 0.16f + board * 0.299f), rawWood);
                Shape(stock, new Vector3(RackDepth - 0.1f, 0.03f, Bay * 2f - 0.1f), new Vector3(0f, y - 0.015f, Bay));
            }
            int empty = seed % 4;
            for (int level = 0; level < RackLevels.Length; level++)
                for (int slot = 0; slot < 4; slot++)
                {
                    if (level == 0 ? slot / 2 == empty / 2 && seed % 2 == 0 : random.Next(7) == 0) continue;
                    var at = new Vector3(0f, RackLevels[level], 0.71f + slot * 1.28f + slot / 2 * 0.14f);
                    float tall = Load(stock, at, random.Next(6), random, level == 2 ? 1.3f : 1.35f);
                    Shape(stock, new Vector3(0.96f, tall, 1.14f), at + Vector3.up * (tall * 0.5f));
                }
        }

        /// <summary>Weitere Kollisionsform an einem Sammelobjekt.</summary>
        static void Shape(Transform root, Vector3 size, Vector3 center)
        {
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.size = size;
            shape.center = center;
        }

        // --- Waren --------------------------------------------------------------------

        static void Pallet(Transform root, Vector3 at)
        {
            for (int i = 0; i < 5; i++) Bar(root, "Palettenbrett", new Vector3(0.98f, 0.022f, 0.16f), at + new Vector3(0f, 0.133f, -0.5f + i * 0.25f), rawWood);
            for (int i = -1; i <= 1; i++)
            {
                Bar(root, "Palettenklotz", new Vector3(0.1f, 0.1f, 1.16f), at + new Vector3(i * 0.42f, 0.072f, 0f), wood);
                Bar(root, "Palettenkufe", new Vector3(0.1f, 0.022f, 1.18f), at + new Vector3(i * 0.42f, 0.011f, 0f), rawWood);
            }
        }

        /// <summary>Beladene Palette, 1 m in X und 1,2 m in Z. Gibt die Höhe zurück. kind: Kartons, Fässer, Säcke, Folie, Kiste, gemischt.</summary>
        static float Load(Transform root, Vector3 at, int kind, System.Random random, float limit)
        {
            const float deck = 0.145f;
            Pallet(root, at);
            Material Tone() => random.Next(3) == 0 ? kraftDark : kraft;
            void Carton(Vector3 size, Vector3 center)
            {
                Bar(root, "Karton", size - Vector3.one * 0.008f, center, Tone());
                Bar(root, "Klebeband", new Vector3(0.05f, size.y - 0.004f, size.z - 0.004f), center, sand);
                if (random.Next(3) == 0) Bar(root, "Aufkleber", new Vector3(size.x - 0.004f, size.y * 0.3f, size.z * 0.3f), center + new Vector3(0f, size.y * 0.1f, size.z * 0.18f), linen);
            }
            switch (kind)
            {
                case 1:
                {
                    var color = new[] { teal, amber, coral, navy }[random.Next(4)];
                    foreach (float x in new[] { -0.245f, 0.245f })
                        foreach (float z in new[] { -0.29f, 0.29f })
                        {
                            var foot = at + new Vector3(x, deck, z);
                            Part(root, "Fass", MeshFactory.Cylinder(10, 0.23f, 0.23f, 0.8f), color, foot + Vector3.up * 0.4f);
                            foreach (float y in new[] { 0.03f, 0.28f, 0.53f, 0.78f }) Part(root, "Sicke", MeshFactory.Cylinder(10, 0.242f, 0.242f, 0.03f), color, foot + Vector3.up * y);
                            Part(root, "Deckel", MeshFactory.Cylinder(10, 0.2f, 0.2f, 0.01f), gunLight, foot + Vector3.up * 0.803f);
                        }
                    return deck + 0.81f;
                }
                case 2:
                {
                    int rows = 4 + random.Next(2);
                    for (int row = 0; row < rows; row++)
                        for (int i = 0; i < 4; i++)
                        {
                            var spot = new Vector3((i % 2 - 0.5f) * 0.47f, deck + 0.075f + row * 0.145f, (i / 2 - 0.5f) * 0.57f);
                            Part(root, "Sack", MeshFactory.Box(new Vector3(0.46f, 0.15f, 0.56f), 0.05f), row % 2 == 0 ? sack : linen, at + spot, new Vector3(0f, random.Next(-4, 5), 0f));
                        }
                    return deck + rows * 0.145f + 0.01f;
                }
                case 3:
                {
                    float tall = Mathf.Min(limit - deck, 0.85f + random.Next(4) * 0.1f);
                    Part(root, "Folie", MeshFactory.Box(new Vector3(0.94f, tall, 1.12f), 0.03f, 0.96f), foil, at + Vector3.up * (deck + tall * 0.5f));
                    for (int i = 0; i < 4; i++) Bar(root, "Umreifung", new Vector3(0.95f, 0.02f, 1.13f), at + Vector3.up * (deck + tall * (0.12f + i * 0.2f)), tileDark);
                    Bar(root, "Lieferschein", new Vector3(0.96f, 0.2f, 0.16f), at + new Vector3(0f, deck + tall * 0.55f, 0.2f), linen);
                    return deck + tall;
                }
                case 4:
                {
                    float tall = Mathf.Min(limit - deck, 0.95f);
                    var middle = at + Vector3.up * (deck + tall * 0.5f);
                    Bar(root, "Kiste", new Vector3(0.88f, tall - 0.02f, 1.06f), middle, wood);
                    for (int i = 0; i < 4; i++) Bar(root, "Kistenfuge", new Vector3(0.886f, 0.012f, 1.066f), at + Vector3.up * (deck + tall * (i + 1) / 5f), darkWood);
                    foreach (int x in new[] { -1, 1 })
                        foreach (int z in new[] { -1, 1 }) Bar(root, "Kistenpfosten", new Vector3(0.1f, tall, 0.1f), middle + new Vector3(x * 0.41f, 0f, z * 0.5f), darkWood);
                    foreach (int y in new[] { -1, 1 }) Bar(root, "Kistenrahmen", new Vector3(0.92f, 0.09f, 1.1f), middle + Vector3.up * (y * (tall * 0.5f - 0.045f)), darkWood);
                    return deck + tall;
                }
                case 5:
                {
                    Carton(new Vector3(0.94f, 0.42f, 0.56f), at + new Vector3(0f, deck + 0.21f, -0.29f));
                    Carton(new Vector3(0.46f, 0.55f, 0.56f), at + new Vector3(-0.24f, deck + 0.275f, 0.29f));
                    Carton(new Vector3(0.46f, 0.38f, 0.56f), at + new Vector3(0.24f, deck + 0.19f, 0.29f));
                    Carton(new Vector3(0.5f, 0.34f, 0.5f), at + new Vector3(-0.1f, deck + 0.59f, -0.28f));
                    return deck + 0.6f;
                }
                default:
                {
                    int rows = limit > 1.32f ? 3 : 2;
                    float tall = 0.36f;
                    for (int row = 0; row < rows; row++)
                        for (int i = 0; i < 4; i++)
                        {
                            if (row == rows - 1 && i == 3 && random.Next(2) == 0) continue;
                            Carton(new Vector3(0.475f, tall, 0.565f), at + new Vector3((i % 2 - 0.5f) * 0.48f, deck + (row + 0.5f) * tall, (i / 2 - 0.5f) * 0.57f));
                        }
                    return deck + rows * tall;
                }
            }
        }

        /// <summary>Palette frei im Raum. level 2 setzt eine zweite obendrauf.</summary>
        static void Stack(Transform parent, float x, float z, float turn, int seed, params int[] kinds)
        {
            var random = new System.Random(seed);
            var root = Furniture(parent, "Palette", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = kinds[0] == 1 ? SurfaceKind.Metall : SurfaceKind.Holz;
            float y = 0f;
            foreach (int kind in kinds) y += Load(root, Vector3.up * y, kind, random, 1.4f);
            Shape(root, new Vector3(0.96f, y, 1.14f), Vector3.up * (y * 0.5f));
        }

        static void EmptyPallets(Transform parent, float x, float z, float turn, int count)
        {
            var root = Furniture(parent, "Palettenstapel", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;
            for (int i = 0; i < count; i++) Pallet(root, new Vector3(i % 3 * 0.012f, i * 0.145f, i % 2 * 0.02f));
            Shape(root, new Vector3(1f, count * 0.145f, 1.18f), Vector3.up * (count * 0.0725f));
        }

        /// <summary>Einzelner Karton, geht bei einem Treffer dumpf kaputt und bleibt es.</summary>
        static void Carton(Transform parent, Vector3 position, Vector3 size, float turn)
        {
            var root = Empty(parent, "Karton", position + Vector3.up * (size.y * 0.5f));
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            Block(root, "Pappe", size, Vector3.zero, kraft, 0.006f);
            Bar(root, "Klebeband", new Vector3(0.05f, size.y + 0.004f, size.z + 0.004f), Vector3.zero, sand);
            Bar(root, "Aufkleber", new Vector3(size.x * 0.3f, size.y * 0.35f, size.z + 0.006f), new Vector3(size.x * 0.22f, size.y * 0.12f, 0f), linen);
            root.gameObject.AddComponent<BoxCollider>().size = size;
            root.gameObject.layer = Layers.Target;
            var breakable = root.gameObject.AddComponent<Breakable>();
            breakable.dull = true;
            breakable.returnDelay = 0f;
            breakable.shardColor = kraft.GetColor("_BaseColor");
        }

        /// <summary>Hohle Lattenkiste: verdeckt, aber Kugeln schlagen sichtbare Löcher hindurch.</summary>
        static void HollowCrate(Transform parent, float x, float z, float turn, float width, float height)
        {
            var root = Furniture(parent, "Lattenkiste", x, z, turn);
            for (int side = 0; side < 4; side++)
            {
                var face = Empty(root, "Seite");
                face.localEulerAngles = new Vector3(0f, side * 90f, 0f);
                Panel(face, "Bretter", new Vector3(width - 0.08f, height, 0.035f), new Vector3(0f, height * 0.5f, width * 0.5f - 0.02f), wood, rawWood, true);
                foreach (float y in new[] { 0.06f, height - 0.06f }) Block(face, "Leiste", new Vector3(width + 0.02f, 0.1f, 0.03f), new Vector3(0f, y, width * 0.5f + 0.012f), darkWood);
                Block(face, "Eckpfosten", new Vector3(0.09f, height + 0.02f, 0.09f), new Vector3(width * 0.5f - 0.03f, height * 0.5f, width * 0.5f - 0.03f), darkWood);
            }
            Panel(root, "Deckel", new Vector3(width, 0.035f, width), new Vector3(0f, height + 0.018f, 0f), wood, rawWood, true);
        }

        static void CableDrum(Transform parent, float x, float z, float turn, float radius)
        {
            var root = Furniture(parent, "Kabeltrommel", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;
            var lie = new Vector3(90f, 0f, 0f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(root, "Scheibe", MeshFactory.Cylinder(16, radius, radius, 0.07f), wood, new Vector3(0f, radius, side * 0.42f), lie);
                Part(root, "Nabe", MeshFactory.Cylinder(8, 0.12f, 0.12f, 0.03f), gunLight, new Vector3(0f, radius, side * 0.465f), lie);
                for (int i = 0; i < 3; i++) Bar(root, "Brettfuge", new Vector3(radius * 1.8f, 0.014f, 0.006f), new Vector3(0f, radius + (i - 1) * radius * 0.42f, side * 0.456f), darkWood);
            }
            Part(root, "Kabel", MeshFactory.Cylinder(16, radius * 0.74f, radius * 0.74f, 0.78f), black, new Vector3(0f, radius, 0f), lie);
            for (int i = 0; i < 7; i++) Part(root, "Windung", MeshFactory.Cylinder(16, radius * 0.77f, radius * 0.77f, 0.07f), gun, new Vector3(0f, radius, -0.33f + i * 0.11f), lie);
            Shape(root, new Vector3(radius * 1.7f, radius * 1.85f, 0.94f), new Vector3(0f, radius * 0.93f, 0f));
        }

        static void HallStores(Transform stores)
        {
            // Deckungen von Süd nach Nord, immer versetzt: Von jeder erreicht man die nächste mit wenigen Schritten.
            Crate(stores, new Vector3(-1.9f, 0f, 3.5f), 1.15f, 8f);
            Crate(stores, new Vector3(-3.15f, 0f, 3.8f), 0.85f, -14f);
            Crate(stores, new Vector3(-1.95f, 1.15f, 3.55f), 0.6f, 31f);
            // Wareneingang: Hohe Paletten schirmen die Tür ab. Wer hereinkommt, wird höchstens aus der Mitte gesehen und tritt selbst um die Ecke.
            Stack(stores, 2.7f, 2.1f, 0f, 14, 0, 3);
            Stack(stores, 2.72f, 3.34f, 2f, 15, 3, 0);
            Stack(stores, 0.8f, 6f, 90f, 13, 3, 0);
            Stack(stores, 2.05f, 6.04f, 91f, 16, 4, 0);
            EmptyPallets(stores, 3.95f, 3.1f, 4f, 8);
            Carton(stores, new Vector3(3.95f, 1.17f, 3.1f), new Vector3(0.42f, 0.3f, 0.34f), 20f);
            Stack(stores, 5.2f, 6.1f, 12f, 4, 1);
            Barrel(stores, new Vector3(6.2f, 0f, 6.6f), teal);
            Barrel(stores, new Vector3(6.05f, 0f, 5.75f), amber);
            Crate(stores, new Vector3(-3.1f, 0f, 8.1f), 1.2f, -6f);
            Crate(stores, new Vector3(-2f, 0f, 8.6f), 0.7f, 22f);
            Stack(stores, 1.2f, 8.5f, 90f, 7, 2, 2);
            HollowCrate(stores, 5f, 10.2f, 9f, 1.25f, 1.35f);
            Crate(stores, new Vector3(-1.3f, 0f, 12.2f), 1.15f, 4f);
            Crate(stores, new Vector3(-0.15f, 0f, 12.5f), 0.8f, -18f);
            CableDrum(stores, -3.6f, 13.8f, 70f, 0.72f);
            CableDrum(stores, -2.7f, 16.5f, 15f, 0.55f);
            Forklift(stores, 3.4f, 14.2f, 205f, coral, 0.25f, 0);
            Stack(stores, -1.6f, 18.3f, 0f, 21, 3);
            Stack(stores, 5.6f, 17.4f, 88f, 23, 0);
            EmptyPallets(stores, 7f, 18f, 10f, 5);

            // Osten: Band, Bereitstellung vor den Toren
            Conveyor(stores, 11.1f, 12.8f, 9.8f);
            Stack(stores, 8.6f, 8.3f, 90f, 31, 3);
            Stack(stores, 10.1f, 8.4f, 90f, 32, 3);
            Stack(stores, 9.3f, 4.6f, 4f, 33, 5);
            HollowCrate(stores, 15.2f, 9.6f, -7f, 1.2f, 1.3f);
            Stack(stores, 15.4f, 6.1f, 0f, 36, 0);
            Stack(stores, 16.6f, 6.2f, 3f, 37, 4);
            Stack(stores, 15f, 16.3f, 90f, 38, 2, 2);
            Stack(stores, 17.6f, 17.3f, 0f, 39, 3);
            Forklift(stores, 9.4f, 17.6f, 75f, amber, 0.12f, 4);
            Stack(stores, 17.4f, 2.4f, 0f, 41, 4, 5);
            Barrel(stores, new Vector3(19.3f, 0f, 0.65f), coral);
            Barrel(stores, new Vector3(18.6f, 0f, 0.75f), coral);
            Barrel(stores, new Vector3(19.2f, 0f, 1.35f), navy);
            PalletJack(stores, 17.9f, 13.2f, 250f);

            // Container in der Halle, einer offen
            Container(stores, new Vector3(9.25f, 0f, 23.8f), West, sage, true);
            Container(stores, new Vector3(9.4f, 2.62f, 23.8f), West, roofTile);
            Container(stores, new Vector3(15.45f, 0f, 21.25f), 0f, navy);
            Carton(stores, new Vector3(11.7f, 0.05f, 24.6f), new Vector3(0.5f, 0.4f, 0.4f), 5f);
            Carton(stores, new Vector3(11.75f, 0.45f, 24.6f), new Vector3(0.4f, 0.3f, 0.36f), -12f);
            Crate(stores, new Vector3(8.4f, 0.05f, 24.55f), 0.7f, 0f);
            Barrel(stores, new Vector3(13f, 0f, 27.3f), amber);
            Barrel(stores, new Vector3(13.7f, 0f, 27.4f), teal);
            Stack(stores, 18.9f, 26.8f, 0f, 43, 5);
            Stack(stores, 7.4f, 27.2f, 90f, 44, 0);

            // Südwesten und unter dem Steg
            Stack(stores, -13.2f, 1f, 90f, 51, 3);
            Stack(stores, -14.7f, 1f, 90f, 52, 0);
            EmptyPallets(stores, -17.8f, 1.1f, 88f, 9);
            Stack(stores, -6.2f, 1.1f, 90f, 54, 5);
            Crate(stores, new Vector3(-19.2f, 0f, 9.3f), 0.95f, 5f);
            Barrel(stores, new Vector3(-19.4f, 0f, 14f), teal);
            Barrel(stores, new Vector3(-19.4f, 0f, 14.7f), teal);
            Stack(stores, -10.4f, 19.2f, 0f, 56, 5);
            Carton(stores, new Vector3(-18.3f, 0f, 19.9f), new Vector3(0.6f, 0.45f, 0.45f), 8f);
            Carton(stores, new Vector3(-18.35f, 0.45f, 19.92f), new Vector3(0.45f, 0.35f, 0.4f), -9f);

            // Offenes Lager unter der Terrasse
            PartsShelf(stores, 0.35f, 23.6f);
            Carton(stores, new Vector3(3f, 0f, 25.9f), new Vector3(0.5f, 0.45f, 0.45f), 12f);
            WallDetails(stores);
            BridgeCrane(stores, 10.6f);
        }

        /// <summary>Niedriges Fachregal mit Kleinteilen an der Umkleidewand.</summary>
        static void PartsShelf(Transform parent, float x, float z)
        {
            var root = Furniture(parent, "Kleinteileregal", x, z, East);
            foreach (int side in new[] { -1, 0, 1 }) Timber(root, "Wange", new Vector3(0.04f, 1.9f, 0.42f), new Vector3(side * 1.2f, 0.95f, 0f), steel);
            var random = new System.Random(5);
            var tones = new[] { coral, teal, amber, kraft };
            for (int row = 0; row < 5; row++)
            {
                Timber(root, "Boden", new Vector3(2.4f, 0.03f, 0.4f), new Vector3(0f, 0.12f + row * 0.42f, 0f), steel);
                for (int i = 0; i < 10; i++)
                    if (random.Next(5) > 0 && row < 4) Block(root, "Sichtlagerkasten", new Vector3(0.19f, 0.17f, 0.32f), new Vector3(-1.07f + i * 0.215f + i / 5 * 0.06f, 0.225f + row * 0.42f, 0.02f), tones[(row + i / 5) % 4], 0.015f);
            }
        }

        static void Forklift(Transform parent, float x, float z, float turn, Material paint, float lift, int load)
        {
            var root = Furniture(parent, "Gabelstapler", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(1.1f, 1.02f, 1.9f), new Vector3(0f, 0.6f, -0.2f));
            Shape(root, new Vector3(0.95f, 2.1f, 0.16f), new Vector3(0f, 1.1f, 0.86f));
            Shape(root, new Vector3(1.05f, 0.06f, 1.3f), new Vector3(0f, 2.12f, -0.2f));
            Block(root, "Rahmen", new Vector3(1.05f, 0.42f, 1.7f), new Vector3(0f, 0.42f, -0.12f), paint, 0.05f);
            Block(root, "Motorhaube", new Vector3(0.92f, 0.42f, 0.95f), new Vector3(0f, 0.82f, -0.42f), paint, 0.07f);
            Block(root, "Gegengewicht", new Vector3(1.08f, 0.72f, 0.42f), new Vector3(0f, 0.64f, -1f), gun, 0.1f);
            Block(root, "Sitz", new Vector3(0.48f, 0.12f, 0.46f), new Vector3(0f, 1.08f, -0.35f), black, 0.04f);
            Block(root, "Rückenlehne", new Vector3(0.46f, 0.5f, 0.1f), new Vector3(0f, 1.34f, -0.6f), black, 0.04f, new Vector3(-10f, 0f, 0f));
            Block(root, "Konsole", new Vector3(0.6f, 0.4f, 0.14f), new Vector3(0f, 0.92f, 0.5f), paint, 0.03f, new Vector3(-15f, 0f, 0f));
            Part(root, "Lenkrad", MeshFactory.Ring(10, 0.17f, 0.14f, 0.025f), black, new Vector3(0f, 1.24f, 0.28f), new Vector3(60f, 0f, 0f));
            Part(root, "Lenksäule", MeshFactory.Cylinder(6, 0.02f, 0.02f, 0.3f), gunLight, new Vector3(0f, 1.13f, 0.36f), new Vector3(-30f, 0f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (var (wheel, size) in new[] { (0.52f, 0.31f), (-0.86f, 0.25f) })
                {
                    Part(root, "Reifen", MeshFactory.Cylinder(12, size, size, 0.22f), black, new Vector3(side * 0.5f, size, wheel), new Vector3(0f, 0f, 90f));
                    Part(root, "Felge", MeshFactory.Cylinder(8, size * 0.52f, size * 0.52f, 0.235f), linen, new Vector3(side * 0.5f, size, wheel), new Vector3(0f, 0f, 90f));
                }
                Strut(root, "Schutzdach vorn", new Vector3(side * 0.48f, 0.7f, 0.62f), new Vector3(side * 0.46f, 2.1f, 0.38f), 0.06f, 0.06f, gun);
                Strut(root, "Schutzdach hinten", new Vector3(side * 0.48f, 0.9f, -0.88f), new Vector3(side * 0.46f, 2.1f, -0.78f), 0.06f, 0.06f, gun);
                Strut(root, "Dachholm", new Vector3(side * 0.47f, 2.12f, 0.42f), new Vector3(side * 0.47f, 2.12f, -0.82f), 0.06f, 0.06f, gun);
                Block(root, "Mastprofil", new Vector3(0.09f, 2.1f, 0.14f), new Vector3(side * 0.36f, 1.1f, 0.86f), gun, 0.01f);
                Block(root, "Gabel", new Vector3(0.11f, 0.045f, 1.1f), new Vector3(side * 0.25f, lift, 1.52f), gunLight, 0.01f);
                Block(root, "Gabelrücken", new Vector3(0.11f, 0.5f, 0.05f), new Vector3(side * 0.25f, lift + 0.24f, 0.98f), gunLight, 0.01f);
                Part(root, "Scheinwerfer", MeshFactory.Cylinder(8, 0.07f, 0.07f, 0.06f), linen, new Vector3(side * 0.44f, 1.9f, 0.5f), new Vector3(90f, 0f, 0f));
            }
            for (int i = 0; i < 6; i++) Bar(root, "Dachstab", new Vector3(0.92f, 0.03f, 0.04f), new Vector3(0f, 2.12f, -0.7f + i * 0.21f), gun);
            foreach (float y in new[] { 0.25f, 1.2f, 2.08f }) Block(root, "Mastquerträger", new Vector3(0.74f, 0.08f, 0.08f), new Vector3(0f, y, 0.86f), gun, 0.01f);
            foreach (float y in new[] { 0.08f, 0.42f }) Block(root, "Gabelträger", new Vector3(0.84f, 0.08f, 0.05f), new Vector3(0f, lift + y, 0.95f), gun, 0.01f);
            Part(root, "Hubzylinder", MeshFactory.Cylinder(8, 0.045f, 0.045f, 1.7f), brass, new Vector3(0f, 1.05f, 0.88f));
            Block(root, "Warnstreifen", new Vector3(1.09f, 0.1f, 0.43f), new Vector3(0f, 0.86f, -1f), amber, 0.02f);
            if (load == 0) { Shape(root, new Vector3(0.75f, 0.1f, 1.1f), new Vector3(0f, lift, 1.5f)); return; }
            float tall = Load(root, new Vector3(0f, lift + 0.02f, 1.62f), load, new System.Random(load), 1.4f);
            Shape(root, new Vector3(0.96f, tall + lift, 1.14f), new Vector3(0f, (tall + lift) * 0.5f, 1.62f));
        }

        static void PalletJack(Transform parent, float x, float z, float turn)
        {
            var root = Furniture(parent, "Hubwagen", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(0.56f, 0.2f, 1.5f), new Vector3(0f, 0.1f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Block(root, "Zinke", new Vector3(0.16f, 0.06f, 1.15f), new Vector3(side * 0.19f, 0.12f, 0.2f), coral, 0.015f);
                Part(root, "Rolle", MeshFactory.Cylinder(8, 0.045f, 0.045f, 0.1f), black, new Vector3(side * 0.19f, 0.045f, 0.62f), new Vector3(0f, 0f, 90f));
            }
            Block(root, "Pumpe", new Vector3(0.5f, 0.34f, 0.16f), new Vector3(0f, 0.27f, -0.44f), coral, 0.03f);
            Part(root, "Rad", MeshFactory.Cylinder(10, 0.1f, 0.1f, 0.2f), black, new Vector3(0f, 0.1f, -0.56f), new Vector3(0f, 0f, 90f));
            Strut(root, "Deichsel", new Vector3(0f, 0.3f, -0.55f), new Vector3(0f, 1.12f, -0.82f), 0.04f, 0.04f, gun);
            Block(root, "Griff", new Vector3(0.38f, 0.05f, 0.05f), new Vector3(0f, 1.14f, -0.83f), black, 0.02f);
        }

        /// <summary>Rollenbahn entlang X mit Paketen.</summary>
        static void Conveyor(Transform parent, float x, float z, float length)
        {
            var root = Furniture(parent, "Förderband", x, z, 0f);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(length, 0.16f, 0.8f), new Vector3(0f, 0.74f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Block(root, "Seitenprofil", new Vector3(length, 0.17f, 0.05f), new Vector3(0f, 0.76f, side * 0.4f), teal, 0.012f);
                Bar(root, "Führung", new Vector3(length, 0.03f, 0.03f), new Vector3(0f, 0.97f, side * 0.41f), amber);
                for (float at = -length * 0.5f + 0.3f; at < length * 0.5f; at += 1.53f)
                {
                    Bar(root, "Bein", new Vector3(0.07f, 0.7f, 0.07f), new Vector3(at, 0.35f, side * 0.36f), gun);
                    Bar(root, "Halter", new Vector3(0.03f, 0.14f, 0.03f), new Vector3(at, 0.9f, side * 0.415f), gun);
                    if (side > 0) Bar(root, "Quersteg", new Vector3(0.05f, 0.05f, 0.7f), new Vector3(at, 0.25f, 0f), gun);
                }
            }
            int rollers = Mathf.RoundToInt(length / 0.15f);
            for (int i = 0; i < rollers; i++) Part(root, "Rolle", MeshFactory.Cylinder(7, 0.045f, 0.045f, 0.75f), gunLight, new Vector3(-length * 0.5f + (i + 0.5f) * length / rollers, 0.79f, 0f), new Vector3(90f, 0f, 0f));
            Block(root, "Antrieb", new Vector3(0.6f, 0.36f, 0.5f), new Vector3(length * 0.5f - 0.7f, 0.46f, 0f), gun, 0.04f);
            Block(root, "Schaltkasten", new Vector3(0.24f, 0.32f, 0.12f), new Vector3(-length * 0.5f + 0.5f, 1.12f, -0.46f), linen, 0.02f);
            Part(root, "Taster", MeshFactory.Cylinder(8, 0.035f, 0.035f, 0.03f), coral, new Vector3(-length * 0.5f + 0.5f, 1.18f, -0.53f), new Vector3(90f, 0f, 0f));
            Part(root, "Taster", MeshFactory.Cylinder(8, 0.03f, 0.03f, 0.03f), teal, new Vector3(-length * 0.5f + 0.5f, 1.07f, -0.53f), new Vector3(90f, 0f, 0f));
            foreach (var (at, wide, tall, turn) in new[] { (-3.6f, 0.55f, 0.4f, 4f), (-2.3f, 0.42f, 0.3f, -7f), (-0.7f, 0.6f, 0.48f, 2f), (1f, 0.4f, 0.32f, 12f), (1.6f, 0.46f, 0.36f, -4f) })
                Carton(parent, new Vector3(x + at, 0.835f, z), new Vector3(wide, tall, 0.45f), turn);
        }

        /// <summary>Seecontainer, Türseite nach +Z. Offen kann man hineingehen.</summary>
        static void Container(Transform parent, Vector3 position, float turn, Material paint, bool open = false, float length = 6.06f)
        {
            const float w = 2.44f, h = 2.6f, skin = 0.06f;
            var root = Empty(parent, "Container", position);
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            if (open)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Shape(root, new Vector3(skin, h, length), new Vector3(side * (w - skin) * 0.5f, h * 0.5f, 0f));
                    Bar(root, "Seitenwand", new Vector3(skin, h - 0.1f, length - 0.1f), new Vector3(side * (w - skin) * 0.5f, h * 0.5f, 0f), paint);
                    // Die Türen liegen zurückgeklappt an der Seite.
                    Bar(root, "Tür", new Vector3(0.05f, h - 0.24f, 1.16f), new Vector3(side * (w * 0.5f + 0.07f), h * 0.5f, length * 0.5f - 0.58f), paint);
                    foreach (float bar in new[] { 0.3f, 0.75f }) Part(root, "Verschlussstange", MeshFactory.Cylinder(6, 0.018f, 0.018f, h - 0.3f), gunLight, new Vector3(side * (w * 0.5f + 0.12f), h * 0.5f, length * 0.5f - bar));
                }
                Shape(root, new Vector3(w, h, skin), new Vector3(0f, h * 0.5f, -(length - skin) * 0.5f));
                Bar(root, "Stirnwand", new Vector3(w - 0.1f, h - 0.1f, skin), new Vector3(0f, h * 0.5f, -(length - skin) * 0.5f), paint);
                Shape(root, new Vector3(w, 0.08f, length), new Vector3(0f, h - 0.04f, 0f));
                Bar(root, "Dach", new Vector3(w - 0.04f, 0.06f, length - 0.04f), new Vector3(0f, h - 0.05f, 0f), paint);
                Shape(root, new Vector3(w, 0.05f, length), new Vector3(0f, 0.025f, 0f));
                for (int i = 0; i < 8; i++) Bar(root, "Bodenbrett", new Vector3(0.28f, 0.045f, length - 0.04f), new Vector3(-1.015f + i * 0.29f, 0.0225f, 0f), i % 2 == 0 ? wood : plankDark);
            }
            else
            {
                Shape(root, new Vector3(w, h, length), new Vector3(0f, h * 0.5f, 0f));
                Bar(root, "Rumpf", new Vector3(w - 0.1f, h - 0.06f, length - 0.1f), new Vector3(0f, h * 0.5f, 0f), paint);
                Bar(root, "Türfuge", new Vector3(0.02f, h - 0.3f, 0.02f), new Vector3(0f, h * 0.5f, length * 0.5f - 0.045f), black);
                foreach (float x in new[] { -0.85f, -0.35f, 0.35f, 0.85f })
                {
                    Part(root, "Verschlussstange", MeshFactory.Cylinder(6, 0.018f, 0.018f, h - 0.3f), gunLight, new Vector3(x, h * 0.5f, length * 0.5f - 0.01f));
                    Bar(root, "Hebel", new Vector3(0.24f, 0.03f, 0.03f), new Vector3(x + 0.08f, 1.1f, length * 0.5f + 0.01f), gunLight);
                }
                Bar(root, "Prüfplakette", new Vector3(0.3f, 0.2f, 0.01f), new Vector3(0.6f, 1.55f, length * 0.5f - 0.04f), linen);
            }
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Bar(root, "Eckpfosten", new Vector3(0.12f, h, 0.12f), new Vector3(x * (w * 0.5f - 0.06f), h * 0.5f, z * (length * 0.5f - 0.06f)), paint);
                    foreach (float y in new[] { 0.06f, h - 0.06f }) Bar(root, "Eckbeschlag", new Vector3(0.17f, 0.125f, 0.19f), new Vector3(x * (w * 0.5f - 0.07f), y, z * (length * 0.5f - 0.08f)), gunLight);
                }
                foreach (float y in new[] { 0.07f, h - 0.06f }) Bar(root, "Längsholm", new Vector3(0.08f, 0.12f, length), new Vector3(x * (w * 0.5f - 0.035f), y, 0f), paint);
                int ribs = Mathf.RoundToInt((length - 0.4f) / 0.27f);
                for (int i = 0; i < ribs; i++)
                {
                    float at = -length * 0.5f + 0.33f + i * 0.27f;
                    if (open && at > length * 0.5f - 1.25f) continue;
                    Bar(root, "Sicke", new Vector3(0.05f, h - 0.24f, 0.12f), new Vector3(x * (w * 0.5f - 0.03f), h * 0.5f, at), paint);
                }
                Bar(root, "Kennung", new Vector3(0.015f, 0.32f, 1.1f), new Vector3(x * (w * 0.5f + 0.003f), h - 0.62f, open ? -1f : 1.6f), linen);
            }
            for (int i = 0; i < 8; i++) Bar(root, "Sicke Stirn", new Vector3(0.12f, h - 0.24f, 0.05f), new Vector3(-0.98f + i * 0.28f, h * 0.5f, -length * 0.5f + 0.03f), paint);
            foreach (int z in new[] { -1, 1 })
                foreach (float y in new[] { 0.07f, h - 0.06f })
                    if (!open || z < 0 || y > 1f) Bar(root, "Querholm", new Vector3(w, 0.12f, 0.08f), new Vector3(0f, y, z * (length * 0.5f - 0.035f)), paint);
        }

        /// <summary>Brückenkran zwischen den mittleren Stützen, der Haken hängt über Kopfhöhe.</summary>
        static void BridgeCrane(Transform parent, float z)
        {
            var root = Empty(parent, "Hallenkran", new Vector3(0f, 5f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Bar(root, "Kranbahn", new Vector3(0.14f, 0.24f, 19f), new Vector3(side * 3.72f, 0f, 10.2f), steel);
                Bar(root, "Schiene", new Vector3(0.05f, 0.05f, 19f), new Vector3(side * 3.72f, 0.14f, 10.2f), gunLight);
                foreach (float at in new[] { 7f, 14f }) Bar(root, "Konsole", new Vector3(0.2f, 0.16f, 0.3f), new Vector3(side * 3.82f, -0.18f, at), steel);
                Bar(root, "Kopfträger", new Vector3(0.22f, 0.26f, 1.5f), new Vector3(side * 3.72f, 0.3f, z), amber);
            }
            foreach (float at in new[] { -0.35f, 0.35f }) Bar(root, "Brücke", new Vector3(7.5f, 0.34f, 0.18f), new Vector3(0f, 0.34f, z + at), amber);
            Block(root, "Laufkatze", new Vector3(0.7f, 0.36f, 0.95f), new Vector3(0.9f, 0.62f, z), gun, 0.04f);
            Part(root, "Seiltrommel", MeshFactory.Cylinder(10, 0.15f, 0.15f, 0.5f), gunLight, new Vector3(0.9f, 0.2f, z), new Vector3(90f, 0f, 0f));
            foreach (float at in new[] { -0.05f, 0.05f }) Part(root, "Seil", MeshFactory.Cylinder(5, 0.01f, 0.01f, 1.5f), black, new Vector3(0.9f + at, -0.6f, z));
            Block(root, "Hakenflasche", new Vector3(0.2f, 0.26f, 0.14f), new Vector3(0.9f, -1.42f, z), amber, 0.03f);
            Part(root, "Haken", MeshFactory.Ring(8, 0.1f, 0.06f, 0.05f), gunLight, new Vector3(0.9f, -1.62f, z));
        }

        /// <summary>Rohre, Kanäle, Löscher, Schilder und Schaltschränke an den Wänden.</summary>
        static void WallDetails(Transform parent)
        {
            Part(parent, "Lüftungsrohr", MeshFactory.Cylinder(12, 0.27f, 0.27f, 25.5f), foil, new Vector3(9f, 5.25f, 14f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 9; i++) Part(parent, "Rohrschelle", MeshFactory.Cylinder(12, 0.295f, 0.295f, 0.06f), steel, new Vector3(9f, 5.25f, 2f + i * 3f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 4; i++) Block(parent, "Auslass", new Vector3(0.36f, 0.14f, 0.5f), new Vector3(9f, 4.95f, 5f + i * 6f), steel, 0.02f);
            foreach (float y in new[] { 2.62f, 2.74f }) Part(parent, "Leitung", MeshFactory.Cylinder(6, 0.028f, 0.028f, 20f), y > 2.7f ? brass : gunLight, new Vector3(-19.76f, y, 10.3f), new Vector3(90f, 0f, 0f));
            void Extinguisher(float x, float z, float turn)
            {
                var root = Furniture(parent, "Feuerlöscher", x, z, turn);
                Block(root, "Hinweis", new Vector3(0.24f, 0.24f, 0.012f), new Vector3(0f, 1.72f, 0f), coral, 0.004f);
                Bar(root, "Flamme", new Vector3(0.08f, 0.13f, 0.016f), new Vector3(0.03f, 1.72f, 0f), linen);
                Part(root, "Flasche", MeshFactory.Cylinder(8, 0.08f, 0.08f, 0.42f), coral, new Vector3(0f, 0.95f, 0.1f));
                Part(root, "Schulter", MeshFactory.Cylinder(8, 0.08f, 0.03f, 0.08f), coral, new Vector3(0f, 1.2f, 0.1f));
                Block(root, "Griff", new Vector3(0.04f, 0.05f, 0.16f), new Vector3(0f, 1.27f, 0.12f), black, 0.01f);
            }
            Extinguisher(1.35f, 0.17f, 0f);
            Extinguisher(-6.2f, 0.17f, 0f);
            Extinguisher(19.83f, 11f, West);
            Extinguisher(-19.83f, 17f, East);
            Extinguisher(4.6f, 27.83f, South);
            Cabinet(parent, "Schaltschrank", 3.6f, 0.36f, 0f, new Vector3(0.9f, 1.9f, 0.36f), sage, 2, 1, true);
            Cabinet(parent, "Verteiler", 4.6f, 0.32f, 0f, new Vector3(0.6f, 1.5f, 0.28f), sage, 1, 1, true);
            foreach (float x in new[] { 3.45f, 3.75f, 4.6f }) Part(parent, "Kabelrohr", MeshFactory.Cylinder(6, 0.022f, 0.022f, 1.2f), gunLight, new Vector3(x, 2.3f, 0.2f));
            // Hinweise: Vorfahrt für Stapler, Helm tragen, Notausgang
            void Sign(float x, float y, float z, float turn, Material back, bool round)
            {
                var root = Furniture(parent, "Hinweisschild", x, z, turn, y);
                Block(root, "Tafel", new Vector3(0.5f, 0.5f, 0.014f), Vector3.zero, linen, 0.004f);
                if (round) Part(root, "Kreis", MeshFactory.Cylinder(14, 0.2f, 0.2f, 0.01f), back, Vector3.forward * 0.008f, new Vector3(90f, 0f, 0f));
                else Part(root, "Raute", MeshFactory.Box(new Vector3(0.28f, 0.28f, 0.01f), 0.003f), back, Vector3.forward * 0.008f, new Vector3(0f, 0f, 45f));
                Bar(root, "Zeichen", new Vector3(0.06f, 0.18f, 0.012f), new Vector3(0f, 0.02f, 0.01f), round ? linen : black);
            }
            Sign(-1.4f, 1.8f, 0.17f, 0f, navy, true);
            Sign(-2.05f, 1.8f, 0.17f, 0f, amber, false);
            Sign(19.83f, 1.9f, 11.7f, West, amber, false);
            Sign(-16.2f, 1.8f, 20.5f, South, navy, true);
            Sign(-9.3f, 1.8f, 20.5f, South, navy, true);
            var exit = Furniture(parent, "Notausgang", 1.9f, 27.8f, South, 2.42f);
            Block(exit, "Leuchte", new Vector3(0.62f, 0.2f, 0.05f), Vector3.zero, teal, 0.01f);
            Bar(exit, "Pfeil", new Vector3(0.3f, 0.05f, 0.056f), Vector3.zero, linen);
            Bar(exit, "Männchen", new Vector3(0.05f, 0.12f, 0.056f), new Vector3(0.2f, 0f, 0f), linen);
            // Feldnummern der Regalgänge hängen von den Bindern
            foreach (var (x, label) in new[] { (-14.8f, "1"), (-9.3f, "2"), (-5.45f, "3") })
            {
                var board = Furniture(parent, "Gangschild", x, 3.4f, 0f, 3.95f);
                Block(board, "Tafel", new Vector3(0.7f, 0.7f, 0.03f), Vector3.zero, navy, 0.01f);
                Lettering(board, label, Vector3.back * 0.022f, 0.09f, paintWhite);
                Lettering(board, label, Vector3.forward * 0.022f, 0.09f, paintWhite, 180f);
                foreach (int side in new[] { -1, 1 }) Bar(board, "Kette", new Vector3(0.012f, 1.7f, 0.012f), new Vector3(side * 0.3f, 1.2f, 0f), gun);
            }
        }

        static void HallLamps(Transform parent, Transform lights)
        {
            foreach (var (x, z) in new[] { (-14.8f, 5.4f), (-14.8f, 15f), (-9.3f, 5.4f), (-9.3f, 15f), (-1f, 4.6f), (-1f, 17f), (6.4f, 4f), (6.4f, 10.8f), (6.4f, 18.6f), (14.6f, 5f), (14.6f, 12f), (14.6f, 17f), (7f, 26f), (17f, 25.2f) })
            {
                var lamp = Empty(parent, "Hallenleuchte", new Vector3(x, 4.95f, z));
                Part(lamp, "Abhängung", MeshFactory.Cylinder(5, 0.012f, 0.012f, 0.95f), black, Vector3.up * 0.65f);
                Part(lamp, "Gehäuse", MeshFactory.Cylinder(8, 0.11f, 0.09f, 0.2f), gun, Vector3.up * 0.16f);
                Part(lamp, "Schirm", MeshFactory.Cylinder(12, 0.34f, 0.12f, 0.2f), teal, Vector3.down * 0.03f);
                Part(lamp, "Leuchtmittel", MeshFactory.Cylinder(12, 0.28f, 0.28f, 0.03f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), Vector3.down * 0.13f);
                foreach (var visual in lamp.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Lamp(lights, lamp.position + Vector3.down * 0.16f, 13f, 30f);
            }
        }

        // --- Räume unten --------------------------------------------------------------

        static void FurnishRooms(Transform floor, Transform lights)
        {
            // Werkstatt
            Workbench(floor, -14.2f, 27.42f, South, 3.4f);
            var press = Furniture(floor, "Ständerbohrmaschine", -11.95f, 27.4f, South);
            press.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(press, new Vector3(0.5f, 1.8f, 0.6f), new Vector3(0f, 0.9f, 0f));
            Block(press, "Fuß", new Vector3(0.45f, 0.08f, 0.6f), new Vector3(0f, 0.04f, 0f), gun, 0.02f);
            Part(press, "Säule", MeshFactory.Cylinder(10, 0.06f, 0.06f, 1.6f), gunLight, new Vector3(0f, 0.85f, -0.16f));
            Block(press, "Tisch", new Vector3(0.4f, 0.05f, 0.4f), new Vector3(0f, 0.95f, 0.06f), gun, 0.01f);
            Block(press, "Kopf", new Vector3(0.3f, 0.36f, 0.62f), new Vector3(0f, 1.62f, 0f), sage, 0.05f);
            Part(press, "Futter", MeshFactory.Cylinder(8, 0.02f, 0.05f, 0.18f), gunLight, new Vector3(0f, 1.36f, 0.16f));
            Cabinet(floor, "Werkzeugwagen", -17.3f, 27.45f, South, new Vector3(0.8f, 1f, 0.5f), coral, 1, 5, true);
            Cabinet(floor, "Werkstattschrank", -19.55f, 27.2f, East, new Vector3(1.2f, 1.95f, 0.5f), steel, 2, 1, true);
            Shelf(floor, -18.95f, 20.86f, 0f, 1.2f, 1.6f, 4, 41);
            var engine = Furniture(floor, "Motorständer", -15.6f, 24.1f, 24f);
            engine.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(engine, new Vector3(1f, 1.15f, 0.8f), new Vector3(0f, 0.58f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int foot in new[] { -1, 1 }) Strut(engine, "Bock", new Vector3(side * 0.38f, 0.02f, foot * 0.36f), new Vector3(side * 0.38f, 0.5f, foot * 0.14f), 0.07f, 0.07f, amber);
                Block(engine, "Bockholm", new Vector3(0.09f, 0.08f, 0.5f), new Vector3(side * 0.38f, 0.48f, 0f), amber, 0.015f);
                Block(engine, "Längsstrebe", new Vector3(0.76f, 0.05f, 0.05f), new Vector3(0f, 0.12f, side * 0.31f), amber, 0.01f);
                for (int i = 0; i < 3; i++) Part(engine, "Zylinder", MeshFactory.Cylinder(8, 0.09f, 0.08f, 0.2f), gunLight, new Vector3(-0.28f + i * 0.28f, 1.02f, side * 0.14f), new Vector3(side * 24f, 0f, 0f));
            }
            Block(engine, "Motorblock", new Vector3(0.95f, 0.46f, 0.52f), new Vector3(0f, 0.72f, 0f), gun, 0.05f);
            Part(engine, "Schwungrad", MeshFactory.Cylinder(14, 0.22f, 0.22f, 0.06f), gunLight, new Vector3(0.52f, 0.72f, 0f), new Vector3(0f, 0f, 90f));
            Part(engine, "Riemenscheibe", MeshFactory.Cylinder(10, 0.12f, 0.12f, 0.08f), brass, new Vector3(-0.52f, 0.66f, 0f), new Vector3(0f, 0f, 90f));
            Tyres(floor, -12.2f, 21.3f, 4);
            Tyres(floor, -12.95f, 21.2f, 2);
            foreach (var (x, paint) in new[] { (-17.8f, teal), (-17.45f, coral) })
            {
                var bottle = Furniture(floor, "Gasflasche", x, 20.98f, 0f);
                bottle.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
                Shape(bottle, new Vector3(0.24f, 1.5f, 0.24f), Vector3.up * 0.75f);
                Part(bottle, "Flasche", MeshFactory.Cylinder(10, 0.12f, 0.12f, 1.25f), paint, Vector3.up * 0.63f);
                Part(bottle, "Schulter", MeshFactory.Cylinder(10, 0.12f, 0.04f, 0.14f), paint, Vector3.up * 1.32f);
                Part(bottle, "Ventil", MeshFactory.Cylinder(6, 0.04f, 0.04f, 0.1f), brass, Vector3.up * 1.43f);
            }
            Pendant(floor, lights, -15.8f, 24.3f, 7.5f, 15f);
            Pendant(floor, lights, -13.4f, 26f, 6f, 8f);

            // Pausenraum
            Cabinet(floor, "Teeküche", -7.7f, 27.55f, South, new Vector3(2f, 0.92f, 0.55f), teal, 4, 1);
            Block(floor, "Kaffeemaschine", new Vector3(0.24f, 0.34f, 0.3f), new Vector3(-7.1f, 1.09f, 27.6f), black, 0.03f);
            Part(floor, "Kanne", MeshFactory.Cylinder(8, 0.06f, 0.05f, 0.13f), glass, new Vector3(-7.1f, 1f, 27.42f));
            for (int i = 0; i < 4; i++) Part(floor, "Becher", MeshFactory.Cylinder(8, 0.033f, 0.04f, 0.09f), i % 2 == 0 ? coral : linen, new Vector3(-7.55f - i * 0.11f, 0.96f, 27.5f + i % 2 * 0.09f));
            Block(floor, "Spüle", new Vector3(0.5f, 0.02f, 0.38f), new Vector3(-8.35f, 0.925f, 27.55f), gunLight, 0.006f);
            Cabinet(floor, "Kühlschrank", -4.45f, 27.5f, South, new Vector3(0.65f, 1.75f, 0.6f), linen, 1, 2, true);
            VendingMachine(floor, -11f, 27.1f, East);
            DiningTable(floor, -8.9f, 24.3f);
            Sofa(floor, -4.62f, 25.5f, West, 1.9f, roofTile);
            Television(floor, -11.32f, 1.1f, 22.6f, East);
            Picture(floor, new Vector3(-5.6f, 1.6f, 20.68f), 0f, 0.7f, 0.5f, amber);
            Clock(floor, new Vector3(-9.6f, 2.1f, 20.68f), 0f);
            Plant(floor, -4.5f, 21.2f, 0.9f);
            Pendant(floor, lights, -8.9f, 24.3f, 7.5f, 15f);

            // Umkleide
            for (int i = 0; i < 3; i++) Cabinet(floor, "Spind", -3.3f + i * 1.12f, 27.6f, South, new Vector3(1.08f, 1.9f, 0.5f), i == 1 ? steel : teal, 3, 1, true);
            Cabinet(floor, "Spind", -0.34f, 25.4f, West, new Vector3(1.5f, 1.9f, 0.5f), teal, 4, 1, true);
            Bench(floor, -2.2f, 25.6f, 90f);
            CoatRack(floor, -0.1f, 22.2f, West);
            Pendant(floor, lights, -2f, 24.2f, 6.5f, 12f);
        }

        static void Workbench(Transform parent, float x, float z, float turn, float width)
        {
            var bench = Furniture(parent, "Werkbank", x, z, turn);
            Timber(bench, "Platte", new Vector3(width, 0.08f, 0.75f), new Vector3(0f, 0.9f, 0f), wood);
            foreach (int side in new[] { -1, 1 }) Timber(bench, "Fuß", new Vector3(0.1f, 0.86f, 0.65f), new Vector3(side * (width * 0.5f - 0.1f), 0.43f, 0f), darkWood);
            Timber(bench, "Ablage", new Vector3(width - 0.3f, 0.04f, 0.6f), new Vector3(0f, 0.25f, 0f), darkWood);
            Block(bench, "Lochwand", new Vector3(width - 0.2f, 0.72f, 0.025f), new Vector3(0f, 1.56f, -0.36f), mist, 0.006f);
            // Schraubstock
            Block(bench, "Schraubstock", new Vector3(0.16f, 0.14f, 0.3f), new Vector3(width * 0.32f, 1.02f, 0.16f), steel, 0.02f);
            Part(bench, "Spindel", MeshFactory.Cylinder(6, 0.014f, 0.014f, 0.26f), gunLight, new Vector3(width * 0.32f, 1f, 0.36f), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 9; i++)
            {
                float at = -width * 0.5f + 0.4f + i * (width - 0.8f) / 8f, tall = 0.2f + i * 7 % 4 * 0.06f;
                Block(bench, "Werkzeugstiel", new Vector3(0.03f, tall, 0.025f), new Vector3(at, 1.62f, -0.33f), i % 3 == 0 ? coral : i % 3 == 1 ? wood : amber, 0.008f);
                Block(bench, "Werkzeugkopf", new Vector3(i % 2 == 0 ? 0.12f : 0.06f, 0.05f, 0.03f), new Vector3(at, 1.62f + tall * 0.5f, -0.33f), gunLight, 0.01f);
            }
            foreach (float at in new[] { -0.3f, 0.12f })
            {
                Block(bench, "Kasten", new Vector3(0.34f, 0.18f, 0.22f), new Vector3(width * at, 1.03f, -0.1f), at < 0f ? coral : teal, 0.02f);
                Block(bench, "Bügel", new Vector3(0.2f, 0.02f, 0.02f), new Vector3(width * at, 1.15f, -0.1f), gun, 0.006f);
            }
            Vase(bench, new Vector3(-0.1f, 0.94f, 0.12f), 2);
            Vase(bench, new Vector3(0.05f, 0.94f, 0.02f), 0);
            for (int i = 0; i < 4; i++) Part(bench, "Dose", MeshFactory.Cylinder(9, 0.09f, 0.09f, 0.2f), new[] { teal, amber, coral, linen }[i], new Vector3(-0.9f + i * 0.24f, 0.37f, 0.05f));
        }

        static void Tyres(Transform parent, float x, float z, int count)
        {
            var root = Furniture(parent, "Reifenstapel", x, z, 0f);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Teppich;
            for (int i = 0; i < count; i++) Part(root, "Reifen", MeshFactory.Ring(14, 0.33f, 0.18f, 0.2f), black, new Vector3(i % 2 * 0.03f, 0.11f + i * 0.215f, 0f), new Vector3(90f, 0f, 0f));
            Shape(root, new Vector3(0.6f, count * 0.215f, 0.6f), Vector3.up * (count * 0.1075f));
        }

        static void VendingMachine(Transform parent, float x, float z, float turn)
        {
            var root = Furniture(parent, "Getränkeautomat", x, z, turn);
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
            Shape(root, new Vector3(0.95f, 1.85f, 0.75f), Vector3.up * 0.925f);
            Block(root, "Gehäuse", new Vector3(0.95f, 1.85f, 0.72f), Vector3.up * 0.925f, roofTile, 0.04f);
            Block(root, "Leuchtfeld", new Vector3(0.6f, 1.25f, 0.02f), new Vector3(-0.12f, 1.12f, 0.365f), Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f), 0.006f);
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 5; i++) Part(root, "Flasche", MeshFactory.Cylinder(6, 0.035f, 0.025f, 0.2f), new[] { coral, amber, teal, navy }[(row + i / 2) % 4], new Vector3(-0.35f + i * 0.115f, 0.65f + row * 0.3f, 0.385f));
            Block(root, "Bedienfeld", new Vector3(0.18f, 0.4f, 0.02f), new Vector3(0.33f, 1.2f, 0.365f), black, 0.005f);
            Block(root, "Ausgabe", new Vector3(0.6f, 0.2f, 0.03f), new Vector3(-0.12f, 0.3f, 0.365f), black, 0.01f);
        }

        // --- Empore ----------------------------------------------------------------

        static void FurnishDeck(Transform floor, Transform lights)
        {
            // Büro
            Desk(floor, -16.4f, 25.2f);
            Shelf(floor, -13.9f, 27.68f, South, 1.6f, 2.05f, 5, 61);
            Cabinet(floor, "Aktenschrank", -18.9f, 27.58f, South, new Vector3(1.4f, 1.3f, 0.5f), navy, 3, 4, true);
            Rug(floor, -16.4f, 24.9f, 3.4f, 2.4f, 0f, navy, amber);
            Plant(floor, -19.4f, 22.8f, 1.1f);
            Sofa(floor, -19.4f, 25.2f, East, 1.7f, teal);
            Picture(floor, new Vector3(-11.6f, 1.6f, 23.7f), West, 1.1f, 0.75f, teal);
            Pendant(floor, lights, -16.4f, 25f, 7f, 15f);

            // Archiv mit Regalreihen voller Kartons
            foreach (float x in new[] { -9.9f, -8.2f })
            {
                var shelf = Furniture(floor, "Archivregal", x, 26.1f, East);
                shelf.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;
                Shape(shelf, new Vector3(2.6f, 2f, 0.5f), Vector3.up);
                foreach (int side in new[] { -1, 0, 1 }) Bar(shelf, "Ständer", new Vector3(0.05f, 2.05f, 0.5f), new Vector3(side * 1.28f, 1.02f, 0f), steel);
                for (int row = 0; row < 5; row++)
                {
                    Bar(shelf, "Boden", new Vector3(2.6f, 0.03f, 0.5f), new Vector3(0f, 0.08f + row * 0.47f, 0f), steel);
                    for (int i = 0; i < 6 && row < 4; i++)
                    {
                        Bar(shelf, "Archivkarton", new Vector3(0.38f, 0.32f, 0.42f), new Vector3(-1.05f + i * 0.42f, 0.26f + row * 0.47f, 0f), (i + row) % 3 == 0 ? kraftDark : kraft);
                        Bar(shelf, "Etikett", new Vector3(0.16f, 0.08f, 0.43f), new Vector3(-1.05f + i * 0.42f, 0.29f + row * 0.47f, 0f), linen);
                    }
                }
            }
            Cabinet(floor, "Karteischrank", -5.2f, 27.6f, South, new Vector3(1.8f, 1.15f, 0.45f), sage, 4, 5, true);
            var table = Furniture(floor, "Packtisch", -5.6f, 25f, 90f);
            Timber(table, "Platte", new Vector3(1.6f, 0.05f, 0.75f), new Vector3(0f, 0.8f, 0f), wood);
            foreach (int side in new[] { -1, 1 }) Timber(table, "Wange", new Vector3(0.06f, 0.78f, 0.65f), new Vector3(side * 0.7f, 0.39f, 0f), darkWood);
            Carton(table, new Vector3(0.35f, 0.83f, 0f), new Vector3(0.4f, 0.28f, 0.32f), 10f);
            for (int i = 0; i < 5; i++) Block(table, "Akte", new Vector3(0.23f, 0.02f, 0.31f), new Vector3(-0.35f, 0.836f + i * 0.021f, 0.02f), i % 2 == 0 ? linen : coral, 0.003f, i * 11f - 16f);
            Pendant(floor, lights, -6.8f, 24.4f, 6.5f, 12f);

            // Terrasse über dem Notausgang
            Crate(floor, new Vector3(-2.7f, 0f, 27.3f), 0.9f, 4f);
            Crate(floor, new Vector3(2.8f, 0f, 23.4f), 0.95f, -5f);
            Stack(floor, 0.4f, 27.2f, 90f, 63, 5);
            var rest = Furniture(floor, "Raucherecke", -2.4f, 23.5f, 90f);
            Timber(rest, "Bank", new Vector3(1.4f, 0.06f, 0.36f), new Vector3(0f, 0.44f, 0.7f), wood);
            foreach (int side in new[] { -1, 1 }) Block(rest, "Wange", new Vector3(0.06f, 0.42f, 0.32f), new Vector3(side * 0.55f, 0.21f, 0.7f), steel);
        }

        // --- Posten und Verstecke -------------------------------------------------------

        static Enemy[] WarehouseEnemies(Transform posts)
        {
            Enemy rifle = Prefab<Enemy>("Gegner Gewehr"), pistol = Prefab<Enemy>("Gegner Pistole"), armored = Prefab<Enemy>("Gegner Gepanzert");
            var ground = Empty(posts, "Unten");
            var upper = Empty(posts, "Oben", Vector3.up * Storey);
            var none = new (float, float)[0];
            return new[]
            {
                // Halle
                Post(ground, "Halle Mitte", rifle, new[] { (-1.5f, 14f, 120f), (1.2f, 10.3f, 260f), (-3.3f, 10.2f, 95f) }, new[] { (1.2f, 9.8f), (-1.3f, 13.5f), (-3.1f, 9.4f) }),
                Post(ground, "Stapler", Prefab<Enemy>("Gegner Schild"), new[] { (5.4f, 15.4f, 135f), (1f, 15.6f, 240f) }, new[] { (5.6f, 18.7f), (4.4f, 16.2f) }),
                Post(ground, "Band", rifle, new[] { (10f, 14.6f, 120f), (13.4f, 14.5f, 265f) }, new[] { (8.4f, 13.7f), (13.2f, 13.7f) }),
                Post(ground, "Bereitstellung", Prefab<Enemy>("Gegner Schild"), new[] { (12.6f, 10.2f, 200f), (13.7f, 8.2f, 20f) }, new[] { (15.2f, 10.8f), (10.1f, 9.6f) }),
                Post(ground, "Rampe", armored, new[] { (18.3f, 15.4f, 290f), (18.2f, 9.2f, 320f) }, new[] { (15f, 17.4f), (17.6f, 18.5f) }),
                Post(ground, "Gang 1", pistol, new[] { (-14.8f, 16f, 180f) }, none, (-14.8f, 17.8f), (-14.8f, 6f)),
                Post(ground, "Gang 2", rifle, new[] { (-9.3f, 14f, 180f) }, none, (-9.3f, 18.2f), (-9.3f, 7.5f)),
                Post(ground, "Regale West", pistol, new[] { (-18.6f, 12.6f, 180f), (-18.7f, 18.4f, 170f) }, new[] { (-19.2f, 10.4f) }),
                Post(ground, "Container", rifle, new[] { (4.9f, 22.3f, 215f), (7.4f, 23.6f, 270f) }, new[] { (4.9f, 25.6f) }),
                Post(ground, "Lager Nordost", pistol, new[] { (13.2f, 22.4f, 215f), (17.7f, 22.6f, 200f) }, new[] { (13.2f, 25.2f), (17.7f, 24.6f) }),
                // Räume
                Post(ground, "Werkstatt", armored, new[] { (-17.4f, 25.2f, 130f), (-13.6f, 25.8f, 200f) }, new[] { (-15.9f, 25.2f) }),
                Post(ground, "Pausenraum 1", rifle, new[] { (-6.2f, 23.4f, 230f), (-10.6f, 25.8f, 140f) }, none),
                Post(ground, "Pausenraum 2", pistol, new[] { (-7.2f, 26.4f, 190f), (-6f, 22f, 280f) }, none),
                Post(ground, "Umkleide", pistol, new[] { (-1.2f, 23.8f, 215f), (-3.4f, 26.4f, 160f) }, none),
                // Empore und Steg
                Post(upper, "Büro", rifle, new[] { (-15.2f, 26.4f, 190f), (-18f, 23.6f, 100f) }, new[] { (-16.4f, 26.3f) }),
                Post(upper, "Archiv", pistol, new[] { (-6.8f, 23.4f, 200f), (-4.4f, 26.2f, 220f) }, new[] { (-9.05f, 24.3f) }),
                Post(upper, "Galerie", Prefab<Enemy>("Gegner Scharfschütze"), new[] { (-6f, 21.3f, 180f), (-1f, 21.3f, 180f) }, none),
                Post(upper, "Terrasse", pistol, new[] { (2.6f, 25.6f, 150f), (-0.8f, 24.8f, 180f) }, new[] { (2.8f, 24.4f) }),
                Post(upper, "Steg West", pistol, new[] { (-19.2f, 12f, 90f) }, none, (-19.2f, 16.8f), (-19.2f, 5f)),
                Post(upper, "Steg Ost", Prefab<Enemy>("Gegner Scharfschütze"), new[] { (19.2f, 16f, 270f), (19.2f, 10f, 270f) }, none),
                Post(upper, "Steg Nord", armored, new[] { (10.8f, 27.2f, 200f), (6f, 27.2f, 180f) }, none)
            };
        }

        /// <summary>Mehr Verstecke als Geiseln.</summary>
        static Transform[] WarehouseHostageSpots(Transform posts)
        {
            var ground = Empty(posts, "Verstecke unten");
            var upper = Empty(posts, "Verstecke oben", Vector3.up * Storey);
            return new[]
            {
                Place(ground, "Container", 11f, 23.6f, 270f), Place(upper, "Archiv", -10.8f, 27.2f, 110f), Place(ground, "Werkstatt", -18.7f, 23.6f, 110f),
                Place(ground, "Umkleide", -3.4f, 21.6f, 40f), Place(ground, "Pausenraum", -10.7f, 21.4f, 40f), Place(upper, "Büro", -12.3f, 26.8f, 220f)
            };
        }

        static Transform[] BombSpots(Transform posts)
        {
            var root = Empty(posts, "Bombenplätze");
            Transform At(string name, float x, float y, float z, float yaw)
            {
                var spot = Place(root, name, x, z, yaw);
                spot.localPosition += Vector3.up * y;
                return spot;
            }
            return new[]
            {
                At("Förderband", 14.2f, 0.84f, 12.8f, 180f), At("Regalgang", -12f, 0f, 9.75f, 0f), At("Rampe", 19.4f, 0f, 22.2f, 270f), At("Werkstatt", -12.2f, 0f, 24.4f, 270f),
                At("Terrasse", 1.6f, Storey, 27.4f, 180f), At("Büro", -12f, Storey, 23.3f, 270f), At("Kisten", -2.9f, 0f, 4.75f, 0f), At("Containerwand", 13.6f, 0f, 19.2f, 270f)
            };
        }

        /// <summary>Flacher Holzkasten mit Uhr, drei Drähten und zwei Kanistern. Vorn ist +Z.</summary>
        static void BuildBomb(Transform[] spots)
        {
            var root = Empty(null, "Bombe", spots[0].position);
            root.rotation = spots[0].rotation;
            var bomb = root.gameObject.AddComponent<Bomb>();
            root.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;
            Shape(root, new Vector3(0.56f, 0.26f, 0.32f), Vector3.up * 0.13f);
            Block(root, "Kasten", new Vector3(0.56f, 0.13f, 0.32f), Vector3.up * 0.065f, wood, 0.012f);
            foreach (int side in new[] { -1, 1 }) Block(root, "Beschlag", new Vector3(0.05f, 0.135f, 0.33f), new Vector3(side * 0.24f, 0.066f, 0f), brass, 0.008f);
            for (int i = 0; i < 3; i++) Part(root, "Patrone", MeshFactory.Cylinder(10, 0.045f, 0.045f, 0.24f), roofTile, new Vector3(-0.17f + i * 0.095f, 0.18f, -0.08f), new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { -0.15f, -0.02f }) Block(root, "Riemen", new Vector3(0.31f, 0.1f, 0.022f), new Vector3(-0.075f, 0.18f, z), leather, 0.02f);
            // Uhr, leicht nach oben geneigt
            var clock = Empty(root, "Uhr", new Vector3(0.17f, 0.2f, 0.07f));
            clock.localEulerAngles = new Vector3(-35f, 0f, 0f);
            Part(clock, "Gehäuse", MeshFactory.Cylinder(16, 0.082f, 0.082f, 0.06f), brass, Vector3.back * 0.032f, new Vector3(90f, 0f, 0f));
            Part(clock, "Zifferblatt", MeshFactory.Cylinder(16, 0.07f, 0.07f, 0.006f), linen, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                var way = Quaternion.Euler(0f, 0f, i * 30f) * Vector3.up;
                Bar(clock, "Strich", new Vector3(0.004f, i % 3 == 0 ? 0.014f : 0.008f, 0.003f), way * 0.058f + Vector3.forward * 0.004f, black, new Vector3(0f, 0f, i * 30f));
            }
            // Von vorn gesehen läuft die Uhr rechts herum, darum ist die Achse umgedreht.
            Transform Hand(string name, Vector3 size, float lift, Material material)
            {
                var axis = Empty(clock, name + "achse", Vector3.forward * lift);
                axis.localEulerAngles = new Vector3(0f, 180f, 0f);
                var hand = Empty(axis, name);
                Bar(hand, name, size, Vector3.up * (size.y * 0.38f), material);
                return hand;
            }
            bomb.minuteHand = Hand("Minutenzeiger", new Vector3(0.008f, 0.04f, 0.003f), 0.006f, black);
            bomb.secondHand = Hand("Sekundenzeiger", new Vector3(0.004f, 0.056f, 0.003f), 0.009f, coral);

            var fuse = Empty(root, "Zündkasten", new Vector3(0f, 0.14f, 0.09f));
            bomb.fuse = fuse.gameObject.AddComponent<BombFuse>();
            bomb.fuse.bomb = bomb;
            Block(fuse, "Klemmleiste", new Vector3(0.3f, 0.03f, 0.03f), new Vector3(-0.09f, 0.0f, 0.05f), black, 0.006f);
            bomb.wires = new GameObject[3];
            bomb.cut = new GameObject[3];
            var colors = new[] { teal, amber, linen };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.18f + i * 0.09f;
                Vector3 low = new Vector3(x, 0.012f, 0.05f), top = new Vector3(x + 0.01f, 0.085f, 0.0f), end = new Vector3(x + 0.01f, 0.06f, -0.05f);
                Part(fuse, "Klemme", MeshFactory.Cylinder(6, 0.01f, 0.01f, 0.014f), brass, low);
                var whole = Empty(fuse, "Draht heil");
                Strut(whole, "Draht", low, top, 0.011f, 0.011f, colors[i]);
                Strut(whole, "Draht", top, end, 0.011f, 0.011f, colors[i]);
                var halves = Empty(fuse, "Draht getrennt");
                Strut(halves, "Draht", low, new Vector3(x - 0.02f, 0.045f, 0.055f), 0.011f, 0.011f, colors[i]);
                Strut(halves, "Draht", end, new Vector3(x + 0.03f, 0.085f, -0.03f), 0.011f, 0.011f, colors[i]);
                Bar(halves, "Kupfer", new Vector3(0.006f, 0.012f, 0.006f), new Vector3(x - 0.023f, 0.052f, 0.056f), brass);
                bomb.wires[i] = whole.gameObject;
                bomb.cut[i] = halves.gameObject;
            }
            bomb.spots = spots;
            MeshMerger.Merge(root.gameObject, "Bombe");
        }
    }
}
