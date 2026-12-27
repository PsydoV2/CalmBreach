using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Einrichtung des Bürohauses, dazu Posten der Gegner, Verstecke der Geiseln und Plätze der Beweise.</summary>
    public static partial class RangeBuilder
    {
        const float DeskHeight = 0.74f;

        static void FurnishOfficeGround(Transform floor, Transform lights)
        {
            // Empfangshalle über beide Etagen
            Rug(floor, -1.5f, 3.4f, 3f, 3.6f, 0f, carpetDark, oakLight);
            Sofa(floor, -3.3f, 2.5f, East, 1.9f, feltWarm);
            Sofa(floor, -1.3f, 1.4f, 0f, 0.95f, teal);
            CoffeeTable(floor, -1.5f, 3.1f);
            Reception(floor, -0.9f, 8.3f);
            Planter(floor, 1.75f, 3.9f, 90f, 1.6f);
            TallPlant(floor, -3.4f, 0.65f, 1.25f, 1);
            TallPlant(floor, 3.35f, 0.7f, 1.1f, 2);
            TallPlant(floor, 3.35f, 10.4f, 1f, 3);
            Turnstile(floor, 1.35f, 8.3f);
            AtriumLights(floor, lights);
            StripLamp(floor, lights, -2.2f, 9.7f, 2f, 90f, 7f, 12f);
            StripLamp(floor, lights, 2.4f, 8.6f, 1.6f, 90f, 6.5f, 11f);

            // Großraumbüro
            DeskIsland(floor, -11.3f, 2.7f, 1, felt);
            DeskIsland(floor, -7.2f, 2.7f, 2, feltWarm);
            DeskIsland(floor, -11.3f, 6.6f, 3, feltWarm);
            DeskIsland(floor, -7.2f, 6.6f, 4, felt);
            Planter(floor, -9.3f, 9.35f, 0f, 1.7f);
            Planter(floor, -6.7f, 9.35f, 0f, 1.7f);
            HalfWall(floor, -12.2f, 9.35f, 0f, 1.8f, felt);
            Whiteboard(floor, new Vector3(-13.2f, 1.45f, 10.92f), South, 1.2f, 0.95f, 3);
            Cabinet(floor, "Sideboard", -8f, 10.7f, South, new Vector3(1.9f, 0.85f, 0.42f), oak, 4, 1);
            for (int i = 0; i < 4; i++) PottedPlant(floor, new Vector3(-8.7f + i * 0.45f, 0.86f, 10.7f), i);
            TallPlant(floor, -4.65f, 10.45f, 1.1f, 4);
            TallPlant(floor, -13.5f, 0.6f, 1.1f, 5);
            Clock(floor, new Vector3(-9.35f, 2.3f, 10.92f), South);
            foreach (float x in new[] { -11.3f, -7.2f })
                foreach (float z in new[] { 2.7f, 6.6f }) StripLamp(floor, lights, x, z, 2.4f, 90f, 6.8f, 12.5f);
            StripLamp(floor, lights, -9f, 9.6f, 2f, 90f, 6f, 9f);

            // Besprechung 1: langer Tisch mit Leinwand. Besprechung 2: Stehtisch, Sofaecke, Whiteboards
            MeetingTable(floor, 6.6f, 3.4f, 0f, 3.6f, 3, 1);
            ScreenWall(floor, 6.6f, 0.2f, 0f, false);
            Whiteboard(floor, new Vector3(8.92f, 1.5f, 3.4f), West, 2.4f, 1.15f, 1);
            Cabinet(floor, "Sideboard", 4.35f, 4.9f, East, new Vector3(1.5f, 0.8f, 0.4f), oak, 3, 1);
            Carafe(floor, new Vector3(4.35f, 0.81f, 4.6f), 3);
            TallPlant(floor, 8.5f, 0.75f, 1.05f, 6);
            StripLamp(floor, lights, 6.6f, 2.4f, 2.4f, 0f, 6.8f, 12f);
            StripLamp(floor, lights, 6.6f, 5f, 1.4f, 0f, 6f, 9f);

            Rug(floor, 12f, 2.6f, 2.8f, 3f, 0f, carpetDark, amber);
            Sofa(floor, 13.3f, 2.6f, West, 2f, teal);
            Sofa(floor, 11.9f, 0.85f, 0f, 0.95f, feltWarm);
            CoffeeTable(floor, 11.7f, 2.7f);
            RollingBoard(floor, 10.1f, 4.5f, 120f, 2);
            Whiteboard(floor, new Vector3(9.08f, 1.5f, 2.6f), East, 2.2f, 1.15f, 4);
            StandingTable(floor, 12.4f, 5.5f);
            TallPlant(floor, 13.4f, 6.6f, 1.1f, 7);
            Beanbag(floor, 9.95f, 1.15f, feltWarm);
            StripLamp(floor, lights, 11.8f, 2.6f, 2.2f, 90f, 6.5f, 11f);
            StripLamp(floor, lights, 11.8f, 5.6f, 1.6f, 90f, 6f, 9f);

            // Flur
            Bench(floor, 9.3f, 7.5f, 0f);
            WaterCooler(floor, 4.35f, 8.98f, South);
            for (int i = 0; i < 2; i++) Picture(floor, new Vector3(11.3f + i * 2.25f, 1.6f, 9.12f), South, 0.5f, 0.65f, new[] { coral, teal }[i]);
            foreach (float x in new[] { 5.6f, 9f, 12.4f }) StripLamp(floor, lights, x, 8.2f, 1.6f, 90f, 5.8f, 9f);

            // Büro 1 und 2
            WorkDesk(floor, 6.5f, 11.9f, South, 11, feltWarm);
            Shelf(floor, 4.66f, 13.38f, South, 1.1f, 2.1f, 5, 21);
            Cabinet(floor, "Aktenschrank", 4.3f, 10.9f, East, new Vector3(1.2f, 1.2f, 0.42f), gunLight, 3, 4, true);
            TallPlant(floor, 7f, 13.1f, 0.95f, 8);
            Picture(floor, new Vector3(7.42f, 1.65f, 11f), West, 0.8f, 0.6f, amber);
            StripLamp(floor, lights, 5.8f, 11.3f, 1.6f, 90f, 6f, 11f);
            WorkDesk(floor, 9.1f, 11.6f, South, 12, felt);
            Shelf(floor, 10.72f, 11.8f, West, 1.6f, 1.2f, 3, 22);
            Sofa(floor, 8.05f, 12.95f, 0f, 0.7f, teal);
            Whiteboard(floor, new Vector3(7.58f, 1.5f, 11.4f), East, 1.4f, 1f, 5);
            StripLamp(floor, lights, 9.2f, 11.3f, 1.6f, 90f, 6f, 11f);

            // Archiv
            for (int i = 0; i < 3; i++) FileRack(floor, 5.2f + i * 1.75f, 17.05f, 90f, 30 + i);
            FileRack(floor, 4.35f, 14.55f, East, 34, 1.1f);
            ArchiveBoxes(floor, 7.4f, 14.2f, 1);
            ArchiveBoxes(floor, 10.4f, 14.3f, 2);
            Ladder(floor, 6.1f, 15.6f);
            StripLamp(floor, lights, 6f, 15f, 1.6f, 90f, 6f, 9f);
            StripLamp(floor, lights, 9.2f, 15f, 1.6f, 90f, 6f, 9f);

            // Serverraum: zwei Reihen Schränke, dahinter die Notstromanlage
            for (int i = 0; i < 4; i++)
            {
                ServerRack(floor, -1.05f + i * 0.72f, 13.45f, South, i);
                ServerRack(floor, -1.05f + i * 0.72f, 15.95f, South, i + 4);
            }
            ServerRack(floor, -3.5f, 12.3f, East, 8);
            Cooler(floor, 1.9f, 17.55f);
            WorkDesk(floor, -2.4f, 16.7f, 0f, 14, felt, 1.3f);
            CableTray(floor, 0f, 13.45f);
            CableTray(floor, 0f, 15.95f);
            Shine(lights, new Vector3(0f, 1.3f, 12.5f), Palette.Hex("7FE0D2"), 4.2f, 2.6f);
            Shine(lights, new Vector3(0f, 1.3f, 14.9f), Palette.Hex("7FE0D2"), 3.8f, 2.4f);
            Shine(lights, new Vector3(-2.6f, 1.4f, 16.6f), Palette.Hex("FFC079"), 3.2f, 1.6f);
            StripLamp(floor, lights, 3f, 14.6f, 1.6f, 0f, 5f, 5f);

            // Teeküche
            TeaKitchen(floor, lights);

            // Kopierraum
            Printer(floor, -4.55f, 16.6f, West, 1);
            Printer(floor, -4.55f, 12.4f, West, 2);
            Shelf(floor, -6.4f, 17.7f, South, 1.8f, 2.1f, 5, 23);
            PaperStack(floor, -7.05f, 14.4f, 3);
            PaperStack(floor, -7f, 15.3f, 5);
            Cabinet(floor, "Postfächer", -7.2f, 16.4f, East, new Vector3(1.1f, 1.7f, 0.36f), oak, 3, 6);
            StripLamp(floor, lights, -5.8f, 14.6f, 1.8f, 0f, 6f, 10f);

            // Hintertreppe
            Vending(floor, 11.55f, 13.4f, East, lights);
            Cabinet(floor, "Spinde", 11.4f, 11f, East, new Vector3(1.8f, 1.9f, 0.45f), teal, 5, 1, true);
            CoatRack(floor, 13.8f, 10.9f, West);
            StripLamp(floor, lights, 12.4f, 10.6f, 1.4f, 90f, 5.8f, 9f);
            StripLamp(floor, lights, 11.8f, 16.6f, 1.4f, 0f, 5.5f, 8f);
        }

        static void FurnishOfficeUpper(Transform floor, Transform lights)
        {
            // Galerie
            Rug(floor, 0f, 9.2f, 5f, 1.3f, 0f, carpetDark, oakLight);
            Planter(floor, -2.9f, 7.75f, 0f, 1.6f);
            Bench(floor, 0f, 10.6f, South);
            TallPlant(floor, 3.4f, 10.4f, 1f, 9);
            StripLamp(floor, lights, -1.8f, 9.2f, 2f, 90f, 6.5f, 11f);
            StripLamp(floor, lights, 2.2f, 9.2f, 2f, 90f, 6.5f, 11f);

            // Großraum oben
            DeskIsland(floor, -11.3f, 2.4f, 6, feltWarm);
            DeskIsland(floor, -7f, 2.4f, 7, felt);
            DeskIsland(floor, -9.4f, 6.2f, 8, feltWarm);
            HalfWall(floor, -12.7f, 6.2f, 90f, 1.7f, felt);
            Printer(floor, -5f, 5.7f, West, 3);
            Cabinet(floor, "Sideboard", -8.4f, 8.7f, South, new Vector3(2.2f, 0.85f, 0.42f), oak, 5, 1);
            for (int i = 0; i < 3; i++) PottedPlant(floor, new Vector3(-9.1f + i * 0.6f, 0.86f, 8.7f), i + 1);
            Whiteboard(floor, new Vector3(-6.2f, 1.5f, 8.92f), South, 1.7f, 1.1f, 6);
            TallPlant(floor, -13.4f, 8.4f, 1.15f, 10);
            TallPlant(floor, -4.6f, 0.65f, 1.05f, 11);
            foreach (var (x, z) in new[] { (-11.3f, 2.4f), (-7f, 2.4f), (-9.4f, 6.2f) }) StripLamp(floor, lights, x, z, 2.4f, 90f, 6.8f, 12.5f);
            StripLamp(floor, lights, -5.4f, 7.4f, 1.6f, 90f, 6f, 9f);

            // Kreativraum mit Tischtennis
            TableTennis(floor, -10.9f, 12.4f);
            Beanbag(floor, -13f, 16.6f, amber);
            Beanbag(floor, -11.9f, 17.2f, feltWarm);
            Beanbag(floor, -12.1f, 15.8f, felt);
            Rug(floor, -11.9f, 16.5f, 3f, 2.4f, 12f, coral, cream);
            RollingBoard(floor, -9.7f, 16.4f, 235f, 7);
            StickyWall(floor, new Vector3(-8.08f, 1.5f, 12.4f), West);
            Whiteboard(floor, new Vector3(-12.4f, 1.5f, 9.08f), 0f, 1.6f, 1.1f, 8);
            Shelf(floor, -8.75f, 17.7f, South, 1.2f, 2.1f, 5, 24);
            TallPlant(floor, -13.4f, 9.7f, 1.1f, 12);
            foreach (int i in new[] { 0, 1, 2 }) PaperLantern(floor, lights, -11.6f + i * 1.1f, 15.4f + i % 2 * 1.1f, 0.5f + i * 0.16f, i == 1);
            StripLamp(floor, lights, -10.9f, 12.4f, 2.6f, 0f, 7f, 13f);

            // Bad
            Washroom(floor);
            StripLamp(floor, lights, -5.8f, 11.2f, 1.6f, 90f, 5.5f, 10f);

            // Ruheraum
            Sofa(floor, -6.2f, 17.3f, South, 1.9f, teal);
            CoffeeTable(floor, -6.2f, 16.1f);
            PhoneBooth(floor, -7.25f, 14.05f, 0f);
            Shelf(floor, -5.3f, 13.65f, 0f, 1.5f, 1.2f, 3, 25);
            TallPlant(floor, -4.6f, 17.4f, 1.1f, 13);
            Picture(floor, new Vector3(-7.92f, 1.6f, 17.1f), East, 0.7f, 0.9f, teal);
            FloorLamp(floor, lights, -7.6f, 17.5f);
            PaperLantern(floor, lights, -6f, 15.4f, 0.55f, true);

            // Großer Konferenzraum
            MeetingTable(floor, 0f, 14.6f, 90f, 5f, 4, 2);
            ScreenWall(floor, -3.78f, 13.2f, East, true);
            Cabinet(floor, "Sideboard", 3.7f, 13f, West, new Vector3(2.2f, 0.85f, 0.42f), oak, 5, 1);
            Carafe(floor, new Vector3(3.7f, 0.86f, 12.5f), 4);
            CoffeeMachine(floor, new Vector3(3.7f, 0.86f, 13.5f), West);
            TallPlant(floor, 3.4f, 17.3f, 1.15f, 14);
            TallPlant(floor, -3.4f, 17.3f, 1.15f, 15);
            StripLamp(floor, lights, -1.3f, 14.6f, 2.2f, 90f, 7f, 13f);
            StripLamp(floor, lights, 1.6f, 14.6f, 2.2f, 90f, 7f, 13f);

            // Flur oben
            foreach (float x in new[] { 5.6f, 9f, 12.4f }) StripLamp(floor, lights, x, 8.2f, 1.6f, 90f, 5.8f, 9f);
            Cabinet(floor, "Vitrine", 9.4f, 7.5f, 0f, new Vector3(1.7f, 0.95f, 0.36f), oak, 4, 1);
            for (int i = 0; i < 4; i++) Trophy(floor, new Vector3(8.85f + i * 0.37f, 0.96f, 7.5f), i);
            Picture(floor, new Vector3(13.6f, 1.6f, 9.12f), South, 0.5f, 0.65f, navy);

            // Vorzimmer
            WorkDesk(floor, 6.1f, 3.5f, 0f, 15, felt, 1.8f);
            Sofa(floor, 4.65f, 5.9f, East, 0.9f, feltWarm);
            Cabinet(floor, "Aktenschrank", 7.65f, 1.7f, West, new Vector3(1.8f, 1.2f, 0.42f), oak, 4, 3);
            for (int i = 0; i < 3; i++) PottedPlant(floor, new Vector3(7.65f, 1.21f, 1.1f + i * 0.55f), i);
            TallPlant(floor, 4.6f, 0.75f, 1.1f, 16);
            StripLamp(floor, lights, 6f, 3.2f, 2f, 90f, 6.5f, 11f);
            StripLamp(floor, lights, 6f, 6f, 1.4f, 90f, 5.5f, 7f);

            // Chefbüro
            Rug(floor, 11.3f, 3f, 4.2f, 3.2f, 0f, navy, amber);
            ExecutiveDesk(floor, 11.9f, 2.6f, South);
            Sofa(floor, 13.4f, 5.6f, West, 1.7f, leather);
            CoffeeTable(floor, 12.1f, 5.7f);
            Shelf(floor, 9.6f, 6.98f, South, 1.8f, 2.1f, 5, 26);
            Cabinet(floor, "Hausbar", 8.35f, 1.6f, East, new Vector3(1.5f, 0.9f, 0.42f), darkWood, 3, 1);
            Carafe(floor, new Vector3(8.35f, 0.91f, 1.3f), 3);
            for (int i = 0; i < 3; i++) Vase(floor, new Vector3(8.35f, 0.91f, 1.8f + i * 0.2f), i);
            Globe(floor, 9f, 0.75f);
            Picture(floor, new Vector3(13.4f, 1.65f, 7.12f), South, 1f, 0.8f, coral);
            TallPlant(floor, 13.4f, 0.7f, 1.2f, 17);
            PuttingMat(floor, 9.35f, 4.6f);
            PaperLantern(floor, lights, 11.2f, 2.9f, 0.6f, true);
            PaperLantern(floor, lights, 12.2f, 3.5f, 0.42f, false);
            StripLamp(floor, lights, 11f, 5.6f, 2f, 90f, 6.5f, 10f);

            // Büro 3 und 4
            WorkDesk(floor, 5.8f, 11.8f, South, 16, felt);
            Cabinet(floor, "Aktenschrank", 5.2f, 13.35f, South, new Vector3(1.4f, 1.2f, 0.42f), gunLight, 3, 4, true);
            Picture(floor, new Vector3(4.08f, 1.65f, 12.6f), East, 0.8f, 0.6f, teal);
            TallPlant(floor, 7.05f, 13.1f, 0.95f, 18);
            StripLamp(floor, lights, 5.8f, 11.3f, 1.6f, 90f, 6f, 11f);
            WorkDesk(floor, 9.7f, 11.8f, South, 17, feltWarm);
            Shelf(floor, 7.75f, 11.6f, East, 1.7f, 2.1f, 5, 27);
            Crate(floor, new Vector3(10.5f, 0f, 13f), 0.5f, 12f);
            StripLamp(floor, lights, 9.2f, 11.3f, 1.6f, 90f, 6f, 11f);

            // Buchhaltung
            WorkDesk(floor, 6.2f, 15.7f, East, 18, feltWarm);
            WorkDesk(floor, 8.7f, 16.4f, West, 19, felt);
            FileRack(floor, 6.4f, 13.88f, 0f, 36, 1.8f);
            FileRack(floor, 4.35f, 17.1f, East, 37, 1.2f);
            Cabinet(floor, "Tresor", 10.62f, 14.4f, West, new Vector3(0.8f, 1.3f, 0.6f), gun, 1, 1, true);
            StripLamp(floor, lights, 7.5f, 15.8f, 2.4f, 90f, 7f, 12f);

            // Oberer Treppenabsatz
            Bench(floor, 11.35f, 14.4f, East);
            for (int i = 0; i < 3; i++) Picture(floor, new Vector3(13.82f, 1.65f, 12.7f + i * 1.3f), West, 0.7f, 0.9f, new[] { teal, amber, coral }[i]);
            TallPlant(floor, 13.5f, 17.5f, 1f, 22);
            StripLamp(floor, lights, 12.4f, 10.6f, 1.4f, 90f, 5.8f, 9f);
            StripLamp(floor, lights, 12f, 17f, 1.2f, 90f, 5.5f, 8f);
        }

        // --- Licht ------------------------------------------------------------------

        /// <summary>Schlanke Hängeleuchte. turn 0 = entlang Z, 90 = entlang X.</summary>
        static void StripLamp(Transform parent, Transform lights, float x, float z, float length, float turn, float range, float intensity)
        {
            var lamp = Furniture(parent, "Lichtleiste", x, z, turn, RoomHeight);
            foreach (int side in new[] { -1, 1 }) Part(lamp, "Seil", MeshFactory.Cylinder(4, 0.004f, 0.004f, 0.32f), black, new Vector3(0f, -0.16f, side * length * 0.4f));
            Part(lamp, "Gehäuse", MeshFactory.Box(new Vector3(0.08f, 0.055f, length), 0.012f), oak, Vector3.down * 0.34f);
            Part(lamp, "Lichtstreifen", MeshFactory.Box(new Vector3(0.05f, 0.018f, length - 0.08f), 0.004f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), Vector3.down * 0.372f);
            foreach (var visual in lamp.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Lamp(lights, lamp.position + Vector3.down * 0.42f, range, intensity);
        }

        /// <summary>Runde Papierleuchte.</summary>
        static void PaperLantern(Transform parent, Transform lights, float x, float z, float drop, bool lit)
        {
            var lamp = Furniture(parent, "Papierleuchte", x, z, 0f, RoomHeight);
            Part(lamp, "Kabel", MeshFactory.Cylinder(4, 0.005f, 0.005f, drop), black, Vector3.down * drop * 0.5f);
            Part(lamp, "Schirm", MeshFactory.Ball(0.21f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), Vector3.down * (drop + 0.1f));
            foreach (var visual in lamp.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (lit) Glimmer(lights, lamp.position + Vector3.down * (drop + 0.1f), 5f, 4.5f);
        }

        /// <summary>Kugelleuchten in verschiedener Höhe im Luftraum der Halle.</summary>
        static void AtriumLights(Transform floor, Transform lights)
        {
            const float top = Storey + RoomHeight;
            var spots = new[] { (-2.9f, 1.5f, 1.5f), (-2.95f, 3.4f, 2.5f), (-0.4f, 6.3f, 1.6f), (-2.9f, 5.2f, 1.9f), (0.9f, 6.2f, 2.6f), (1f, 0.9f, 2.2f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (x, z, drop) = spots[i];
                var lamp = Empty(floor, "Kugelleuchte", new Vector3(x, top, z));
                Part(lamp, "Kabel", MeshFactory.Cylinder(4, 0.006f, 0.006f, drop), black, Vector3.down * drop * 0.5f);
                Part(lamp, "Fassung", MeshFactory.Cylinder(8, 0.06f, 0.035f, 0.09f), brass, Vector3.down * (drop - 0.02f));
                Part(lamp, "Kugel", MeshFactory.Ball(0.17f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), Vector3.down * (drop + 0.17f));
                foreach (var visual in lamp.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (i % 2 == 0) Glimmer(lights, lamp.position + Vector3.down * (drop + 0.2f), 7f, 7f);
            }
            Lamp(lights, new Vector3(0f, top - 0.6f, 6.3f), 9f, 18f);
        }

        /// <summary>
        /// Schein der Serverschränke. Sie hängen an der Notstromanlage und leuchten auch, wenn der Strom abgestellt ist.
        /// Sky lässt Lichter mit dem Namen "Feuerschein" in Ruhe.
        /// </summary>
        static void Shine(Transform lights, Vector3 position, Color color, float range, float intensity)
        {
            Glimmer(lights, position, range, intensity, "Feuerschein");
            lights.GetChild(lights.childCount - 1).GetComponent<Light>().color = color;
        }

        // --- Zerbrechliches ----------------------------------------------------------------

        /// <summary>Kleinkram, der bei einem Treffer zerspringt. Nur Kugeln merken etwas davon, Blicke und Wege nicht.</summary>
        static Transform Fragile(Transform parent, string name, Vector3 position, float turn, Vector3 box, Color shards)
        {
            var root = Empty(parent, name, position);
            root.localEulerAngles = new Vector3(0f, turn, 0f);
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.center = Vector3.up * (box.y * 0.5f);
            shape.size = box;
            root.gameObject.layer = Layers.Target;
            var breakable = root.gameObject.AddComponent<Breakable>();
            breakable.shardColor = shards;
            breakable.returnDelay = 0f;
            return root;
        }

        /// <summary>Bildschirm auf Standfuß, die Anzeige zeigt nach +Z.</summary>
        static void Monitor(Transform parent, Vector3 position, float turn, int variant)
        {
            var root = Fragile(parent, "Bildschirm", position, turn, new Vector3(0.58f, 0.5f, 0.12f), Palette.Hex("5B6A72"));
            Block(root, "Fuß", new Vector3(0.22f, 0.012f, 0.16f), new Vector3(0f, 0.006f, 0f), black, 0.003f);
            Block(root, "Hals", new Vector3(0.04f, 0.16f, 0.025f), new Vector3(0f, 0.09f, -0.03f), black, 0.004f);
            Block(root, "Gehäuse", new Vector3(0.58f, 0.35f, 0.028f), new Vector3(0f, 0.32f, 0f), black, 0.008f);
            var glow = variant % 3 == 0 ? Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f) : variant % 3 == 1 ? screenWarm : screenLilac;
            Block(root, "Anzeige", new Vector3(0.545f, 0.315f, 0.004f), new Vector3(0f, 0.32f, 0.0145f), glow, 0.001f);
            // Fensterchen, Zeilen und Balken
            if (variant % 2 == 0)
                for (int i = 0; i < 5; i++) Block(root, "Zeile", new Vector3(0.34f - (i * variant + i) % 4 * 0.05f, 0.014f, 0.003f), new Vector3(0.03f + (i * variant) % 3 * 0.02f, 0.42f - i * 0.045f, 0.0175f), black, 0.0005f);
            else
                for (int i = 0; i < 6; i++)
                {
                    float tall = 0.06f + (i * 5 + variant) % 7 * 0.022f;
                    Block(root, "Balken", new Vector3(0.045f, tall, 0.003f), new Vector3(-0.19f + i * 0.075f, 0.2f + tall * 0.5f, 0.0175f), black, 0.0005f);
                }
        }

        static void LaptopOn(Transform parent, Vector3 position, float turn)
        {
            var root = Fragile(parent, "Laptop", position, turn, new Vector3(0.34f, 0.24f, 0.26f), Palette.Hex("8C949B"));
            Block(root, "Tastaturteil", new Vector3(0.33f, 0.015f, 0.23f), new Vector3(0f, 0.008f, 0.02f), gunLight, 0.004f);
            Block(root, "Tasten", new Vector3(0.28f, 0.004f, 0.11f), new Vector3(0f, 0.017f, -0.01f), black, 0.001f);
            Block(root, "Deckel", new Vector3(0.33f, 0.22f, 0.01f), new Vector3(0f, 0.115f, -0.125f), gunLight, 0.003f, new Vector3(-14f, 0f, 0f));
            Block(root, "Anzeige", new Vector3(0.3f, 0.19f, 0.003f), new Vector3(0f, 0.117f, -0.118f), screenWarm, 0.001f, new Vector3(-14f, 0f, 0f));
        }

        static void Mug(Transform parent, Vector3 position, int variant)
        {
            var material = new[] { coral, amber, teal, linen, navy }[variant % 5];
            var root = Fragile(parent, "Becher", position, variant * 47f, new Vector3(0.12f, 0.12f, 0.12f), material.GetColor("_BaseColor"));
            Part(root, "Becher", MeshFactory.Cylinder(9, 0.034f, 0.04f, 0.095f), material, Vector3.up * 0.048f);
            Part(root, "Kaffee", MeshFactory.Cylinder(9, 0.034f, 0.034f, 0.004f), darkWood, Vector3.up * 0.093f);
            Block(root, "Henkel", new Vector3(0.012f, 0.05f, 0.03f), new Vector3(0f, 0.05f, 0.05f), material, 0.004f);
        }

        static void PottedPlant(Transform parent, Vector3 position, int variant)
        {
            var pot = new[] { coral, linen, amber, teal }[variant % 4];
            var root = Fragile(parent, "Töpfchen", position, variant * 71f, new Vector3(0.18f, 0.28f, 0.18f), pot.GetColor("_BaseColor"));
            Part(root, "Topf", MeshFactory.Cylinder(8, 0.05f, 0.07f, 0.1f), pot, Vector3.up * 0.05f);
            for (int i = 0; i < 6; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(variant % 2 == 0 ? 12f + i * 4f : 34f + i * 5f, 0f, 0f);
                Part(root, "Blatt", MeshFactory.Diamond(new Vector3(0.026f, 0.1f, 0.006f)), i % 3 == 0 ? leaf : hedge, Vector3.up * 0.1f + rotation * Vector3.up * 0.09f).transform.localRotation = rotation;
            }
        }

        static void DeskLamp(Transform parent, Vector3 position, float turn, Material material)
        {
            var root = Fragile(parent, "Schreibtischlampe", position, turn, new Vector3(0.18f, 0.42f, 0.3f), material.GetColor("_BaseColor"));
            Part(root, "Fuß", MeshFactory.Cylinder(10, 0.07f, 0.06f, 0.025f), material, Vector3.up * 0.012f);
            Block(root, "Arm unten", new Vector3(0.014f, 0.26f, 0.014f), new Vector3(0f, 0.14f, -0.05f), brass, 0.003f, new Vector3(-24f, 0f, 0f));
            Block(root, "Arm oben", new Vector3(0.014f, 0.24f, 0.014f), new Vector3(0f, 0.32f, 0f), brass, 0.003f, new Vector3(58f, 0f, 0f));
            Part(root, "Schirm", MeshFactory.Cylinder(9, 0.07f, 0.03f, 0.08f), material, new Vector3(0f, 0.36f, 0.12f), new Vector3(-18f, 0f, 0f));
            Part(root, "Licht", MeshFactory.Cylinder(9, 0.058f, 0.058f, 0.006f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), new Vector3(0f, 0.322f, 0.132f), new Vector3(-18f, 0f, 0f));
        }

        static void PhotoFrame(Transform parent, Vector3 position, float turn, Material motif)
        {
            var root = Fragile(parent, "Fotorahmen", position, turn, new Vector3(0.16f, 0.2f, 0.1f), Palette.Hex("D6EDEE"));
            Block(root, "Rahmen", new Vector3(0.15f, 0.19f, 0.014f), new Vector3(0f, 0.093f, 0f), oak, 0.004f, new Vector3(-12f, 0f, 0f));
            Block(root, "Foto", new Vector3(0.115f, 0.15f, 0.004f), new Vector3(0f, 0.095f, 0.008f), motif, 0.001f, new Vector3(-12f, 0f, 0f));
        }

        static void Carafe(Transform parent, Vector3 position, int glasses)
        {
            var root = Fragile(parent, "Karaffe", position, 0f, new Vector3(0.16f, 0.3f, 0.16f), Palette.Hex("D6EDEE"));
            Part(root, "Bauch", MeshFactory.Cylinder(9, 0.055f, 0.06f, 0.15f), glass, Vector3.up * 0.075f);
            Part(root, "Hals", MeshFactory.Cylinder(9, 0.06f, 0.028f, 0.07f), glass, Vector3.up * 0.185f);
            Part(root, "Stopfen", MeshFactory.Ball(0.03f), oak, Vector3.up * 0.235f);
            for (int i = 0; i < glasses; i++)
            {
                var cup = Fragile(parent, "Glas", position + new Vector3(0.14f * Mathf.Cos(i * 1.3f + 0.6f), 0f, 0.14f * Mathf.Sin(i * 1.3f + 0.6f)), 0f, new Vector3(0.09f, 0.11f, 0.09f), Palette.Hex("D6EDEE"));
                Part(cup, "Glas", MeshFactory.Cylinder(8, 0.026f, 0.032f, 0.09f), glass, Vector3.up * 0.045f);
            }
        }

        static void CoffeeMachine(Transform parent, Vector3 position, float turn)
        {
            var root = Fragile(parent, "Kaffeemaschine", position, turn, new Vector3(0.36f, 0.44f, 0.4f), Palette.Hex("9AA3A8"));
            Block(root, "Rücken", new Vector3(0.34f, 0.4f, 0.16f), new Vector3(0f, 0.2f, -0.1f), gunLight, 0.02f);
            Block(root, "Kopf", new Vector3(0.34f, 0.13f, 0.3f), new Vector3(0f, 0.345f, 0.02f), coral, 0.025f);
            Block(root, "Tropfschale", new Vector3(0.3f, 0.035f, 0.24f), new Vector3(0f, 0.018f, 0.06f), black, 0.008f);
            foreach (int side in new[] { -1, 1 }) Part(root, "Auslauf", MeshFactory.Cylinder(6, 0.012f, 0.016f, 0.05f), black, new Vector3(side * 0.05f, 0.26f, 0.1f));
            Part(root, "Tasse", MeshFactory.Cylinder(9, 0.026f, 0.034f, 0.055f), linen, new Vector3(-0.05f, 0.063f, 0.1f));
            Part(root, "Bohnenbehälter", MeshFactory.Cylinder(9, 0.07f, 0.09f, 0.08f), glass, new Vector3(0.06f, 0.44f, -0.06f));
            Block(root, "Anzeige", new Vector3(0.09f, 0.045f, 0.004f), new Vector3(0f, 0.36f, 0.171f), screenWarm, 0.001f);
            for (int i = 0; i < 3; i++) Part(root, "Knopf", MeshFactory.Cylinder(8, 0.011f, 0.011f, 0.012f), brass, new Vector3(0.085f + i * 0.028f, 0.36f, 0.171f), new Vector3(90f, 0f, 0f));
        }

        static void Trophy(Transform parent, Vector3 position, int variant)
        {
            var root = Fragile(parent, "Pokal", position, 0f, new Vector3(0.16f, 0.3f, 0.16f), brass.GetColor("_BaseColor"));
            Block(root, "Sockel", new Vector3(0.11f, 0.05f, 0.11f), Vector3.up * 0.025f, darkWood, 0.008f);
            Part(root, "Stiel", MeshFactory.Cylinder(7, 0.03f, 0.012f, 0.09f), brass, Vector3.up * 0.095f);
            if (variant % 2 == 0) Part(root, "Kelch", MeshFactory.Cylinder(9, 0.025f, 0.07f, 0.12f), brass, Vector3.up * 0.195f);
            else Part(root, "Stern", MeshFactory.Diamond(new Vector3(0.06f, 0.08f, 0.025f)), variant == 1 ? coral : teal, Vector3.up * 0.21f);
        }

        // --- Arbeitsplätze ------------------------------------------------------------------

        static void OfficeChair(Transform parent, float x, float z, float turn, Material fabric)
        {
            var chair = Furniture(parent, "Bürostuhl", x, z, turn);
            Cushion(chair, "Sitz", new Vector3(0.48f, 0.09f, 0.46f), new Vector3(0f, 0.47f, 0f), fabric, 0.035f);
            Cushion(chair, "Lehne", new Vector3(0.44f, 0.52f, 0.06f), new Vector3(0f, 0.86f, -0.23f), fabric, 0.028f, new Vector3(-9f, 0f, 0f));
            Block(chair, "Bügel", new Vector3(0.06f, 0.36f, 0.03f), new Vector3(0f, 0.6f, -0.25f), black, 0.008f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(chair, "Armlehne", new Vector3(0.05f, 0.03f, 0.26f), new Vector3(side * 0.27f, 0.68f, 0.02f), black, 0.01f);
                Block(chair, "Strebe", new Vector3(0.03f, 0.2f, 0.04f), new Vector3(side * 0.27f, 0.58f, -0.02f), black, 0.008f);
            }
            Part(chair, "Säule", MeshFactory.Cylinder(8, 0.028f, 0.028f, 0.36f), gunLight, Vector3.up * 0.25f);
            for (int i = 0; i < 5; i++)
            {
                var arm = Quaternion.Euler(0f, i * 72f, 0f);
                Block(chair, "Ausleger", new Vector3(0.045f, 0.03f, 0.28f), arm * new Vector3(0f, 0.075f, 0.13f), black, 0.008f, i * 72f);
                Part(chair, "Rolle", MeshFactory.Ball(0.03f), black, arm * new Vector3(0f, 0.03f, 0.26f));
            }
        }

        /// <summary>Alles, was auf einem Arbeitsplatz steht. Wer hier arbeitet, sitzt bei -Z und schaut nach +Z.</summary>
        static void DeskPlace(Transform desk, float x, float z, float turn, int seed)
        {
            var place = Empty(desk, "Arbeitsplatz", new Vector3(x, DeskHeight + 0.021f, z));
            place.localEulerAngles = new Vector3(0f, turn, 0f);
            var random = new System.Random(seed * 97 + 11);
            int kind = random.Next(4);
            if (kind == 0) LaptopOn(place, new Vector3(0f, 0f, 0.02f), South + random.Next(-8, 9));
            else if (kind == 1)
                foreach (int side in new[] { -1, 1 }) Monitor(place, new Vector3(side * 0.3f, 0f, 0.17f), South + side * 14f, random.Next(12));
            else Monitor(place, new Vector3(random.Next(-1, 2) * 0.08f, 0f, 0.17f), South + random.Next(-9, 10), random.Next(12));
            if (kind != 0)
            {
                Block(place, "Tastatur", new Vector3(0.4f, 0.016f, 0.13f), new Vector3(0f, 0.008f, -0.13f), random.Next(3) == 0 ? linen : black, 0.004f, random.Next(-4, 5));
                Block(place, "Maus", new Vector3(0.055f, 0.025f, 0.09f), new Vector3(0.29f, 0.012f, -0.13f), black, 0.01f, random.Next(-20, 21));
            }
            if (random.Next(3) > 0) Mug(place, new Vector3(-0.42f - (float)random.NextDouble() * 0.1f, 0f, -0.04f), random.Next(5));
            int corner = random.Next(5);
            var at = new Vector3(0.58f, 0f, 0.16f);
            if (corner == 0) PottedPlant(place, at, random.Next(4));
            else if (corner == 1) DeskLamp(place, at, 200f, random.Next(2) == 0 ? teal : coral);
            else if (corner == 2) PhotoFrame(place, at, 200f, random.Next(2) == 0 ? amber : sage);
            else
                for (int i = 0; i < 3 + random.Next(4); i++) Block(place, "Akte", new Vector3(0.22f, 0.018f, 0.3f), new Vector3(0.56f, 0.01f + i * 0.019f, 0.02f), new[] { linen, amber, teal, linen }[random.Next(4)], 0.003f, random.Next(-14, 15));
            // Notizen und Zettel
            for (int i = 0; i < random.Next(4); i++) Block(place, "Notiz", new Vector3(0.075f, 0.003f, 0.075f), new Vector3(-0.3f + i * 0.1f, 0.002f, -0.26f + i % 2 * 0.03f), new[] { amber, peach, sage }[i], 0.0005f, random.Next(-25, 26));
            if (random.Next(2) == 0) Block(place, "Papier", new Vector3(0.21f, 0.004f, 0.29f), new Vector3(-0.55f, 0.002f, -0.1f), linen, 0.0005f, random.Next(-20, 21));
        }

        /// <summary>Vier Schreibtische Kopf an Kopf mit halbhohen Trennwänden aus Filz. Dahinter kann man hocken.</summary>
        static void DeskIsland(Transform parent, float x, float z, int seed, Material fabric)
        {
            var island = Furniture(parent, "Schreibtischinsel", x, z, 0f);
            Screen(island, new Vector3(3.04f, 1f, 0.05f), new Vector3(0f, 0.78f, 0f), fabric);
            Screen(island, new Vector3(0.05f, 1f, 1.5f), new Vector3(0f, 0.78f, 0f), fabric);
            foreach (int side in new[] { -1, 1 })
                foreach (int row in new[] { -1, 1 })
                {
                    Timber(island, "Platte", new Vector3(1.46f, 0.04f, 0.74f), new Vector3(side * 0.77f, DeskHeight, row * 0.4f), oakLight, 0.01f);
                    foreach (int end in new[] { -1, 1 }) Block(island, "Bein", new Vector3(0.05f, DeskHeight, 0.05f), new Vector3(side * 0.77f + end * 0.68f, DeskHeight * 0.5f, row * 0.7f), anthracite, 0.008f);
                    int number = seed * 4 + (side + 1) + (row + 1) / 2;
                    Drawers(island, side * 1.24f, row * 0.36f, row > 0 ? 0f : South, number % 2 == 0 ? linen : anthracite);
                    DeskPlace(island, side * 0.77f, row * 0.4f, row > 0 ? South : 0f, number);
                    var random = new System.Random(number * 5);
                    OfficeChair(parent, x + side * 0.7f + (float)random.NextDouble() * 0.2f - 0.1f, z + row * (1f + (float)random.NextDouble() * 0.2f), (row > 0 ? South : 0f) + random.Next(-35, 36), number % 3 == 0 ? feltWarm : number % 3 == 1 ? navy : felt);
                    // Zettel an der Trennwand
                    for (int i = 0; i < 4; i++) Block(island, "Zettel", new Vector3(0.085f, 0.1f, 0.003f), new Vector3(side * (0.35f + i * 0.27f), 1.14f + i % 2 * 0.05f, row * 0.028f), new[] { amber, linen, peach, sage }[(i + number) % 4], 0.0005f, new Vector3(0f, 0f, (i * 37 + number * 13) % 15 - 7f));
                }
        }

        /// <summary>Bespannte Trennwand. Kugeln gehen hindurch, Blicke nicht.</summary>
        static void Screen(Transform parent, Vector3 size, Vector3 position, Material fabric)
        {
            Cushion(parent, "Trennwand", size, position, fabric, 0.015f).AddComponent<Penetrable>();
            Block(parent, "Kante", new Vector3(size.x + 0.02f, 0.03f, size.z + 0.02f), position + Vector3.up * (size.y * 0.5f), oak, 0.006f);
        }

        static void HalfWall(Transform parent, float x, float z, float turn, float width, Material fabric)
        {
            var root = Furniture(parent, "Stellwand", x, z, turn);
            Screen(root, new Vector3(width, 1.3f, 0.07f), new Vector3(0f, 0.72f, 0f), fabric);
            foreach (int side in new[] { -1, 1 }) Block(root, "Standfuß", new Vector3(0.07f, 0.05f, 0.46f), new Vector3(side * width * 0.38f, 0.025f, 0f), anthracite, 0.01f);
            for (int i = 0; i < 5; i++) Block(root, "Zettel", new Vector3(0.15f, 0.2f, 0.003f), new Vector3((i - 2) * width * 0.17f, 0.95f + i % 2 * 0.12f, -0.038f), new[] { linen, amber, linen, peach, sage }[i], 0.0005f, new Vector3(0f, 0f, i * 23f % 9f - 4f));
        }

        static void Drawers(Transform parent, float x, float z, float turn, Material material)
        {
            var root = Furniture(parent, "Rollcontainer", x, z, turn);
            Solid(root, "Korpus", new Vector3(0.4f, 0.56f, 0.52f), new Vector3(0f, 0.34f, 0f), material, 0.01f).AddComponent<Surface>().kind = SurfaceKind.Metall;
            for (int i = 0; i < 3; i++)
            {
                Block(root, "Lade", new Vector3(0.37f, 0.16f, 0.015f), new Vector3(0f, 0.16f + i * 0.175f, 0.263f), material, 0.004f);
                Block(root, "Griff", new Vector3(0.12f, 0.014f, 0.02f), new Vector3(0f, 0.2f + i * 0.175f, 0.278f), brass, 0.004f);
            }
        }

        /// <summary>Einzelner Schreibtisch. Wer hier arbeitet, sitzt bei -Z.</summary>
        static void WorkDesk(Transform parent, float x, float z, float turn, int seed, Material fabric, float width = 1.7f)
        {
            var desk = Furniture(parent, "Schreibtisch", x, z, turn);
            Timber(desk, "Platte", new Vector3(width, 0.045f, 0.78f), new Vector3(0f, DeskHeight, 0f), oak);
            Timber(desk, "Blende", new Vector3(width - 0.2f, 0.42f, 0.025f), new Vector3(0f, 0.5f, 0.33f), oakLight);
            foreach (int side in new[] { -1, 1 })
            {
                Block(desk, "Gestell", new Vector3(0.05f, DeskHeight, 0.05f), new Vector3(side * (width * 0.5f - 0.06f), DeskHeight * 0.5f, 0.32f), anthracite, 0.008f);
                Block(desk, "Gestell", new Vector3(0.05f, DeskHeight, 0.05f), new Vector3(side * (width * 0.5f - 0.06f), DeskHeight * 0.5f, -0.32f), anthracite, 0.008f);
                Block(desk, "Kufe", new Vector3(0.05f, 0.04f, 0.68f), new Vector3(side * (width * 0.5f - 0.06f), 0.02f, 0f), anthracite, 0.008f);
            }
            Drawers(desk, width * 0.5f - 0.32f, 0.02f, South, anthracite);
            DeskPlace(desk, 0f, 0.02f, 0f, seed);
            var chair = desk.TransformPoint(new Vector3(-0.12f, 0f, -0.75f)) - parent.position;
            OfficeChair(parent, chair.x, chair.z, turn + (seed * 31 % 50 - 25), fabric);
        }

        static void ExecutiveDesk(Transform parent, float x, float z, float turn)
        {
            var desk = Furniture(parent, "Chefschreibtisch", x, z, turn);
            Solid(desk, "Front", new Vector3(2.3f, 0.68f, 0.08f), new Vector3(0f, 0.36f, 0.42f), darkWood, 0.02f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            for (int i = 0; i < 9; i++) Block(desk, "Leiste", new Vector3(0.05f, 0.62f, 0.03f), new Vector3(-1f + i * 0.25f, 0.36f, 0.47f), wood, 0.008f);
            Timber(desk, "Platte", new Vector3(2.5f, 0.06f, 1.05f), new Vector3(0f, 0.75f, 0f), darkWood, 0.02f);
            Block(desk, "Unterlage", new Vector3(0.75f, 0.008f, 0.45f), new Vector3(0f, 0.784f, -0.2f), leather, 0.003f);
            foreach (int side in new[] { -1, 1 }) Cabinet(desk, "Unterschrank", side * 0.92f, -0.05f, South, new Vector3(0.5f, 0.72f, 0.8f), darkWood, 1, 3);
            Monitor(desk, new Vector3(-0.55f, 0.78f, 0.12f), South - 24f, 3);
            DeskLamp(desk, new Vector3(0.95f, 0.78f, 0.15f), 215f, brass);
            PhotoFrame(desk, new Vector3(0.6f, 0.78f, 0.25f), 195f, teal);
            Mug(desk, new Vector3(0.45f, 0.78f, -0.1f), 4);
            Part(desk, "Füller", MeshFactory.Cylinder(6, 0.007f, 0.004f, 0.14f), brass, new Vector3(0.22f, 0.795f, -0.15f), new Vector3(90f, 24f, 0f));
            for (int i = 0; i < 4; i++) Block(desk, "Mappe", new Vector3(0.24f, 0.02f, 0.32f), new Vector3(-1f, 0.79f + i * 0.021f, -0.1f), i % 2 == 0 ? leather : navy, 0.003f, i * 8f - 10f);
            var pendulum = Fragile(desk, "Kugelpendel", new Vector3(0.2f, 0.78f, 0.28f), 0f, new Vector3(0.24f, 0.2f, 0.14f), brass.GetColor("_BaseColor"));
            Block(pendulum, "Sockel", new Vector3(0.22f, 0.02f, 0.12f), Vector3.up * 0.01f, darkWood, 0.004f);
            foreach (int side in new[] { -1, 1 }) Block(pendulum, "Bügel", new Vector3(0.2f, 0.008f, 0.008f), new Vector3(0f, 0.18f, side * 0.045f), gunLight, 0.002f);
            for (int i = 0; i < 5; i++) Part(pendulum, "Kugel", MeshFactory.Ball(0.017f), gunLight, new Vector3(-0.07f + i * 0.035f, 0.07f, 0f));

            var seat = desk.TransformPoint(new Vector3(-0.1f, 0f, -1f)) - parent.position;
            var chair = Furniture(parent, "Chefsessel", seat.x, seat.z, turn + 14f);
            Cushion(chair, "Sitz", new Vector3(0.6f, 0.14f, 0.56f), new Vector3(0f, 0.48f, 0f), leather, 0.05f);
            Cushion(chair, "Lehne", new Vector3(0.58f, 0.84f, 0.12f), new Vector3(0f, 0.95f, -0.28f), leather, 0.05f, new Vector3(-8f, 0f, 0f));
            foreach (int side in new[] { -1, 1 }) Block(chair, "Armlehne", new Vector3(0.08f, 0.24f, 0.44f), new Vector3(side * 0.32f, 0.62f, 0f), leather, 0.03f);
            Part(chair, "Säule", MeshFactory.Cylinder(8, 0.035f, 0.035f, 0.36f), brass, Vector3.up * 0.25f);
            for (int i = 0; i < 5; i++) Block(chair, "Ausleger", new Vector3(0.05f, 0.035f, 0.32f), Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.05f, 0.15f), brass, 0.01f, i * 72f);
        }

        // --- Besprechen und Zeigen ---------------------------------------------------------------

        /// <summary>Langer Tisch mit Stühlen an beiden Seiten. Ohne Drehung läuft er entlang Z.</summary>
        static void MeetingTable(Transform parent, float x, float z, float turn, float length, int seats, int seed)
        {
            var table = Furniture(parent, "Besprechungstisch", x, z, turn);
            Timber(table, "Platte", new Vector3(1.25f, 0.055f, length), new Vector3(0f, 0.75f, 0f), oak, 0.02f);
            foreach (int end in new[] { -1, 1 }) Timber(table, "Fuß", new Vector3(0.75f, 0.72f, 0.09f), new Vector3(0f, 0.36f, end * length * 0.34f), anthracite);
            Block(table, "Kabelkanal", new Vector3(0.16f, 0.008f, length * 0.5f), new Vector3(0f, 0.781f, 0f), anthracite, 0.002f);
            var random = new System.Random(seed * 41);
            float step = (length - 0.3f) / seats;
            for (int i = 0; i < seats; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float at = -length * 0.5f + 0.15f + (i + 0.5f) * step;
                    var seat = table.TransformPoint(new Vector3(side * (0.92f + (float)random.NextDouble() * 0.12f), 0f, at)) - parent.position;
                    OfficeChair(parent, seat.x, seat.z, turn + (side < 0 ? East : West) + random.Next(-22, 23), i % 2 == 0 ? felt : navy);
                    int kind = random.Next(4);
                    var spot = new Vector3(side * 0.4f, 0.778f, at);
                    if (kind == 0) LaptopOn(table, spot, side < 0 ? West : East);
                    else if (kind == 1) Mug(table, spot + new Vector3(0f, 0f, 0.2f), random.Next(5));
                    if (kind > 0) Block(table, "Unterlagen", new Vector3(0.3f, 0.012f, 0.21f), spot + Vector3.up * 0.006f, random.Next(2) == 0 ? linen : amber, 0.002f, random.Next(-12, 13));
                }
            Carafe(table, new Vector3(0f, 0.785f, length * 0.12f), 4);
        }

        static void StandingTable(Transform parent, float x, float z)
        {
            var table = Furniture(parent, "Stehtisch", x, z, 0f);
            Timber(table, "Platte", new Vector3(1.5f, 0.05f, 0.65f), new Vector3(0f, 1.08f, 0f), oak);
            foreach (int side in new[] { -1, 1 })
            {
                Block(table, "Fuß", new Vector3(0.06f, 1.06f, 0.5f), new Vector3(side * 0.6f, 0.53f, 0f), anthracite, 0.012f);
                Stool(parent, x + side * 0.42f, z - 0.62f, side < 0 ? feltWarm : felt);
            }
            LaptopOn(table, new Vector3(-0.3f, 1.105f, 0f), 170f);
            Mug(table, new Vector3(0.35f, 1.105f, 0.1f), 2);
        }

        static void Stool(Transform parent, float x, float z, Material fabric)
        {
            var stool = Furniture(parent, "Barhocker", x, z, x * 50f);
            Part(stool, "Polster", MeshFactory.Cylinder(10, 0.18f, 0.17f, 0.08f), fabric, Vector3.up * 0.76f);
            Part(stool, "Stange", MeshFactory.Cylinder(8, 0.025f, 0.025f, 0.72f), gunLight, Vector3.up * 0.38f);
            Part(stool, "Fußring", MeshFactory.Ring(12, 0.15f, 0.135f, 0.018f), gunLight, Vector3.up * 0.3f, new Vector3(90f, 0f, 0f));
            Part(stool, "Teller", MeshFactory.Cylinder(12, 0.19f, 0.17f, 0.025f), anthracite, Vector3.up * 0.013f);
            var shape = stool.gameObject.AddComponent<CapsuleCollider>();
            shape.center = Vector3.up * 0.4f;
            shape.radius = 0.16f;
            shape.height = 0.8f;
        }

        /// <summary>Weiße Tafel mit Gekritzel. position ist die Mitte an der Wand.</summary>
        static void Whiteboard(Transform parent, Vector3 position, float turn, float width, float height, int seed)
        {
            var board = Furniture(parent, "Whiteboard", position.x, position.z, turn, position.y);
            Block(board, "Rahmen", new Vector3(width + 0.05f, height + 0.05f, 0.025f), Vector3.zero, gunLight, 0.006f);
            Scribbles(board, width, height, 0.014f, seed);
            Block(board, "Ablage", new Vector3(width * 0.5f, 0.02f, 0.07f), new Vector3(0f, -height * 0.5f - 0.02f, 0.04f), gunLight, 0.005f);
            for (int i = 0; i < 3; i++) Block(board, "Stift", new Vector3(0.12f, 0.016f, 0.016f), new Vector3(-0.15f + i * 0.15f, -height * 0.5f, 0.045f), new[] { coral, teal, navy }[i], 0.005f);
        }

        static void Scribbles(Transform board, float width, float height, float front, int seed)
        {
            Block(board, "Fläche", new Vector3(width, height, 0.006f), new Vector3(0f, 0f, front - 0.001f), Palette.Lit("Emaille", Palette.Hex("FBF8F0"), 0.6f), 0.001f);
            var random = new System.Random(seed * 53);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            var inks = new[] { navy, coral, teal };
            void Line(float x, float y, float length, float angle, Material ink, float thick = 0.011f) => Block(board, "Strich", new Vector3(length, thick, 0.002f), new Vector3(x, y, front + 0.003f), ink, 0.0005f, new Vector3(0f, 0f, angle));
            // links eine Kurve, rechts Kästen mit Pfeilen, dazwischen Text
            float left = -width * 0.5f, low = -height * 0.5f;
            Line(left + width * 0.2f, low + height * 0.16f, width * 0.3f, 0f, navy);
            Line(left + width * 0.05f, low + height * 0.42f, height * 0.52f, 90f, navy);
            float level = low + height * 0.24f;
            for (int i = 0; i < 4; i++)
            {
                float rise = Next(-0.04f, 0.15f) * height, step = width * 0.07f;
                Line(left + width * 0.085f + i * step, level + rise * 0.5f, Mathf.Sqrt(rise * rise + step * step) + 0.006f, Mathf.Atan2(rise, step) * Mathf.Rad2Deg, coral, 0.014f);
                level += rise;
            }
            for (int i = 0; i < 6; i++)
            {
                float length = Next(0.1f, 0.24f) * width;
                Line(left + width * 0.42f + length * 0.5f, low + height * (0.86f - i * 0.11f), length, Next(-1.5f, 1.5f), inks[random.Next(3)], i == 0 ? 0.02f : 0.01f);
            }
            for (int i = 0; i < 3; i++)
            {
                float w = width * 0.16f, h = height * 0.17f, cx = left + width * 0.84f - i % 2 * width * 0.07f, cy = low + height * (0.8f - i * 0.28f);
                var ink = inks[(i + seed) % 3];
                foreach (int side in new[] { -1, 1 })
                {
                    Line(cx, cy + side * h * 0.5f, w, 0f, ink);
                    Line(cx + side * w * 0.5f, cy, h, 90f, ink);
                }
                if (i < 2) Line(cx, cy - h * 0.82f, height * 0.09f, 80f, navy);
            }
            for (int i = 0; i < 4; i++) Block(board, "Haftnotiz", new Vector3(0.09f, 0.09f, 0.003f), new Vector3(left + width * (0.1f + i * 0.075f), low + height * 0.88f + Next(-0.02f, 0.02f), front + 0.004f), new[] { amber, peach, sage, amber }[i], 0.0005f, new Vector3(0f, 0f, Next(-9f, 9f)));
        }

        static void RollingBoard(Transform parent, float x, float z, float turn, int seed)
        {
            var board = Furniture(parent, "Rolltafel", x, z, turn);
            var plate = Solid(board, "Platte", new Vector3(1.7f, 1.1f, 0.035f), new Vector3(0f, 1.3f, 0f), gunLight, 0.008f);
            plate.AddComponent<Penetrable>();
            var face = Empty(board, "Vorderseite", new Vector3(0f, 1.3f, 0f));
            Scribbles(face, 1.62f, 1.02f, 0.02f, seed);
            var back = Empty(board, "Rückseite", new Vector3(0f, 1.3f, 0f));
            back.localEulerAngles = new Vector3(0f, South, 0f);
            Scribbles(back, 1.62f, 1.02f, 0.02f, seed + 9);
            foreach (int side in new[] { -1, 1 })
            {
                Block(board, "Ständer", new Vector3(0.04f, 1.9f, 0.04f), new Vector3(side * 0.88f, 0.95f, 0f), anthracite, 0.008f);
                Block(board, "Fuß", new Vector3(0.05f, 0.04f, 0.6f), new Vector3(side * 0.88f, 0.07f, 0f), anthracite, 0.01f);
                foreach (int end in new[] { -1, 1 }) Part(board, "Rolle", MeshFactory.Ball(0.035f), black, new Vector3(side * 0.88f, 0.035f, end * 0.27f));
            }
        }

        static void StickyWall(Transform parent, Vector3 position, float turn)
        {
            var wall = Furniture(parent, "Ideenwand", position.x, position.z, turn, position.y);
            var random = new System.Random(77);
            for (int c = 0; c < 12; c++)
                for (int r = 0; r < 6; r++)
                    if (random.Next(5) > 0)
                        Block(wall, "Haftnotiz", new Vector3(0.12f, 0.12f, 0.004f), new Vector3(-1f + c * 0.18f, 0.5f - r * 0.18f, 0.004f), new[] { amber, peach, sage, coral, linen }[(c / 3 + r / 3 + random.Next(2)) % 5], 0.0005f, new Vector3(0f, 0f, random.Next(-8, 9)));
        }

        /// <summary>Großer Bildschirm an der Wand mit Kamera und Diagramm.</summary>
        static void ScreenWall(Transform parent, float x, float z, float turn, bool large)
        {
            float width = large ? 2.3f : 1.7f, height = width * 0.56f;
            var root = Fragile(parent, "Großbildschirm", new Vector3(x, 1.05f, z), turn, new Vector3(width, height, 0.1f), Palette.Hex("5B6A72"));
            Block(root, "Gehäuse", new Vector3(width, height, 0.05f), new Vector3(0f, height * 0.5f, 0f), black, 0.012f);
            Block(root, "Anzeige", new Vector3(width - 0.05f, height - 0.05f, 0.005f), new Vector3(0f, height * 0.5f, 0.026f), large ? screenWarm : Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f), 0.001f);
            for (int i = 0; i < 7; i++)
            {
                float tall = height * (0.18f + (i * 3 % 5) * 0.08f + i * 0.03f);
                Block(root, "Balken", new Vector3(width * 0.06f, tall, 0.004f), new Vector3(-width * 0.36f + i * width * 0.085f, height * 0.16f + tall * 0.5f, 0.03f), navy, 0.0005f);
            }
            for (int i = 0; i < 5; i++) Block(root, "Zeile", new Vector3(width * (0.2f - i % 3 * 0.03f), 0.03f, 0.004f), new Vector3(width * 0.33f, height * (0.76f - i * 0.12f), 0.03f), navy, 0.0005f);
            Block(root, "Kamera", new Vector3(0.18f, 0.05f, 0.06f), new Vector3(0f, height + 0.03f, 0.01f), black, 0.015f);
        }

        // --- Halle und Flure -----------------------------------------------------------------------

        static void Reception(Transform parent, float x, float z)
        {
            var desk = Furniture(parent, "Empfang", x, z, South);
            Solid(desk, "Front", new Vector3(3f, 1.08f, 0.16f), new Vector3(0f, 0.54f, 0.3f), oak, 0.02f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            foreach (int side in new[] { -1, 1 }) Solid(desk, "Wange", new Vector3(0.14f, 1.08f, 0.75f), new Vector3(side * 1.43f, 0.54f, -0.05f), oak, 0.02f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            for (int i = 0; i < 24; i++) Block(desk, "Lamelle", new Vector3(0.05f, 0.92f, 0.035f), new Vector3(-1.38f + i * 0.12f, 0.56f, 0.39f), i % 5 == 2 ? cedar : oakLight, 0.01f);
            Block(desk, "Sockel", new Vector3(2.9f, 0.07f, 0.12f), new Vector3(0f, 0.04f, 0.36f), anthracite, 0.008f);
            Block(desk, "Tresen", new Vector3(3.12f, 0.05f, 0.42f), new Vector3(0f, 1.1f, 0.26f), screed, 0.012f);
            Timber(desk, "Arbeitsplatte", new Vector3(2.7f, 0.04f, 0.6f), new Vector3(0f, 0.74f, -0.08f), oakLight);
            Monitor(desk, new Vector3(-0.7f, 0.76f, 0f), South + 10f, 4);
            Monitor(desk, new Vector3(0.55f, 0.76f, 0f), South - 10f, 7);
            Block(desk, "Tastatur", new Vector3(0.4f, 0.016f, 0.13f), new Vector3(-0.68f, 0.77f, -0.26f), black, 0.004f);
            PottedPlant(desk, new Vector3(1.15f, 1.125f, 0.26f), 1);
            Block(desk, "Gästebuch", new Vector3(0.36f, 0.03f, 0.26f), new Vector3(0.1f, 1.14f, 0.26f), linen, 0.005f, 7f);
            Part(desk, "Klingel", MeshFactory.Cylinder(10, 0.045f, 0.02f, 0.035f), brass, new Vector3(-0.45f, 1.145f, 0.26f));
            for (int i = 0; i < 6; i++) Block(desk, "Besucherausweis", new Vector3(0.06f, 0.09f, 0.004f), new Vector3(-1.2f + i * 0.085f, 1.13f, 0.25f), i % 2 == 0 ? coral : teal, 0.001f, new Vector3(80f, i * 9f - 20f, 0f));
            OfficeChair(parent, x - 0.6f, z + 0.85f, South + 20f, navy);
        }

        /// <summary>Drehsperre neben dem Empfang, nur Deko und Deckung.</summary>
        static void Turnstile(Transform parent, float x, float z)
        {
            var gate = Furniture(parent, "Zugangssperre", x, z, 0f);
            Solid(gate, "Säule", new Vector3(0.24f, 0.98f, 0.9f), new Vector3(0f, 0.49f, 0f), anthracite, 0.03f).AddComponent<Surface>();
            Block(gate, "Deckel", new Vector3(0.26f, 0.03f, 0.92f), new Vector3(0f, 0.99f, 0f), oak, 0.01f);
            Block(gate, "Leser", new Vector3(0.1f, 0.01f, 0.14f), new Vector3(0f, 1.01f, -0.3f), ledTeal, 0.003f);
            Block(gate, "Streifen", new Vector3(0.005f, 0.03f, 0.6f), new Vector3(-0.122f, 0.8f, 0f), ledTeal, 0.001f);
        }

        static void WaterCooler(Transform parent, float x, float z, float turn)
        {
            var root = Furniture(parent, "Wasserspender", x, z, turn);
            Solid(root, "Korpus", new Vector3(0.32f, 0.95f, 0.32f), new Vector3(0f, 0.475f, 0f), linen, 0.03f).AddComponent<Surface>();
            Block(root, "Nische", new Vector3(0.2f, 0.2f, 0.02f), new Vector3(0f, 0.72f, 0.155f), anthracite, 0.006f);
            foreach (int side in new[] { -1, 1 }) Block(root, "Hahn", new Vector3(0.03f, 0.03f, 0.05f), new Vector3(side * 0.05f, 0.78f, 0.18f), side < 0 ? coral : teal, 0.008f);
            var bottle = Fragile(root, "Wasserflasche", new Vector3(0f, 0.95f, 0f), 0f, new Vector3(0.27f, 0.42f, 0.27f), Palette.Hex("BFE3EA"));
            Part(bottle, "Hals", MeshFactory.Cylinder(10, 0.05f, 0.12f, 0.07f), glass, Vector3.up * 0.035f);
            Part(bottle, "Flasche", MeshFactory.Cylinder(12, 0.13f, 0.13f, 0.3f), glass, Vector3.up * 0.22f);
            Part(bottle, "Boden", MeshFactory.Cylinder(12, 0.13f, 0.1f, 0.04f), glass, Vector3.up * 0.39f);
        }

        static void Vending(Transform parent, float x, float z, float turn, Transform lights)
        {
            var box = Furniture(parent, "Automat", x, z, turn);
            Solid(box, "Korpus", new Vector3(0.95f, 1.85f, 0.72f), new Vector3(0f, 0.925f, 0f), feltWarm, 0.03f).AddComponent<Surface>();
            Block(box, "Licht", new Vector3(0.62f, 1.2f, 0.01f), new Vector3(-0.12f, 1.12f, 0.362f), vendingGlow, 0.003f);
            var colors = new[] { teal, coral, navy, amber, leaf, leather };
            for (int r = 0; r < 5; r++)
            {
                Block(box, "Fach", new Vector3(0.62f, 0.015f, 0.05f), new Vector3(-0.12f, 0.56f + r * 0.235f, 0.385f), anthracite, 0.003f);
                for (int i = 0; i < 6; i++) Block(box, "Riegel", new Vector3(0.07f, 0.12f + (r + i) % 3 * 0.02f, 0.03f), new Vector3(-0.37f + i * 0.1f, 0.635f + r * 0.235f, 0.385f), colors[(i / 2 + r * 2) % 6], 0.008f);
            }
            var pane = Fragile(box, "Scheibe", new Vector3(-0.12f, 0.5f, 0.42f), 0f, new Vector3(0.66f, 1.25f, 0.03f), Palette.Hex("D6EDEE"));
            Part(pane, "Glas", MeshFactory.Box(new Vector3(0.66f, 1.25f, 0.01f), 0.002f), windowGlass, Vector3.up * 0.625f).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Block(box, "Bedienfeld", new Vector3(0.17f, 0.42f, 0.015f), new Vector3(0.34f, 1.2f, 0.364f), anthracite, 0.005f);
            for (int i = 0; i < 9; i++) Block(box, "Taste", new Vector3(0.03f, 0.03f, 0.01f), new Vector3(0.3f + i % 3 * 0.042f, 1.28f - i / 3 * 0.045f, 0.374f), linen, 0.004f);
            Block(box, "Ausgabe", new Vector3(0.6f, 0.18f, 0.02f), new Vector3(-0.12f, 0.27f, 0.36f), black, 0.01f);
            Glimmer(lights, box.TransformPoint(new Vector3(0f, 1.2f, 0.8f)), 2.8f, 1.6f);
        }

        // --- Grün --------------------------------------------------------------------------------------

        /// <summary>Hochbeet als Raumteiler, dahinter kann man hocken.</summary>
        static void Planter(Transform parent, float x, float z, float turn, float length)
        {
            var bed = Furniture(parent, "Hochbeet", x, z, turn);
            Solid(bed, "Kasten", new Vector3(length, 0.62f, 0.42f), new Vector3(0f, 0.31f, 0f), anthracite, 0.02f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            for (int i = 0; i < 4; i++) foreach (int side in new[] { -1, 1 }) Block(bed, "Leiste", new Vector3(length + 0.01f, 0.1f, 0.02f), new Vector3(0f, 0.12f + i * 0.14f, side * 0.212f), i % 2 == 0 ? oak : oakLight, 0.006f);
            Block(bed, "Erde", new Vector3(length - 0.08f, 0.03f, 0.34f), new Vector3(0f, 0.62f, 0f), darkWood, 0.008f);
            var random = new System.Random((int)(x * 10f + z * 3f));
            int count = Mathf.RoundToInt(length * 13f);
            for (int i = 0; i < count; i++)
            {
                float tall = 0.16f + (float)random.NextDouble() * 0.17f;
                var rotation = Quaternion.Euler(0f, i * 137f, 0f) * Quaternion.Euler(8f + random.Next(34), 0f, 0f);
                Part(bed, "Blatt", MeshFactory.Diamond(new Vector3(0.05f, 0.25f, 0.01f)), i % 3 == 0 ? leaf : hedge, new Vector3(-length * 0.5f + 0.12f + (float)random.NextDouble() * (length - 0.24f), 0.62f, (float)random.NextDouble() * 0.2f - 0.1f) + rotation * Vector3.up * tall).transform.localRotation = rotation;
            }
            for (int i = 0; i < length * 3f; i++) Part(bed, "Blüte", MeshFactory.Ball(0.03f), i % 2 == 0 ? coral : amber, new Vector3(-length * 0.5f + 0.15f + (float)random.NextDouble() * (length - 0.3f), 0.95f + (float)random.NextDouble() * 0.12f, (float)random.NextDouble() * 0.24f - 0.12f));
            // Das Laub hält Blicke etwas auf, Kugeln nicht.
            var shape = Empty(bed, "Laub", new Vector3(0f, 0.75f, 0f));
            shape.gameObject.AddComponent<BoxCollider>().size = new Vector3(length - 0.1f, 0.26f, 0.3f);
            shape.gameObject.AddComponent<Surface>().kind = SurfaceKind.Teppich;
            shape.gameObject.AddComponent<Penetrable>();
        }

        /// <summary>Große Zimmerpflanze im Kübel: Fensterblatt, Palme oder Gummibaum.</summary>
        static void TallPlant(Transform parent, float x, float z, float size, int kind)
        {
            var plant = Furniture(parent, "Kübelpflanze", x, z, kind * 67f);
            plant.localScale = Vector3.one * size;
            var pot = Part(plant, "Kübel", MeshFactory.Cylinder(10, 0.17f, 0.23f, 0.42f), new[] { linen, anthracite, coral }[kind % 3], Vector3.up * 0.21f);
            var shape = pot.AddComponent<CapsuleCollider>();
            shape.radius = 0.21f;
            shape.height = 0.8f;
            Part(plant, "Erde", MeshFactory.Cylinder(10, 0.2f, 0.2f, 0.03f), darkWood, Vector3.up * 0.41f);
            if (kind % 3 == 0)
            {
                // Gummibaum mit Stamm
                Part(plant, "Stamm", MeshFactory.Cylinder(6, 0.025f, 0.015f, 1.1f), darkWood, Vector3.up * 0.95f);
                for (int i = 0; i < 16; i++) Leafy(plant, new Vector3(0f, 0.75f + i * 0.055f, 0f), i * 137f, 52f + i % 4 * 9f, new Vector3(0.075f, 0.17f, 0.01f), i);
            }
            else if (kind % 3 == 1)
                for (int i = 0; i < 15; i++)
                {
                    // Palmwedel aus zwei Gliedern
                    float turn = i * 137f, tilt = 14f + i % 5 * 9f;
                    var rotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                    var knee = Vector3.up * 0.42f + rotation * Vector3.up * 0.66f;
                    Leafy(plant, Vector3.up * 0.42f, turn, tilt, new Vector3(0.05f, 0.36f, 0.012f), i);
                    Leafy(plant, knee, turn, tilt + 48f, new Vector3(0.055f, 0.2f, 0.01f), i);
                }
            else
                for (int i = 0; i < 12; i++)
                {
                    float turn = i * 137f, tilt = 10f + i % 4 * 11f;
                    var rotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                    float tall = 0.45f + i % 5 * 0.12f;
                    Part(plant, "Stängel", MeshFactory.Cylinder(4, 0.01f, 0.007f, 1f), hedge, Vector3.up * 0.42f + rotation * Vector3.up * tall * 0.5f, rotation.eulerAngles).transform.localScale = new Vector3(1f, tall, 1f);
                    Leafy(plant, Vector3.up * 0.42f + rotation * Vector3.up * tall, turn, tilt + 62f, new Vector3(0.14f, 0.18f, 0.01f), i);
                }
        }

        static void Leafy(Transform plant, Vector3 root, float turn, float tilt, Vector3 size, int index)
        {
            var rotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(tilt, 0f, 0f);
            Part(plant, "Blatt", MeshFactory.Diamond(size), index % 3 == 0 ? leaf : hedge, root + rotation * Vector3.up * size.y * 0.95f).transform.localRotation = rotation;
        }

        // --- Technik, Archiv, Küche ------------------------------------------------------------------------

        /// <summary>Serverschrank mit Reihen kleiner Leuchten hinter der Glastür. Hart genug als Deckung.</summary>
        static void ServerRack(Transform parent, float x, float z, float turn, int seed)
        {
            var rack = Furniture(parent, "Serverschrank", x, z, turn);
            Solid(rack, "Korpus", new Vector3(0.7f, 2.05f, 0.9f), new Vector3(0f, 1.025f, 0f), anthracite, 0.015f).AddComponent<Surface>();
            Block(rack, "Front", new Vector3(0.6f, 1.88f, 0.01f), new Vector3(0f, 1.04f, 0.45f), black, 0.003f);
            var random = new System.Random(seed * 19 + 2);
            for (int i = 0; i < 15; i++)
            {
                float y = 0.2f + i * 0.12f;
                if (random.Next(6) == 0) continue;
                Block(rack, "Einschub", new Vector3(0.55f, 0.095f, 0.02f), new Vector3(0f, y, 0.46f), gun, 0.004f);
                for (int k = 0; k < 2 + random.Next(4); k++) Block(rack, "Leuchte", new Vector3(0.016f, 0.016f, 0.006f), new Vector3(-0.23f + k * 0.034f, y + 0.012f, 0.472f), random.Next(5) == 0 ? ledAmber : ledTeal, 0.002f);
                if (random.Next(3) == 0) Block(rack, "Statuszeile", new Vector3(0.16f, 0.012f, 0.006f), new Vector3(0.16f, y - 0.015f, 0.472f), ledTeal, 0.002f);
                for (int k = 0; k < 4; k++) Block(rack, "Schlitz", new Vector3(0.028f, 0.05f, 0.004f), new Vector3(0.02f + k * 0.05f, y + 0.01f, 0.471f), black, 0.001f);
            }
            Block(rack, "Griff", new Vector3(0.02f, 0.24f, 0.03f), new Vector3(0.31f, 1.05f, 0.47f), gunLight, 0.006f);
            for (int i = 0; i < 6; i++) Block(rack, "Lüftung", new Vector3(0.5f, 0.02f, 0.01f), new Vector3(0f, 1.2f + i * 0.09f, -0.452f), black, 0.002f);
            // Kabelbündel an der Rückseite
            for (int i = 0; i < 4; i++) Part(rack, "Kabel", MeshFactory.Cylinder(5, 0.012f, 0.012f, 1.5f), new[] { teal, amber, navy, coral }[i], new Vector3(-0.24f + i * 0.035f, 1.25f, -0.47f));
        }

        static void CableTray(Transform parent, float x, float z)
        {
            var tray = Furniture(parent, "Kabeltrasse", x, z, 0f, 2.42f);
            foreach (int side in new[] { -1, 1 }) Block(tray, "Holm", new Vector3(7.8f, 0.05f, 0.02f), new Vector3(0f, 0f, side * 0.17f), gunLight, 0.004f);
            for (int i = 0; i < 20; i++) Block(tray, "Sprosse", new Vector3(0.025f, 0.015f, 0.34f), new Vector3(-3.8f + i * 0.4f, -0.015f, 0f), gunLight, 0.003f);
            for (int i = 0; i < 5; i++) Block(tray, "Kabel", new Vector3(7.7f, 0.022f, 0.022f), new Vector3(0f, 0.01f + i % 2 * 0.012f, -0.1f + i * 0.05f), new[] { navy, teal, black, coral, black }[i], 0.006f);
        }

        static void Cooler(Transform parent, float x, float z)
        {
            var box = Furniture(parent, "Klimaschrank", x, z, South);
            Solid(box, "Korpus", new Vector3(1.7f, 1.95f, 0.6f), new Vector3(0f, 0.975f, 0f), linen, 0.02f).AddComponent<Surface>();
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 12; i++) Block(box, "Lamelle", new Vector3(0.7f, 0.02f, 0.02f), new Vector3(side * 0.42f, 0.35f + i * 0.09f, 0.305f), gunLight, 0.004f);
            Block(box, "Anzeige", new Vector3(0.2f, 0.09f, 0.01f), new Vector3(0f, 1.65f, 0.302f), ledAmber, 0.003f);
        }

        /// <summary>Regal voller Ordner. Ohne Drehung zeigt die Vorderseite nach +Z.</summary>
        static void FileRack(Transform parent, float x, float z, float turn, int seed, float width = 1.7f)
        {
            const float height = 2.1f, depth = 0.36f;
            var rack = Furniture(parent, "Ordnerregal", x, z, turn);
            foreach (int side in new[] { -1, 1 }) Timber(rack, "Wange", new Vector3(0.035f, height, depth), new Vector3(side * (width * 0.5f - 0.018f), height * 0.5f, 0f), anthracite);
            Timber(rack, "Rückwand", new Vector3(width - 0.06f, height - 0.02f, 0.02f), new Vector3(0f, height * 0.5f, -depth * 0.5f + 0.01f), oakLight, 0.004f);
            var random = new System.Random(seed);
            var colors = new[] { teal, coral, navy, amber, linen, sage };
            for (int b = 0; b < 6; b++)
            {
                float level = 0.05f + b * 0.4f;
                Timber(rack, "Brett", new Vector3(width - 0.07f, 0.025f, depth - 0.02f), new Vector3(0f, level, 0f), oakLight, 0.006f);
                if (b == 5) continue;
                var color = colors[random.Next(6)];
                for (float at = -width * 0.5f + 0.09f; at < width * 0.5f - 0.1f; at += 0.083f)
                {
                    if (random.Next(9) == 0) { at += 0.05f; color = colors[random.Next(6)]; continue; }
                    if (random.Next(16) == 0 && at < width * 0.5f - 0.4f)
                    {
                        Block(rack, "Karton", new Vector3(0.3f, 0.24f, 0.28f), new Vector3(at + 0.13f, level + 0.135f, 0f), rawWood, 0.008f);
                        at += 0.25f;
                        continue;
                    }
                    Block(rack, "Ordner", new Vector3(0.074f, 0.31f, 0.27f), new Vector3(at, level + 0.17f, 0f), color, 0.005f, new Vector3(0f, 0f, random.Next(12) == 0 ? -6f : 0f));
                    Block(rack, "Etikett", new Vector3(0.05f, 0.11f, 0.004f), new Vector3(at, level + 0.22f, 0.136f), linen, 0.0005f);
                }
            }
        }

        static void ArchiveBoxes(Transform parent, float x, float z, int seed)
        {
            var random = new System.Random(seed * 7);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(x + i % 2 * 0.46f - 0.2f, 0.17f + i / 2 * 0.33f, z + (i / 2 % 2) * 0.05f);
                var box = Cushion(parent, "Archivkarton", new Vector3(0.42f, 0.32f, 0.36f), at, rawWood, 0.01f, new Vector3(0f, random.Next(-9, 10), 0f));
                Block(box.transform, "Deckel", new Vector3(0.44f, 0.07f, 0.38f), new Vector3(0f, 0.13f, 0f), oakLight, 0.008f);
                Block(box.transform, "Schild", new Vector3(0.16f, 0.09f, 0.004f), new Vector3(0f, -0.02f, 0.181f), linen, 0.001f);
                Block(box.transform, "Schild", new Vector3(0.16f, 0.09f, 0.004f), new Vector3(0f, -0.02f, -0.181f), linen, 0.001f);
            }
        }

        static void Ladder(Transform parent, float x, float z)
        {
            var ladder = Furniture(parent, "Trittleiter", x, z, 20f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(ladder, "Holm", new Vector3(0.05f, 1.2f, 0.03f), new Vector3(side * 0.22f, 0.58f, 0.14f), oak, 0.008f, new Vector3(-13f, 0f, 0f));
                Block(ladder, "Holm", new Vector3(0.04f, 1.2f, 0.03f), new Vector3(side * 0.2f, 0.58f, -0.14f), oak, 0.008f, new Vector3(13f, 0f, 0f));
            }
            for (int i = 0; i < 4; i++) Block(ladder, "Tritt", new Vector3(0.44f, 0.03f, 0.14f), new Vector3(0f, 0.25f + i * 0.27f, 0.2f - i * 0.062f), oakLight, 0.006f);
            var shape = ladder.gameObject.AddComponent<BoxCollider>();
            shape.center = Vector3.up * 0.55f;
            shape.size = new Vector3(0.45f, 1.1f, 0.45f);
        }

        static void Printer(Transform parent, float x, float z, float turn, int seed)
        {
            var box = Furniture(parent, "Kopierer", x, z, turn);
            Solid(box, "Korpus", new Vector3(0.72f, 0.95f, 0.62f), new Vector3(0f, 0.475f, 0f), linen, 0.025f).AddComponent<Surface>();
            Block(box, "Deckel", new Vector3(0.7f, 0.09f, 0.58f), new Vector3(0f, 1.02f, -0.01f), anthracite, 0.02f);
            for (int i = 0; i < 3; i++)
            {
                Block(box, "Papierfach", new Vector3(0.64f, 0.15f, 0.02f), new Vector3(0f, 0.16f + i * 0.17f, 0.312f), screed, 0.006f);
                Block(box, "Griffmulde", new Vector3(0.2f, 0.03f, 0.01f), new Vector3(0f, 0.2f + i * 0.17f, 0.322f), anthracite, 0.004f);
            }
            Block(box, "Schacht", new Vector3(0.56f, 0.12f, 0.02f), new Vector3(0f, 0.74f, 0.305f), black, 0.008f);
            for (int i = 0; i < 4; i++) Block(box, "Ausdruck", new Vector3(0.21f, 0.004f, 0.29f), new Vector3(-0.06f + i * 0.015f, 0.7f + i * 0.006f, 0.34f), linen, 0.0005f, i * 5f - 8f);
            Block(box, "Bedienfeld", new Vector3(0.26f, 0.02f, 0.14f), new Vector3(0.18f, 1.03f, 0.34f), anthracite, 0.006f, new Vector3(28f, 0f, 0f));
            Block(box, "Anzeige", new Vector3(0.14f, 0.005f, 0.08f), new Vector3(0.18f, 1.042f, 0.345f), seed % 2 == 0 ? screenLilac : screenWarm, 0.001f, new Vector3(28f, 0f, 0f));
        }

        static void PaperStack(Transform parent, float x, float z, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var box = Cushion(parent, "Papierkarton", new Vector3(0.44f, 0.24f, 0.32f), new Vector3(x + i % 2 * 0.02f, 0.12f + i * 0.24f, z), i % 3 == 1 ? linen : rawWood, 0.012f, new Vector3(0f, i * 29f % 17f - 8f + 90f, 0f));
                Block(box.transform, "Streifen", new Vector3(0.45f, 0.06f, 0.33f), Vector3.zero, teal, 0.012f);
            }
        }

        static void TeaKitchen(Transform floor, Transform lights)
        {
            // Zeile an der Ostwand
            var line = Furniture(floor, "Küchenzeile", -7.86f, 15.9f, West);
            Cabinet(line, "Unterschränke", 0f, 0f, 0f, new Vector3(3.4f, 0.9f, 0.56f), felt, 6, 1);
            Block(line, "Arbeitsplatte", new Vector3(3.46f, 0.04f, 0.62f), new Vector3(0f, 0.915f, 0.01f), oakLight, 0.01f);
            Block(line, "Rückwand", new Vector3(3.4f, 0.5f, 0.015f), new Vector3(0f, 1.19f, -0.27f), tile, 0.003f);
            for (int i = 0; i < 8; i++) Block(line, "Fuge", new Vector3(0.008f, 0.5f, 0.004f), new Vector3(-1.5f + i * 0.43f, 1.19f, -0.26f), tileDark, 0.001f);
            Block(line, "Spüle", new Vector3(0.55f, 0.02f, 0.4f), new Vector3(-0.6f, 0.93f, 0f), gunLight, 0.006f);
            Block(line, "Becken", new Vector3(0.45f, 0.012f, 0.3f), new Vector3(-0.6f, 0.938f, 0f), gun, 0.004f);
            Part(line, "Hahn", MeshFactory.Cylinder(6, 0.014f, 0.014f, 0.26f), brass, new Vector3(-0.6f, 1.06f, -0.18f));
            Block(line, "Auslauf", new Vector3(0.022f, 0.022f, 0.16f), new Vector3(-0.6f, 1.19f, -0.11f), brass);
            CoffeeMachine(line, new Vector3(0.3f, 0.936f, -0.02f), 0f);
            for (int i = 0; i < 6; i++) Mug(line, new Vector3(0.75f + i % 3 * 0.13f, 0.936f, -0.1f + i / 3 * 0.14f), i);
            for (int i = 0; i < 3; i++) Vase(line, new Vector3(-1.5f + i * 0.2f, 0.936f, -0.1f), i);
            foreach (float y in new[] { 1.62f, 1.98f })
            {
                Timber(line, "Wandbrett", new Vector3(2.6f, 0.035f, 0.24f), new Vector3(0f, y, -0.16f), oak);
                for (int i = 0; i < 7; i++)
                    if ((i + (int)(y * 10f)) % 3 == 0) PottedPlant(line, new Vector3(-1.1f + i * 0.36f, y + 0.018f, -0.16f), i);
                    else if (i % 2 == 0) Mug(line, new Vector3(-1.1f + i * 0.36f, y + 0.018f, -0.16f), i + 1);
                    else Carafe(line, new Vector3(-1.1f + i * 0.36f, y + 0.018f, -0.16f), 0);
            }

            var fridge = Furniture(floor, "Kühlschrank", -7.88f, 13.85f, West);
            Solid(fridge, "Korpus", new Vector3(0.68f, 1.85f, 0.62f), new Vector3(0f, 0.93f, 0f), coral, 0.05f).AddComponent<Surface>();
            Block(fridge, "Tür unten", new Vector3(0.64f, 1.1f, 0.03f), new Vector3(0f, 0.6f, 0.315f), coral, 0.02f);
            Block(fridge, "Tür oben", new Vector3(0.64f, 0.6f, 0.03f), new Vector3(0f, 1.48f, 0.315f), coral, 0.02f);
            foreach (float y in new[] { 0.98f, 1.33f }) Block(fridge, "Griff", new Vector3(0.022f, 0.24f, 0.03f), new Vector3(-0.25f, y, 0.345f), brass);
            for (int i = 0; i < 5; i++) Block(fridge, "Zettel", new Vector3(0.09f, 0.11f, 0.004f), new Vector3(0.02f + i % 2 * 0.14f, 1.36f + i / 2 * 0.15f, 0.332f), new[] { amber, linen, sage, linen, peach }[i], 0.001f, new Vector3(0f, 0f, i * 7f - 10f));

            // Tresen mit Hockern, hoch genug als Deckung
            var bar = Cabinet(floor, "Tresen", -10.6f, 15.2f, East, new Vector3(2.2f, 1.06f, 0.6f), oak, 5, 1);
            Block(bar, "Platte", new Vector3(2.36f, 0.05f, 0.82f), new Vector3(0f, 1.07f, -0.06f), screed, 0.012f);
            for (int i = 0; i < 3; i++) Stool(floor, -11.25f, 14.5f + i * 0.7f, i == 1 ? feltWarm : felt);
            Part(bar, "Schale", MeshFactory.Cylinder(12, 0.09f, 0.18f, 0.08f), linen, new Vector3(0.5f, 1.135f, 0f));
            for (int i = 0; i < 5; i++) Part(bar, "Apfel", MeshFactory.Ball(0.045f), i % 2 == 0 ? coral : leaf, new Vector3(0.46f + i % 2 * 0.09f, 1.19f + i / 4 * 0.05f, -0.04f + i / 2 * 0.06f));
            Mug(bar, new Vector3(-0.6f, 1.096f, 0f), 1);
            Mug(bar, new Vector3(-0.3f, 1.096f, -0.15f), 3);
            Block(bar, "Kuchenplatte", new Vector3(0.34f, 0.02f, 0.26f), new Vector3(0.05f, 1.105f, 0.05f), oakLight, 0.006f, 10f);
            Part(bar, "Kuchen", MeshFactory.Cylinder(10, 0.11f, 0.1f, 0.07f), leather, new Vector3(0.05f, 1.15f, 0.05f));

            // Essecke am Fenster
            DiningTable(floor, -12.5f, 12.7f);
            TallPlant(floor, -13.4f, 17.3f, 1.1f, 19);
            TallPlant(floor, -13.5f, 11.5f, 0.9f, 20);
            Picture(floor, new Vector3(-13.82f, 1.6f, 16.95f), East, 0.6f, 0.8f, coral);
            Clock(floor, new Vector3(-8.4f, 2.2f, 11.1f), 0f);
            PaperLantern(floor, lights, -12.5f, 12.7f, 0.5f, true);
            StripLamp(floor, lights, -10.6f, 15.2f, 2f, 0f, 6.8f, 13f);
            StripLamp(floor, lights, -9f, 12.8f, 1.6f, 90f, 6f, 9f);
        }

        // --- Kreativraum, Bad, Ruheraum -------------------------------------------------------------------------

        static void TableTennis(Transform parent, float x, float z)
        {
            var table = Furniture(parent, "Tischtennisplatte", x, z, 0f);
            Timber(table, "Platte", new Vector3(1.45f, 0.05f, 2.6f), new Vector3(0f, 0.76f, 0f), felt, 0.01f);
            Block(table, "Mittellinie", new Vector3(0.015f, 0.004f, 2.56f), new Vector3(0f, 0.787f, 0f), linen, 0.001f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(table, "Linie", new Vector3(0.025f, 0.004f, 2.58f), new Vector3(side * 0.71f, 0.787f, 0f), linen, 0.001f);
                Block(table, "Linie", new Vector3(1.43f, 0.004f, 0.025f), new Vector3(0f, 0.787f, side * 1.285f), linen, 0.001f);
                Solid(table, "Wagen", new Vector3(1.1f, 0.7f, 0.08f), new Vector3(0f, 0.37f, side * 0.45f), anthracite, 0.02f);
                Part(table, "Schläger", MeshFactory.Cylinder(12, 0.075f, 0.075f, 0.012f), side < 0 ? coral : navy, new Vector3(side * 0.35f, 0.795f, side * 0.9f));
                Block(table, "Schlägergriff", new Vector3(0.028f, 0.02f, 0.1f), new Vector3(side * 0.35f, 0.797f, side * 1.02f), oak, 0.006f);
            }
            Block(table, "Netz", new Vector3(1.6f, 0.14f, 0.008f), new Vector3(0f, 0.86f, 0f), linen, 0.002f);
            Part(table, "Ball", MeshFactory.Ball(0.02f), linen, new Vector3(0.2f, 0.807f, -0.5f));
        }

        static void Beanbag(Transform parent, float x, float z, Material fabric)
        {
            var bag = Furniture(parent, "Sitzsack", x, z, x * 90f);
            Part(bag, "Boden", MeshFactory.Cylinder(14, 0.4f, 0.47f, 0.12f), fabric, Vector3.up * 0.06f);
            Part(bag, "Bauch", MeshFactory.Cylinder(14, 0.47f, 0.41f, 0.17f), fabric, Vector3.up * 0.205f);
            Part(bag, "Mulde", MeshFactory.Cylinder(14, 0.41f, 0.24f, 0.09f), fabric, new Vector3(0f, 0.33f, 0.01f), new Vector3(5f, 0f, 0f));
            Part(bag, "Lehne", MeshFactory.Cylinder(12, 0.33f, 0.24f, 0.26f), fabric, new Vector3(0f, 0.42f, -0.17f), new Vector3(-22f, 0f, 0f));
            Part(bag, "Kopf", MeshFactory.Cylinder(12, 0.24f, 0.1f, 0.11f), fabric, new Vector3(0f, 0.59f, -0.24f), new Vector3(-22f, 0f, 0f));
            Block(bag, "Schlaufe", new Vector3(0.1f, 0.03f, 0.02f), new Vector3(0f, 0.65f, -0.27f), oak, 0.006f);
            var shape = bag.gameObject.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, 0.28f, -0.05f);
            shape.size = new Vector3(0.7f, 0.56f, 0.72f);
            bag.gameObject.AddComponent<Surface>().kind = SurfaceKind.Teppich;
        }

        static void PhoneBooth(Transform parent, float x, float z, float turn)
        {
            var booth = Furniture(parent, "Telefonzelle", x, z, turn);
            foreach (int side in new[] { -1, 1 }) Cushion(booth, "Seite", new Vector3(0.08f, 2.1f, 1f), new Vector3(side * 0.52f, 1.05f, 0f), feltWarm, 0.02f).AddComponent<Penetrable>();
            Cushion(booth, "Rücken", new Vector3(1.12f, 2.1f, 0.08f), new Vector3(0f, 1.05f, -0.48f), feltWarm, 0.02f).AddComponent<Penetrable>();
            Block(booth, "Dach", new Vector3(1.16f, 0.09f, 1.08f), new Vector3(0f, 2.14f, 0f), oak, 0.02f);
            Timber(booth, "Bord", new Vector3(0.9f, 0.04f, 0.32f), new Vector3(0f, 1.05f, -0.28f), oakLight);
            var phone = Fragile(booth, "Telefon", new Vector3(-0.1f, 1.07f, -0.28f), 10f, new Vector3(0.24f, 0.12f, 0.2f), coral.GetColor("_BaseColor"));
            Block(phone, "Gehäuse", new Vector3(0.2f, 0.05f, 0.17f), new Vector3(0f, 0.025f, 0f), coral, 0.015f);
            Block(phone, "Hörer", new Vector3(0.05f, 0.04f, 0.2f), new Vector3(-0.07f, 0.075f, 0f), coral, 0.015f);
            Block(booth, "Licht", new Vector3(0.6f, 0.012f, 0.05f), new Vector3(0f, 2.09f, -0.2f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), 0.003f);
        }

        static void Washroom(Transform floor)
        {
            var sinks = Cabinet(floor, "Waschtisch", -7.72f, 10.6f, East, new Vector3(1.9f, 0.82f, 0.46f), oak, 4, 1);
            Block(sinks, "Spiegel", new Vector3(1.8f, 0.85f, 0.03f), new Vector3(0f, 1.6f, -0.19f), Palette.Lit("Spiegel", Palette.Hex("DCE6E4"), 0.92f, 1f), 0.01f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(sinks, "Becken", MeshFactory.Cylinder(14, 0.13f, 0.19f, 0.11f), linen, new Vector3(side * 0.45f, 0.88f, 0.02f));
                Part(sinks, "Hahn", MeshFactory.Cylinder(6, 0.013f, 0.013f, 0.22f), brass, new Vector3(side * 0.45f, 0.94f, -0.18f));
            }
            PottedPlant(sinks, new Vector3(0f, 0.825f, 0f), 1);
            for (int i = 0; i < 2; i++)
            {
                float x = -5.95f + i * 1.25f;
                Timber(floor, "Kabinenwand", new Vector3(0.05f, 1.95f, 1.45f), new Vector3(x - 0.62f, 1.05f, 12.6f), felt);
                var toilet = Furniture(floor, "Toilette", x, 12.92f, South);
                Solid(toilet, "Fuß", new Vector3(0.3f, 0.4f, 0.5f), new Vector3(0f, 0.2f, 0.05f), linen, 0.06f);
                Block(toilet, "Brille", new Vector3(0.38f, 0.05f, 0.46f), new Vector3(0f, 0.42f, 0.09f), oak, 0.02f);
                Solid(toilet, "Kasten", new Vector3(0.4f, 0.36f, 0.17f), new Vector3(0f, 0.6f, -0.24f), linen, 0.03f);
                Part(floor, "Papierrolle", MeshFactory.Cylinder(10, 0.05f, 0.05f, 0.1f), linen, new Vector3(x - 0.55f, 0.8f, 12.7f), new Vector3(0f, 0f, 90f));
            }
            Cushion(floor, "Papierkorb", new Vector3(0.3f, 0.5f, 0.3f), new Vector3(-7.75f, 0.25f, 12f), anthracite, 0.04f);
            TallPlant(floor, -4.5f, 9.45f, 0.75f, 21);
        }

        static void Globe(Transform parent, float x, float z)
        {
            var globe = Furniture(parent, "Globus", x, z, 0f);
            Part(globe, "Fuß", MeshFactory.Cylinder(8, 0.16f, 0.05f, 0.5f), darkWood, Vector3.up * 0.25f);
            var ball = Fragile(globe, "Kugel", new Vector3(0f, 0.55f, 0f), 0f, new Vector3(0.5f, 0.5f, 0.5f), teal.GetColor("_BaseColor"));
            Part(ball, "Meer", MeshFactory.Ball(0.25f), teal, Vector3.up * 0.25f, new Vector3(23f, 0f, 0f));
            for (int i = 0; i < 6; i++) Part(ball, "Land", MeshFactory.Ball(0.12f), i % 2 == 0 ? leaf : sand, Vector3.up * 0.25f + Quaternion.Euler(i * 41f - 60f, i * 97f, 0f) * Vector3.forward * 0.15f);
            Part(ball, "Bügel", MeshFactory.Ring(16, 0.29f, 0.272f, 0.02f), brass, Vector3.up * 0.25f, new Vector3(0f, 0f, 23f));
        }

        static void PuttingMat(Transform parent, float x, float z)
        {
            var mat = Furniture(parent, "Puttmatte", x, z, 0f);
            Block(mat, "Matte", new Vector3(0.45f, 0.012f, 2.2f), new Vector3(0f, 0.006f, 0f), leaf, 0.004f);
            Part(mat, "Loch", MeshFactory.Cylinder(10, 0.055f, 0.055f, 0.004f), black, new Vector3(0f, 0.014f, -0.85f));
            for (int i = 0; i < 3; i++) Part(mat, "Ball", MeshFactory.Ball(0.022f), linen, new Vector3(-0.08f + i * 0.09f, 0.03f, 0.7f + i % 2 * 0.1f));
        }

        // --- Posten -------------------------------------------------------------------------------------------------

        static Enemy[] OfficeEnemies(Transform posts)
        {
            Enemy rifle = Prefab<Enemy>("Gegner Gewehr"), pistol = Prefab<Enemy>("Gegner Pistole"), armored = Prefab<Enemy>("Gegner Gepanzert");
            // Das Ziel dazu legt BuildOffice an.
            var boss = Prefab<Enemy>("Gegner Zielperson");
            var ground = Empty(posts, "Unten");
            var upper = Empty(posts, "Oben", Vector3.up * Storey);
            var none = new (float, float)[0];
            return new[]
            {
                // Erdgeschoss
                Post(ground, "Empfang", pistol, new[] { (-1.2f, 9.7f, 180f), (0.5f, 9.8f, 190f), (-2.9f, 9.6f, 150f) }, new[] { (-0.6f, 9.25f), (0.2f, 9.25f) }),
                Post(ground, "Halle", rifle, new[] { (-3f, 7.2f, 170f), (2.6f, 9.6f, 200f) }, new[] { (1.4f, 9.35f) }, (-2.9f, 6.9f), (0.6f, 5.4f), (2.7f, 9.6f)),
                Post(ground, "Großraum 1", rifle, new[] { (-9.3f, 5f, 100f), (-13.2f, 4.9f, 80f) }, new[] { (-10.6f, 4.75f), (-7.9f, 4.75f) }),
                Post(ground, "Großraum 2", pistol, new[] { (-5f, 8.6f, 200f), (-12.4f, 8.6f, 110f) }, new[] { (-9.3f, 10f), (-6.7f, 10f) }, (-5f, 8.5f), (-13.2f, 8.5f)),
                Post(ground, "Besprechung 1", rifle, new[] { (5f, 6.4f, 230f), (8.3f, 5.5f, 270f) }, new[] { (8.3f, 1.8f), (6.6f, 6f) }),
                Post(ground, "Besprechung 2", pistol, new[] { (10.9f, 6.4f, 300f), (10.9f, 3.9f, 330f) }, new[] { (12.4f, 6.4f), (10.8f, 3.8f) }),
                Post(ground, "Flur", Prefab<Enemy>("Gegner Schild"), new[] { (12.8f, 8.2f, 270f) }, none, (13f, 8.3f), (5.2f, 8f)),
                Post(ground, "Büro 1", pistol, new[] { (4.8f, 12.5f, 140f), (6.8f, 10.4f, 230f) }, new[] { (5.15f, 12.3f) }),
                Post(ground, "Archiv", armored, new[] { (8f, 15.1f, 200f), (5.2f, 15.2f, 90f) }, new[] { (7.9f, 16.6f), (6.1f, 16.8f) }),
                Post(ground, "Teeküche", rifle, new[] { (-9.4f, 14.6f, 200f), (-9.2f, 12.2f, 250f) }, new[] { (-9.75f, 15f), (-9.75f, 15.8f) }),
                Post(ground, "Serverraum", armored, new[] { (3f, 14.6f, 250f), (0f, 14.7f, 270f), (-3f, 14f, 90f) }, new[] { (2.4f, 14.7f), (-1.9f, 13.9f) }),

                // Obergeschoss
                Post(upper, "Galerie", Prefab<Enemy>("Gegner Scharfschütze"), new[] { (-1.2f, 8f, 180f), (1.4f, 8.1f, 190f) }, new[] { (-2.9f, 8.35f) }),
                Post(upper, "Großraum oben", rifle, new[] { (-11.8f, 4.7f, 90f), (-5.8f, 4.4f, 200f) }, new[] { (-13.2f, 6.2f), (-9.4f, 4.4f) }),
                Post(upper, "Kreativraum", pistol, new[] { (-9f, 14.3f, 200f), (-12.9f, 14.4f, 140f) }, new[] { (-10.9f, 14.2f) }),
                Post(upper, "Konferenz", armored, new[] { (0.6f, 16.9f, 180f), (-2.8f, 16.6f, 150f), (2.6f, 12f, 230f) }, new[] { (1.5f, 16.5f), (-1.4f, 16.5f) }),
                Post(upper, "Flur oben", pistol, new[] { (12.6f, 8.2f, 270f) }, none, (12.9f, 8.3f), (5.2f, 8.2f)),
                Post(upper, "Vorzimmer", armored, new[] { (6.9f, 5.6f, 330f), (5f, 4.7f, 20f) }, new[] { (6.9f, 2.5f) }),
                Post(upper, "Chefbüro", boss, new[] { (12.3f, 1.4f, 340f), (10.3f, 5.9f, 270f), (13.2f, 4.3f, 300f) }, new[] { (11.3f, 1.5f), (12.6f, 1.45f) }),
                Post(upper, "Buchhaltung", rifle, new[] { (7.4f, 17.2f, 200f), (9.7f, 14.7f, 200f) }, new[] { (5f, 15.2f) })
            };
        }

        /// <summary>Mehr Verstecke als Geiseln, bei jedem Anlauf werden sie neu verteilt.</summary>
        static Transform[] OfficeHostageSpots(Transform posts)
        {
            var ground = Empty(posts, "Verstecke unten");
            var upper = Empty(posts, "Verstecke oben", Vector3.up * Storey);
            return new[]
            {
                Place(ground, "Kopierraum", -5.9f, 16.4f, 180f), Place(upper, "Ruheraum", -4.9f, 14.9f, 270f), Place(upper, "Büro 4", 10.2f, 10.5f, 330f), Place(ground, "Archiv", 9.7f, 17.2f, 190f),
                Place(ground, "Serverraum", 0f, 17f, 180f), Place(upper, "Bad", -5.4f, 11.3f, 180f), Place(ground, "Büro 2", 10f, 13f, 200f)
            };
        }

        // --- Beweise ---------------------------------------------------------------------------------------------------

        /// <summary>Drei Beweise auf neun möglichen Plätzen, alle auf Tischhöhe und von einem freien Platz aus zu greifen.</summary>
        static void PlaceEvidence(Transform posts)
        {
            var goal = Empty(null, "Beweise").gameObject.AddComponent<EvidenceGoal>();
            var ground = Empty(posts, "Beweisplätze unten");
            var upper = Empty(posts, "Beweisplätze oben", Vector3.up * Storey);
            Transform Spot(Transform floor, string name, float x, float y, float z, float yaw)
            {
                var spot = Place(floor, name, x, z, yaw);
                spot.localPosition += Vector3.up * y;
                return spot;
            }
            goal.spots = new[]
            {
                Spot(ground, "Besprechung 1", 6.6f, 0.785f, 4.7f, 160f), Spot(ground, "Büro 2", 9.75f, 0.77f, 11.35f, 20f), Spot(ground, "Serverraum", -2.8f, 0.77f, 16.5f, 200f),
                Spot(ground, "Großraum", -8f, 0.865f, 10.6f, 170f), Spot(ground, "Kopierraum", -4.6f, 1.07f, 16.65f, 280f), Spot(upper, "Chefbüro", 12.02f, 0.789f, 2.8f, 12f),
                Spot(upper, "Konferenz", 1.9f, 0.785f, 14.6f, 90f), Spot(upper, "Buchhaltung", 8.92f, 0.77f, 15.7f, 86f), Spot(upper, "Vorzimmer", 7.6f, 1.215f, 2.35f, 280f)
            };
            goal.items = new[] { LaptopEvidence(goal.transform), FileEvidence(goal.transform), DriveEvidence(goal.transform) };
        }

        static Evidence NewEvidence(Transform parent, string what, Vector3 bandSize, Vector3 bandAt)
        {
            var root = Empty(parent, "Beweis " + what);
            var evidence = root.gameObject.AddComponent<Evidence>();
            evidence.what = what;
            evidence.glow = Palette.Hex("FFB84D");
            evidence.band = Part(root, "Band", MeshFactory.Box(bandSize, 0.002f), Palette.Glow("Beweisband", Palette.Hex("FFB84D"), 0.8f), bandAt).GetComponent<Renderer>();
            return evidence;
        }

        static Evidence LaptopEvidence(Transform parent)
        {
            var evidence = NewEvidence(parent, "Laptop", new Vector3(0.05f, 0.036f, 0.262f), new Vector3(0.09f, 0.0175f, 0f));
            Block(evidence.transform, "Gehäuse", new Vector3(0.36f, 0.032f, 0.255f), new Vector3(0f, 0.016f, 0f), gun, 0.006f);
            Part(evidence.transform, "Zeichen", MeshFactory.Cylinder(6, 0.03f, 0.03f, 0.003f), gunLight, new Vector3(-0.05f, 0.033f, 0f));
            Block(evidence.transform, "Aufkleber", new Vector3(0.07f, 0.002f, 0.05f), new Vector3(-0.12f, 0.033f, 0.07f), coral, 0.0005f, 14f);
            return evidence;
        }

        static Evidence FileEvidence(Transform parent)
        {
            var evidence = NewEvidence(parent, "Akten", new Vector3(0.262f, 0.088f, 0.03f), new Vector3(0f, 0.043f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Block(evidence.transform, "Mappe", new Vector3(0.25f, 0.022f, 0.33f), new Vector3(0f, 0.013f + i * 0.027f, 0f), i == 1 ? navy : leather, 0.004f, i * 3f - 3f);
                Block(evidence.transform, "Blätter", new Vector3(0.235f, 0.006f, 0.325f), new Vector3(0.006f, 0.0265f + i * 0.027f, 0.004f), linen, 0.001f, i * 3f - 1f);
            }
            return evidence;
        }

        static Evidence DriveEvidence(Transform parent)
        {
            var evidence = NewEvidence(parent, "Festplatte", new Vector3(0.144f, 0.044f, 0.024f), new Vector3(0f, 0.0215f, 0.035f));
            Block(evidence.transform, "Gehäuse", new Vector3(0.135f, 0.04f, 0.19f), new Vector3(0f, 0.02f, 0f), gunLight, 0.01f);
            Block(evidence.transform, "Rillen", new Vector3(0.1f, 0.004f, 0.06f), new Vector3(0f, 0.04f, -0.04f), gun, 0.001f);
            for (int i = 0; i < 4; i++) Block(evidence.transform, "Kabel", new Vector3(0.012f, 0.012f, 0.07f), new Vector3(0.02f + i * 0.018f * i, 0.008f, -0.12f - i * 0.045f), black, 0.004f, i * 22f);
            return evidence;
        }
    }
}
