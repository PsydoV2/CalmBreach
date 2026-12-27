using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Baut das Institut am Nordhang: 42 x 28 Meter, drei Etagen, 45 Räume. Vier Flügel stehen um einen verglasten Innenhof, ringsum läuft auf zwei
    /// Etagen ein Flur. Der Nordflügel trägt ein drittes Geschoss. Drei Treppen, sechs Eingänge. Süden ist -Z.
    /// </summary>
    public static partial class RangeBuilder
    {
        public const string InstitutePath = "Assets/_Game/Scenes/Institut.unity";
        const float LabX = 21f, LabZ = 28f; // halbe Breite und Tiefe
        const float TopFloor = Storey * 2f;

        static readonly Rect Court = Rect.MinMaxRect(-6f, 10f, 6f, 18f);
        // Treppenlöcher im ersten Stock (Flügeltreppen und Haupttreppe) und im zweiten
        const float FlightZ = 21.6f, ReturnZ = 21.8f;
        static readonly Rect WestWell = new Rect(-21f, FlightZ, 1.55f, StairLength), EastWell = new Rect(19.45f, FlightZ, 1.55f, StairLength), MiddleWell = new Rect(0.6f, FlightZ, 1.8f, StairLength);
        static readonly Rect WestTop = new Rect(-17.75f, ReturnZ, 1.75f, StairLength), EastTop = new Rect(16f, ReturnZ, 1.75f, StairLength);

        static Material labWhite, labSteel, growLight;

        static void BuildInstitute()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            OfficeMaterials();
            // Eigene Fassade: heller Putz, oben graugrüne Schindeln
            render = Palette.Lit("Putz hell", Palette.Hex("EFE4D0"), 0.02f);
            cedar = Palette.Lit("Schindel salbei", Palette.Hex("8DA094"), 0.04f);
            cedarDark = Palette.Lit("Schindel dunkel", Palette.Hex("7D9087"), 0.04f);
            labWhite = Palette.Lit("Labormöbel", Palette.Hex("E9E2D2"), 0.25f);
            labSteel = Palette.Lit("Edelstahl", Palette.Hex("B4B7B2"), 0.5f, 0.35f);
            growLight = Palette.Glow("Pflanzenlicht", Palette.Hex("FFC6A0"), 1.6f);
            var lights = BuildMood("Stimmung Institut", new Vector3(20f, 38f, 0f), Palette.Hex("FFBA7C"), 2.7f, Palette.Hex("A9B0C8"), Palette.Hex("B99C86"), Palette.Hex("F1BE90"));
            glassShower = BuildGlassShower();

            var house = Empty(null, "Institut");
            var ground = Empty(house, "Erdgeschoss");
            var upper = Empty(house, "Erster Stock", Vector3.up * Storey);
            var top = Empty(house, "Zweiter Stock", Vector3.up * TopFloor);
            InstituteGroundWalls(ground);
            InstituteUpperWalls(upper);
            InstituteTopWalls(top);
            InstituteFloors(ground, upper, top);
            var shell = Empty(house, "Hülle");
            InstituteShell(shell);

            var furniture = Empty(null, "Einrichtung");
            var below = Empty(furniture, "Möbel unten");
            var middle = Empty(furniture, "Möbel erster Stock", Vector3.up * Storey);
            var above = Empty(furniture, "Möbel zweiter Stock", Vector3.up * TopFloor);
            var court = Empty(furniture, "Innenhof");
            FurnishInstituteGround(below, lights);
            FurnishInstituteUpper(middle, lights);
            FurnishInstituteTop(above, lights);
            FurnishCourt(court);
            var garden = Empty(null, "Garten");
            InstituteGarden(garden);

            var inside = new Bounds(new Vector3(0f, Storey * 1.5f, LabZ * 0.5f), new Vector3(LabX * 2f, Storey * 3f, LabZ));
            BuildNavigation("Wegenetz Institut", inside, house, furniture);
            BuildFuseBox(new Vector3(-LabX - 1.2f, 1.35f, 7.45f), Vector3.right);

            var posts = Empty(null, "Posten");
            var enemies = InstituteEnemies(posts);
            var spots = InstituteHostageSpots(posts);
            var hostages = new[] { "Geisel Weiß", "Geisel Petrol", "Geisel Flieder", "Geisel Senf", "Geisel Blaumann" }.Select((h, i) => PlaceHostage(Prefab<Hostage>(h), i * 1.5f, -3f, 0f)).ToArray();
            for (int i = 0; i < hostages.Length; i++)
            {
                hostages[i].transform.SetPositionAndRotation(spots[i].position, spots[i].rotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(hostages[i].transform);
            }
            PlaceInstituteEvidence(posts);
            Empty(null, "Zielperson").gameObject.AddComponent<ArrestTarget>().person = enemies.First(e => e.name == "Gegner Direktion");
            BuildBomb(InstituteBombSpots(posts));
            Object.FindAnyObjectByType<Bomb>().more = 240f;

            var sky = BuildSky(lights, inside, Rect.MinMaxRect(-29f, -19f, 29f, 37f));
            // Auch in den Hof regnet es
            var wet = sky.rain[0].transform.parent;
            var drops = Palette.Particle("Regen", false);
            var open = Rect.MinMaxRect(Court.xMin + 0.3f, Court.yMin + 0.3f, Court.xMax - 0.3f, Court.yMax - 0.3f);
            sky.rain = sky.rain.Append(Rain(wet, open, drops)).Append(Splashes(wet, open, drops)).ToArray();

            const string asset = "Einsatz Institut";
            FinishMission(asset, 45, 3, new Vector3(0f, 0.05f, -15.4f), inside, enemies, hostages, spots, sky,
                new StartPoint("Westflügel", new Vector3(-26.8f, 0.05f, 13f), 125f), new StartPoint("Nordseite", new Vector3(0f, 0.05f, 33.6f), 180f));
            var mission = Object.FindAnyObjectByType<Mission>();
            mission.masks = 0.3f;
            mission.info.goals = new[] { "Beweise sichern", "Zielperson festnehmen", "Bombe entschärfen" };
            EditorUtility.SetDirty(mission.info);
            var dark = Palette.Glass("Fensterglas Nacht", Palette.Hex("31435E"), 0.2f);
            sky.glowing = sky.glowing.Concat(new[] { glassWall, frost, shardGlass, screenWarm, screenLilac, vendingGlow, growLight }).ToArray();
            sky.dimmed = sky.dimmed.Concat(new[] { dark, Palette.Glass("Milchglas Nacht", Palette.Hex("55688A"), 0.4f), Palette.Glass("Glasscherben Nacht", Palette.Hex("7F95B8"), 0.4f), black, black, black, black }).ToArray();

            Flicker.Settle(ground, upper, top, shell, garden, below, middle, above, court);
            foreach (var part in new[] { ground, upper, top, shell, garden, below, middle, above, court }) MeshMerger.Merge(part.gameObject, "Institut " + part.name);
            Photograph("Institut", new Vector3(22f, 6.4f, -17.5f), new Vector3(-2.5f, 3.2f, 6f), 58f);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, InstitutePath);
            OfficeMaterials();
        }

        // --- Wände -------------------------------------------------------------------------

        /// <summary>Gläserne Wände rund um den Innenhof. Die Türen gibt es nur unten.</summary>
        static void CourtGlass(Transform floor, bool doors)
        {
            Gap[] At(float at) => doors ? new[] { DoorAt(at) } : new Gap[0];
            GlassRun(floor, "Hof Süd", new Vector2(6f, 10f), new Vector2(-6f, 10f), At(6f));
            GlassRun(floor, "Hof Nord", new Vector2(-6f, 18f), new Vector2(6f, 18f), At(6f));
            GlassRun(floor, "Hof West", new Vector2(-6f, 10f), new Vector2(-6f, 18f));
            GlassRun(floor, "Hof Ost", new Vector2(6f, 18f), new Vector2(6f, 10f), At(4f));
        }

        /// <summary>Türen quer im Flur, damit niemand das ganze Haus entlangsieht.</summary>
        static void CorridorDoors(Transform floor, Material paper)
        {
            foreach (int side in new[] { -1, 1 })
            {
                string name = side < 0 ? "West" : "Ost";
                Inner(floor, "Flurtür Süd" + name, new Vector2(side * 8f, 8f), new Vector2(side * 8f, 10f), paper, DoorAt(1f));
                Inner(floor, "Flurtür Nord" + name, new Vector2(side * 8f, 18f), new Vector2(side * 8f, 20f), paper, DoorAt(1f));
                Inner(floor, "Ringtür " + name, new Vector2(side * 7f - 1f, 10f), new Vector2(side * 7f + 1f, 10f), paper, DoorAt(1f));
            }
        }

        static void InstituteGroundWalls(Transform floor)
        {
            const float x = LabX, z = LabZ;
            OfficeOuter(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Band(5f, 6.6f), Band(12.5f, 2.4f, 1.1f), Front(17.9f, 3.6f), Exit(21f), Front(24.1f, 3.6f), Band(29.5f, 2.6f, 1.1f), Band(36.6f, 6.6f));
            OfficeOuter(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), Band(3.8f, 4.4f), Exit(9f), Exit(12f), Band(15.2f, 3f, 1.1f), Band(19f, 1.1f), Band(27f, 1.2f, 1.1f));
            OfficeOuter(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), Exit(3.4f), Band(8f, 2f, 1.5f), Band(14f, 3f, 1.1f), Band(19.5f, 3f), Band(24.5f, 3.4f, 1.1f), Band(29.5f, 3.4f), Band(34.5f, 3.4f), Exit(38.6f));
            OfficeOuter(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), Band(1f, 1.2f, 1.1f), Band(9f, 1.1f), Band(14f, 5.4f, 1.1f), Exit(19f), Band(24f, 5f));
            CourtGlass(floor, true);
            CorridorDoors(floor, sage);

            Inner(floor, "Flur Süd", new Vector2(-x, 8f), new Vector2(x, 8f), sage, DoorAt(6f), DoorAt(11.5f), ArchAt(18f), ArchAt(24f), DoorAt(30.5f), DoorAt(34f), DoorAt(39.5f));
            Inner(floor, "Küche West", new Vector2(-11f, 0f), new Vector2(-11f, 8f), peach, DoorAt(5.4f));
            Inner(floor, "Halle West", new Vector2(-6f, 0f), new Vector2(-6f, 8f), cream);
            Inner(floor, "Halle Ost", new Vector2(6f, 0f), new Vector2(6f, 8f), cream, DoorAt(5.4f));
            Inner(floor, "Hörsaal West", new Vector2(11f, 0f), new Vector2(11f, 8f), mist);

            Inner(floor, "Westflügel Süd", new Vector2(-x, 10f), new Vector2(-8f, 10f), mist, DoorAt(3.5f), DoorAt(10.4f));
            GlassRun(floor, "Labor 2 Ost", new Vector2(-8f, 10f), new Vector2(-8f, 18f), DoorAt(4f));
            Inner(floor, "Labor 1 Ost", new Vector2(-13.5f, 10f), new Vector2(-13.5f, 18f), mist, DoorAt(6f));
            Inner(floor, "Westflügel Nord", new Vector2(-x, 18f), new Vector2(-8f, 18f), mist, DoorAt(4.5f), DoorAt(10.5f));

            Inner(floor, "Ostflügel Süd", new Vector2(8f, 10f), new Vector2(x, 10f), sage, DoorAt(3f), DoorAt(9.5f));
            Inner(floor, "Server West", new Vector2(8f, 10f), new Vector2(8f, 18f), sage, DoorAt(4f));
            Inner(floor, "Werkstatt West", new Vector2(14f, 10f), new Vector2(14f, 18f), peach, DoorAt(2f));
            Inner(floor, "Ostflügel Nord", new Vector2(8f, 18f), new Vector2(x, 18f), sage, DoorAt(10f));

            Inner(floor, "Flur Nord", new Vector2(-x, 20f), new Vector2(x, 20f), sage, ArchAt(2.7f), DoorAt(7.5f), DoorAt(11.5f), DoorAt(17.5f), ArchAt(22.5f), DoorAt(27f), DoorAt(34f), ArchAt(39.3f));
            Inner(floor, "Treppe West", new Vector2(-16f, 20f), new Vector2(-16f, z), cream);
            Inner(floor, "Station 1 Ost", new Vector2(-11f, 20f), new Vector2(-11f, z), mist, DoorAt(6f));
            Inner(floor, "Station 2 Ost", new Vector2(-6f, 20f), new Vector2(-6f, z), peach, DoorAt(2.5f));
            Inner(floor, "Mitteltreppe West", new Vector2(-1f, 20f), new Vector2(-1f, z), cream);
            Inner(floor, "Mitteltreppe Ost", new Vector2(4f, 20f), new Vector2(4f, z), cream);
            Inner(floor, "Archiv Ost", new Vector2(10f, 20f), new Vector2(10f, z), mist, DoorAt(6f));
            Inner(floor, "Treppe Ost", new Vector2(16f, 20f), new Vector2(16f, z), cream, DoorAt(6.7f));
        }

        static void InstituteUpperWalls(Transform floor)
        {
            const float x = LabX, z = LabZ;
            OfficeOuter(floor, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), Band(3f, 3.8f), Band(8.5f, 3.4f), Front(14f, 4.4f), Front(21f, 6.4f), Band(28f, 3.8f), Front(36.5f, 7.6f));
            OfficeOuter(floor, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), Band(3.8f, 4.4f), Band(9f, 1.3f), Band(14f, 5.4f), Band(19f, 1.1f), Band(27f, 1.2f, 1.1f));
            OfficeOuter(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), Band(2.5f, 2.4f, 1.1f), Band(7f, 2.4f), Band(11f, 2.4f), Band(15f, 1.3f, 1.5f), Band(19.5f, 3f), Band(24.5f, 3.4f), Band(29.5f, 3.4f), Band(34.5f, 3.4f), Band(39.5f, 2.4f, 1.1f));
            OfficeOuter(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), Band(1f, 1.2f, 1.1f), Band(9f, 1.1f), Band(14f, 5.4f, 1.1f), Band(19f, 1.3f), Band(24.2f, 4.4f));
            CourtGlass(floor, false);
            CorridorDoors(floor, cream);

            Inner(floor, "Flur Süd West", new Vector2(-x, 8f), new Vector2(-10f, 8f), cream, DoorAt(3.5f), DoorAt(8f));
            GlassRun(floor, "Flur Süd Glas", new Vector2(-10f, 8f), new Vector2(4f, 8f), DoorAt(4.6f), ArchAt(10f));
            Inner(floor, "Flur Süd Ost", new Vector2(4f, 8f), new Vector2(x, 8f), cream, DoorAt(2f), DoorAt(13f));
            Inner(floor, "Büro 1 Ost", new Vector2(-15f, 0f), new Vector2(-15f, 8f), sage, DoorAt(3f));
            Inner(floor, "Büro 2 Ost", new Vector2(-10f, 0f), new Vector2(-10f, 8f), peach);
            GlassRun(floor, "Besprechung Ost", new Vector2(-4f, 0f), new Vector2(-4f, 8f));
            Inner(floor, "Sekretariat West", new Vector2(4f, 0f), new Vector2(4f, 8f), sage, DoorAt(2.5f));
            Inner(floor, "Direktion West", new Vector2(10f, 0f), new Vector2(10f, 8f), peach, DoorAt(4f));

            Inner(floor, "Westflügel Süd", new Vector2(-x, 10f), new Vector2(-8f, 10f), mist, DoorAt(3.5f), DoorAt(10.4f));
            GlassRun(floor, "Labor 3 Ost", new Vector2(-14f, 10f), new Vector2(-14f, 18f), DoorAt(5f));
            Inner(floor, "Gewächslabor Ost", new Vector2(-8f, 10f), new Vector2(-8f, 18f), sage, DoorAt(3f));
            Inner(floor, "Westflügel Nord", new Vector2(-x, 18f), new Vector2(-8f, 18f), mist, DoorAt(3.5f), DoorAt(10.4f));

            Inner(floor, "Ostflügel Süd", new Vector2(8f, 10f), new Vector2(x, 10f), mist, DoorAt(9.5f));
            GlassRun(floor, "Reinraum West", new Vector2(8f, 10f), new Vector2(8f, 18f), DoorAt(4f));
            GlassRun(floor, "Reinraum Ost", new Vector2(14f, 10f), new Vector2(14f, 18f), DoorAt(5f));
            Inner(floor, "Ostflügel Nord", new Vector2(8f, 18f), new Vector2(x, 18f), mist, DoorAt(3f), DoorAt(10f));

            Inner(floor, "Flur Nord", new Vector2(-x, 20f), new Vector2(x, 20f), cream, ArchAt(2.7f), DoorAt(7.5f), DoorAt(11.5f), DoorAt(17.5f), ArchAt(22.5f), DoorAt(27f), DoorAt(31.5f), DoorAt(35f), ArchAt(39.3f));
            Inner(floor, "Treppe West", new Vector2(-16f, 20f), new Vector2(-16f, z), cream);
            Inner(floor, "Zimmer 1 Ost", new Vector2(-11f, 20f), new Vector2(-11f, z), sage);
            Inner(floor, "Zimmer 2 Ost", new Vector2(-6f, 20f), new Vector2(-6f, z), peach, DoorAt(6f));
            Inner(floor, "Mitteltreppe West", new Vector2(-1f, 20f), new Vector2(-1f, z), cream);
            Inner(floor, "Mitteltreppe Ost", new Vector2(4f, 20f), new Vector2(4f, z), cream);
            Inner(floor, "Bad Nord", new Vector2(4f, 24.4f), new Vector2(8f, 24.4f), mist);
            Inner(floor, "Bad Ost", new Vector2(8f, 20f), new Vector2(8f, z), mist, DoorAt(6.4f));
            Inner(floor, "Zimmer 3 Ost", new Vector2(12f, 20f), new Vector2(12f, z), sage, DoorAt(5f));
            Inner(floor, "Treppe Ost", new Vector2(16f, 20f), new Vector2(16f, z), cream);
        }

        static void InstituteTopWalls(Transform floor)
        {
            const float x = LabX, z = LabZ;
            OfficeOuter(floor, "Südwand", new Vector2(-x, 18f), new Vector2(x, 18f), Band(5f, 5.2f), Band(13f, 5.2f), Band(21f, 6.4f), Band(29f, 5.2f), Band(37f, 5.2f));
            OfficeOuter(floor, "Ostwand", new Vector2(x, 18f), new Vector2(x, z), Band(1f, 1.2f, 1.1f), Band(6f, 3f, 1.1f));
            OfficeOuter(floor, "Nordwand", new Vector2(x, z), new Vector2(-x, z), Band(2.5f, 2.4f, 1.1f), Band(8f, 2.6f, 1.1f), Band(14f, 2.6f, 1.1f), Band(22f, 6.4f), Band(32f, 6.6f), Band(39.5f, 2.4f, 1.1f));
            OfficeOuter(floor, "Westwand", new Vector2(-x, z), new Vector2(-x, 18f), Band(4f, 3f, 1.1f), Band(9f, 1.2f, 1.1f));

            Inner(floor, "Flurtür West", new Vector2(-7f, 18f), new Vector2(-7f, 20f), peach, DoorAt(1f));
            Inner(floor, "Flurtür Ost", new Vector2(6f, 18f), new Vector2(6f, 20f), peach, DoorAt(1f));
            Inner(floor, "Flur West", new Vector2(-x, 20f), new Vector2(-6f, 20f), peach, ArchAt(4f), DoorAt(8.5f));
            GlassRun(floor, "Leitwarte Süd", new Vector2(-6f, 20f), new Vector2(4f, 20f), DoorAt(5f));
            Inner(floor, "Flur Ost", new Vector2(4f, 20f), new Vector2(x, 20f), peach, DoorAt(6f), ArchAt(13f));
            Inner(floor, "Treppe West", new Vector2(-16f, 20f), new Vector2(-16f, z), cream);
            Inner(floor, "Leitwarte West", new Vector2(-6f, 20f), new Vector2(-6f, z), sage, DoorAt(5f));
            Inner(floor, "Leitwarte Ost", new Vector2(4f, 20f), new Vector2(4f, z), sage, DoorAt(5f));
            Inner(floor, "Treppe Ost", new Vector2(16f, 20f), new Vector2(16f, z), cream);
        }

        // --- Böden, Treppen, Dach --------------------------------------------------------------

        static void InstituteFloors(Transform ground, Transform upper, Transform top)
        {
            const float x = LabX, z = LabZ;
            Slabs(ground, "Halle", -6f, 6f, 0f, 8f, 1f, SurfaceKind.Stein, screed, screedDark);
            Slabs(ground, "Cafeteria", -x, -11f, 0f, 8f, 1f, SurfaceKind.Stein, screed, peach, screedDark);
            Tiles(ground, "Küche", -11f, -6f, 0f, 8f);
            Slabs(ground, "Sicherheit", 6f, 11f, 0f, 8f, 0.5f, SurfaceKind.Teppich, carpetDark, carpet);
            Planks(ground, "Hörsaal", 11f, x, 0f, 8f, false);
            Slabs(ground, "Labor 1", -x, -13.5f, 10f, 18f, 1f, SurfaceKind.Stein, screed, mist);
            Slabs(ground, "Labor 2", -13.5f, -8f, 10f, 18f, 1f, SurfaceKind.Stein, screed, mist);
            Slabs(ground, "Server", 8f, 14f, 10f, 18f, 1f, SurfaceKind.Stein, screedDark, screed);
            Slabs(ground, "Werkstatt", 14f, x, 10f, 18f, 1f, SurfaceKind.Stein, concreteLight, concrete);
            Tiles(ground, "Station 1", -16f, -11f, 20f, z);
            Tiles(ground, "Station 2", -11f, -6f, 20f, z);
            Tiles(ground, "Behandlung", -6f, -1f, 20f, z);
            Planks(ground, "Archiv", 4f, 10f, 20f, z, false);
            Tiles(ground, "Kühlraum", 10f, 16f, 20f, z);
            foreach (var (name, a, b) in new[] { ("West", -x, -16f), ("Mitte", -1f, 4f), ("Ost", 16f, x) }) Slabs(ground, "Treppenhaus " + name, a, b, 20f, z, 1f, SurfaceKind.Stein, screedDark, screed);

            Slabs(upper, "Büro 1", -x, -15f, 0f, 8f, 1f, SurfaceKind.Teppich, carpet, carpetDark);
            Slabs(upper, "Büro 2", -15f, -10f, 0f, 8f, 1f, SurfaceKind.Teppich, carpetWarm, carpet);
            Slabs(upper, "Besprechung", -10f, -4f, 0f, 8f, 1f, SurfaceKind.Teppich, carpetDark, carpet);
            Planks(upper, "Bibliothek", -4f, 4f, 0f, 8f, true);
            Slabs(upper, "Sekretariat", 4f, 10f, 0f, 8f, 1f, SurfaceKind.Teppich, carpetWarm, carpet);
            Planks(upper, "Direktion", 10f, x, 0f, 8f, false);
            Slabs(upper, "Labor 3", -x, -14f, 10f, 18f, 1f, SurfaceKind.Stein, screed, mist);
            Slabs(upper, "Gewächslabor", -14f, -8f, 10f, 18f, 1f, SurfaceKind.Stein, screed, sage);
            Tiles(upper, "Reinraum", 8f, 14f, 10f, 18f);
            Slabs(upper, "Großlabor", 14f, x, 10f, 18f, 1f, SurfaceKind.Stein, screed, mist);
            Planks(upper, "Zimmer 1", -16f, -11f, 20f, z, true);
            Planks(upper, "Zimmer 2", -11f, -6f, 20f, z, true);
            Slabs(upper, "Dienstzimmer", -6f, -1f, 20f, z, 1f, SurfaceKind.Teppich, carpet, carpetWarm);
            Tiles(upper, "Bad", 4f, 8f, 20f, 24.4f);
            Tiles(upper, "Wäschekammer", 4f, 8f, 24.4f, z);
            Planks(upper, "Zimmer 3", 8f, 12f, 20f, z, true);
            Planks(upper, "Zimmer 4", 12f, 16f, 20f, z, true);

            Slabs(top, "Flur", -x, x, 18f, 20f, 1f, SurfaceKind.Stein, screed, screedDark);
            Slabs(top, "Klimalabor", -16f, -6f, 20f, z, 1f, SurfaceKind.Stein, screed, sage);
            Slabs(top, "Leitwarte", -6f, 4f, 20f, z, 1f, SurfaceKind.Teppich, carpetDark, carpet);
            Slabs(top, "Datenarchiv", 4f, 16f, 20f, z, 1f, SurfaceKind.Stein, screedDark, screed);

            // Ringflur auf beiden unteren Etagen
            foreach (var floor in new[] { ground, upper })
            {
                Slabs(floor, "Flur Süd", -x, x, 8f, 10f, 1f, SurfaceKind.Stein, screed, screedDark);
                Slabs(floor, "Flur Nord", -x, x, 18f, 20f, 1f, SurfaceKind.Stein, screed, screedDark);
                Slabs(floor, "Flur West", -8f, -6f, 10f, 18f, 1f, SurfaceKind.Stein, screed, screedDark);
                Slabs(floor, "Flur Ost", 6f, 8f, 10f, 18f, 1f, SurfaceKind.Stein, screed, screedDark);
            }

            // Treppenhäuser: Boden rund um das Loch
            Rect west = Rect.MinMaxRect(-x, 20f, -16f, z), east = Rect.MinMaxRect(16f, 20f, x, z), mid = Rect.MinMaxRect(-1f, 20f, 4f, z);
            void Landing(Transform floor, Rect room, Rect well)
            {
                foreach (var piece in Around(room, well)) Slabs(floor, "Treppenabsatz", piece.xMin, piece.xMax, piece.yMin, piece.yMax, 1f, SurfaceKind.Stein, screedDark, screed);
                foreach (int side in new[] { -1, 1 })
                {
                    Part(floor, "Blende", MeshFactory.Box(new Vector3(0.03f, 0.32f, well.height), 0.006f), oak, new Vector3(side < 0 ? well.xMin : well.xMax, -0.15f, well.center.y));
                    Part(floor, "Blende", MeshFactory.Box(new Vector3(well.width, 0.32f, 0.03f), 0.006f), oak, new Vector3(well.center.x, -0.15f, side < 0 ? well.yMin : well.yMax));
                }
            }
            Landing(upper, west, WestWell);
            Landing(upper, east, EastWell);
            Landing(upper, mid, MiddleWell);
            Landing(top, west, WestTop);
            Landing(top, east, EastTop);

            void Ceiling(Transform floor, IEnumerable<Rect> pieces)
            {
                foreach (var piece in pieces) Part(floor, "Decke", MeshFactory.Box(new Vector3(piece.width, 0.18f, piece.height), 0.002f), linen, new Vector3(piece.center.x, RoomHeight + 0.09f, piece.center.y));
            }
            var wings = Around(Rect.MinMaxRect(-x, 0f, x, 20f), Court).ToList();
            Ceiling(ground, wings.Concat(new[] { Rect.MinMaxRect(-16f, 20f, -1f, z), Rect.MinMaxRect(4f, 20f, 16f, z) }).Concat(Around(west, WestWell)).Concat(Around(east, EastWell)).Concat(Around(mid, MiddleWell)));
            Ceiling(upper, new[] { Rect.MinMaxRect(-x, 18f, x, 20f), Rect.MinMaxRect(-16f, 20f, 16f, z) }.Concat(Around(west, WestTop)).Concat(Around(east, EastTop)));
            // Flachdächer: niedrige Flügel über dem ersten Stock, der Nordflügel eine Etage höher
            foreach (var piece in Around(Rect.MinMaxRect(-x - 0.15f, -0.15f, x + 0.15f, 18f), Court)) Solid(upper, "Decke", new Vector3(piece.width, 0.2f, piece.height), new Vector3(piece.center.x, RoomHeight + 0.1f, piece.center.y), linen, 0.002f);
            Solid(top, "Decke", new Vector3(x * 2f + 0.3f, 0.2f, 10.3f), new Vector3(0f, RoomHeight + 0.1f, 23f), linen, 0.002f);

            // Flügeltreppen: erst nach Norden an der Außenwand hinauf, eine Etage höher daneben zurück nach Süden
            foreach (int side in new[] { -1, 1 })
            {
                var well = side < 0 ? WestWell : EastWell;
                Stairs(ground, side * 20.17f, well.yMin, 1.34f, side > 0, side < 0);
                float edge = side < 0 ? well.xMax + 0.05f : well.xMin - 0.05f;
                Railing(upper, new Vector2(edge, well.yMax), new Vector2(edge, well.yMin - 0.05f));
                Railing(upper, new Vector2(edge, well.yMin - 0.05f), new Vector2(side * (x - OuterWall * 0.5f), well.yMin - 0.05f));

                var back = side < 0 ? WestTop : EastTop;
                var turned = Empty(upper, "Kehrtreppe", new Vector3(side * 16.84f, 0f, back.yMax));
                turned.localEulerAngles = new Vector3(0f, 180f, 0f);
                Stairs(turned, 0f, 0f, 1.5f, side > 0, side < 0);
                edge = side < 0 ? back.xMin - 0.05f : back.xMax + 0.05f;
                Railing(top, new Vector2(edge, back.yMin), new Vector2(edge, back.yMax + 0.05f));
                Railing(top, new Vector2(edge, back.yMax + 0.05f), new Vector2(side * (16f + InnerWall * 0.5f), back.yMax + 0.05f));
            }
            Stairs(ground, MiddleWell.center.x, MiddleWell.yMin, 1.6f, true, true);
            Railing(upper, new Vector2(MiddleWell.xMin - 0.05f, MiddleWell.yMax), new Vector2(MiddleWell.xMin - 0.05f, MiddleWell.yMin - 0.05f));
            Railing(upper, new Vector2(MiddleWell.xMin - 0.05f, MiddleWell.yMin - 0.05f), new Vector2(MiddleWell.xMax + 0.05f, MiddleWell.yMin - 0.05f));
            Railing(upper, new Vector2(MiddleWell.xMax + 0.05f, MiddleWell.yMin - 0.05f), new Vector2(MiddleWell.xMax + 0.05f, MiddleWell.yMax));
        }

        static readonly Dictionary<char, string> Dots = new Dictionary<char, string>
        {
            ['I'] = "1 1 1 1 1", ['N'] = "1001 1101 1011 1001 1001", ['S'] = "111 100 111 001 111", ['T'] = "111 010 010 010 010", ['U'] = "101 101 101 101 111",
        };

        static void InstituteShell(Transform shell)
        {
            const float x = LabX, z = LabZ, thick = OuterWall + 0.1f, low = Storey + RoomHeight + 0.2f, high = TopFloor + RoomHeight + 0.2f;
            void Bar(Vector3 size, Vector3 at) => Solid(shell, "Band", size, at, anthracite, 0.015f);
            void Ring(Rect area, float y, float height)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Bar(new Vector3(area.width + thick, height, thick), new Vector3(area.center.x, y, side < 0 ? area.yMin : area.yMax));
                    Bar(new Vector3(thick, height, area.height + thick), new Vector3(side < 0 ? area.xMin : area.xMax, y, area.center.y));
                }
            }
            var whole = Rect.MinMaxRect(-x, 0f, x, z);
            Ring(whole, RoomHeight + 0.14f, 0.3f);
            Ring(Court, RoomHeight + 0.14f, 0.3f);
            // Attika der niedrigen Flügel, sie stößt an den Nordflügel
            Bar(new Vector3(x * 2f + thick, 0.5f, thick), new Vector3(0f, low + 0.2f, 0f));
            foreach (int side in new[] { -1, 1 }) Bar(new Vector3(thick, 0.5f, 18f), new Vector3(side * x, low + 0.2f, 9f));
            foreach (int side in new[] { -1, 1 }) Bar(new Vector3(thick, 0.5f, 8f), new Vector3(side * 6f, low + 0.2f, 14f));
            Bar(new Vector3(12f + thick, 0.5f, thick), new Vector3(0f, low + 0.2f, 10f));
            foreach (int side in new[] { -1, 1 }) Bar(new Vector3(thick, 0.3f, 10f), new Vector3(side * x, Storey + RoomHeight + 0.14f, 23f));
            Bar(new Vector3(x * 2f + thick, 0.3f, thick), new Vector3(0f, Storey + RoomHeight + 0.14f, z));
            Bar(new Vector3(12f, 0.3f, thick), new Vector3(0f, Storey + RoomHeight + 0.14f, 18f));
            Ring(Rect.MinMaxRect(-x, 18f, x, z), high + 0.2f, 0.5f);

            foreach (var piece in Around(Rect.MinMaxRect(-x + 0.2f, 0.2f, x - 0.2f, 17.8f), Rect.MinMaxRect(-6.2f, 9.8f, 6.2f, 17.8f))) Part(shell, "Kies", MeshFactory.Box(new Vector3(piece.width, 0.04f, piece.height), 0.004f), stone, new Vector3(piece.center.x, low + 0.02f, piece.center.y));
            Part(shell, "Kies", MeshFactory.Box(new Vector3(x * 2f - 0.4f, 0.04f, 9.6f), 0.004f), stone, new Vector3(0f, high + 0.02f, 23f));

            // Technik auf den Dächern
            void Vent(float ax, float az, float roof, float size)
            {
                Part(shell, "Lüftung", MeshFactory.Box(new Vector3(size * 1.3f, size * 0.75f, size), 0.04f), linen, new Vector3(ax, roof + size * 0.4f, az));
                Part(shell, "Lüfterrad", MeshFactory.Cylinder(12, size * 0.36f, size * 0.36f, 0.06f), anthracite, new Vector3(ax, roof + size * 0.79f, az));
                for (int i = 0; i < 5; i++) Part(shell, "Schlitz", MeshFactory.Box(new Vector3(size * 1.1f, 0.025f, 0.02f), 0.004f), anthracite, new Vector3(ax, roof + size * (0.2f + i * 0.1f), az - size * 0.505f));
            }
            Vent(-17.5f, 13f, low, 1.5f);
            Vent(-14.6f, 14f, low, 1.2f);
            Vent(16.5f, 13.4f, low, 1.6f);
            Vent(8f, 4.4f, low, 1.2f);
            Vent(-9f, 23.6f, high, 1.7f);
            Vent(10f, 24.4f, high, 1.4f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 7; i++)
                {
                    var panel = Empty(shell, "Solarfeld", new Vector3(-17.5f + i * 1.45f, low + 0.35f, 2.2f + row * 2.1f));
                    panel.localEulerAngles = new Vector3(-24f, 0f, 0f);
                    Part(panel, "Rahmen", MeshFactory.Box(new Vector3(1.38f, 0.04f, 0.95f), 0.01f), gunLight, Vector3.zero);
                    Part(panel, "Zellen", MeshFactory.Box(new Vector3(1.3f, 0.01f, 0.87f), 0.003f), navy, new Vector3(0f, 0.022f, 0f));
                }
            // Funkmast und Schüssel auf dem Nordflügel
            Part(shell, "Mast", MeshFactory.Cylinder(8, 0.06f, 0.03f, 5f), gunLight, new Vector3(17f, high + 2.5f, 25.6f));
            for (int i = 0; i < 4; i++) Part(shell, "Sprosse", MeshFactory.Box(new Vector3(0.9f - i * 0.16f, 0.03f, 0.03f), 0.006f), gunLight, new Vector3(17f, high + 2.6f + i * 0.6f, 25.6f));
            var dish = Empty(shell, "Schüssel", new Vector3(13.6f, high + 1.1f, 21.4f));
            dish.localEulerAngles = new Vector3(-48f, 200f, 0f);
            Part(dish, "Schirm", MeshFactory.Cylinder(16, 0.25f, 0.95f, 0.34f), linen, Vector3.zero, new Vector3(90f, 0f, 0f));
            Part(dish, "Empfänger", MeshFactory.Cylinder(8, 0.05f, 0.05f, 0.7f), gunLight, Vector3.forward * 0.5f, new Vector3(90f, 0f, 0f));
            Part(shell, "Ständer", MeshFactory.Cylinder(8, 0.1f, 0.07f, 1f), anthracite, new Vector3(13.6f, high + 0.5f, 21.4f));

            // Sonnenschutz über den großen Fenstern im Süden
            foreach (var (at, width) in new[] { (-18f, 4f), (-12.5f, 3.6f), (7f, 4f) })
                for (int i = 0; i < 4; i++) Part(shell, "Sonnenschutz", MeshFactory.Box(new Vector3(width, 0.03f, 0.09f), 0.008f), oak, new Vector3(at, Storey + 2.56f, -0.28f - i * 0.15f), new Vector3(24f, 0f, 0f));

            // Schriftzug über dem Eingang
            var board = Empty(shell, "Schriftzug", new Vector3(0f, 3.12f, -2.02f));
            Part(board, "Tafel", MeshFactory.Box(new Vector3(4.3f, 0.74f, 0.05f), 0.012f), anthracite, new Vector3(0f, 0f, 0.05f));
            foreach (int side in new[] { -1, 1 }) Part(board, "Halter", MeshFactory.Box(new Vector3(0.06f, 0.16f, 0.06f), 0.01f), anthracite, new Vector3(side * 1.7f, -0.42f, 0.05f));
            var glow = Palette.Glow("Leuchtschrift", Palette.Hex("FFC25A"), 1.7f);
            const float dot = 0.105f;
            const string word = "INSTITUT";
            float pen = -(word.Sum(c => Dots[c].IndexOf(' ') + 1.1f) - 1.1f) * dot * 0.5f;
            foreach (char letter in word)
            {
                var rows = Dots[letter].Split(' ');
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < rows[r].Length; c++)
                        if (rows[r][c] == '1') Part(board, "Klotz", MeshFactory.Box(new Vector3(dot, dot, 0.05f), 0.008f), glow, new Vector3(pen + (c + 0.5f) * dot, (2 - r) * dot, 0f));
                pen += (rows[0].Length + 1.1f) * dot;
            }
        }

        // --- Außenanlage ---------------------------------------------------------------------

        static void InstituteGarden(Transform garden)
        {
            Grounds(garden, 29f, -19f, 37f, new Rect(-23f, -12f, 46f, 43f));
            var random = new System.Random(31);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            void Paving(float x0, float x1, float z0, float z1)
            {
                int columns = Mathf.RoundToInt((x1 - x0) / 1f), rows = Mathf.RoundToInt((z1 - z0) / 1f);
                float dx = (x1 - x0) / columns, dz = (z1 - z0) / rows;
                for (int c = 0; c < columns; c++)
                    for (int r = 0; r < rows; r++)
                        Part(garden, "Gehwegplatte", RawBox(new Vector3(dx - 0.02f, 0.06f, dz - 0.02f)), random.Next(4) == 0 ? screedDark : stone, new Vector3(x0 + (c + 0.5f) * dx, -0.045f + Next(0f, 0.006f), z0 + (r + 0.5f) * dz));
            }
            Paving(-4f, 4f, -8f, -0.15f);
            Paving(-1.6f, 1.6f, -18.6f, -8f);
            // Weg rund ums Haus zu den Seiteneingängen
            foreach (int side in new[] { -1, 1 })
            {
                Paving(side < 0 ? -24f : 4f, side < 0 ? -4f : 24f, -3.6f, -2f);
                Paving(side < 0 ? -24f : 22.4f, side < 0 ? -22.4f : 24f, -2f, 30.4f);
                Paving(side < 0 ? -22.4f : 21.15f, side < 0 ? -21.15f : 22.4f, 8.2f, 9.8f);
            }
            Paving(-22.4f, 22.4f, 28.9f, 30.4f);

            Canopy(garden, new Vector3(0f, 0f, -0.15f), 0f, 5f, 2f);
            Canopy(garden, new Vector3(LabX + 0.15f, 0f, 9f), -90f, 1.9f, 1.1f);
            Canopy(garden, new Vector3(LabX + 0.15f, 0f, 12f), -90f, 1.9f, 1.1f);
            Canopy(garden, new Vector3(-LabX - 0.15f, 0f, 9f), 90f, 1.9f, 1.1f);
            foreach (float at in new[] { -17.6f, 17.6f }) Canopy(garden, new Vector3(at, 0f, LabZ + 0.15f), 180f, 1.9f, 1.1f);

            // Parkplatz im Osten, Einsatzwagen im Westen
            Part(garden, "Asphalt", MeshFactory.Box(new Vector3(19f, 0.05f, 8f), 0.01f), asphalt, new Vector3(17f, -0.045f, -10f));
            for (int i = 0; i < 8; i++) Part(garden, "Markierung", MeshFactory.Box(new Vector3(0.09f, 0.008f, 4.4f), 0.002f), linen, new Vector3(8f + i * 2.6f, -0.018f, -8.6f));
            foreach (var (at, turn, paint) in new[] { (9.3f, 2f, teal), (14.5f, 180f, coral), (17.1f, -1f, linen), (22.3f, 181f, amber) }) Car(garden, new Vector3(at, 0f, -8.6f), turn, paint);
            Van(garden, new Vector3(-8.4f, 0f, -13.2f), 74f);
            Van(garden, new Vector3(-15f, 0f, -12f), 100f);

            foreach (int side in new[] { -1, 1 })
            {
                Planter(garden, side * 5.4f, -1.2f, 0f, 1.7f);
                Planter(garden, side * 4.6f, -5.6f, 90f, 1.7f);
                Lantern(garden, new Vector3(side * 4.4f, 0f, -8.4f));
                Lantern(garden, new Vector3(side * 24.6f, 0f, 9f));
                var flag = Empty(garden, "Fahne", new Vector3(side * 7.4f, 0f, -5.2f));
                Part(flag, "Mast", MeshFactory.Cylinder(8, 0.045f, 0.03f, 7.4f), linen, Vector3.up * 3.7f);
                Part(flag, "Tuch", MeshFactory.Box(new Vector3(0.95f, 2.3f, 0.02f), 0.006f), side < 0 ? leaf : teal, new Vector3(0.52f, 6.1f, 0f), new Vector3(0f, 18f, 0f));
            }
            for (int i = 0; i < 4; i++) Bicycle(garden, new Vector3(-9.6f - i * 0.75f, 0f, -1.2f), 6f - i * 4f, new[] { teal, coral, navy, amber }[i]);
            foreach (float at in new[] { -18f, -15f, 11f, 14f, 18f })
                for (int i = 0; i < 6; i++)
                    Part(garden, "Busch", MeshFactory.Ball(0.42f), i % 3 == 0 ? leaf : hedge, new Vector3(at + Next(-1.2f, 1.2f), Next(0.05f, 0.25f), -0.8f + Next(-0.15f, 0.2f)), new Vector3(0f, Next(0f, 360f), 0f)).transform.localScale = Vector3.one * Next(0.6f, 1f);

            // Laderampe an der Werkstatt
            Stack(garden, 25.4f, 15.4f, 12f, 71, 0, 0);
            Stack(garden, 26.6f, 13.6f, -8f, 72, 3);
            EmptyPallets(garden, 25.6f, 11.8f, 4f, 5);

            foreach (var (at, size, round) in new[] { (new Vector3(-26f, -0.1f, 4f), 1.4f, true), (new Vector3(-26.4f, -0.1f, 21f), 1.5f, false), (new Vector3(26.4f, -0.1f, 26f), 1.4f, true), (new Vector3(-25.6f, -0.1f, -5f), 1.2f, true), (new Vector3(9f, -0.1f, 33.4f), 1.4f, false), (new Vector3(-9f, -0.1f, 33.8f), 1.3f, true) })
                Tree(garden, at, size, at.x * 17f, round);
        }

        static void FurnishCourt(Transform court)
        {
            Slabs(court, "Innenhof", Court.xMin, Court.xMax, Court.yMin, Court.yMax, 1f, SurfaceKind.Stein, stone, stone, screedDark);
            var bed = Empty(court, "Baumbeet", new Vector3(0f, 0f, 14f));
            Solid(bed, "Einfassung", new Vector3(2.4f, 0.5f, 2.4f), new Vector3(0f, 0.25f, 0f), anthracite, 0.03f).AddComponent<Surface>().kind = SurfaceKind.Holz;
            Part(bed, "Sitzkante", MeshFactory.Box(new Vector3(2.6f, 0.06f, 2.6f), 0.015f), oak, Vector3.up * 0.51f);
            Part(bed, "Erde", MeshFactory.Box(new Vector3(2f, 0.05f, 2f), 0.01f), darkWood, Vector3.up * 0.53f);
            Tree(court, new Vector3(0f, 0.4f, 14f), 1.15f, 30f, true);
            foreach (int side in new[] { -1, 1 })
            {
                Planter(court, side * 3.6f, 12f, 0f, 1.7f);
                Planter(court, side * 3.6f, 16f, 0f, 1.7f);
                Lantern(court, new Vector3(side * 1.9f, 0f, 12.2f));
            }
            Bench(court, -4.9f, 14f, East);
            foreach (float at in new[] { -2.6f, 2.6f }) Beanbag(court, at, 13.6f, at < 0f ? feltWarm : felt);
        }
    }
}
