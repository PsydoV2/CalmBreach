using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Baut das Wohnhaus: acht Räume auf einer Ebene, 16 x 14 Meter, Vordertür im Süden, Hintertür im Osten.
    /// Süden ist -Z. Außenwände halten Kugeln auf, Innenwände sind Trockenbau. Möbel stehen in FurnitureBuilder.cs.
    /// </summary>
    public static partial class RangeBuilder
    {
        public const string HousePath = "Assets/_Game/Scenes/Haus.unity";
        const float RoomHeight = 2.7f;
        const float OuterWall = 0.3f;
        const float InnerWall = 0.12f;
        const float HouseWidth = 16f, HouseDepth = 14f;
        /// <summary>Höhe von Fußboden zu Fußboden bei mehreren Etagen.</summary>
        const float Storey = 3f;

        static Material sage, peach, mist, tile, tileDark, roofTile, facade, windowGlass, linen, hedge, stone, plankLight, plankDark, roofTileDark;

        enum GapKind { Tür, Durchgang, Fenster }

        readonly struct Gap
        {
            public readonly GapKind Kind;
            public readonly float At, Width, Bottom, Top;
            public readonly bool Bare;

            public Gap(GapKind kind, float at, bool bare = false)
            {
                Bare = bare;
                Kind = kind;
                At = at;
                Width = kind == GapKind.Tür ? 1.18f : kind == GapKind.Durchgang ? 1.7f : 1.5f;
                Bottom = kind == GapKind.Fenster ? 0.95f : 0f;
                Top = kind == GapKind.Tür ? 2.18f : kind == GapKind.Durchgang ? 2.3f : 2.25f;
            }
        }

        static Gap DoorAt(float at) => new Gap(GapKind.Tür, at);
        static Gap ArchAt(float at) => new Gap(GapKind.Durchgang, at);
        /// <summary>bare = ohne Vorhänge, für schmale Räume.</summary>
        static Gap WindowAt(float at, bool bare = false) => new Gap(GapKind.Fenster, at, bare);

        /// <summary>Alle Einsatzorte. Die Prefabs müssen vor dem ersten Szenenwechsel entstehen.</summary>
        static void BuildMissions()
        {
            sage = Palette.Lit("Tapete Salbei", Palette.Hex("B4BE9C"), 0.03f);
            peach = Palette.Lit("Tapete Pfirsich", Palette.Hex("E3B48F"), 0.03f);
            mist = Palette.Lit("Tapete Nebel", Palette.Hex("A6BCC0"), 0.03f);
            tile = Palette.Lit("Fliese hell", Palette.Hex("E8E1D0"), 0.45f);
            tileDark = Palette.Lit("Fliese dunkel", Palette.Hex("8FA9A8"), 0.45f);
            roofTile = Palette.Lit("Dachziegel", Palette.Hex("A9543A"), 0.05f);
            roofTileDark = Palette.Lit("Dachziegel dunkel", Palette.Hex("94452F"), 0.05f);
            plankLight = Palette.Lit("Diele hell", Palette.Wood * 1.12f, 0.2f);
            plankDark = Palette.Lit("Diele dunkel", Palette.Wood * 0.86f, 0.2f);
            facade = Palette.Lit("Fassade", Palette.Hex("EAD9B8"), 0.03f);
            linen = Palette.Lit("Leinen", Palette.Hex("EFE6D4"), 0.02f);
            hedge = Palette.Lit("Hecke", Palette.Hex("5F7F45"), 0f);
            stone = Palette.Lit("Wegplatte", Palette.Hex("B3A58F"), 0.05f);
            windowGlass = Palette.Glass("Fensterglas", Palette.Hex("CFE6E8"), 0.16f);

            BuildEnemyPrefab("Gegner Gewehr", true);
            BuildEnemyPrefab("Gegner Pistole", false);
            BuildEnemyPrefab("Gegner Gepanzert", true, true);
            BuildTargetPersonPrefab();
            BuildEnemyPrefab("Gegner Schild", false, true, role: Role.Schildträger);
            BuildEnemyPrefab("Gegner Scharfschütze", true, role: Role.Scharfschütze);
            BuildDoorTrap();
            BuildHostagePrefab("Geisel Petrol", Palette.Lit("Hemd Petrol", Palette.Hex("4FA39A"), 0.05f), Palette.Lit("Hemd Petrol dunkel", Palette.Hex("3C7F78"), 0.05f), navy, leather);
            BuildHostagePrefab("Geisel Weiß", linen, tileDark, teal, Palette.Lit("Haar hell", Palette.Hex("C79A55"), 0.1f));
            BuildHostagePrefab("Geisel Senf", Palette.Lit("Hemd Senf", Palette.Hex("D8A740"), 0.05f), Palette.Lit("Hemd Senf dunkel", Palette.Hex("A97F2C"), 0.05f), navy, black);
            BuildHostagePrefab("Geisel Flieder", Palette.Lit("Hemd Flieder", Palette.Hex("A79AC4"), 0.05f), Palette.Lit("Hemd Flieder dunkel", Palette.Hex("7F739C"), 0.05f), leather, Palette.Lit("Haar grau", Palette.Hex("B9B4AC"), 0.1f));
            WarehouseMaterials();
            BuildHostagePrefab("Geisel Warnweste", amber, Palette.Lit("Hemd Senf dunkel", Palette.Hex("A97F2C"), 0.05f), navy, leather);
            BuildHostagePrefab("Geisel Blaumann", Palette.Lit("Blaumann", Palette.Hex("4E6E96"), 0.05f), Palette.Lit("Blaumann dunkel", Palette.Hex("3B5475"), 0.05f), Palette.Lit("Blaumann dunkel", Palette.Hex("3B5475"), 0.05f), black);

            BuildHouse();
            BuildHotel();
            BuildOffice();
            BuildWarehouse();
            BuildInstitute();
            BuildTutorial();
        }

        static void BuildHouse()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lights = BuildMood("Stimmung Haus");

            var house = Empty(null, "Haus");
            BuildWalls(house);
            BuildFloors(house);
            BuildRoof(house, HouseWidth, HouseDepth, RoomHeight + 0.2f);
            var garden = Empty(null, "Garten");
            BuildGarden(garden);
            var furniture = Empty(null, "Einrichtung");
            Furnish(furniture, lights);

            var inside = new Bounds(new Vector3(0f, RoomHeight * 0.5f, HouseDepth * 0.5f), new Vector3(HouseWidth, RoomHeight, HouseDepth));
            BuildNavigation("Wegenetz", inside, house, furniture);
            BuildFuseBox(new Vector3(HouseWidth * 0.5f + 2f, 1.35f, 4.05f), Vector3.left);

            var posts = Empty(null, "Posten");
            var enemies = PlaceEnemies(posts, Prefab<Enemy>("Gegner Gewehr"), Prefab<Enemy>("Gegner Pistole"));
            var hostages = new[] { PlaceHostage(Prefab<Hostage>("Geisel Petrol"), -4.7f, 13.2f, 180f), PlaceHostage(Prefab<Hostage>("Geisel Weiß"), 7f, 12.7f, 215f) };

            FinishMission("Einsatz Wohnhaus", 8, 1, new Vector3(0f, 0.05f, -7.4f), inside, enemies, hostages, new Transform[0], BuildSky(lights, inside, Rect.MinMaxRect(-13f, -10.5f, 13f, 19f)),
                new StartPoint("Seitentür", new Vector3(11.4f, 0.05f, 16.6f), 205f), new StartPoint("Garten", new Vector3(-11.2f, 0.05f, 16.6f), 150f));
            Flicker.Settle(house, garden, furniture);
            foreach (var root in new[] { house, garden, furniture }) MeshMerger.Merge(root.gameObject, "Haus " + root.name);
            Photograph("Wohnhaus", new Vector3(8.8f, 2.6f, -9.4f), new Vector3(-0.6f, 2.1f, 0f), 58f);
            GraphicsBuilder.Finish(lights, inside);
            EditorSceneManager.SaveScene(scene, HousePath);
        }

        // --- Einsätze ----------------------------------------------------------

        static readonly string[] Pictures = { "Wohnhaus", "Hotel", "Buero", "Lagerhalle", "Institut" };

        static IEnumerable<(Daytime time, Weather weather)> Skies =>
            from time in (Daytime[])System.Enum.GetValues(typeof(Daytime)) from weather in (Weather[])System.Enum.GetValues(typeof(Weather)) select (time, weather);

        static string PicturePath(string picture) => $"Assets/_Game/UI/Einsätze/{picture}.jpg";

        /// <summary>Beim allerersten Aufbau gibt es noch kein Foto, dann hält ein leeres Bild den Platz.</summary>
        static Texture2D PictureAsset(string picture)
        {
            string path = PicturePath(picture);
            if (!System.IO.File.Exists(path))
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                System.IO.File.WriteAllBytes(path, new Texture2D(16, 9).EncodeToJPG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static MissionInfo[] MissionAssets() => new[]
        {
            Describe("Einsatz Wohnhaus", "Wohnhaus am Waldrand", Game.HouseScene, "Wohnhaus", "Acht Räume auf einer Ebene, dazwischen dünne Wände und viele Türen. Die beiden Bewohner werden im Schlafzimmer und im Büro festgehalten."),
            Describe("Einsatz Hotel", "Hotel Abendrot", Game.HotelScene, "Hotel", "Zwei Etagen, lange Flure, zwei Treppenhäuser. Wo die Gäste festgehalten werden, weiß niemand, und einige Bewacher tragen Schutzwesten."),
            Describe("Einsatz Büro", "Kontor Lindenhof", Game.OfficeScene, "Buero", "Zwei Etagen voller Glaswände: Man sieht weit und wird weit gesehen. Ein Schuss, und aus der Wand wird ein Weg. Irgendwo zwischen den Schreibtischen liegen die Beweise, der Chef sitzt oben."),
            Describe("Einsatz Lagerhalle", "Lagerhalle am Hafen", Game.WarehouseScene, "Lagerhalle", "Eine weite Halle mit Hochregalen, Rampe und Laufsteg. Zwei Arbeiter werden festgehalten, und irgendwo tickt eine Bombe. Von Kiste zu Kiste kommst du ungesehen voran."),
            Describe("Einsatz Institut", "Institut am Nordhang", Game.InstituteScene, "Institut", "Drei Etagen, 45 Räume und ein gläserner Innenhof, durch den man von Flügel zu Flügel sieht. Fünf Geiseln, Beweise, ein Anführer und eine Bombe. Viele Bewacher tragen Gasmasken. Der Stromkasten hängt an der Westseite.")
        };

        static MissionInfo Describe(string asset, string title, string scene, string picture, string briefing)
        {
            var info = Asset<MissionInfo>(asset, null);
            info.displayName = title;
            info.scene = scene;
            info.briefing = briefing;
            info.picture = PictureAsset(picture);
            info.pictures = Skies.Select(s => PictureAsset($"{picture} {s.time} {s.weather}")).ToArray();
            EditorUtility.SetDirty(info);
            return info;
        }

        /// <summary>Setzt Spieler, Dienste und Einsatzablauf in die fertige Karte und trägt die Zahlen für die Auswahl ein.</summary>
        static void FinishMission(string asset, int rooms, int floors, Vector3 start, Bounds inside, Enemy[] enemies, Hostage[] hostages, Transform[] spots, Sky sky, params StartPoint[] others)
        {
            var info = AssetDatabase.LoadAssetAtPath<MissionInfo>($"{Data}/{asset}.asset");
            info.rooms = rooms;
            info.floors = floors;
            info.enemies = enemies.Length;
            info.hostages = hostages.Length;
            EditorUtility.SetDirty(info);

            var player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Spieler.prefab"))).GetComponent<PlayerController>();
            player.transform.position = start;
            player.targetGroups = new TargetGroup[0];
            info.starts = others.Prepend(new StartPoint("Am Fahrzeug", start, 0f)).ToArray();
            OpenGrounds(info.starts, inside);

            var game = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GamePrefab))).GetComponent<Game>();
            game.look = player.look;
            game.hud.player = player;
            game.sound.room = BuildHouseTone(inside);
            var mission = game.gameObject.AddComponent<Mission>();
            mission.info = info;
            mission.trap = Prefab<DoorTrap>("Sprengfalle");
            mission.enemies = enemies;
            Dress(asset, enemies);
            mission.hostages = hostages;
            mission.hostageSpots = spots;
            mission.player = player;
            mission.health = player.health;
            mission.sky = sky;
            mission.insertion = BuildInsertion(asset, inside);
            game.mission = mission;
            if (others.Length > 0) DrawPlans(info, asset, inside, floors);
            EditorUtility.SetDirty(info);
            foreach (var changed in new Object[] { player, game, game.hud, game.sound }) PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            Debug.Log($"{info.displayName} gebaut: {enemies.Length} Gegner, {hostages.Length} Geiseln");
        }

        /// <summary>Foto des Einsatzorts für Tafel und Auswahl.</summary>
        static void Photograph(string picture, Vector3 from, Vector3 to, float view)
        {
            const int width = 1280, height = 720;
            // Der Szenenwechsel hat die Vorgaben der Bildeffekte verworfen, ohne sie bricht das Rendern ab.
            if (VolumeManager.instance.isInitialized) VolumeManager.instance.Deinitialize();
            VolumeManager.instance.Initialize(GraphicsSettings.GetRenderPipelineSettings<URPDefaultVolumeProfileSettings>().volumeProfile, ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).volumeProfile);
            var player = Object.FindAnyObjectByType<PlayerController>().gameObject;
            player.SetActive(false);
            var heli = Object.FindAnyObjectByType<Insertion>().heli.gameObject;
            heli.SetActive(false);
            var camera = new GameObject("Fotokamera").AddComponent<Camera>();
            camera.transform.position = from;
            camera.transform.LookAt(to);
            camera.fieldOfView = view;
            camera.farClipPlane = 150f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var sky = Object.FindAnyObjectByType<Sky>();
            void Take(string name)
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                RenderTexture.active = null;
                PictureAsset(name);
                System.IO.File.WriteAllBytes(PicturePath(name), image.EncodeToJPG(88));
                AssetDatabase.ImportAsset(PicturePath(name));
            }
            foreach (var (time, weather) in Skies)
            {
                sky.Apply(time, weather);
                foreach (var system in sky.rain)
                    if (weather == Weather.Regen) system.Simulate(1.5f, true, true);
                Take($"{picture} {time} {weather}");
                if (time == Daytime.Abend && weather == Weather.Klar) Take(picture);
            }
            sky.Undo();
            foreach (var trash in new Object[] { camera.gameObject, image, target }) Object.DestroyImmediate(trash);
            player.SetActive(true);
            heli.SetActive(true);
        }

        /// <summary>Tageszeit und Wetter. Der Regen fällt in vier Streifen rund ums Haus, nie hinein.</summary>
        static Sky BuildSky(Transform lights, Bounds inside, Rect ground)
        {
            var sky = lights.gameObject.AddComponent<Sky>();
            lights.gameObject.AddComponent<Ambience>().sky = sky;
            sky.sun = lights.Find("Sonne").GetComponent<Light>();
            sky.mood = lights.Find("Stimmung").GetComponent<Volume>();
            sky.inside = inside;
            sky.glowing = new[] { Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), Palette.Glow("Lampenschirm", Palette.Hex("FFD59A"), 1.15f), Palette.Glow("Leuchtschrift", Palette.Hex("FFC25A"), 1.7f), Palette.Glow("Bildschirm", Palette.Hex("9FD3C7"), 0.9f), windowGlass, Palette.Glass("Visierglas", Palette.Hex("6FC7C0"), 0.07f) };
            var off = Palette.Lit("Lampe aus", Palette.Hex("CDB893"), 0.1f);
            sky.dimmed = new[] { off, off, off, black, Palette.Glass("Fensterglas Nacht", Palette.Hex("31435E"), 0.2f), Palette.Glass("Visierglas Nacht", Palette.Hex("14302E"), 0.07f) };
            sky.emergency = Palette.Glow("Notlicht", Palette.Hex("FFC98A"), 1.7f);
            sky.emergencyShape = MeshFactory.Box(new Vector3(0.24f, 0.05f, 0.09f), 0.015f);
            const string path = "Assets/_Game/Art/Materials/Himmel.mat";
            sky.dome = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky.dome == null)
            {
                sky.dome = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Himmel.shader"));
                AssetDatabase.CreateAsset(sky.dome, path);
            }

            const float eaves = 1.35f;
            var dry = Rect.MinMaxRect(inside.min.x - eaves, inside.min.z - eaves, inside.max.x + eaves, inside.max.z + eaves);
            var root = Empty(null, "Regen");
            var drops = Palette.Particle("Regen", false);
            sky.rain = Around(ground, dry).SelectMany(area => new[] { Rain(root, area, drops), Splashes(root, area, drops) }).ToArray();
            return sky;
        }

        static ParticleSystem Rain(Transform parent, Rect area, Material material)
        {
            const float height = 9f, speed = 13f;
            var system = Precipitation(parent, "Tropfen", area, height, material, 9f, out var visual);
            system.transform.localEulerAngles = new Vector3(86f, 0f, 0f);
            var main = system.main;
            main.startLifetime = height / speed;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.95f, speed * 1.02f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.008f);
            visual.renderMode = ParticleSystemRenderMode.Stretch;
            visual.velocityScale = 0.028f;
            visual.lengthScale = 1f;
            return system;
        }

        static ParticleSystem Splashes(Transform parent, Rect area, Material material)
        {
            var system = Precipitation(parent, "Spritzer", area, 0.02f, material, 2.6f, out var visual);
            system.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            var main = system.main;
            main.startLifetime = 0.26f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f)));
            visual.renderMode = ParticleSystemRenderMode.Mesh;
            visual.mesh = MeshFactory.Ring(8, 0.05f, 0.042f, 0.002f);
            visual.alignment = ParticleSystemRenderSpace.Local;
            return system;
        }

        static ParticleSystem Precipitation(Transform parent, string name, Rect area, float height, Material material, float density, out ParticleSystemRenderer visual)
        {
            var system = Empty(parent, name, new Vector3(area.center.x, height, area.center.y)).gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 6000;
            var emission = system.emission;
            emission.rateOverTime = area.width * area.height * density;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.width, area.height, 0.01f);
            visual = system.GetComponent<ParticleSystemRenderer>();
            visual.sharedMaterial = material;
            visual.shadowCastingMode = ShadowCastingMode.Off;
            visual.receiveShadows = false;
            return system;
        }

        /// <summary>Beim Szenenwechsel entlädt Unity Prefabs, deshalb wird erst danach geladen.</summary>
        static T Prefab<T>(string name) where T : Component => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{name}.prefab").GetComponent<T>();

        // --- Wände -------------------------------------------------------------

        static void BuildWalls(Transform house)
        {
            float x = HouseWidth * 0.5f, z = HouseDepth;
            // Gegen den Uhrzeigersinn: Innen liegt immer bei +Z der Wand.
            Outer(house, "Südwand", new Vector2(-x, 0f), new Vector2(x, 0f), WindowAt(3.2f), DoorAt(8f), WindowAt(13.4f));
            Outer(house, "Ostwand", new Vector2(x, 0f), new Vector2(x, z), WindowAt(2.2f), WindowAt(5.8f), DoorAt(8.5f), WindowAt(11.7f));
            Outer(house, "Nordwand", new Vector2(x, z), new Vector2(-x, z), WindowAt(3.5f), WindowAt(8.7f), WindowAt(13.2f));
            Outer(house, "Westwand", new Vector2(-x, z), new Vector2(-x, 0f), WindowAt(2.3f), WindowAt(5.5f, true), WindowAt(8.6f), WindowAt(11.8f));

            Inner(house, "Diele West", new Vector2(-1.6f, 0f), new Vector2(-1.6f, 7.6f), sage, DoorAt(2.4f));
            Inner(house, "Diele Ost", new Vector2(1.6f, 0f), new Vector2(1.6f, 7.6f), peach, DoorAt(1.9f), DoorAt(6f));
            Inner(house, "Küche Nord", new Vector2(1.6f, 4f), new Vector2(x, 4f), peach, ArchAt(3.9f));
            Inner(house, "Flur Süd", new Vector2(-x, 7.6f), new Vector2(x, 7.6f), cream, DoorAt(2.4f), DoorAt(8f));
            Inner(house, "Flur Nord", new Vector2(-x, 9.4f), new Vector2(x, 9.4f), cream, DoorAt(2.8f), DoorAt(7.3f), DoorAt(12.6f));
            Inner(house, "Bad West", new Vector2(-2.4f, 9.4f), new Vector2(-2.4f, z), mist);
            Inner(house, "Bad Ost", new Vector2(1f, 9.4f), new Vector2(1f, z), mist);
        }

        static Transform WallRoot(Transform parent, string name, Vector2 from, Vector2 to, out float length)
        {
            var along = new Vector3(to.x - from.x, 0f, to.y - from.y);
            length = along.magnitude;
            var root = Empty(parent, name, new Vector3(from.x, 0f, from.y));
            root.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up);
            return root;
        }

        /// <summary>Zerlegt eine Wand in volle Abschnitte und die Stücke über und unter Öffnungen.</summary>
        static void Split(float start, float end, Gap[] gaps, System.Action<float, float, float, float> piece)
        {
            float at = start;
            foreach (var gap in gaps.OrderBy(g => g.At))
            {
                float left = gap.At - gap.Width * 0.5f, right = gap.At + gap.Width * 0.5f;
                piece(at, left, 0f, RoomHeight);
                piece(left, right, gap.Top, RoomHeight);
                if (gap.Bottom > 0f) piece(left, right, 0f, gap.Bottom);
                at = right;
            }
            piece(at, end, 0f, RoomHeight);
        }

        static void Outer(Transform house, string name, Vector2 from, Vector2 to, params Gap[] gaps)
        {
            var root = WallRoot(house, name, from, to, out float length);
            const float half = OuterWall * 0.5f;
            bool ground = house.position.y < 0.1f;
            Split(-half, length + half, gaps, (a, b, low, high) =>
            {
                float middle = (a + b) * 0.5f, width = b - a, center = (low + high) * 0.5f;
                Solid(root, "Mauer", new Vector3(width, high - low, OuterWall), new Vector3(middle, center, 0f), facade, 0.004f);
                if (low > 0f) return;
                if (ground) Part(root, "Sockel", MeshFactory.Box(new Vector3(width, 0.42f, 0.05f), 0.012f), stone, new Vector3(middle, 0.2f, -half - 0.015f));
                Part(root, "Fußleiste", MeshFactory.Box(new Vector3(width, 0.12f, 0.03f), 0.008f), darkWood, new Vector3(middle, 0.06f, half + 0.01f));
            });
            Part(root, "Deckenleiste", MeshFactory.Box(new Vector3(length, 0.07f, 0.04f), 0.01f), wood, new Vector3(length * 0.5f, RoomHeight - 0.035f, half + 0.015f));

            foreach (var gap in gaps)
            {
                if (gap.Kind == GapKind.Tür) MakeDoor(root, new Vector3(gap.At, 0f, 0f), OuterWall);
                else Window(root, gap);
            }
        }

        static void Inner(Transform house, string name, Vector2 from, Vector2 to, Material paper, params Gap[] gaps)
        {
            var root = WallRoot(house, name, from, to, out float length);
            Split(0f, length, gaps, (a, b, low, high) =>
            {
                float middle = (a + b) * 0.5f, width = b - a;
                Panel(root, "Trockenbau", new Vector3(width, high - low, InnerWall), new Vector3(middle, (low + high) * 0.5f, 0f), paper, plaster, false);
                if (low == 0f) Trim(root, "Fußleiste", new Vector3(width, 0.12f, InnerWall + 0.05f), new Vector3(middle, 0.06f, 0f), darkWood);
            });
            Trim(root, "Deckenleiste", new Vector3(length, 0.07f, InnerWall + 0.06f), new Vector3(length * 0.5f, RoomHeight - 0.035f, 0f), wood);

            foreach (var gap in gaps)
            {
                if (gap.Kind == GapKind.Tür)
                {
                    MakeDoor(root, new Vector3(gap.At, 0f, 0f), InnerWall);
                    continue;
                }
                foreach (int side in new[] { -1, 1 })
                    Trim(root, "Laibung", new Vector3(0.08f, gap.Top, InnerWall + 0.08f), new Vector3(gap.At + side * (gap.Width * 0.5f - 0.03f), gap.Top * 0.5f, 0f), darkWood);
                Trim(root, "Laibung oben", new Vector3(gap.Width + 0.02f, 0.09f, InnerWall + 0.08f), new Vector3(gap.At, gap.Top - 0.03f, 0f), darkWood);
            }
        }

        /// <summary>Fenster mit zerbrechlicher Scheibe, Läden außen und Vorhängen innen.</summary>
        static void Window(Transform wallRoot, Gap gap)
        {
            float height = gap.Top - gap.Bottom, middle = (gap.Top + gap.Bottom) * 0.5f, half = gap.Width * 0.5f;
            var root = Empty(wallRoot, "Fenster", new Vector3(gap.At, middle, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Part(root, "Rahmen", MeshFactory.Box(new Vector3(0.07f, height, 0.1f), 0.01f), linen, new Vector3(side * (half - 0.035f), 0f, 0f));
                Part(root, "Rahmen quer", MeshFactory.Box(new Vector3(gap.Width, 0.07f, 0.1f), 0.01f), linen, new Vector3(0f, side * (height * 0.5f - 0.035f), 0f));
                var shutter = Empty(root, "Laden", new Vector3(side * (half + 0.36f), 0f, -OuterWall * 0.5f - 0.03f));
                Part(shutter, "Blatt", MeshFactory.Box(new Vector3(0.66f, height + 0.06f, 0.04f), 0.012f), teal, Vector3.zero);
                for (int i = 0; i < 9; i++)
                    Part(shutter, "Lamelle", MeshFactory.Box(new Vector3(0.54f, 0.045f, 0.03f), 0.008f), teal, new Vector3(0f, -height * 0.5f + 0.1f + i * (height - 0.2f) / 8f, -0.02f), new Vector3(28f, 0f, 0f));
                if (gap.Bare) continue;
                // Vorhang aus drei Falten
                for (int i = 0; i < 3; i++)
                    Part(root, "Vorhang", MeshFactory.Box(new Vector3(0.12f, height + 0.45f, 0.07f), 0.03f), side < 0 == (i == 1) ? amber : peach, new Vector3(side * (half + 0.05f + (i - 1) * 0.1f), -0.08f, OuterWall * 0.5f + 0.08f + i % 2 * 0.025f));
            }
            var bars = Empty(root, "Sprossen");
            Part(bars, "Sprosse", MeshFactory.Box(new Vector3(0.035f, height, 0.05f), 0.008f), linen, Vector3.zero);
            Part(bars, "Sprosse quer", MeshFactory.Box(new Vector3(gap.Width, 0.035f, 0.05f), 0.008f), linen, new Vector3(0f, 0.15f, 0f));
            var sash = bars.gameObject.AddComponent<BoxCollider>();
            sash.isTrigger = true; // hält nichts auf, nur wer hindurchklettert, findet sie
            sash.size = new Vector3(gap.Width, height, 0.05f);
            bars.gameObject.AddComponent<Sash>().color = Palette.Hex("EFE6D4");
            if (!gap.Bare) Part(root, "Vorhangstange", MeshFactory.Cylinder(6, 0.014f, 0.014f, gap.Width + 0.6f), brass, new Vector3(0f, height * 0.5f + 0.16f, OuterWall * 0.5f + 0.09f), new Vector3(0f, 0f, 90f));
            Part(root, "Fensterbank", MeshFactory.Box(new Vector3(gap.Width + 0.1f, 0.04f, 0.2f), 0.012f), wood, new Vector3(0f, -height * 0.5f - 0.01f, OuterWall * 0.5f + 0.05f));
            Part(root, "Sims", MeshFactory.Box(new Vector3(gap.Width + 0.14f, 0.05f, 0.14f), 0.012f), stone, new Vector3(0f, -height * 0.5f - 0.01f, -OuterWall * 0.5f - 0.05f));

            var pane = Part(root, "Scheibe", MeshFactory.Box(new Vector3(gap.Width - 0.1f, height - 0.1f, 0.012f), 0.002f), windowGlass, Vector3.zero);
            pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            pane.AddComponent<BoxCollider>().size = new Vector3(gap.Width, height, 0.02f);
            var glassPane = pane.AddComponent<Breakable>();
            glassPane.glass = true;
            glassPane.returnDelay = 0f;
            glassPane.shardColor = Palette.Hex("D6EDEE");
        }

        // --- Böden, Decke und Dach --------------------------------------------------

        static void BuildFloors(Transform house)
        {
            Planks(house, "Diele", -1.6f, 1.6f, 0f, 7.6f, true);
            Planks(house, "Wohnzimmer", -8f, -1.6f, 0f, 7.6f, false);
            Tiles(house, "Küche", 1.6f, 8f, 0f, 4f);
            Planks(house, "Esszimmer", 1.6f, 8f, 4f, 7.6f, false);
            Planks(house, "Flur", -8f, 8f, 7.6f, 9.4f, false);
            Planks(house, "Schlafzimmer", -8f, -2.4f, 9.4f, 14f, true);
            Tiles(house, "Bad", -2.4f, 1f, 9.4f, 14f);
            Planks(house, "Büro", 1f, 8f, 9.4f, 14f, false);

            Solid(house, "Decke", new Vector3(HouseWidth + 0.3f, 0.2f, HouseDepth + 0.3f), new Vector3(0f, RoomHeight + 0.1f, HouseDepth * 0.5f), linen, 0.01f);
            for (float x = -7f; x <= -2f; x += 1.25f) Part(house, "Deckenbalken", MeshFactory.Box(new Vector3(0.14f, 0.12f, 7.6f), 0.015f), darkWood, new Vector3(x, RoomHeight - 0.06f, 3.8f));
            for (float x = 2.6f; x <= 7.5f; x += 1.2f) Part(house, "Deckenbalken", MeshFactory.Box(new Vector3(0.12f, 0.1f, 3.6f), 0.015f), wood, new Vector3(x, RoomHeight - 0.05f, 5.8f));
        }

        static Transform FloorBase(Transform house, string name, float x0, float x1, float z0, float z1, SurfaceKind kind)
        {
            var root = Empty(house, "Boden " + name, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f));
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.size = new Vector3(x1 - x0, 0.3f, z1 - z0);
            shape.center = Vector3.down * 0.15f;
            root.gameObject.AddComponent<Surface>().kind = kind;
            Part(root, "Fugengrund", MeshFactory.Box(new Vector3(x1 - x0, 0.1f, z1 - z0), 0.002f), darkWood, Vector3.down * 0.058f);
            return root;
        }

        static void Planks(Transform house, string name, float x0, float x1, float z0, float z1, bool lengthwise)
        {
            var root = FloorBase(house, name, x0, x1, z0, z1, SurfaceKind.Holz);
            float across = lengthwise ? x1 - x0 : z1 - z0, along = lengthwise ? z1 - z0 : x1 - x0;
            int rows = Mathf.RoundToInt(across / 0.2f);
            float width = across / rows;
            var random = new System.Random(name.Length * 7 + (int)(x0 * 3f));
            var tones = new[] { wood, wood, plankLight, plankDark };
            for (int row = 0; row < rows; row++)
            {
                float at = 0f;
                while (at < along - 0.01f)
                {
                    float length = Mathf.Min(along - at, 1.2f + (float)random.NextDouble() * 1.4f);
                    if (along - at - length < 0.4f) length = along - at;
                    float u = -across * 0.5f + (row + 0.5f) * width, v = -along * 0.5f + at + length * 0.5f;
                    var size = lengthwise ? new Vector3(width - 0.008f, 0.04f, length - 0.008f) : new Vector3(length - 0.008f, 0.04f, width - 0.008f);
                    Part(root, "Diele", RawBox(size), tones[random.Next(4)], new Vector3(lengthwise ? u : v, -0.02f, lengthwise ? v : u));
                    at += length;
                }
            }
        }

        static void Tiles(Transform house, string name, float x0, float x1, float z0, float z1)
        {
            var root = FloorBase(house, name, x0, x1, z0, z1, SurfaceKind.Stein);
            int columns = Mathf.RoundToInt((x1 - x0) / 0.5f), rows = Mathf.RoundToInt((z1 - z0) / 0.5f);
            float dx = (x1 - x0) / columns, dz = (z1 - z0) / rows;
            var mesh = RawBox(new Vector3(dx - 0.012f, 0.04f, dz - 0.012f));
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    Part(root, "Fliese", mesh, (x + z) % 2 == 0 ? tile : tileDark, new Vector3(-(x1 - x0) * 0.5f + (x + 0.5f) * dx, -0.02f, -(z1 - z0) * 0.5f + (z + 0.5f) * dz));
        }

        /// <summary>Nur für diesen Aufbau, landet verschmolzen im Haus und nicht als eigene Datei.</summary>
        static Mesh RawBox(Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var source = box.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(box);
            var mesh = new Mesh { vertices = source.vertices.Select(v => Vector3.Scale(v, size)).ToArray(), normals = source.normals, uv = source.uv };
            mesh.triangles = source.triangles;
            return mesh;
        }

        static void BuildRoof(Transform house, float width, float depth, float eaves)
        {
            var roof = Empty(house, "Dach", new Vector3(0f, eaves, depth * 0.5f));
            float reach = depth * 0.5f + 0.7f, rise = reach * 0.4f, length = width + 1.3f;
            Part(roof, "Giebel", MeshFactory.Profile("Giebel", new[] { new Vector2(reach - 0.75f, 0f), new Vector2(-reach + 0.75f, 0f), new Vector2(0f, rise - 0.28f) }, width + 0.1f, 0.01f), facade, Vector3.zero);
            float slope = Mathf.Atan2(rise, reach) * Mathf.Rad2Deg, run = Mathf.Sqrt(rise * rise + reach * reach);
            foreach (int side in new[] { -1, 1 })
            {
                var face = Empty(roof, "Dachfläche", new Vector3(0f, rise * 0.5f + 0.02f, side * reach * 0.5f));
                face.localEulerAngles = new Vector3(side * slope, 0f, 0f);
                Part(face, "Schalung", MeshFactory.Box(new Vector3(length, 0.09f, run + 0.1f), 0.01f), darkWood, Vector3.zero);
                int rows = Mathf.RoundToInt(run / 0.55f);
                for (int i = 0; i < rows; i++)
                    Part(face, "Ziegelreihe", MeshFactory.Box(new Vector3(length + 0.04f, 0.07f, run / rows + 0.05f), 0.02f), i % 3 == 1 ? roofTile : roofTileDark, new Vector3(0f, 0.08f, -run * 0.5f + (i + 0.5f) * run / rows), new Vector3(side * -5f, 0f, 0f));
            }
            Part(roof, "First", MeshFactory.Cylinder(8, 0.14f, 0.14f, length + 0.06f), roofTile, new Vector3(0f, rise + 0.1f, 0f), new Vector3(0f, 0f, 90f));
            var chimney = Empty(roof, "Schornstein", new Vector3(-width * 0.28f, rise * 0.75f, 1.4f));
            Part(chimney, "Schaft", MeshFactory.Box(new Vector3(0.75f, 2f, 0.75f), 0.03f), roofTileDark, Vector3.up * 0.4f);
            Part(chimney, "Haube", MeshFactory.Box(new Vector3(0.9f, 0.12f, 0.9f), 0.03f), stone, Vector3.up * 1.45f);
        }

        // --- Garten ---------------------------------------------------------------

        static void BuildGarden(Transform garden)
        {
            var random = new System.Random(5);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            Grounds(garden, 13f, -10.5f, 19f, new Rect(-9.2f, -1.2f, 18.4f, 16.2f));

            // Wege zur Vorder- und zur Hintertür
            void Slab(float x, float z, float turn) => Part(garden, "Wegplatte", MeshFactory.Box(new Vector3(Next(0.8f, 1.05f), 0.06f, Next(0.55f, 0.75f)), 0.02f), stone, new Vector3(x + Next(-0.08f, 0.08f), -0.045f, z), new Vector3(0f, turn + Next(-9f, 9f), 0f));
            for (float z = -9.4f; z < -1.8f; z += 0.85f) Slab(0f, z, 0f);
            for (float x = 1.3f; x < 10.4f; x += 0.9f) Slab(x, -3.4f, 90f);
            for (float z = -2.6f; z < 8.6f; z += 0.85f) Slab(10.4f, z, 0f);
            Slab(9.6f, 8.5f, 90f);

            Porch(garden, new Vector3(0f, 0f, -OuterWall * 0.5f), 0f);
            Porch(garden, new Vector3(HouseWidth * 0.5f + OuterWall * 0.5f, 0f, 8.5f), -90f);
            Van(garden, new Vector3(-6.4f, 0f, -7.6f), 78f);

            var bench = Empty(garden, "Gartenbank", new Vector3(4.6f, 0f, -0.75f));
            Solid(bench, "Sitz", new Vector3(1.5f, 0.06f, 0.42f), new Vector3(0f, 0.44f, 0f), wood, 0.015f);
            Solid(bench, "Lehne", new Vector3(1.5f, 0.36f, 0.05f), new Vector3(0f, 0.74f, 0.2f), wood, 0.015f, new Vector3(8f, 0f, 0f));
            foreach (int side in new[] { -1, 1 }) Part(bench, "Fuß", MeshFactory.Box(new Vector3(0.06f, 0.44f, 0.4f), 0.012f), darkWood, new Vector3(side * 0.62f, 0.2f, 0f));

            // Büsche an der Fassade
            foreach (var at in new[] { new Vector2(-2.6f, -0.8f), new Vector2(-7.2f, -0.8f), new Vector2(7.6f, -0.9f), new Vector2(-8.9f, 4.6f), new Vector2(-8.9f, 9.8f), new Vector2(2.6f, -0.8f), new Vector2(9f, 4f) })
                for (int i = 0; i < 4; i++)
                {
                    var bush = Part(garden, "Busch", MeshFactory.Ball(0.42f), i == 0 ? leaf : hedge, new Vector3(at.x + Next(-0.45f, 0.45f), Next(0.12f, 0.35f), at.y + Next(-0.2f, 0.2f)), new Vector3(0f, Next(0f, 360f), 0f));
                    bush.transform.localScale = Vector3.one * Next(0.7f, 1.15f);
                }
            Tree(garden, new Vector3(-10.4f, -0.1f, 1.6f), 1.25f, 40f, true);
            Tree(garden, new Vector3(10.8f, -0.1f, 15.6f), 1.15f, 10f, true);
        }

        /// <summary>Wiese, Hecken, Gartentor, Blumen und die Landschaft ringsum. building bleibt frei von Blumen.</summary>
        static void Grounds(Transform garden, float wide, float south, float north, Rect building)
        {
            var random = new System.Random(5);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();

            Solid(garden, "Rasen", new Vector3(190f, 0.5f, 190f), new Vector3(0f, -0.3f, 7f), meadow, 0.02f);
            // Hecken begrenzen das Grundstück
            void Hedge(Vector3 center, Vector3 size)
            {
                Solid(garden, "Hecke", size, center + Vector3.up * (size.y * 0.5f - 0.1f), hedge, 0.12f);
                float length = Mathf.Max(size.x, size.z);
                for (float at = -length * 0.5f + 0.4f; at < length * 0.5f; at += 0.85f)
                {
                    var along = size.x > size.z ? Vector3.right : Vector3.forward;
                    var tuft = Part(garden, "Laub", MeshFactory.Ball(0.5f), random.Next(3) == 0 ? leaf : hedge, center + along * at + Vector3.up * (size.y - 0.2f + Next(-0.1f, 0.12f)), new Vector3(0f, Next(0f, 360f), 0f));
                    tuft.transform.localScale = new Vector3(Next(0.9f, 1.3f), Next(0.6f, 1f), Next(0.9f, 1.3f));
                }
            }
            Hedge(new Vector3(-wide, 0f, (south + north) * 0.5f), new Vector3(0.8f, 2.1f, north - south));
            Hedge(new Vector3(wide, 0f, (south + north) * 0.5f), new Vector3(0.8f, 2.1f, north - south));
            Hedge(new Vector3(0f, 0f, north), new Vector3(wide * 2f, 2.1f, 0.8f));
            foreach (int side in new[] { -1, 1 }) Hedge(new Vector3(side * (wide + 1.8f) * 0.5f, 0f, south), new Vector3(wide - 1.8f, 2.1f, 0.8f));
            // Gartentor hinter dem Startplatz
            var gate = Empty(garden, "Tor", new Vector3(0f, 0f, south));
            foreach (int side in new[] { -1, 1 }) Solid(gate, "Torpfosten", new Vector3(0.22f, 1.7f, 0.22f), new Vector3(side * 1.75f, 0.8f, 0f), stone, 0.03f);
            Solid(gate, "Torflügel", new Vector3(3.3f, 1.2f, 0.06f), new Vector3(0f, 0.7f, 0f), teal, 0.01f);
            for (int i = 0; i < 12; i++) Part(gate, "Latte", MeshFactory.Box(new Vector3(0.14f, 1.35f, 0.05f), 0.015f), wood, new Vector3(-1.5f + i * 0.273f, 0.75f, 0.06f));

            var petals = new[] { amber, linen, coral };
            for (int i = 0; i < wide * 7f; i++)
            {
                var at = new Vector3(Next(-wide + 1f, wide - 1f), 0f, Next(south + 0.7f, north - 0.6f));
                if (building.Contains(new Vector2(at.x, at.z)) || Mathf.Abs(at.x) < 1f) continue;
                Part(garden, "Stiel", MeshFactory.Cylinder(5, 0.008f, 0.006f, 0.2f), hedge, at + Vector3.up * 0.04f);
                Part(garden, "Blüte", MeshFactory.Ball(0.035f), petals[i % 3], at + Vector3.up * 0.15f);
            }

            // Bäume und Hügel ringsum
            for (int i = 0; i < 14; i++)
            {
                float angle = i / 14f * Mathf.PI * 2f + Next(-0.15f, 0.15f), far = Next(north + 39f, north + 59f);
                var hill = Part(garden, "Hügel", MeshFactory.Ball(1f), i % 2 == 0 ? leaf : meadow, new Vector3(Mathf.Cos(angle) * far, -3f, 7f + Mathf.Sin(angle) * far), new Vector3(0f, Next(0f, 360f), 0f));
                hill.transform.localScale = new Vector3(Next(14f, 22f), Next(7f, 13f), Next(14f, 22f));
            }
            for (int i = 0; i < 46; i++)
            {
                float angle = i / 46f * Mathf.PI * 2f, far = Next(north + 2f, north + 29f);
                Tree(garden, new Vector3(Mathf.Cos(angle) * far, -0.2f, 5f + Mathf.Sin(angle) * far), Next(0.95f, 1.7f), Next(0f, 360f), i % 3 == 0);
            }
        }

        static void Tree(Transform parent, Vector3 position, float size, float turn, bool round)
        {
            var tree = Empty(parent, "Baum", position);
            tree.localScale = Vector3.one * size;
            tree.localEulerAngles = new Vector3(0f, turn, 0f);
            Part(tree, "Stamm", MeshFactory.Cylinder(6, 0.2f, 0.12f, 1.8f), darkWood, Vector3.up * 0.9f);
            if (round)
            {
                Part(tree, "Krone", MeshFactory.Ball(1.25f), leaf, new Vector3(0f, 2.7f, 0f));
                Part(tree, "Krone", MeshFactory.Ball(0.85f), hedge, new Vector3(0.8f, 2.2f, 0.3f));
                Part(tree, "Krone", MeshFactory.Ball(0.75f), leaf, new Vector3(-0.6f, 2.3f, -0.5f));
            }
            else
                for (int c = 0; c < 3; c++) Part(tree, "Zweige", MeshFactory.Cylinder(7, 1.3f - c * 0.3f, 0.12f, 1.4f), hedge, Vector3.up * (1.9f + c * 0.85f), new Vector3(0f, c * 25f, 0f));
        }

        /// <summary>Podest, Vordach und Lampe vor einer Außentür. Ohne Drehung zeigt es nach Süden.</summary>
        static void Porch(Transform parent, Vector3 position, float turn)
        {
            var porch = Empty(parent, "Vordach", position);
            porch.localEulerAngles = new Vector3(0f, turn, 0f);
            Part(porch, "Podest", MeshFactory.Box(new Vector3(2.3f, 0.06f, 1.4f), 0.02f), stone, new Vector3(0f, -0.028f, -0.7f));
            Part(porch, "Fußmatte", MeshFactory.Box(new Vector3(0.8f, 0.02f, 0.45f), 0.006f), leather, new Vector3(0f, 0.01f, -0.45f));
            Part(porch, "Dach", MeshFactory.Box(new Vector3(2.4f, 0.09f, 1.35f), 0.02f), roofTile, new Vector3(0f, 2.62f, -0.6f), new Vector3(-12f, 0f, 0f));
            Part(porch, "Dachbalken", MeshFactory.Box(new Vector3(2.3f, 0.1f, 0.1f), 0.015f), darkWood, new Vector3(0f, 2.42f, -1.1f));
            foreach (int side in new[] { -1, 1 })
            {
                Solid(porch, "Pfosten", new Vector3(0.11f, 2.4f, 0.11f), new Vector3(side * 1.05f, 1.2f, -1.12f), wood, 0.015f);
                var pot = Empty(porch, "Blumentopf", new Vector3(side * 0.85f, 0f, -0.32f));
                Part(pot, "Topf", MeshFactory.Cylinder(9, 0.13f, 0.18f, 0.3f), coral, Vector3.up * 0.15f);
                for (int i = 0; i < 3; i++) Part(pot, "Kraut", MeshFactory.Ball(0.16f), i == 0 ? hedge : leaf, new Vector3((i - 1) * 0.09f, 0.4f + i % 2 * 0.08f, (i % 2 - 0.5f) * 0.1f));
            }
            Part(porch, "Leuchte", MeshFactory.Cylinder(6, 0.07f, 0.09f, 0.18f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), new Vector3(0.78f, 2.05f, -0.09f));
        }

        /// <summary>Einsatzwagen am Startplatz.</summary>
        static void Van(Transform parent, Vector3 position, float turn)
        {
            var van = Empty(parent, "Einsatzwagen", position);
            van.localEulerAngles = new Vector3(0f, turn, 0f);
            void Body(string name, Vector3 size, Vector3 at, Material material, float chamfer = 0.08f) => Solid(van, name, size, at, material, chamfer).AddComponent<Surface>();
            Body("Aufbau", new Vector3(2f, 1.55f, 3.5f), new Vector3(0f, 1.35f, -0.65f), navy);
            Body("Haube", new Vector3(1.95f, 0.75f, 1.15f), new Vector3(0f, 0.95f, 1.6f), navy);
            Part(van, "Streifen", MeshFactory.Box(new Vector3(2.03f, 0.2f, 3.45f), 0.02f), amber, new Vector3(0f, 1.05f, -0.65f));
            Part(van, "Frontscheibe", MeshFactory.Box(new Vector3(1.75f, 0.62f, 0.05f), 0.02f), glass, new Vector3(0f, 1.65f, 1.13f), new Vector3(-12f, 0f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Part(van, "Seitenscheibe", MeshFactory.Box(new Vector3(0.05f, 0.5f, 0.85f), 0.02f), glass, new Vector3(side * 1f, 1.7f, 0.5f));
                Part(van, "Scheinwerfer", MeshFactory.Cylinder(10, 0.13f, 0.13f, 0.05f), linen, new Vector3(side * 0.7f, 1f, 2.18f), new Vector3(90f, 0f, 0f));
                Part(van, "Spiegel", MeshFactory.Box(new Vector3(0.16f, 0.22f, 0.08f), 0.02f), black, new Vector3(side * 1.12f, 1.5f, 1.05f));
                foreach (float z in new[] { -1.6f, 1.45f })
                {
                    Part(van, "Reifen", MeshFactory.Cylinder(14, 0.38f, 0.38f, 0.26f), black, new Vector3(side * 0.9f, 0.3f, z), new Vector3(0f, 0f, 90f));
                    Part(van, "Felge", MeshFactory.Cylinder(8, 0.2f, 0.2f, 0.28f), gunLight, new Vector3(side * 0.905f, 0.3f, z), new Vector3(0f, 0f, 90f));
                }
            }
            Part(van, "Stoßstange", MeshFactory.Box(new Vector3(1.9f, 0.2f, 0.12f), 0.03f), black, new Vector3(0f, 0.55f, 2.2f));
            Part(van, "Blaulicht", MeshFactory.Box(new Vector3(1.1f, 0.12f, 0.22f), 0.03f), glass, new Vector3(0f, 2.2f, 0.4f));
        }

        // --- Wegenetz und Raumklang ------------------------------------------------

        static NavMeshBuildSettings HouseAgent()
        {
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.28f;
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.12f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.07f;
            return settings;
        }

        static void BuildNavigation(string asset, Bounds inside, params Transform[] roots)
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            foreach (var root in roots)
            {
                // Türflügel zählen nicht als Hindernis, zerbrechliche Deko auch nicht.
                var ignored = root.GetComponentsInChildren<Door>().Select(d => new NavMeshBuildMarkup { root = d.transform, ignoreFromBuild = true }).ToList();
                // Glaswände sperren den Weg nur, solange sie stehen. Das übernimmt ihr eigenes Hindernis.
                ignored.AddRange(root.GetComponentsInChildren<GlassWall>().Select(g => new NavMeshBuildMarkup { root = g.transform, ignoreFromBuild = true }));
                var found = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(root, ~(1 << Layers.Target), NavMeshCollectGeometry.PhysicsColliders, 0, ignored, found);
                sources.AddRange(found);
            }
            var bounds = new Bounds(inside.center, inside.size + new Vector3(1f, 0.4f, 1f));
            var data = NavMeshBuilder.BuildNavMeshData(HouseAgent(), sources, bounds, Vector3.zero, Quaternion.identity);
            string path = $"{Data}/{asset}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            Empty(null, "Wegenetz").gameObject.AddComponent<NavMeshHolder>().data = data;
        }

        /// <summary>Erweitert das fertige Wegenetz bis zum Startplatz, damit befreite Geiseln hinausfinden. Draußen ist ein eigener Bereich, den Gegner meiden.</summary>
        static void OpenGrounds(StartPoint[] starts, Bounds inside)
        {
            Physics.SyncTransforms();
            var holder = Object.FindAnyObjectByType<NavMeshHolder>();
            var ignored = Object.FindObjectsByType<Door>().Select(d => new NavMeshBuildMarkup { root = d.transform, ignoreFromBuild = true }).ToList();
            ignored.AddRange(Object.FindObjectsByType<GlassWall>().Select(g => new NavMeshBuildMarkup { root = g.transform, ignoreFromBuild = true }));
            var bounds = new Bounds(inside.center, inside.size + new Vector3(1f, 0.4f, 1f));
            bounds.Encapsulate(starts[0].position + new Vector3(0f, -0.2f, -3.2f));
            foreach (var start in starts.Skip(1)) bounds.Encapsulate(new Bounds(start.position, new Vector3(3f, 0.4f, 3f)));
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~((1 << Layers.Target) | (1 << Layers.Player) | (1 << Layers.Debris)), NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            var outer = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            var walls = Rect.MinMaxRect(inside.min.x, inside.min.z, inside.max.x, inside.max.z);
            foreach (var area in Around(outer, walls))
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(area.width, 12f, area.height), transform = Matrix4x4.Translate(new Vector3(area.center.x, 0f, area.center.y)), area = NavMeshHolder.Outside });
            NavMeshBuilder.UpdateNavMeshData(holder.data, HouseAgent(), sources, bounds);
            EditorUtility.SetDirty(holder.data);
        }

        /// <summary>Kleine, möblierte Räume: kurzer, dichter Nachhall.</summary>
        static AudioReverbZone BuildHouseTone(Bounds inside)
        {
            var zone = BuildRoomTone();
            zone.transform.position = inside.center;
            zone.minDistance = inside.extents.magnitude;
            zone.maxDistance = zone.minDistance + 9f;
            zone.decayTime = 0.5f;
            zone.decayHFRatio = 0.6f;
            zone.reflections = -300;
            zone.reflectionsDelay = 0.005f;
            zone.reverbDelay = 0.012f;
            return zone;
        }
    }
}
