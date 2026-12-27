using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Einrichtung des Instituts: Labore, Krankenzimmer, Hörsaal, Leitwarte. Dazu Posten, Verstecke, Beweis- und Bombenplätze.</summary>
    public static partial class RangeBuilder
    {
        static void FurnishInstituteGround(Transform floor, Transform lights)
        {
            // Eingangshalle
            Reception(floor, 0f, 6f);
            Sofa(floor, -5.2f, 2.8f, East, 1.9f, felt);
            CoffeeTable(floor, -3.8f, 2.8f);
            Sofa(floor, 4.4f, 1.1f, 0f, 1.9f, feltWarm);
            Planter(floor, -3.5f, 5.2f, 0f, 1.7f);
            Turnstile(floor, 2.2f, 6f);
            Turnstile(floor, 3.7f, 6f);
            TallPlant(floor, -5.4f, .7f, 1.2f, 1);
            TallPlant(floor, 5.4f, 7.3f, 1.1f, 2);
            foreach (float x in new[] { -3f, 3f }) StripLamp(floor, lights, x, 3f, 2.4f, 90f, 7f, 12f);
            StripLamp(floor, lights, 0f, 6.9f, 2f, 90f, 6f, 10f);

            // Cafeteria und Küche
            foreach (float x in new[] { -19.2f, -15.9f }) foreach (float z in new[] { 1.8f, 4.7f }) DiningTable(floor, x, z);
            var counter = Cabinet(floor, "Ausgabe", -12.7f, 2.3f, West, new Vector3(3.4f, 1.06f, 0.6f), oak, 6, 1);
            CoffeeMachine(counter, new Vector3(-1.1f, 1.06f, 0f), South);
            for (int i = 0; i < 5; i++) Mug(counter, new Vector3(-0.4f + i * 0.14f, 1.06f, 0.1f), i);
            Vending(floor, -20.45f, 6.9f, East, lights);
            TallPlant(floor, -20.3f, 0.6f, 1.1f, 3);
            TallPlant(floor, -11.6f, 7.4f, 1f, 4);
            foreach (float x in new[] { -19f, -15f }) foreach (float z in new[] { 2.2f, 5.6f }) StripLamp(floor, lights, x, z, 2f, 90f, 6.5f, 10f);

            Cabinet(floor, "Küchenzeile", -6.4f, 3.4f, West, new Vector3(4.6f, 0.9f, 0.6f), labWhite, 8, 1);
            Cabinet(floor, "Arbeitsinsel", -8.8f, 3.4f, East, new Vector3(2.2f, 0.9f, 0.8f), labSteel, 4, 1, true);
            Freezer(floor, -10.6f, 0.75f, East);
            Freezer(floor, -10.6f, 1.6f, East);
            StripLamp(floor, lights, -8.6f, 3.4f, 2.4f, 0f, 7f, 12f);

            // Sicherheitszentrale
            ScreenWall(floor, 10.85f, 2.9f, West, true);
            WorkDesk(floor, 9.7f, 1.9f, East, 41, felt);
            WorkDesk(floor, 9.7f, 3.9f, East, 42, felt);
            Cabinet(floor, "Spinde", 6.4f, 2f, East, new Vector3(2.4f, 1.9f, 0.45f), teal, 6, 1, true);
            TallPlant(floor, 10.4f, 7.3f, 0.9f, 5);
            StripLamp(floor, lights, 8.6f, 3f, 2f, 0f, 6.5f, 10f);

            // Hörsaal: vier Reihen vor der Leinwand
            for (int i = 0; i < 4; i++) LectureRow(floor, 12.6f + i * 1.6f, 2.9f, 4.4f);
            ScreenWall(floor, 20.8f, 7f, West, false);
            Podium(floor, 19.7f, 5.2f);
            Whiteboard(floor, new Vector3(11.08f, 1.5f, 5.6f), East, 2.2f, 1.15f, 21);
            TallPlant(floor, 20.4f, 0.6f, 1.1f, 6);
            foreach (float x in new[] { 13.5f, 16.7f, 19.4f }) StripLamp(floor, lights, x, 3.4f, 2.4f, 0f, 6.5f, 10f);

            // Flure
            foreach (float z in new[] { 9f, 19f })
                foreach (float x in new[] { -18.5f, -14f, -10.4f, -4f, 0f, 4f, 10.4f, 14f, 18.5f }) StripLamp(floor, lights, x, z, 1.6f, 90f, 5.5f, x == 0f ? 6f : 9f);
            foreach (float x in new[] { -7f, 7f }) StripLamp(floor, lights, x, 14f, 2.4f, 0f, 6f, 9f);
            Bench(floor, -12.6f, 8.3f, 0f);
            Bench(floor, 15.6f, 8.3f, 0f);
            WaterCooler(floor, 20.6f, 9.75f, South);
            HospitalBed(floor, -1.3f, 19.42f, 90f);
            HospitalBed(floor, 14.6f, 18.58f, 90f);
            TallPlant(floor, -20.5f, 18.5f, 0.9f, 7);
            for (int i = 0; i < 3; i++) Picture(floor, new Vector3(-19.6f + i * 4.4f, 1.6f, i == 2 ? 9.92f : 9.92f), South, 0.7f, 0.55f, new[] { teal, amber, coral }[i]);

            // Labor 1 und 2
            LabBench(floor, -18.8f, 14f, 90f, 3.4f, 1);
            LabBench(floor, -15.9f, 13.6f, 90f, 3f, 2);
            FumeHood(floor, -20.42f, 17.1f, East);
            FumeHood(floor, -20.42f, 10.95f, East);
            Cabinet(floor, "Laborschrank", -13.82f, 12.4f, West, new Vector3(2.4f, 0.9f, 0.48f), labWhite, 4, 1);
            Analyzer(floor, new Vector3(-13.82f, 0.9f, 11.9f), West, 1);
            foreach (float x in new[] { -18.8f, -15.4f }) StripLamp(floor, lights, x, 14f, 2.6f, 0f, 7f, 12f);
            LabBench(floor, -10.9f, 13.7f, 90f, 3f, 3);
            GrowRack(floor, -13.1f, 12.4f, East, 1);
            Freezer(floor, -12.95f, 17.55f, South);
            Freezer(floor, -8.5f, 17.55f, South);
            StripLamp(floor, lights, -10.6f, 14f, 2.6f, 0f, 7f, 12f);

            // Serverraum hinter der Wand zum Ostflur
            for (int i = 0; i < 4; i++)
            {
                ServerRack(floor, 9.9f + i * 0.72f, 12.7f, South, 50 + i);
                ServerRack(floor, 9.9f + i * 0.72f, 15.6f, South, 60 + i);
            }
            Cooler(floor, 11.2f, 17.55f);
            WorkDesk(floor, 13.53f, 15.6f, East, 43, felt, 1.4f);
            Shine(lights, new Vector3(11f, 1.3f, 11.6f), Palette.Hex("7FE0D2"), 4.2f, 2.6f);
            Shine(lights, new Vector3(11f, 1.3f, 14.4f), Palette.Hex("7FE0D2"), 3.8f, 2.4f);
            StripLamp(floor, lights, 9f, 14f, 1.8f, 0f, 5f, 5f);

            // Werkstatt mit Laderampe
            Workbench(floor, 20.45f, 15.4f, West, 2.6f);
            Cabinet(floor, "Spinde", 14.4f, 15f, East, new Vector3(1.8f, 1.9f, 0.45f), navy, 5, 1, true);
            Stack(floor, 17.2f, 14f, 6f, 81, 0);
            HollowCrate(floor, 17.3f, 15.7f, 8f, 1.2f, 1.1f);
            GasBottles(floor, 14.75f, 17.3f, East);
            Stack(floor, 15.2f, 11f, -5f, 82, 2);
            CableDrum(floor, 20.1f, 17.33f, 20f, 0.5f);
            foreach (float z in new[] { 12.4f, 16f }) StripLamp(floor, lights, 17.4f, z, 2.4f, 90f, 7f, 11f);

            // Station: zwei Zimmer mit Betten, daneben Behandlung
            HospitalBed(floor, -14.75f, 22.6f, East);
            HospitalBed(floor, -14.75f, 25.8f, East);
            Curtain(floor, -14.8f, 24.2f, 0f, 2.1f);
            DripStand(floor, -15.6f, 23.4f);
            Cabinet(floor, "Schrank", -11.3f, 22.7f, West, new Vector3(1.6f, 2f, 0.45f), labWhite, 3, 1);
            Cabinet(floor, "Beistelltisch", -15.7f, 26.8f, East, new Vector3(0.45f, 0.7f, 0.4f), labWhite, 1, 2);
            StripLamp(floor, lights, -13.4f, 24f, 2.4f, 0f, 7f, 11f);
            HospitalBed(floor, -9.75f, 23.4f, East);
            HospitalBed(floor, -7.25f, 26f, West);
            Curtain(floor, -7.3f, 24.7f, 0f, 2.1f);
            DripStand(floor, -10.6f, 22.4f);
            DripStand(floor, -6.4f, 27.1f);
            Cabinet(floor, "Schrank", -10.7f, 21.1f, East, new Vector3(1.4f, 2f, 0.45f), labWhite, 3, 1);
            StripLamp(floor, lights, -8.6f, 24f, 2.4f, 0f, 7f, 11f);
            HospitalBed(floor, -3.5f, 24.6f, 0f);
            MonitorCart(floor, -4.9f, 25.4f, 120f);
            DripStand(floor, -2.7f, 25.7f);
            Cabinet(floor, "Instrumentenschrank", -1.33f, 24.4f, West, new Vector3(2.6f, 0.9f, 0.48f), labWhite, 5, 2);
            Flask(floor, new Vector3(-1.33f, 0.9f, 23.6f), 1);
            Flask(floor, new Vector3(-1.33f, 0.9f, 23.85f), 2);
            Freezer(floor, -5.55f, 27.5f, 0f + South);
            StripLamp(floor, lights, -3.5f, 24.4f, 2.6f, 0f, 7f, 14f);

            // Archiv und Kühlraum
            foreach (float x in new[] { 5.6f, 7.2f, 8.8f }) foreach (float z in new[] { 23f, 25.2f }) FileRack(floor, x, z, 90f, (int)(x * 10f + z));
            ArchiveBoxes(floor, 4.7f, 27.4f, 5);
            ArchiveBoxes(floor, 8.2f, 27.4f, 6);
            Ladder(floor, 6.4f, 26.7f);
            foreach (float x in new[] { 6.4f, 9.4f }) StripLamp(floor, lights, x, 24f, 1.8f, 0f, 6f, 8f);
            Cabinet(floor, "Kühlfächer", 15.6f, 23.2f, West, new Vector3(3.8f, 2.1f, 0.62f), labSteel, 4, 3, true);
            Cabinet(floor, "Stahltisch", 12.6f, 24f, 0f, new Vector3(2.2f, 0.9f, 0.8f), labSteel, 4, 1, true);
            for (int i = 0; i < 3; i++) Freezer(floor, 10.45f, 21.2f + i * 0.85f, East);
            Shine(lights, new Vector3(11.4f, 1.6f, 22f), Palette.Hex("BFE3EA"), 3.6f, 1.6f);
            StripLamp(floor, lights, 13f, 24f, 2.6f, 90f, 7f, 10f);

            // Treppenhäuser
            foreach (float x in new[] { -18.3f, 18.3f }) StripLamp(floor, lights, x, 21.2f, 1.6f, 90f, 5.5f, 8f);
            foreach (float x in new[] { -17.6f, 17.6f }) StripLamp(floor, lights, x, 26.4f, 1.4f, 90f, 5.5f, 8f);
            StripLamp(floor, lights, 1.5f, 20.8f, 1.8f, 90f, 5.5f, 9f);
            Bench(floor, 1.5f, 27.6f, South);
            TallPlant(floor, 3.4f, 20.7f, 1f, 8);
            Cabinet(floor, "Spinde", -16.32f, 23.4f, West, new Vector3(1.8f, 1.9f, 0.45f), sage, 5, 1, true);
            Cabinet(floor, "Spinde", 16.32f, 23.4f, East, new Vector3(1.8f, 1.9f, 0.45f), amber, 5, 1, true);
        }

        static void FurnishInstituteUpper(Transform floor, Transform lights)
        {
            // Büros
            WorkDesk(floor, -18.4f, 3f, 0f, 44, felt, 1.8f);
            Shelf(floor, -20.7f, 7f, East, 1.6f, 2.1f, 5, 31);
            Sofa(floor, -15.6f, 6f, West, 1.7f, teal);
            CoffeeTable(floor, -17.1f, 6f);
            FileRack(floor, -19.4f, 7.72f, South, 71, 1.5f);
            TallPlant(floor, -20.4f, 0.7f, 1.1f, 9);
            StripLamp(floor, lights, -18.2f, 3.8f, 2.4f, 90f, 7f, 11f);
            WorkDesk(floor, -12.4f, 2.8f, 0f, 45, feltWarm);
            Cabinet(floor, "Aktenschrank", -10.3f, 5.4f, West, new Vector3(2f, 1.2f, 0.42f), gunLight, 4, 3, true);
            Shelf(floor, -14.72f, 5.6f, East, 1.7f, 2.1f, 5, 32);
            TallPlant(floor, -10.6f, 0.7f, 1f, 10);
            StripLamp(floor, lights, -12.4f, 4f, 2.4f, 90f, 7f, 11f);

            // Besprechung hinter Glas
            MeetingTable(floor, -7f, 3.8f, 0f, 4.2f, 3, 5);
            ScreenWall(floor, -9.85f, 3.8f, East, true);
            Cabinet(floor, "Sideboard", -8.6f, 7.65f, South, new Vector3(1.8f, 0.85f, 0.42f), oak, 4, 1);
            TallPlant(floor, -4.6f, 0.7f, 1.1f, 11);
            StripLamp(floor, lights, -7f, 3.8f, 2.6f, 0f, 7f, 12f);

            // Bibliothek über der Halle
            Rug(floor, -0.6f, 3.2f, 3.8f, 2.8f, 0f, carpetDark, oakLight);
            Sofa(floor, -2.6f, 3.2f, East, 1.9f, feltWarm);
            Sofa(floor, 0.9f, 3.6f, West, 1.9f, felt);
            CoffeeTable(floor, -0.9f, 3.2f);
            for (int i = 0; i < 2; i++) Shelf(floor, 3.7f, 5.1f + i * 1.7f, West, 1.6f, 2.1f, 5, 33 + i);
            Planter(floor, -2.6f, 6.4f, 0f, 1.7f);
            TallPlant(floor, -3.4f, 0.7f, 1.2f, 12);
            Globe(floor, 3.3f, 0.8f);
            PaperLantern(floor, lights, -0.8f, 3.2f, 0.6f, true);
            StripLamp(floor, lights, 0.6f, 6f, 2f, 90f, 6.5f, 10f);

            // Sekretariat und Direktion
            WorkDesk(floor, 6.9f, 3.4f, 0f, 46, feltWarm, 1.8f);
            Cabinet(floor, "Aktenschrank", 9.65f, 6.6f, West, new Vector3(1.8f, 1.2f, 0.42f), oak, 4, 3);
            Sofa(floor, 4.7f, 5.4f, East, 1.6f, teal);
            TallPlant(floor, 9.4f, 0.7f, 1.1f, 13);
            StripLamp(floor, lights, 7f, 4f, 2.4f, 90f, 7f, 11f);
            Rug(floor, 17.6f, 3.6f, 4.6f, 3.4f, 0f, navy, amber);
            ExecutiveDesk(floor, 18f, 3.6f, West);
            Sofa(floor, 12.8f, 1f, 0f, 2f, leather);
            Sofa(floor, 11f, 2.4f, East, 1f, leather);
            CoffeeTable(floor, 12.8f, 2.4f);
            Cabinet(floor, "Hausbar", 13f, 7.65f, South, new Vector3(2.2f, 0.9f, 0.42f), darkWood, 4, 1);
            Carafe(floor, new Vector3(12.3f, 0.91f, 7.65f), 3);
            Shelf(floor, 20.7f, 7.05f, West, 1.5f, 2.1f, 5, 35);
            TallPlant(floor, 20.3f, 0.7f, 1.2f, 14);
            Trophy(floor, new Vector3(13.8f, 0.91f, 7.65f), 1);
            PaperLantern(floor, lights, 17.4f, 3.6f, 0.6f, true);
            StripLamp(floor, lights, 12.8f, 4.6f, 2.2f, 90f, 7f, 10f);

            // Flure
            foreach (float z in new[] { 9f, 19f })
                foreach (float x in new[] { -18.5f, -14f, -10.4f, -4f, 0f, 4f, 10.4f, 14f, 18.5f }) StripLamp(floor, lights, x, z, 1.6f, 90f, 5.5f, x == 0f ? 6f : 9f);
            foreach (float x in new[] { -7f, 7f }) StripLamp(floor, lights, x, 14f, 2.4f, 0f, 6f, 9f);
            Cabinet(floor, "Vitrine", 14f, 8.28f, 0f, new Vector3(2f, 0.95f, 0.36f), oak, 4, 1);
            for (int i = 0; i < 4; i++) Trophy(floor, new Vector3(13.4f + i * 0.4f, 0.96f, 8.28f), i);
            Bench(floor, -16f, 9.72f, South);
            HospitalBed(floor, 3.4f, 19.42f, 90f);
            TallPlant(floor, 20.5f, 18.5f, 0.9f, 15);

            // Labor 3 und Gewächslabor
            LabBench(floor, -19f, 14f, 90f, 3.4f, 4);
            LabBench(floor, -16f, 14f, 90f, 3f, 5);
            FumeHood(floor, -20.42f, 17.1f, East);
            GasBottles(floor, -20.45f, 10.8f, East);
            foreach (float x in new[] { -18.8f, -15.6f }) StripLamp(floor, lights, x, 14f, 2.6f, 0f, 7f, 12f);
            GrowRack(floor, -12.5f, 11.9f, East, 2);
            GrowRack(floor, -12.5f, 17f, East, 3);
            GrowRack(floor, -10.6f, 13.2f, East, 4);
            GrowRack(floor, -8.6f, 16f, West, 5);
            Planter(floor, -10.6f, 15.6f, 90f, 1.6f);
            Glimmer(lights, floor.TransformPoint(new Vector3(-11.5f, 1.4f, 12.4f)), 4f, 3f);
            Glimmer(lights, floor.TransformPoint(new Vector3(-10f, 1.4f, 16f)), 4f, 3f);
            StripLamp(floor, lights, -11f, 14.4f, 2f, 0f, 6.5f, 8f);

            // Reinraum hinter Glas und Großlabor
            LabBench(floor, 11f, 14f, 0f, 3.2f, 6);
            FumeHood(floor, 9.4f, 10.58f, 0f);
            FumeHood(floor, 12.6f, 10.58f, 0f);
            Freezer(floor, 13.4f, 17.5f, South);
            Freezer(floor, 8.6f, 17.5f, South);
            foreach (float z in new[] { 12.4f, 16f }) StripLamp(floor, lights, 11f, z, 2.4f, 90f, 7f, 12f);
            LabBench(floor, 16.4f, 13.8f, 90f, 3.4f, 7);
            LabBench(floor, 19.2f, 14.2f, 90f, 3.4f, 8);
            Cabinet(floor, "Laborschrank", 14.5f, 12.6f, East, new Vector3(1.8f, 0.9f, 0.48f), labWhite, 4, 1);
            Analyzer(floor, new Vector3(14.5f, 0.9f, 12.4f), East, 2);
            FumeHood(floor, 15.6f, 17.4f, South);
            GasBottles(floor, 20.4f, 17.4f, West);
            foreach (float x in new[] { 16.4f, 19.2f }) StripLamp(floor, lights, x, 14f, 2.6f, 0f, 7f, 12f);

            // Zimmer
            void Room(float x, float z, float turn, int kind)
            {
                HospitalBed(floor, x, z, turn);
                StripLamp(floor, lights, x + (turn == East ? 1f : -1f), z + 0.8f, 1.8f, 0f, 6.5f, 10f);
                DripStand(floor, x + (turn == East ? -0.9f : 0.9f), z - 0.95f);
                TallPlant(floor, x + (turn == East ? -0.7f : 0.7f), 27.3f, 1f, 16 + kind);
            }
            Room(-14.75f, 23.2f, East, 0);
            Sofa(floor, -12f, 26.9f, South, 1.6f, teal);
            Cabinet(floor, "Schrank", -11.33f, 23.4f, West, new Vector3(1.6f, 2f, 0.48f), oak, 3, 1);
            Room(-9.75f, 23.4f, East, 1);
            Cabinet(floor, "Schrank", -6.33f, 23f, West, new Vector3(1.6f, 2f, 0.48f), oak, 3, 1);
            Sofa(floor, -8.4f, 27.3f, South, 1.5f, feltWarm);
            WorkDesk(floor, -3.4f, 23.6f, 0f, 47, felt);
            Sofa(floor, -3.4f, 27.3f, South, 1.9f, feltWarm);
            Shelf(floor, -1.26f, 25f, West, 1.8f, 2.1f, 5, 36);
            FileRack(floor, -5.72f, 22.4f, East, 72, 1.6f);
            StripLamp(floor, lights, -3.4f, 24.2f, 2.4f, 90f, 7f, 11f);
            Room(9.25f, 22.6f, East, 2);
            Cabinet(floor, "Schrank", 11.7f, 22.6f, West, new Vector3(1.5f, 2f, 0.45f), oak, 3, 1);
            Room(14.75f, 23f, West, 3);
            Cabinet(floor, "Schrank", 12.33f, 22.3f, East, new Vector3(1.5f, 2f, 0.45f), oak, 3, 1);

            // Bad: gleicher Zuschnitt wie im Bürohaus
            Washroom(Empty(floor, "Bad", new Vector3(12f, 0f, 11f)));
            StripLamp(floor, lights, 6f, 22.2f, 1.6f, 90f, 5.5f, 10f);
            for (int i = 0; i < 3; i++) Carton(floor, new Vector3(4.5f + i * 0.62f, 0f, 27.4f), new Vector3(0.5f, 0.4f, 0.4f), i * 9f);
            Shelf(floor, 4.3f, 25.8f, East, 1.7f, 2.1f, 5, 37);
            StripLamp(floor, lights, 6.2f, 26.2f, 1.4f, 90f, 5f, 7f);

            // Treppenhäuser
            foreach (float x in new[] { -18.4f, 18.4f })
            {
                StripLamp(floor, lights, x, 20.9f, 1.4f, 90f, 5.5f, 8f);
                StripLamp(floor, lights, x, 27.2f, 1.4f, 90f, 5.5f, 8f);
            }
            StripLamp(floor, lights, 1.5f, 27f, 1.8f, 90f, 5.5f, 9f);
            StripLamp(floor, lights, 1.5f, 20.7f, 1.8f, 90f, 5.5f, 8f);
            TallPlant(floor, 3.5f, 27.4f, 1.1f, 20);
        }

        static void FurnishInstituteTop(Transform floor, Transform lights)
        {
            foreach (float x in new[] { -18f, -13.4f, -9.4f, -4f, 1f, 9f, 13.4f, 18f }) StripLamp(floor, lights, x, 19f, 1.6f, 90f, 5.5f, 9f);
            Bench(floor, -10.6f, 18.32f, 0f);
            Bench(floor, 9f, 18.32f, 0f);
            TallPlant(floor, 0f, 18.55f, 0.9f, 22);
            Cabinet(floor, "Sideboard", 14f, 18.35f, 0f, new Vector3(2f, 0.95f, 0.4f), oak, 4, 1);

            // Klimalabor: Pflanzenregale und ein langer Labortisch
            LabBench(floor, -11f, 25.2f, 0f, 4f, 9);
            GrowRack(floor, -15.5f, 22.4f, East, 6);
            GrowRack(floor, -15.5f, 25.2f, East, 7);
            GrowRack(floor, -9.6f, 22.2f, 0f, 8);
            GrowRack(floor, -6.5f, 22.4f, West, 9);
            FumeHood(floor, -8f, 27.4f, South);
            Cabinet(floor, "Laborschrank", -14.8f, 27.55f, South, new Vector3(2.2f, 0.9f, 0.48f), labWhite, 4, 1);
            Analyzer(floor, new Vector3(-15.2f, 0.9f, 27.55f), South, 3);
            Glimmer(lights, floor.TransformPoint(new Vector3(-14.4f, 1.4f, 23.6f)), 4f, 3f);
            Glimmer(lights, floor.TransformPoint(new Vector3(-8.4f, 1.4f, 23f)), 4f, 3f);
            foreach (float x in new[] { -13f, -9f }) StripLamp(floor, lights, x, 25.4f, 2.4f, 90f, 7f, 10f);

            // Leitwarte
            DeskIsland(floor, -3.3f, 24.2f, 21, felt);
            DeskIsland(floor, 1.2f, 24.2f, 22, feltWarm);
            ScreenWall(floor, 3.85f, 22.6f, West, true);
            ScreenWall(floor, -5.85f, 22.6f, East, true);
            Cabinet(floor, "Sideboard", -1f, 27.55f, South, new Vector3(2.4f, 0.8f, 0.42f), oak, 5, 1);
            TallPlant(floor, 3.3f, 27.3f, 1.1f, 23);
            TallPlant(floor, -5.4f, 27.3f, 1.1f, 24);
            foreach (float x in new[] { -3.3f, 1.2f }) StripLamp(floor, lights, x, 24.2f, 2.6f, 90f, 7f, 12f);

            // Datenarchiv
            foreach (float x in new[] { 7.6f, 9.5f, 11.4f }) foreach (float z in new[] { 22.7f, 25.6f }) FileRack(floor, x, z, 90f, (int)(x * 13f + z));
            for (int i = 0; i < 4; i++) ServerRack(floor, 13.7f, 22.2f + i * 0.72f, West, 70 + i);
            WorkDesk(floor, 5.5f, 21.7f, 0f, 48, felt);
            ArchiveBoxes(floor, 14.6f, 27.3f, 7);
            Ladder(floor, 10.4f, 24.6f);
            Shine(lights, floor.TransformPoint(new Vector3(12.7f, 1.3f, 23.4f)), Palette.Hex("7FE0D2"), 4f, 2.4f);
            foreach (float x in new[] { 6f, 10.4f, 14.8f }) StripLamp(floor, lights, x, 24.2f, 2f, 0f, 6.5f, 9f);

            foreach (float x in new[] { -18.6f, 18.6f })
            {
                StripLamp(floor, lights, x, 24f, 2f, 0f, 6.5f, 8f);
                Bench(floor, x < 0f ? -20.65f : 20.65f, 25.8f, x < 0f ? East : West);
            }
        }

        // --- Labormöbel ----------------------------------------------------------------------------

        static readonly Color GlassShard = new Color(0.84f, 0.93f, 0.93f);

        /// <summary>Kolben oder Becherglas mit farbigem Inhalt, zerspringt beim Treffer.</summary>
        static void Flask(Transform parent, Vector3 position, int kind)
        {
            var root = Fragile(parent, "Kolben", position, 0f, new Vector3(0.14f, 0.24f, 0.14f), GlassShard);
            var inside = new[] { teal, amber, coral, leaf, sage }[Mathf.Abs(kind) % 5];
            if (kind % 2 == 0)
            {
                Part(root, "Inhalt", MeshFactory.Cylinder(12, 0.066f, 0.035f, 0.08f), inside, Vector3.up * 0.045f);
                Part(root, "Glas", MeshFactory.Cylinder(12, 0.075f, 0.024f, 0.14f), glass, Vector3.up * 0.075f);
                Part(root, "Hals", MeshFactory.Cylinder(10, 0.022f, 0.026f, 0.08f), glass, Vector3.up * 0.18f);
            }
            else
            {
                Part(root, "Inhalt", MeshFactory.Cylinder(12, 0.048f, 0.048f, 0.08f), inside, Vector3.up * 0.045f);
                Part(root, "Glas", MeshFactory.Cylinder(12, 0.055f, 0.057f, 0.15f), glass, Vector3.up * 0.077f);
            }
        }

        static void Microscope(Transform parent, Vector3 position, float turn)
        {
            var root = Fragile(parent, "Mikroskop", position, turn, new Vector3(0.2f, 0.4f, 0.28f), Palette.Hex("5B6A72"));
            Block(root, "Fuß", new Vector3(0.17f, 0.04f, 0.24f), new Vector3(0f, 0.02f, 0f), anthracite, 0.012f);
            Block(root, "Arm", new Vector3(0.05f, 0.26f, 0.06f), new Vector3(0f, 0.16f, -0.09f), labWhite, 0.015f);
            Block(root, "Tisch", new Vector3(0.14f, 0.014f, 0.14f), new Vector3(0f, 0.14f, 0.01f), black, 0.004f);
            Block(root, "Kopf", new Vector3(0.07f, 0.06f, 0.16f), new Vector3(0f, 0.29f, -0.02f), labWhite, 0.015f);
            Part(root, "Objektiv", MeshFactory.Cylinder(8, 0.014f, 0.02f, 0.07f), gunLight, new Vector3(0f, 0.225f, 0.02f));
            foreach (int side in new[] { -1, 1 }) Part(root, "Okular", MeshFactory.Cylinder(8, 0.013f, 0.016f, 0.09f), black, new Vector3(side * 0.024f, 0.345f, -0.07f), new Vector3(-35f, 0f, 0f));
        }

        /// <summary>Tischgerät mit Anzeige. Ohne Drehung zeigt es nach +Z.</summary>
        static void Analyzer(Transform parent, Vector3 position, float turn, int kind)
        {
            var root = Fragile(parent, "Messgerät", position, turn, new Vector3(0.5f, 0.38f, 0.4f), Palette.Hex("5B6A72"));
            Block(root, "Gehäuse", new Vector3(0.5f, 0.34f, 0.38f), new Vector3(0f, 0.18f, 0f), labWhite, 0.025f);
            Block(root, "Blende", new Vector3(0.46f, 0.12f, 0.01f), new Vector3(0f, 0.09f, 0.19f), kind % 2 == 0 ? teal : amber, 0.004f);
            Block(root, "Anzeige", new Vector3(0.2f, 0.11f, 0.008f), new Vector3(-0.09f, 0.25f, 0.191f), kind % 2 == 0 ? screenWarm : Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f), 0.002f);
            for (int i = 0; i < 6; i++) Block(root, "Taste", new Vector3(0.03f, 0.022f, 0.01f), new Vector3(0.08f + i % 3 * 0.045f, 0.27f - i / 3 * 0.04f, 0.192f), i == 5 ? coral : anthracite, 0.003f);
        }

        /// <summary>
        /// Labortisch mit Aufsatz, entlang X. Geduckt ist er sichere Deckung. Am Ende bei +X bleibt ein Stück Platte frei.
        /// </summary>
        static void LabBench(Transform parent, float x, float z, float turn, float length, int seed)
        {
            var bench = Furniture(parent, "Labortisch", x, z, turn);
            Solid(bench, "Korpus", new Vector3(length - 0.12f, 0.82f, 1.08f), new Vector3(0f, 0.45f, 0f), labWhite, 0.012f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            Block(bench, "Sockel", new Vector3(length - 0.24f, 0.07f, 1f), new Vector3(0f, 0.035f, 0f), black, 0.005f);
            Timber(bench, "Platte", new Vector3(length, 0.045f, 1.36f), new Vector3(0f, 0.885f, 0f), anthracite, 0.012f);
            int doors = Mathf.RoundToInt((length - 0.12f) / 0.6f);
            float wide = (length - 0.14f) / doors;
            for (int i = 0; i < doors; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float at = -length * 0.5f + 0.07f + (i + 0.5f) * wide;
                    bool drawers = (i + seed) % 3 == 0;
                    for (int k = 0; k < (drawers ? 3 : 1); k++)
                    {
                        float tall = drawers ? 0.24f : 0.74f, y = drawers ? 0.2f + k * 0.25f : 0.46f;
                        Block(bench, "Front", new Vector3(wide - 0.02f, tall, 0.02f), new Vector3(at, y, side * 0.548f), (i + k) % 4 == 1 ? sage : labWhite, 0.006f);
                        Block(bench, "Griff", new Vector3(wide * 0.4f, 0.016f, 0.024f), new Vector3(at, y + tall * 0.5f - 0.06f, side * 0.568f), gunLight, 0.004f);
                    }
                }

            // Reagenzienaufsatz über der Mitte
            float shelf = length - 0.9f;
            foreach (int side in new[] { -1, 1 }) Block(bench, "Holm", new Vector3(0.05f, 0.86f, 0.05f), new Vector3(-0.35f + side * shelf * 0.5f, 1.33f, 0f), gunLight, 0.008f);
            foreach (float y in new[] { 1.3f, 1.68f }) Timber(bench, "Bord", new Vector3(shelf, 0.025f, 0.28f), new Vector3(-0.35f, y, 0f), oakLight, 0.006f);
            var random = new System.Random(seed * 23 + 3);
            var labels = new[] { amber, teal, linen, coral, leather, navy };
            foreach (float y in new[] { 1.313f, 1.693f })
                for (float at = -0.35f - shelf * 0.5f + 0.16f; at < -0.35f + shelf * 0.5f - 0.12f; at += 0.2f + (float)random.NextDouble() * 0.14f)
                {
                    if (random.Next(4) == 0) { Flask(bench, new Vector3(at, y, 0.02f), random.Next(10)); continue; }
                    var bottle = Fragile(bench, "Flasche", new Vector3(at, y, random.Next(-5, 6) * 0.01f), 0f, new Vector3(0.1f, 0.24f, 0.1f), GlassShard);
                    var tone = labels[random.Next(6)];
                    Part(bottle, "Bauch", MeshFactory.Cylinder(10, 0.045f, 0.043f, 0.15f), tone, Vector3.up * 0.075f);
                    Part(bottle, "Schulter", MeshFactory.Cylinder(10, 0.043f, 0.018f, 0.035f), tone, Vector3.up * 0.167f);
                    Part(bottle, "Kappe", MeshFactory.Cylinder(8, 0.022f, 0.022f, 0.03f), black, Vector3.up * 0.2f);
                    Block(bottle, "Etikett", new Vector3(0.06f, 0.06f, 0.094f), new Vector3(0f, 0.08f, 0f), linen, 0.004f);
                }

            // Arbeitsplätze zu beiden Seiten
            float end = length * 0.5f - 0.85f;
            foreach (int side in new[] { -1, 1 })
                for (float at = -length * 0.5f + 0.4f; at < end; at += 0.62f)
                {
                    var spot = new Vector3(at, 0.908f, side * 0.42f);
                    int kind = random.Next(6);
                    if (kind == 0) Microscope(bench, spot, side > 0 ? South : 0f);
                    else if (kind == 1) Analyzer(bench, new Vector3(at, 0.908f, side * 0.36f), side > 0 ? 0f : South, random.Next(4));
                    else if (kind == 2) for (int i = 0; i < 3; i++) Flask(bench, spot + new Vector3(i * 0.17f - 0.17f, 0f, i % 2 * 0.09f), random.Next(10));
                    else if (kind == 3) Block(bench, "Protokoll", new Vector3(0.22f, 0.02f, 0.3f), spot + Vector3.up * 0.01f, random.Next(2) == 0 ? linen : amber, 0.003f, random.Next(-20, 21));
                    else if (kind == 4)
                    {
                        Block(bench, "Ständer", new Vector3(0.28f, 0.05f, 0.09f), spot + Vector3.up * 0.05f, oak, 0.006f);
                        for (int i = 0; i < 5; i++) Part(bench, "Reagenzglas", MeshFactory.Cylinder(6, 0.011f, 0.011f, 0.13f), labels[(i + seed) % 6], spot + new Vector3(-0.11f + i * 0.055f, 0.085f, 0f));
                    }
                }
            foreach (int side in new[] { -1, 1 })
            {
                var stool = bench.TransformPoint(new Vector3(side * length * 0.2f, 0f, side * 0.95f)) - parent.position;
                Stool(parent, stool.x, stool.z, side < 0 ? felt : feltWarm);
            }
        }

        /// <summary>Abzug mit Glasschieber, die offene Seite zeigt nach +Z.</summary>
        static void FumeHood(Transform parent, float x, float z, float turn)
        {
            var hood = Furniture(parent, "Abzug", x, z, turn);
            Solid(hood, "Unterschrank", new Vector3(1.5f, 0.86f, 0.8f), new Vector3(0f, 0.43f, 0f), labWhite, 0.012f).AddComponent<Surface>().kind = SurfaceKind.Metall;
            foreach (int side in new[] { -1, 1 })
            {
                Block(hood, "Front", new Vector3(0.72f, 0.7f, 0.02f), new Vector3(side * 0.37f, 0.47f, 0.405f), sage, 0.006f);
                Block(hood, "Griff", new Vector3(0.018f, 0.2f, 0.025f), new Vector3(side * 0.06f, 0.6f, 0.428f), gunLight, 0.004f);
                Solid(hood, "Wange", new Vector3(0.06f, 1.35f, 0.78f), new Vector3(side * 0.72f, 1.55f, -0.01f), labWhite, 0.01f);
            }
            Block(hood, "Platte", new Vector3(1.52f, 0.045f, 0.84f), new Vector3(0f, 0.88f, 0.01f), anthracite, 0.01f);
            Solid(hood, "Rückwand", new Vector3(1.4f, 1.3f, 0.05f), new Vector3(0f, 1.55f, -0.37f), tile, 0.006f);
            Solid(hood, "Haube", new Vector3(1.5f, 0.36f, 0.8f), new Vector3(0f, 2.36f, 0f), labWhite, 0.015f);
            Block(hood, "Leuchte", new Vector3(1.2f, 0.02f, 0.1f), new Vector3(0f, 2.17f, -0.1f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), 0.004f);
            Block(hood, "Streifen", new Vector3(0.5f, 0.06f, 0.01f), new Vector3(0f, 2.4f, 0.403f), teal, 0.003f);
            var pane = Fragile(hood, "Scheibe", new Vector3(0f, 1.4f, 0.37f), 0f, new Vector3(1.36f, 0.76f, 0.03f), GlassShard);
            Part(pane, "Glas", MeshFactory.Box(new Vector3(1.36f, 0.76f, 0.01f), 0.002f), windowGlass, Vector3.up * 0.38f).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Block(pane, "Griffleiste", new Vector3(1.36f, 0.04f, 0.04f), Vector3.up * 0.01f, gunLight, 0.008f);
            for (int i = 0; i < 4; i++) Flask(hood, new Vector3(-0.45f + i * 0.28f, 0.903f, -0.1f + i % 2 * 0.12f), i + (int)Mathf.Abs(x));
        }

        /// <summary>Regal voller Setzlinge unter warmem Licht. Vorn ist +Z.</summary>
        static void GrowRack(Transform parent, float x, float z, float turn, int seed)
        {
            const float width = 1.8f, depth = 0.55f;
            var rack = Furniture(parent, "Pflanzenregal", x, z, turn);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(rack, "Holm", new Vector3(0.045f, 2.1f, 0.045f), new Vector3(a * (width * 0.5f - 0.03f), 1.05f, b * (depth * 0.5f - 0.03f)), gunLight, 0.006f);
            var random = new System.Random(seed * 37 + 1);
            var pots = new[] { coral, linen, amber, teal };
            for (int level = 0; level < 3; level++)
            {
                float y = 0.32f + level * 0.62f;
                Timber(rack, "Boden", new Vector3(width, 0.035f, depth), new Vector3(0f, y, 0f), oakLight, 0.006f);
                Block(rack, "Leuchte", new Vector3(width - 0.2f, 0.02f, 0.07f), new Vector3(0f, y + 0.56f, 0f), growLight, 0.004f);
                for (int i = 0; i < 6; i++)
                {
                    var pot = new Vector3(-width * 0.5f + 0.18f + i * 0.29f, y + 0.018f, random.Next(-6, 7) * 0.01f);
                    Part(rack, "Topf", MeshFactory.Cylinder(8, 0.06f, 0.08f, 0.11f), pots[(i + level + seed) % 4], pot + Vector3.up * 0.055f);
                    int blades = 5 + random.Next(4);
                    for (int k = 0; k < blades; k++)
                    {
                        var way = Quaternion.Euler(0f, k * 137f, 0f) * Quaternion.Euler(12f + random.Next(38), 0f, 0f);
                        Part(rack, "Blatt", MeshFactory.Diamond(new Vector3(0.055f, 0.24f, 0.01f)), k % 3 == 0 ? leaf : hedge, pot + Vector3.up * 0.1f + way * Vector3.up * 0.11f).transform.localRotation = way;
                    }
                    if (random.Next(3) == 0) Part(rack, "Blüte", MeshFactory.Ball(0.028f), random.Next(2) == 0 ? coral : amber, pot + new Vector3(0.01f, 0.32f, 0.02f));
                }
            }
            Block(rack, "Deckel", new Vector3(width, 0.03f, depth), new Vector3(0f, 2.12f, 0f), gunLight, 0.006f);
            // Laub nimmt die Sicht, hält aber keine Kugel auf.
            var shape = Empty(rack, "Laub", new Vector3(0f, 1.2f, 0f));
            shape.gameObject.AddComponent<BoxCollider>().size = new Vector3(width - 0.05f, 1.75f, depth - 0.15f);
            shape.gameObject.AddComponent<Surface>().kind = SurfaceKind.Teppich;
            shape.gameObject.AddComponent<Penetrable>();
        }

        static void Freezer(Transform parent, float x, float z, float turn)
        {
            var box = Furniture(parent, "Laborkühlschrank", x, z, turn);
            Solid(box, "Korpus", new Vector3(0.75f, 1.9f, 0.66f), new Vector3(0f, 0.95f, 0f), labWhite, 0.03f).AddComponent<Surface>().kind = SurfaceKind.Metall;
            Block(box, "Tür", new Vector3(0.71f, 1.6f, 0.03f), new Vector3(0f, 0.92f, 0.335f), labWhite, 0.015f);
            Block(box, "Griff", new Vector3(0.025f, 0.5f, 0.035f), new Vector3(-0.28f, 1.05f, 0.362f), gunLight, 0.006f);
            Block(box, "Anzeige", new Vector3(0.18f, 0.06f, 0.008f), new Vector3(0f, 1.81f, 0.332f), ledTeal, 0.002f);
            Block(box, "Aufkleber", new Vector3(0.16f, 0.16f, 0.004f), new Vector3(0.15f, 1.3f, 0.352f), amber, 0.001f, new Vector3(0f, 0f, 45f));
        }

        static void GasBottles(Transform parent, float x, float z, float turn)
        {
            var rack = Furniture(parent, "Druckflaschen", x, z, turn);
            for (int i = 0; i < 3; i++)
            {
                float at = -0.3f + i * 0.3f;
                Part(rack, "Flasche", MeshFactory.Cylinder(12, 0.12f, 0.12f, 1.25f), new[] { teal, amber, linen }[i], new Vector3(at, 0.64f, 0f));
                Part(rack, "Schulter", MeshFactory.Cylinder(12, 0.12f, 0.04f, 0.14f), new[] { teal, amber, linen }[i], new Vector3(at, 1.33f, 0f));
                Part(rack, "Ventil", MeshFactory.Cylinder(8, 0.03f, 0.03f, 0.12f), brass, new Vector3(at, 1.45f, 0f));
            }
            foreach (float y in new[] { 0.45f, 1f }) Block(rack, "Bügel", new Vector3(0.95f, 0.04f, 0.03f), new Vector3(0f, y, 0.135f), gunLight, 0.006f);
            Shape(rack, new Vector3(0.95f, 1.5f, 0.28f), Vector3.up * 0.75f);
            rack.gameObject.AddComponent<Surface>().kind = SurfaceKind.Metall;
        }

        // --- Station und Hörsaal ------------------------------------------------------------------------

        /// <summary>Krankenbett auf Rollen, das Kopfende liegt bei -Z.</summary>
        static void HospitalBed(Transform parent, float x, float z, float turn)
        {
            var bed = Furniture(parent, "Krankenbett", x, z, turn);
            Timber(bed, "Rahmen", new Vector3(0.95f, 0.1f, 2.05f), new Vector3(0f, 0.42f, 0f), labWhite, 0.02f);
            foreach (int a in new[] { -1, 1 })
            {
                foreach (int b in new[] { -1, 1 })
                {
                    Block(bed, "Bein", new Vector3(0.05f, 0.32f, 0.05f), new Vector3(a * 0.4f, 0.24f, b * 0.85f), gunLight, 0.008f);
                    Part(bed, "Rolle", MeshFactory.Cylinder(10, 0.06f, 0.06f, 0.04f), black, new Vector3(a * 0.4f, 0.06f, b * 0.85f), new Vector3(0f, 0f, 90f));
                }
                foreach (float y in new[] { 0.72f, 0.86f }) Block(bed, "Gitter", new Vector3(0.025f, 0.03f, 1f), new Vector3(a * 0.49f, y, -0.2f), gunLight, 0.006f);
                for (int i = 0; i < 3; i++) Block(bed, "Gitterstab", new Vector3(0.02f, 0.42f, 0.02f), new Vector3(a * 0.49f, 0.66f, -0.65f + i * 0.45f), gunLight, 0.004f);
            }
            Timber(bed, "Kopfteil", new Vector3(0.97f, 0.62f, 0.05f), new Vector3(0f, 0.72f, -1.03f), oak, 0.03f);
            Timber(bed, "Fußteil", new Vector3(0.97f, 0.42f, 0.05f), new Vector3(0f, 0.62f, 1.03f), oak, 0.03f);
            Cushion(bed, "Matratze", new Vector3(0.88f, 0.15f, 1.95f), new Vector3(0f, 0.54f, 0f), linen, 0.04f);
            Block(bed, "Decke", new Vector3(0.93f, 0.08f, 1.2f), new Vector3(0f, 0.62f, 0.35f), Mathf.RoundToInt(Mathf.Abs(x)) % 2 == 0 ? sage : peach, 0.03f);
            Block(bed, "Kissen", new Vector3(0.6f, 0.12f, 0.36f), new Vector3(0f, 0.67f, -0.74f), linen, 0.05f, new Vector3(-8f, 0f, 0f));
        }

        static void DripStand(Transform parent, float x, float z)
        {
            var stand = Furniture(parent, "Infusionsständer", x, z, x * 40f);
            for (int i = 0; i < 3; i++) Block(stand, "Fuß", new Vector3(0.04f, 0.03f, 0.3f), new Vector3(0f, 0.03f, 0f), gunLight, 0.006f, i * 60f);
            Part(stand, "Stange", MeshFactory.Cylinder(8, 0.014f, 0.014f, 1.85f), gunLight, Vector3.up * 0.95f);
            Block(stand, "Haken", new Vector3(0.3f, 0.02f, 0.02f), new Vector3(0f, 1.87f, 0f), gunLight, 0.004f);
            var bag = Fragile(stand, "Beutel", new Vector3(0.12f, 1.55f, 0f), 0f, new Vector3(0.13f, 0.28f, 0.06f), GlassShard);
            Block(bag, "Hülle", new Vector3(0.12f, 0.24f, 0.045f), new Vector3(0f, 0.14f, 0f), frost, 0.015f);
            Part(stand, "Schlauch", MeshFactory.Cylinder(5, 0.005f, 0.005f, 0.8f), linen, new Vector3(0.12f, 1.16f, 0f));
        }

        /// <summary>Vorhang an einer Stange. Er nimmt nur die Sicht.</summary>
        static void Curtain(Transform parent, float x, float z, float turn, float width)
        {
            var root = Furniture(parent, "Sichtschutz", x, z, turn);
            Part(root, "Schiene", MeshFactory.Cylinder(6, 0.015f, 0.015f, width + 0.2f), gunLight, Vector3.up * 2.15f, new Vector3(0f, 0f, 90f));
            foreach (int side in new[] { -1, 1 }) Block(root, "Pfosten", new Vector3(0.04f, 2.15f, 0.04f), new Vector3(side * (width * 0.5f + 0.08f), 1.075f, 0f), gunLight, 0.006f);
            int folds = Mathf.RoundToInt(width / 0.14f);
            for (int i = 0; i < folds; i++) Block(root, "Falte", new Vector3(0.12f, 1.75f, 0.07f), new Vector3(-width * 0.5f + (i + 0.5f) * width / folds, 1.24f, i % 2 * 0.03f), i % 5 == 2 ? mist : sage, 0.03f);
            var shape = Empty(root, "Stoff", new Vector3(0f, 1.24f, 0.01f));
            shape.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, 1.8f, 0.06f);
            shape.gameObject.AddComponent<Surface>().kind = SurfaceKind.Teppich;
            shape.gameObject.AddComponent<Penetrable>();
        }

        static void MonitorCart(Transform parent, float x, float z, float turn)
        {
            var cart = Furniture(parent, "Gerätewagen", x, z, turn);
            foreach (float y in new[] { 0.2f, 0.55f, 0.95f }) Timber(cart, "Ablage", new Vector3(0.5f, 0.03f, 0.42f), new Vector3(0f, y, 0f), labWhite, 0.008f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(cart, "Holm", new Vector3(0.03f, 0.94f, 0.03f), new Vector3(a * 0.23f, 0.49f, b * 0.19f), gunLight, 0.005f);
            Monitor(cart, new Vector3(0f, 0.966f, 0f), 0f, 5);
            Block(cart, "Messgerät", new Vector3(0.4f, 0.2f, 0.32f), new Vector3(0f, 0.665f, 0f), anthracite, 0.015f);
            Block(cart, "Anzeige", new Vector3(0.24f, 0.09f, 0.006f), new Vector3(-0.04f, 0.68f, 0.162f), ledTeal, 0.002f);
        }

        /// <summary>Sitzreihe des Hörsaals mit Pult davor, entlang Z. Man schaut nach Osten.</summary>
        static void LectureRow(Transform parent, float x, float z, float length)
        {
            var row = Furniture(parent, "Sitzreihe", x, z, East);
            Timber(row, "Pult", new Vector3(length, 0.04f, 0.4f), new Vector3(0f, 0.78f, 0.42f), oak, 0.01f);
            Timber(row, "Blende", new Vector3(length, 0.6f, 0.03f), new Vector3(0f, 0.46f, 0.58f), oakLight, 0.006f);
            foreach (int side in new[] { -1, 1 }) Timber(row, "Wange", new Vector3(0.05f, 0.78f, 0.5f), new Vector3(side * (length * 0.5f - 0.03f), 0.39f, 0.36f), oak, 0.01f);
            int seats = Mathf.RoundToInt(length / 0.62f);
            for (int i = 0; i < seats; i++)
            {
                float at = -length * 0.5f + (i + 0.5f) * length / seats;
                Cushion(row, "Sitz", new Vector3(0.48f, 0.07f, 0.4f), new Vector3(at, 0.44f, -0.12f), i % 3 == 1 ? feltWarm : felt, 0.02f);
                Cushion(row, "Lehne", new Vector3(0.48f, 0.42f, 0.05f), new Vector3(at, 0.75f, -0.33f), i % 3 == 1 ? feltWarm : felt, 0.02f, new Vector3(-8f, 0f, 0f)).AddComponent<Penetrable>();
                Block(row, "Fuß", new Vector3(0.05f, 0.42f, 0.05f), new Vector3(at, 0.21f, -0.12f), anthracite, 0.008f);
                if ((i * 5 + (int)x) % 4 == 0) Block(row, "Heft", new Vector3(0.2f, 0.012f, 0.28f), new Vector3(at, 0.806f, 0.42f), new[] { linen, amber, teal }[i % 3], 0.002f, i * 23f % 30f - 15f);
            }
        }

        static void Podium(Transform parent, float x, float z)
        {
            var desk = Furniture(parent, "Rednerpult", x, z, East);
            Solid(desk, "Korpus", new Vector3(0.75f, 1.05f, 0.45f), new Vector3(0f, 0.525f, 0f), oak, 0.02f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            for (int i = 0; i < 6; i++) Block(desk, "Lamelle", new Vector3(0.06f, 0.9f, 0.02f), new Vector3(-0.3f + i * 0.12f, 0.52f, -0.235f), i % 2 == 0 ? oakLight : cedar, 0.006f);
            Block(desk, "Auflage", new Vector3(0.8f, 0.04f, 0.5f), new Vector3(0f, 1.09f, 0f), oakLight, 0.01f, new Vector3(9f, 0f, 0f));
            Part(desk, "Mikrofon", MeshFactory.Cylinder(6, 0.008f, 0.008f, 0.3f), black, new Vector3(0.2f, 1.24f, 0.1f), new Vector3(-20f, 0f, 0f));
        }

        // --- Posten --------------------------------------------------------------------------------------

        static Enemy[] InstituteEnemies(Transform posts)
        {
            Enemy rifle = Prefab<Enemy>("Gegner Gewehr"), pistol = Prefab<Enemy>("Gegner Pistole"), armored = Prefab<Enemy>("Gegner Gepanzert"), boss = Prefab<Enemy>("Gegner Zielperson");
            var ground = Empty(posts, "Unten");
            var upper = Empty(posts, "Erster Stock", Vector3.up * Storey);
            var top = Empty(posts, "Zweiter Stock", Vector3.up * TopFloor);
            var none = new (float, float)[0];
            return new[]
            {
                // Erdgeschoss
                Post(ground, "Eingangshalle", rifle, new[] { (-1.2f, 7.4f, 180f), (1.4f, 7.3f, 190f), (-4.6f, 6.6f, 150f) }, new[] { (0.2f, 7f), (1.3f, 6.95f), (-3.5f, 5.9f) }),
                Post(ground, "Cafeteria", pistol, new[] { (-17.5f, 6.6f, 160f), (-14f, 6.4f, 210f), (-14.2f, 0.8f, 280f) }, new[] { (-12f, 2f), (-12f, 3.2f) }, (-17.4f, 6.6f), (-13.8f, 6.4f), (-17.5f, 3.2f)),
                Post(ground, "Küche", pistol, new[] { (-9.8f, 4.4f, 200f), (-7.7f, 1.2f, 330f) }, new[] { (-8.8f, 5f), (-7.7f, 3.2f) }),
                Post(ground, "Sicherheit", Prefab<Enemy>("Gegner Schild"), new[] { (8.2f, 6.4f, 230f), (7.7f, 3f, 340f) }, new[] { (7.2f, 1.2f), (8.6f, 5.2f) }),
                Post(ground, "Hörsaal", rifle, new[] { (19f, 6.4f, 270f), (17f, 6.4f, 280f), (12f, 6.6f, 90f) }, new[] { (20.2f, 4.4f), (18.6f, 3.2f), (15.2f, 5.9f) }),
                Post(ground, "Flur Süd", rifle, new[] { (-16.4f, 9f, 90f) }, none, (-19.6f, 9f), (-9.2f, 9f)),
                Post(ground, "Labor 1", rifle, new[] { (-17.3f, 16.8f, 170f), (-14.8f, 16.6f, 200f), (-17.3f, 11.4f, 20f) }, new[] { (-18.8f, 16.4f), (-15.9f, 15.8f), (-17.4f, 13.6f) }),
                Post(ground, "Labor 2", pistol, new[] { (-9.4f, 16.4f, 180f), (-9.2f, 11.4f, 60f) }, new[] { (-10.9f, 15.8f), (-11.95f, 13.1f) }),
                Post(ground, "Server", armored, new[] { (9f, 16.7f, 180f), (12.9f, 13.8f, 270f) }, new[] { (9f, 15.4f), (12.8f, 14f) }),
                Post(ground, "Werkstatt", rifle, new[] { (18.6f, 16.7f, 200f), (19.2f, 13.4f, 120f), (15.8f, 13f, 290f) }, new[] { (17.3f, 16.8f), (18.4f, 15.6f), (17.2f, 12.9f) }),
                Post(ground, "Flur Nord", Prefab<Enemy>("Gegner Schild"), new[] { (12f, 19f, 270f) }, none, (17.6f, 19f), (9.2f, 19f)),
                Post(ground, "Station", rifle, new[] { (-12.4f, 26.6f, 190f), (-12.6f, 21.4f, 100f) }, new[] { (-13.2f, 24.6f), (-12.6f, 26.8f) }),
                Post(ground, "Behandlung", armored, new[] { (-4.8f, 22f, 160f), (-2.3f, 26.8f, 200f) }, new[] { (-3.5f, 26.2f), (-2.4f, 23.4f) }),
                Post(ground, "Kühlraum", pistol, new[] { (13.8f, 26.8f, 200f), (11.6f, 26.6f, 170f) }, new[] { (12.6f, 25f), (12.2f, 22.9f) }),

                // Erster Stock
                Post(upper, "Büros", pistol, new[] { (-17.2f, 1.2f, 20f), (-13.4f, 6.6f, 210f) }, new[] { (-18.2f, 4.2f), (-12.2f, 4f) }),
                Post(upper, "Bibliothek", Prefab<Enemy>("Gegner Scharfschütze"), new[] { (1.4f, 6.8f, 0f), (-1f, 6.8f, 350f), (2.4f, 1.4f, 330f) }, new[] { (-2.6f, 5.6f), (1.9f, 3.6f) }),
                Post(upper, "Flur Süd", rifle, new[] { (4.6f, 9f, 270f) }, none, (6.8f, 9f), (-6.8f, 9f)),
                Post(upper, "Sekretariat", armored, new[] { (6f, 6.6f, 0f), (8.6f, 5f, 320f) }, new[] { (7.9f, 4.7f), (8.8f, 6.8f) }),
                Post(upper, "Direktion", boss, new[] { (19.4f, 3.4f, 280f), (15.6f, 6.2f, 340f), (15.2f, 1.6f, 20f) }, new[] { (19.4f, 2.8f), (19.4f, 4.4f) }),
                Post(upper, "Labor 3", rifle, new[] { (-17.5f, 16.8f, 180f), (-14.9f, 11.6f, 80f) }, new[] { (-19f, 16.4f), (-16f, 16.2f), (-17.5f, 13.6f) }),
                Post(upper, "Gewächslabor", pistol, new[] { (-9.4f, 13f, 100f), (-11.6f, 15f, 200f) }, new[] { (-9.6f, 15f), (-11.6f, 13.4f) }),
                Post(upper, "Reinraum", armored, new[] { (12.8f, 15.6f, 270f), (9f, 13f, 250f) }, new[] { (11f, 15.1f), (11.4f, 12.9f) }),
                Post(upper, "Großlabor", rifle, new[] { (17.8f, 16.8f, 190f), (17.8f, 11.4f, 200f) }, new[] { (16.4f, 16.2f), (19.2f, 16.6f), (17.8f, 14f) }),
                Post(upper, "Dienstzimmer", rifle, new[] { (-4.6f, 21f, 100f), (-2.2f, 25.6f, 200f) }, new[] { (-3.2f, 24.8f), (-4.8f, 24.6f) }),
                Post(upper, "Flur Nord", pistol, new[] { (0f, 19f, 90f) }, none, (-6.6f, 19f), (6.6f, 19f)),
                Post(upper, "Zimmer 3", pistol, new[] { (10.6f, 25.6f, 190f), (11f, 24.2f, 180f) }, new[] { (10.4f, 23.9f) }),

                // Zweiter Stock
                Post(top, "Klimalabor", armored, new[] { (-13f, 23.4f, 160f), (-7.4f, 25f, 100f), (-11f, 27f, 180f) }, new[] { (-11.8f, 26.4f), (-10f, 26.4f) }),
                Post(top, "Leitwarte", Prefab<Enemy>("Gegner Scharfschütze"), new[] { (-1f, 21.6f, 190f), (-1f, 26.4f, 180f), (3f, 21.4f, 230f) }, new[] { (-1f, 24.4f), (-1.2f, 26f) }),
                Post(top, "Datenarchiv", rifle, new[] { (6f, 25.4f, 200f), (12.6f, 27.2f, 220f), (5.2f, 23.6f, 260f) }, new[] { (6.8f, 26.4f), (12.4f, 25.8f) }),
                Post(top, "Flur oben", armored, new[] { (12f, 19f, 270f) }, none, (14.8f, 19f), (7.2f, 19f))
            };
        }

        /// <summary>Doppelt so viele Verstecke wie Geiseln.</summary>
        static Transform[] InstituteHostageSpots(Transform posts)
        {
            var ground = Empty(posts, "Verstecke unten");
            var upper = Empty(posts, "Verstecke erster Stock", Vector3.up * Storey);
            var top = Empty(posts, "Verstecke zweiter Stock", Vector3.up * TopFloor);
            return new[]
            {
                Place(ground, "Station 2", -7.6f, 21.4f, 270f), Place(upper, "Zimmer 1", -13.4f, 25.2f, 180f), Place(upper, "Wäschekammer", 6.6f, 26.6f, 90f), Place(top, "Datenarchiv", 14.9f, 25.8f, 200f), Place(ground, "Archiv", 6.4f, 21.4f, 180f),
                Place(ground, "Kühlraum", 14.6f, 26.9f, 210f), Place(upper, "Zimmer 4", 13.6f, 26.2f, 190f), Place(upper, "Besprechung", -9.2f, 1.2f, 40f), Place(ground, "Küche", -7.6f, 6.8f, 220f), Place(top, "Klimalabor", -13.6f, 26.4f, 160f)
            };
        }

        static Transform Raise(Transform floor, string name, float x, float y, float z, float yaw)
        {
            var spot = Place(floor, name, x, z, yaw);
            spot.localPosition += Vector3.up * y;
            return spot;
        }

        /// <summary>Drei Beweise auf zehn Plätzen: freie Tischenden und Schränke.</summary>
        static void PlaceInstituteEvidence(Transform posts)
        {
            var goal = Empty(null, "Beweise").gameObject.AddComponent<EvidenceGoal>();
            var ground = Empty(posts, "Beweisplätze unten");
            var upper = Empty(posts, "Beweisplätze erster Stock", Vector3.up * Storey);
            var top = Empty(posts, "Beweisplätze zweiter Stock", Vector3.up * TopFloor);
            goal.spots = new[]
            {
                Raise(ground, "Labor 1", -18.8f, 0.908f, 12.65f, 90f), Raise(ground, "Labor 2", -10.9f, 0.908f, 12.5f, 100f), Raise(ground, "Kühlraum", 12.2f, 0.905f, 24f, 15f), Raise(ground, "Laborschrank", -13.82f, 0.905f, 13.2f, 270f),
                Raise(upper, "Labor 3", -16f, 0.908f, 12.8f, 95f), Raise(upper, "Großlabor", 19.2f, 0.908f, 12.8f, 80f), Raise(upper, "Hausbar", 13.2f, 0.905f, 7.65f, 180f), Raise(upper, "Reinraum", 12.25f, 0.908f, 14f, 0f),
                Raise(top, "Klimalabor", -9.35f, 0.908f, 25.2f, 10f), Raise(top, "Leitwarte", -0.6f, 0.805f, 27.55f, 180f)
            };
            goal.items = new[] { LaptopEvidence(goal.transform), FileEvidence(goal.transform), DriveEvidence(goal.transform) };
        }

        static Transform[] InstituteBombSpots(Transform posts)
        {
            var ground = Empty(posts, "Bombenplätze unten");
            var upper = Empty(posts, "Bombenplätze erster Stock", Vector3.up * Storey);
            var top = Empty(posts, "Bombenplätze zweiter Stock", Vector3.up * TopFloor);
            return new[]
            {
                Raise(ground, "Haupttreppe", 0f, 0f, 27.6f, 180f), Raise(ground, "Werkstatt", 19.1f, 0f, 17.6f, 180f), Raise(ground, "Serverraum", 9.3f, 0f, 17.6f, 180f), Raise(ground, "Hörsaal", 17f, 0f, 7.6f, 180f),
                Raise(upper, "Labor 3", -14.4f, 0f, 10.4f, 0f), Raise(upper, "Dienstzimmer", -5.5f, 0f, 26.6f, 90f), Raise(upper, "Direktion", 10.6f, 0f, 6.6f, 90f),
                Raise(top, "Klimalabor", -11.2f, 0f, 27.6f, 180f), Raise(top, "Leitwarte", 3.5f, 0f, 20.6f, 270f), Raise(top, "Treppenhaus", 20.5f, 0f, 27.4f, 270f)
            };
        }
    }
}
