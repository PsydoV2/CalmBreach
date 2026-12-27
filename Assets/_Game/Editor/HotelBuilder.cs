using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Baut das Hotel Abendrot: 30 x 18 Meter, zwei Etagen, 26 Räume, Haupttreppe in der Mitte, Hintertreppe im Osten.
    /// Auf beiden Etagen teilt ein Flur von West nach Ost das Haus, zwei Türen unterteilen ihn. Süden ist -Z.
    /// </summary>
    public static partial class RangeBuilder
    {
        public const string HotelPath = "Assets/_Game/Scenes/Hotel.unity";
        const float HotelWidth = 30f, HotelDepth = 18f;
        const float FlurSouth = 7.2f, FlurNorth = 9.2f;
        const int StairSteps = 15;
        const float StairRun = 0.28f;
        const float StairLength = StairSteps * StairRun;

        // Öffnungen im Fußboden des Obergeschosses über den beiden Treppen
        static readonly Rect MainWell = new Rect(-0.9f, 10.9f, 1.8f, StairLength);
        static readonly Rect BackWell = new Rect(13.45f, 12f, 1.55f, StairLength);

        static void BuildHotel()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lights = BuildMood("Stimmung Hotel", new Vector3(21f, 48f, 0f), Palette.Hex("FFC185"), 2.5f, Palette.Hex("A7AAC6"), Palette.Hex("B8937F"), Palette.Hex("EDB88C"));

            var hotel = Empty(null, "Hotel");
            var ground = Empty(hotel, "Erdgeschoss");
            var upper = Empty(hotel, "Obergeschoss", Vector3.up * Storey);
            GroundWalls(ground);
            UpperWalls(upper);
            HotelFloors(ground, upper);
            var shell = Empty(hotel, "Hülle");
            HotelShell(shell);

            var furniture = Empty(null, "Einrichtung");
            var below = Empty(furniture, "Möbel unten");
            var above = Empty(furniture, "Möbel oben", Vector3.up * Storey);
            FurnishGround(below, lights);
            var rooms = FurnishUpper(above, lights);
            var garden = Empty(null, "Garten");
            HotelGarden(garden);

            var inside = new Bounds(new Vector3(0f, Storey, HotelDepth * 0.5f), new Vector3(HotelWidth, Storey * 2f, HotelDepth));
            BuildNavigation("Wegenetz Hotel", inside, hotel, furniture);
            BuildFuseBox(new Vector3(HotelWidth * 0.5f + 2f, 1.35f, 3.7f), Vector3.left);

            var posts = Empty(null, "Posten");
            var enemies = HotelEnemies(posts, rooms);
            var hostages = new[] { "Geisel Petrol", "Geisel Weiß", "Geisel Senf", "Geisel Flieder" }.Select((h, i) => PlaceHostage(Prefab<Hostage>(h), i * 1.5f, -3f, 0f)).ToArray();
            var spots = HostageSpots(posts, rooms);
            for (int i = 0; i < hostages.Length; i++)
            {
                hostages[i].transform.SetPositionAndRotation(spots[i].position, spots[i].rotation);
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(hostages[i].transform);
            }

            FinishMission("Einsatz Hotel", 26, 2, new Vector3(0f, 0.05f, -10.6f), inside, enemies, hostages, spots, BuildSky(lights, inside, Rect.MinMaxRect(-22f, -14f, 22f, 26f)),
                new StartPoint("Nebeneingang", new Vector3(20.2f, 0.05f, 20.5f), 200f), new StartPoint("Garten", new Vector3(-19.6f, 0.05f, 22.5f), 145f));
            Flicker.Settle(ground, upper, shell, garden, below, above);
            foreach (var part in new[] { ground, upper, shell, garden, below, above }) MeshMerger.Merge(part.gameObject, "Hotel " + part.name);
            Photograph("Hotel", new Vector3(17.5f, 3.4f, -14.5f), new Vector3(-1f, 3.1f, 1f), 56f);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, HotelPath);
        }

        // --- Wände -------------------------------------------------------------

        static Gap[] Windows(bool bare, params float[] at) => at.Select(a => WindowAt(a, bare)).ToArray();

        static void GroundWalls(Transform floor)
        {
            const float x = HotelWidth * 0.5f, z = HotelDepth;
            Outer(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Windows(false, 2.3f, 5f, 7.7f, 11.9f, 18.1f, 22.3f, 25f, 27.7f).Append(DoorAt(15f)).ToArray());
            Outer(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), WindowAt(1.5f), WindowAt(5.9f), WindowAt(8.2f, true), DoorAt(10.4f));
            Outer(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), WindowAt(2f, true), WindowAt(4.7f), WindowAt(15f), WindowAt(19f), WindowAt(21.5f), WindowAt(26.5f, true));
            Outer(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), WindowAt(2f, true), WindowAt(5.8f, true), WindowAt(9.8f, true), WindowAt(12.8f), WindowAt(15.8f));

            Inner(floor, "Flur Süd", new Vector2(-x, FlurSouth), new Vector2(x, FlurSouth), sage, DoorAt(5f), DoorAt(8.7f), ArchAt(12.4f), ArchAt(17.6f), DoorAt(25f));
            Inner(floor, "Flur Nord", new Vector2(-x, FlurNorth), new Vector2(x, FlurNorth), sage, DoorAt(3.5f), DoorAt(8.5f), ArchAt(15f), DoorAt(22f), DoorAt(25.3f), DoorAt(27.9f));
            Inner(floor, "Halle West", new Vector2(-5f, 0f), new Vector2(-5f, FlurSouth), peach, DoorAt(3.6f));
            Inner(floor, "Halle Ost", new Vector2(5f, 0f), new Vector2(5f, FlurSouth), peach, ArchAt(3.6f));
            Inner(floor, "Flurtür West", new Vector2(-5f, FlurSouth), new Vector2(-5f, FlurNorth), sage, DoorAt(1f));
            Inner(floor, "Flurtür Ost", new Vector2(5f, FlurSouth), new Vector2(5f, FlurNorth), sage, DoorAt(1f));
            Inner(floor, "Küche Ost", new Vector2(-8f, FlurNorth), new Vector2(-8f, z), mist, DoorAt(3f));
            Inner(floor, "Küche Nord", new Vector2(-x, 14.2f), new Vector2(-8f, 14.2f), mist, DoorAt(5.8f));
            Inner(floor, "Treppenhaus West", new Vector2(-2.5f, FlurNorth), new Vector2(-2.5f, z), cream);
            Inner(floor, "Treppenhaus Ost", new Vector2(2.5f, FlurNorth), new Vector2(2.5f, z), cream);
            Inner(floor, "Büro Nord", new Vector2(2.5f, 13.6f), new Vector2(8.6f, 13.6f), mist, DoorAt(5.1f));
            Inner(floor, "Bad West", new Vector2(8.6f, FlurNorth), new Vector2(8.6f, z), mist);
            Inner(floor, "Bad Nord", new Vector2(8.6f, 13.8f), new Vector2(12f, 13.8f), mist);
            Inner(floor, "Hintertreppe West", new Vector2(12f, FlurNorth), new Vector2(12f, z), cream, DoorAt(6.3f));
        }

        static void UpperWalls(Transform floor)
        {
            const float x = HotelWidth * 0.5f, z = HotelDepth;
            Outer(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Windows(false, Enumerable.Range(0, 10).Select(i => 1.5f + i * 3f).ToArray()));
            Outer(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), WindowAt(3.6f), WindowAt(8.2f, true), WindowAt(10.5f, true));
            Outer(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), WindowAt(2f, true), WindowAt(4.7f, true), WindowAt(8f), WindowAt(11f), WindowAt(15f), WindowAt(19f), WindowAt(22f), WindowAt(25.2f), WindowAt(28.2f));
            Outer(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), WindowAt(2.5f), WindowAt(6.5f), WindowAt(9.8f, true), WindowAt(14.4f));

            Inner(floor, "Flur Süd", new Vector2(-x, FlurSouth), new Vector2(x, FlurSouth), cream, DoorAt(3f), DoorAt(9f), DoorAt(15f), DoorAt(21f), DoorAt(27f));
            Inner(floor, "Flur Nord", new Vector2(-x, FlurNorth), new Vector2(x, FlurNorth), cream, DoorAt(4f), DoorAt(8.5f), ArchAt(15f), DoorAt(22f), DoorAt(25.3f), DoorAt(27.9f));
            Inner(floor, "Flurtür West", new Vector2(-5f, FlurSouth), new Vector2(-5f, FlurNorth), cream, DoorAt(1f));
            Inner(floor, "Flurtür Ost", new Vector2(5f, FlurSouth), new Vector2(5f, FlurNorth), cream, DoorAt(1f));
            var papers = new[] { sage, peach, mist, sage };
            for (int i = 0; i < 4; i++) Inner(floor, "Zimmerwand " + (i + 1), new Vector2(-9f + i * 6f, 0f), new Vector2(-9f + i * 6f, FlurSouth), papers[i]);
            Inner(floor, "Suite Ost", new Vector2(-8.5f, FlurNorth), new Vector2(-8.5f, z), peach);
            Inner(floor, "Treppenhaus West", new Vector2(-2.5f, FlurNorth), new Vector2(-2.5f, z), cream);
            Inner(floor, "Treppenhaus Ost", new Vector2(2.5f, FlurNorth), new Vector2(2.5f, z), cream);
            Inner(floor, "Bad West", new Vector2(8.6f, FlurNorth), new Vector2(8.6f, z), mist);
            Inner(floor, "Bad Nord", new Vector2(8.6f, 13.8f), new Vector2(12f, 13.8f), mist);
            Inner(floor, "Hintertreppe West", new Vector2(12f, FlurNorth), new Vector2(12f, z), cream, DoorAt(7.7f));
        }

        // --- Böden, Treppen, Hülle ----------------------------------------------

        /// <summary>Teilt eine Fläche in bis zu vier Rechtecke rund um ein Loch.</summary>
        static IEnumerable<Rect> Around(Rect area, Rect hole)
        {
            var pieces = new[]
            {
                Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, hole.yMin), Rect.MinMaxRect(area.xMin, hole.yMax, area.xMax, area.yMax),
                Rect.MinMaxRect(area.xMin, hole.yMin, hole.xMin, hole.yMax), Rect.MinMaxRect(hole.xMax, hole.yMin, area.xMax, hole.yMax)
            };
            return pieces.Where(p => p.width > 0.05f && p.height > 0.05f);
        }

        static void HotelFloors(Transform ground, Transform upper)
        {
            const float x = HotelWidth * 0.5f, z = HotelDepth;
            Planks(ground, "Speisesaal", -x, -5f, 0f, FlurSouth, false);
            Tiles(ground, "Halle", -5f, 5f, 0f, FlurSouth);
            Planks(ground, "Salon", 5f, x, 0f, FlurSouth, false);
            Planks(ground, "Flur", -x, x, FlurSouth, FlurNorth, false);
            Tiles(ground, "Küche", -x, -8f, FlurNorth, 14.2f);
            Planks(ground, "Lager", -x, -8f, 14.2f, z, false);
            Planks(ground, "Personalraum", -8f, -2.5f, FlurNorth, z, true);
            Planks(ground, "Treppenhaus", -2.5f, 2.5f, FlurNorth, z, true);
            Planks(ground, "Büro", 2.5f, 8.6f, FlurNorth, 13.6f, false);
            Planks(ground, "Sicherheitsraum", 2.5f, 8.6f, 13.6f, z, false);
            Tiles(ground, "Bad", 8.6f, 12f, FlurNorth, 13.8f);
            Tiles(ground, "Wäscherei", 8.6f, 12f, 13.8f, z);
            Tiles(ground, "Hintertreppe", 12f, x, FlurNorth, z);

            for (int i = 0; i < 5; i++) Planks(upper, "Zimmer " + (i + 1), -x + i * 6f, -x + 6f + i * 6f, 0f, FlurSouth, i % 2 == 0);
            Planks(upper, "Flur", -x, x, FlurSouth, FlurNorth, false);
            Planks(upper, "Suite", -x, -8.5f, FlurNorth, z, false);
            Planks(upper, "Zimmer 6", -8.5f, -2.5f, FlurNorth, z, true);
            Planks(upper, "Konferenzraum", 2.5f, 8.6f, FlurNorth, z, true);
            Tiles(upper, "Bad", 8.6f, 12f, FlurNorth, 13.8f);
            Planks(upper, "Archiv", 8.6f, 12f, 13.8f, z, false);
            var main = Rect.MinMaxRect(-2.5f, FlurNorth, 2.5f, z);
            var back = Rect.MinMaxRect(12f, FlurNorth, x, z);
            int part = 0;
            foreach (var piece in Around(main, MainWell).Concat(Around(back, BackWell))) Planks(upper, "Treppenabsatz " + ++part, piece.xMin, piece.xMax, piece.yMin, piece.yMax, piece.height > piece.width);

            // Decke unten: füllt die Etagendecke bis an die Treppenlöcher
            var ceilings = new List<Rect> { Rect.MinMaxRect(-x, 0f, x, FlurNorth), Rect.MinMaxRect(-x, FlurNorth, -2.5f, z), Rect.MinMaxRect(2.5f, FlurNorth, 12f, z) };
            ceilings.AddRange(Around(main, MainWell));
            ceilings.AddRange(Around(back, BackWell));
            foreach (var piece in ceilings) Part(ground, "Decke", MeshFactory.Box(new Vector3(piece.width, 0.18f, piece.height), 0.002f), linen, new Vector3(piece.center.x, RoomHeight + 0.09f, piece.center.y));
            Solid(upper, "Decke", new Vector3(HotelWidth + 0.3f, 0.2f, z + 0.3f), new Vector3(0f, RoomHeight + 0.1f, z * 0.5f), linen, 0.01f);

            foreach (float bx in new[] { -13.4f, -11.7f, -10f, -8.3f, -6.6f, 6.6f, 8.3f, 10f, 11.7f, 13.4f })
                Part(ground, "Deckenbalken", MeshFactory.Box(new Vector3(0.16f, 0.13f, 7.1f), 0.015f), darkWood, new Vector3(bx, RoomHeight - 0.065f, 3.6f));

            foreach (var well in new[] { MainWell, BackWell })
            {
                // Blende um das Loch, sonst sähe man in die Decke hinein
                foreach (int side in new[] { -1, 1 })
                {
                    Part(upper, "Blende", MeshFactory.Box(new Vector3(0.03f, 0.32f, well.height), 0.006f), wood, new Vector3(side < 0 ? well.xMin : well.xMax, -0.15f, well.center.y));
                    Part(upper, "Blende", MeshFactory.Box(new Vector3(well.width, 0.32f, 0.03f), 0.006f), wood, new Vector3(well.center.x, -0.15f, side < 0 ? well.yMin : well.yMax));
                }
            }
            Stairs(ground, 0f, MainWell.yMin, 1.6f, true, true);
            Railing(upper, new Vector2(MainWell.xMin - 0.05f, MainWell.yMax), new Vector2(MainWell.xMin - 0.05f, MainWell.yMin - 0.05f));
            Railing(upper, new Vector2(MainWell.xMin - 0.05f, MainWell.yMin - 0.05f), new Vector2(MainWell.xMax + 0.05f, MainWell.yMin - 0.05f));
            Railing(upper, new Vector2(MainWell.xMax + 0.05f, MainWell.yMin - 0.05f), new Vector2(MainWell.xMax + 0.05f, MainWell.yMax));
            Stairs(ground, 14.17f, BackWell.yMin, 1.34f, true, false);
            Railing(upper, new Vector2(BackWell.xMin - 0.05f, BackWell.yMax), new Vector2(BackWell.xMin - 0.05f, BackWell.yMin - 0.05f));
            Railing(upper, new Vector2(BackWell.xMin - 0.05f, BackWell.yMin - 0.05f), new Vector2(x - OuterWall * 0.5f, BackWell.yMin - 0.05f));
        }

        /// <summary>Unsichtbares Hindernis für Körper und Wegenetz. Kugeln und Blicke gehen hindurch, wie durch ein Geländer.</summary>
        static void Barrier(Transform parent, Vector3 size, Vector3 position, Vector3 euler = default)
        {
            var barrier = Empty(parent, "Sperre", position);
            barrier.localEulerAngles = euler;
            barrier.gameObject.layer = 2;
            barrier.gameObject.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Gerade Holztreppe entlang +Z bis zur nächsten Etage. Man läuft auf einer Schräge, die Stufen sind nur zu sehen.</summary>
        static void Stairs(Transform parent, float x, float z, float width, bool openWest, bool openEast)
        {
            var stairs = Empty(parent, "Treppe", new Vector3(x, 0f, z));
            const float rise = Storey / StairSteps;
            float slope = Mathf.Atan2(Storey, StairLength) * Mathf.Rad2Deg, run = Mathf.Sqrt(Storey * Storey + StairLength * StairLength);
            var tilt = new Vector3(-slope, 0f, 0f);
            var middle = new Vector3(0f, Storey * 0.5f, StairLength * 0.5f);
            var normal = Quaternion.Euler(tilt) * Vector3.up;

            for (int i = 0; i < StairSteps; i++)
            {
                Part(stairs, "Trittstufe", MeshFactory.Box(new Vector3(width, 0.045f, StairRun + 0.035f), 0.01f), i % 2 == 0 ? wood : plankLight, new Vector3(0f, (i + 1) * rise - 0.0225f, (i + 0.5f) * StairRun - 0.01f));
                Part(stairs, "Setzstufe", MeshFactory.Box(new Vector3(width - 0.04f, rise, 0.025f), 0.004f), linen, new Vector3(0f, (i + 0.5f) * rise - 0.02f, i * StairRun + 0.02f));
            }
            for (int i = 0; i < StairSteps; i++) Part(stairs, "Läufer", MeshFactory.Box(new Vector3(width * 0.55f, 0.012f, StairRun + 0.02f), 0.004f), coral, new Vector3(0f, (i + 1) * rise + 0.003f, (i + 0.5f) * StairRun - 0.004f));
            Part(stairs, "Untersicht", MeshFactory.Box(new Vector3(width, 0.04f, run), 0.004f), linen, middle - normal * 0.24f, tilt);

            var ramp = Empty(stairs, "Schräge", middle - normal * 0.12f);
            ramp.localEulerAngles = tilt;
            ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(width, 0.24f, run);
            ramp.gameObject.AddComponent<Surface>().kind = SurfaceKind.Holz;

            foreach (int side in new[] { -1, 1 })
            {
                float at = side * (width * 0.5f + 0.02f);
                Part(stairs, "Wange", MeshFactory.Box(new Vector3(0.05f, 0.36f, run), 0.01f), darkWood, new Vector3(at, 0f, 0f) + middle - normal * 0.06f, tilt);
                if (side < 0 ? !openWest : !openEast) continue;
                Part(stairs, "Handlauf", MeshFactory.Box(new Vector3(0.07f, 0.055f, run), 0.018f), wood, new Vector3(at, 0.95f, 0f) + middle, tilt);
                for (int i = 0; i < StairSteps; i++) Part(stairs, "Stab", MeshFactory.Box(new Vector3(0.028f, 0.92f, 0.028f), 0.006f), linen, new Vector3(at, (i + 0.5f) * rise + 0.46f, (i + 0.5f) * StairRun));
                Solid(stairs, "Antrittspfosten", new Vector3(0.11f, 1.15f, 0.11f), new Vector3(at, 0.57f, -0.06f), darkWood, 0.02f);
                Barrier(stairs, new Vector3(0.05f, 0.95f, run), new Vector3(at, 0.5f, 0f) + middle, tilt);
            }
        }

        static void Railing(Transform parent, Vector2 from, Vector2 to)
        {
            float length = Vector2.Distance(from, to);
            var middle = (from + to) * 0.5f;
            var root = Empty(parent, "Geländer", new Vector3(middle.x, 0f, middle.y));
            root.localEulerAngles = new Vector3(0f, Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg, 0f);
            Part(root, "Handlauf", MeshFactory.Box(new Vector3(0.07f, 0.055f, length), 0.018f), wood, Vector3.up * 0.97f);
            Part(root, "Fußholz", MeshFactory.Box(new Vector3(0.06f, 0.05f, length), 0.01f), darkWood, Vector3.up * 0.05f);
            int bars = Mathf.RoundToInt(length / 0.16f);
            for (int i = 0; i < bars; i++) Part(root, "Stab", MeshFactory.Box(new Vector3(0.028f, 0.9f, 0.028f), 0.006f), linen, new Vector3(0f, 0.5f, (i + 0.5f) * length / bars - length * 0.5f));
            foreach (int side in new[] { -1, 1 }) Part(root, "Pfosten", MeshFactory.Box(new Vector3(0.1f, 1.08f, 0.1f), 0.018f), darkWood, new Vector3(0f, 0.54f, side * length * 0.5f));
            Barrier(root, new Vector3(0.06f, 1.05f, length), Vector3.up * 0.53f);
        }

        /// <summary>Dach, Gesimsband zwischen den Etagen und das Schild über dem Eingang.</summary>
        static void HotelShell(Transform shell)
        {
            BuildRoof(shell, HotelWidth, HotelDepth, Storey + RoomHeight + 0.2f);
            const float thick = OuterWall + 0.08f;
            foreach (int side in new[] { -1, 1 })
            {
                Solid(shell, "Gesimsband", new Vector3(HotelWidth + thick, 0.34f, thick), new Vector3(0f, RoomHeight + 0.15f, side < 0 ? 0f : HotelDepth), stone, 0.02f);
                Solid(shell, "Gesimsband", new Vector3(thick, 0.34f, HotelDepth + thick), new Vector3(side * HotelWidth * 0.5f, RoomHeight + 0.15f, HotelDepth * 0.5f), stone, 0.02f);
            }

            // Leuchtschrift aus Klötzchen, fünf Zeilen je Buchstabe
            var letters = new[] { "101101111101101", "111101101101111", "111010010010010", "111100110100111", "100100100100111" };
            var board = Empty(shell, "Schild", new Vector3(0f, 3.32f, -OuterWall * 0.5f - 0.06f));
            Part(board, "Tafel", MeshFactory.Box(new Vector3(3.3f, 0.66f, 0.06f), 0.02f), navy, Vector3.zero);
            var glow = Palette.Glow("Leuchtschrift", Palette.Hex("FFC25A"), 1.7f);
            for (int letter = 0; letter < 5; letter++)
                for (int dot = 0; dot < 15; dot++)
                    if (letters[letter][dot] == '1')
                        Part(board, "Klotz", MeshFactory.Box(new Vector3(0.092f, 0.092f, 0.04f), 0.01f), glow, new Vector3(-1.23f + letter * 0.57f + dot % 3 * 0.095f, 0.19f - dot / 3 * 0.095f, -0.05f));
        }

        static void HotelGarden(Transform garden)
        {
            Grounds(garden, 22f, -14f, 26f, new Rect(-16.4f, -1.4f, 32.8f, 20.8f));
            var random = new System.Random(9);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            void Slab(float x, float z, float turn) => Part(garden, "Wegplatte", MeshFactory.Box(new Vector3(Next(0.8f, 1.05f), 0.06f, Next(0.55f, 0.75f)), 0.02f), stone, new Vector3(x + Next(-0.08f, 0.08f), -0.045f, z), new Vector3(0f, turn + Next(-9f, 9f), 0f));
            for (float z = -12.8f; z < -1.8f; z += 0.85f) foreach (int side in new[] { -1, 1 }) Slab(side * 0.55f, z, 0f);
            for (float x = 1.9f; x < 17.6f; x += 0.9f) Slab(x, -4f, 90f);
            for (float z = -3.2f; z < 10.6f; z += 0.85f) Slab(17.6f, z, 0f);
            Slab(16.8f, 10.4f, 90f);

            Porch(garden, new Vector3(0f, 0f, -OuterWall * 0.5f), 0f);
            Porch(garden, new Vector3(HotelWidth * 0.5f + OuterWall * 0.5f, 0f, 10.4f), -90f);
            Van(garden, new Vector3(-7.4f, 0f, -10.2f), 74f);
            Van(garden, new Vector3(-13.4f, 0f, -9.4f), 98f);

            foreach (float x in new[] { -13f, -8.6f, -5f, 5f, 8.6f, 13f })
                for (int i = 0; i < 5; i++)
                    Part(garden, "Busch", MeshFactory.Ball(0.42f), i % 3 == 0 ? leaf : hedge, new Vector3(x + Next(-0.8f, 0.8f), Next(0.12f, 0.35f), -0.85f + Next(-0.2f, 0.2f)), new Vector3(0f, Next(0f, 360f), 0f)).transform.localScale = Vector3.one * Next(0.7f, 1.2f);

            // Terrasse vor dem Salon
            Part(garden, "Terrasse", MeshFactory.Box(new Vector3(8f, 0.06f, 3.4f), 0.02f), plankLight, new Vector3(10f, -0.03f, -7.4f));
            foreach (float x in new[] { 7.8f, 11.8f })
            {
                var table = Empty(garden, "Gartentisch", new Vector3(x, 0f, -7.4f));
                Part(table, "Platte", MeshFactory.Cylinder(12, 0.5f, 0.5f, 0.05f), wood, Vector3.up * 0.74f);
                Part(table, "Fuß", MeshFactory.Cylinder(8, 0.05f, 0.05f, 0.72f), darkWood, Vector3.up * 0.36f);
                Part(table, "Schirmstange", MeshFactory.Cylinder(6, 0.025f, 0.025f, 1.7f), linen, Vector3.up * 1.6f);
                Part(table, "Sonnenschirm", MeshFactory.Cylinder(8, 1.35f, 0.06f, 0.42f), x < 9f ? coral : teal, Vector3.up * 2.4f);
                table.gameObject.AddComponent<CapsuleCollider>().center = Vector3.up * 0.5f;
                table.GetComponent<CapsuleCollider>().radius = 0.45f;
                foreach (int side in new[] { -1, 1 }) Chair(garden, x + side * 0.85f, -7.4f, side < 0 ? East : West);
            }
            Tree(garden, new Vector3(-18.4f, -0.1f, 2f), 1.3f, 40f, true);
            Tree(garden, new Vector3(18.8f, -0.1f, 20f), 1.2f, 10f, true);
            Tree(garden, new Vector3(-17.6f, -0.1f, 21.5f), 1.4f, 80f, false);
            Tree(garden, new Vector3(18.6f, -0.1f, -9f), 1.25f, 120f, true);
        }
    }
}
