using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace CalmBreach.EditorTools
{
    /// <summary>Baut Puppe, Halle und die Schießstand-Szene aus Platzhaltern. Waffen und Spieler stehen in GearBuilder.cs.</summary>
    public static partial class RangeBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Schiessstand.unity";
        /// <summary>Der Ladebildschirm steht vorn, denn die erste Szene startet mit dem Spiel.</summary>
        public static readonly string[] Scenes = { BootPath, ScenePath, HousePath, HotelPath, OfficePath, WarehousePath, InstitutePath, TutorialPath };
        const string GamePrefab = "Assets/_Game/Prefabs/Spiel.prefab";
        const string Data = "Assets/_Game/Data";
        const string Prefabs = "Assets/_Game/Prefabs";

        static Material floor, wall, wood, darkWood, teal, sand, coral, cream, navy, amber, olive, gun, gunLight, gunTan, glove, sleeve, brass, glass;
        static Material floorLight, floorDark, skin, jacket, jacketDark, trousers, leather, black, plaster, rawWood, leaf, meadow, blood;

        [MenuItem("CalmBreach/Schießstand neu bauen")]
        public static void Build()
        {
            foreach (var folder in new[] { Data, Prefabs, "Assets/_Game/Scenes", "Assets/_Game/UI" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            MeshFactory.Begin();
            GraphicsBuilder.Prepare();
            CreateMaterials();

            var feel = Asset<GameFeelConfig>("GameFeelConfig", null);
            var sounds = Asset<SoundBank>("SoundBank", FillSounds);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLighting();
            BuildHall();

            var dummy = BuildDummyPrefab();
            var groups = PlaceTargets(dummy);
            PlaceProps();
            BuildExtras(groups);

            var player = BuildPlayer();
            BuildGame(feel, sounds, player, groups);

            Flicker.Settle(new[] { "Halle", "Draußen", "Einrichtung" }.Select(n => GameObject.Find(n).transform).ToArray());
            foreach (var root in new[] { "Halle", "Draußen", "Einrichtung" }) MeshMerger.Merge(GameObject.Find(root), root);
            EditorSceneManager.SaveScene(scene, ScenePath);
            // Spieler und Dienste kommen als Prefab in die Einsätze, damit alle Karten dieselben benutzen.
            PrefabUtility.SaveAsPrefabAsset(GameObject.Find("Spiel"), GamePrefab);
            GraphicsBuilder.Finish(GameObject.Find("Licht").transform, new Bounds(new Vector3(0f, 2.5f, 17f), new Vector3(14f, 5f, 42f)));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Schießstand gebaut");
            BuildMissions();
            BuildBoot();
            EditorBuildSettings.scenes = Scenes.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        // --- Daten ---------------------------------------------------------

        static T Asset<T>(string name, System.Action<T> fillNew) where T : ScriptableObject
        {
            string path = $"{Data}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                // Eigene Einstellungen bleiben beim Neuaufbau erhalten, nur leere Felder werden gefüllt.
                if (fillNew != null) FillGaps(asset, fillNew);
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            fillNew?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void FillGaps<T>(T asset, System.Action<T> fill) where T : ScriptableObject
        {
            var fresh = ScriptableObject.CreateInstance<T>();
            fill(fresh);
            foreach (var field in typeof(T).GetFields())
            {
                object value = field.GetValue(asset);
                bool empty = value == null || value is Object reference && reference == null || value is Object[] list && (list.Length == 0 || list[0] == null);
                if (empty) field.SetValue(asset, field.GetValue(fresh));
            }
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(asset);
        }

        static void FillSounds(SoundBank bank)
        {
            bank.hit = SoundBuilder.Clips("hit");
            bank.headshot = SoundBuilder.Clip("headshot");
            bank.kill = SoundBuilder.Clip("kill");
            bank.impact = SoundBuilder.Clips("impact");
            bank.impactMetal = SoundBuilder.Clips("impact_metal");
            bank.impactDrywall = SoundBuilder.Clips("impact_drywall");
            bank.impactWood = SoundBuilder.Clips("impact_wood");
            bank.impactBody = SoundBuilder.Clips("impact_body");
            bank.shatter = SoundBuilder.Clips("shatter");
            bank.woodBreak = SoundBuilder.Clips("wood_break");
            bank.woodFall = SoundBuilder.Clips("wood_fall");
            bank.rubbleFall = SoundBuilder.Clips("rubble_fall");
            bank.casingSoft = SoundBuilder.Clips("casing_soft");
            bank.bodyFall = SoundBuilder.Clips("body_fall");
            bank.stepConcrete = SoundBuilder.Clips("step_concrete");
            bank.stepWood = SoundBuilder.Clips("step_wood");
            bank.stepCarpet = SoundBuilder.Clips("step_carpet");
            bank.stepGear = SoundBuilder.Clips("step_gear");
            bank.land = SoundBuilder.Clips("land");
            bank.stance = SoundBuilder.Clips("stance");
            bank.gearSwitch = SoundBuilder.Clips("gear_switch");
            bank.aimIn = SoundBuilder.Clips("aim_in");
            bank.aimOut = SoundBuilder.Clips("aim_out");
            bank.whoosh = SoundBuilder.Clips("whoosh");
            bank.switchClick = SoundBuilder.Clip("switch_click");
            bank.ram = SoundBuilder.Clip("ram");
            bank.shieldHit = SoundBuilder.Clip("shield_hit");
            bank.doorBurst = SoundBuilder.Clip("door_burst");
            bank.doorOpen = SoundBuilder.Clip("door_open");
            bank.kick = SoundBuilder.Clip("kick");
            bank.focusIn = SoundBuilder.Clip("focus_in");
            bank.focusOut = SoundBuilder.Clip("focus_out");
            bank.untie = SoundBuilder.Clip("untie");
            bank.freed = SoundBuilder.Clip("freed");
            bank.voiceNotice = Calls("ziel", "achtung", "halt", "bereit", "verstaerkung");
            bank.voiceHold = Calls("halt", "achtung", "bereit", "ruecken");
            bank.voiceAlert = Calls("verstaerkung", "achtung", "runter", "bereit");
            bank.voiceFire = Calls("feuer", "deckung", "vor");
            bank.voiceMove = Calls("los", "beeilung", "deckung", "vor", "ruecken");
            bank.voiceCover = Calls("nachladen", "deckung", "ruecken");
            bank.voiceDown = Calls("sanitaeter", "ruecken", "verstaerkung", "deckung");
            bank.voiceGrenade = Calls("runter", "achtung", "los");
            bank.voiceHurt = SoundBuilder.Clips("voice_hurt");
            bank.voiceDeath = SoundBuilder.Clips("voice_death");
            bank.birds = SoundBuilder.Clips("bird");
            bank.crickets = SoundBuilder.Clips("cricket");
            bank.wind = SoundBuilder.Clips("wind");
            bank.thunder = SoundBuilder.Clips("thunder");
            bank.creaks = SoundBuilder.Clips("creak");
            bank.rain = SoundBuilder.Clip("rain");
            bank.rotor = SoundBuilder.Clip("rotor");
            bank.ropeSlide = SoundBuilder.Clip("rope_slide");
            bank.grenadePin = SoundBuilder.Clip("grenade_pin");
            bank.grenadeSpoon = SoundBuilder.Clip("grenade_spoon");
            bank.enemyMagOut = SoundBuilder.Clip("rifle_mag_out");
            bank.enemyMagIn = SoundBuilder.Clip("rifle_mag_in");
            bank.grenadeBounce = SoundBuilder.Clips("grenade_bounce");
            bank.explosion = SoundBuilder.Clip("explosion");
            bank.explosionTail = SoundBuilder.Clip("explosion_tail");
            bank.flashbang = SoundBuilder.Clip("flashbang");
            bank.flashbangTail = SoundBuilder.Clip("flashbang_tail");
            bank.voiceSurrender = Calls("okay", "gnade", "schongut");
            bank.voiceCall = SoundBuilder.Clips("voice_ruf");
            bank.voiceThreaten = Calls("runter", "halt");
            bank.voiceHelp = SoundBuilder.Clips("voice_hilfe");
            bank.voiceHostage = SoundBuilder.Clips("voice_danke");
            bank.voiceFollow = SoundBuilder.Clips("voice_mitkommen");
            bank.voiceStay = SoundBuilder.Clips("voice_warten");
            bank.gunDrop = SoundBuilder.Clips("gun_drop");
            bank.zipTie = SoundBuilder.Clip("zip_tie");
            bank.smokePop = SoundBuilder.Clip("smoke_pop");
            bank.smokeHiss = SoundBuilder.Clip("smoke_hiss");
            bank.launcherShot = SoundBuilder.Clips("launcher_shot");
            bank.launcherTail = SoundBuilder.Clips("launcher_tail");
            bank.launcherTurn = SoundBuilder.Clips("launcher_turn");
            bank.launcherOpen = SoundBuilder.Clip("launcher_open");
            bank.launcherLoad = SoundBuilder.Clips("launcher_load");
            bank.launcherClose = SoundBuilder.Clip("launcher_close");
            bank.cough = SoundBuilder.Clips("cough");
            bank.maskOn = SoundBuilder.Clip("mask_on");
            bank.maskOff = SoundBuilder.Clip("mask_off");
            bank.maskBreath = SoundBuilder.Clips("mask_breath");
            bank.powerOff = SoundBuilder.Clip("power_off");
            bank.powerOn = SoundBuilder.Clip("power_on");
            bank.chargePlace = SoundBuilder.Clip("charge_place");
            bank.chargeArm = SoundBuilder.Clip("charge_arm");
            bank.chargeBlast = SoundBuilder.Clip("charge_blast");
            bank.chargeTail = SoundBuilder.Clip("charge_tail");
            bank.cameraIn = SoundBuilder.Clip("camera_in");
            bank.cameraOut = SoundBuilder.Clip("camera_out");
            bank.evidenceTake = SoundBuilder.Clips("evidence_take");
            bank.bombTick = SoundBuilder.Clip("bomb_tick");
            bank.bombSnip = SoundBuilder.Clip("bomb_snip");
            bank.bombSafe = SoundBuilder.Clip("bomb_safe");
            bank.glassPane = SoundBuilder.Clips("glass_pane");
            bank.musicRange = SoundBuilder.Clip("music_range");
            bank.musicMission = SoundBuilder.Clip("music_mission");
            bank.musicMore = new[] { "rain", "corridor", "dawn" }.Select(piece => SoundBuilder.Clip("music_mission_" + piece)).ToArray();
            bank.musicResult = SoundBuilder.Clip("music_result");
            bank.uiHover = SoundBuilder.Clip("ui_hover");
            bank.uiClick = SoundBuilder.Clip("ui_click");
            bank.uiTab = SoundBuilder.Clip("ui_tab");
            bank.uiEquip = SoundBuilder.Clip("ui_equip");
            bank.uiBack = SoundBuilder.Clip("ui_back");
            bank.uiConfirm = SoundBuilder.Clip("ui_confirm");
        }

        /// <summary>Rufe für eine Lage: erst alle vom ersten Sprecher, dann dieselben vom nächsten. So findet EnemyVoice die eigenen.</summary>
        static AudioClip[] Calls(params string[] words) =>
            Enumerable.Range(0, EnemyVoice.Speakers).SelectMany(speaker => words.Select(word => SoundBuilder.Clip($"voice_{word}_{speaker}"))).ToArray();

        static void CreateMaterials()
        {
            floor = Palette.Lit("Boden", Palette.Floor);
            wall = Palette.Lit("Wand", Palette.Wall, 0.05f);
            wood = Palette.Lit("Holz", Palette.Wood);
            darkWood = Palette.Lit("Holz dunkel", Palette.DarkWood);
            teal = Palette.Lit("Petrol", Palette.Teal);
            sand = Palette.Lit("Sand", Palette.Sand, 0.02f);
            coral = Palette.Lit("Ziel Koralle", Palette.Coral, 0.1f);
            cream = Palette.Lit("Ziel Creme", Palette.Cream, 0.1f);
            navy = Palette.Lit("Ziel Weste", Palette.Navy, 0.1f);
            olive = Palette.Lit("Oliv", Palette.Hex("6E7552"), 0.2f);
            amber = Palette.Lit("Akzent", Palette.Amber);
            gun = Palette.Lit("Waffe dunkel", Palette.Gun, 0.35f);
            gunLight = Palette.Lit("Waffe Metall", Palette.GunLight, 0.45f, 0.3f);
            gunTan = Palette.Lit("Waffe Sand", Palette.GunTan, 0.2f);
            glove = Palette.Lit("Handschuh", Palette.Glove, 0.1f);
            sleeve = Palette.Lit("Ärmel", Palette.Sleeve, 0.05f);
            brass = Palette.Lit("Messing", Palette.Brass, 0.6f, 0.2f);
            glass = Palette.Lit("Glas", Palette.Teal * 1.3f, 0.7f);
            floorLight = Palette.Lit("Boden hell", Palette.Floor * 1.09f);
            floorDark = Palette.Lit("Boden dunkel", Palette.Floor * 0.91f);
            skin = Palette.Lit("Haut", Palette.Skin, 0.1f);
            jacket = Palette.Lit("Jacke", Palette.Jacket, 0.08f);
            jacketDark = Palette.Lit("Jacke dunkel", Palette.Jacket * 0.72f, 0.08f);
            trousers = Palette.Lit("Hose", Palette.Trousers, 0.05f);
            leather = Palette.Lit("Leder", Palette.Leather, 0.25f);
            black = Palette.Lit("Schwarz", Palette.Hex("1D2024"), 0.3f);
            plaster = Palette.Lit("Gips", Palette.Plaster, 0f);
            rawWood = Palette.Lit("Holz roh", Palette.RawWood, 0.05f);
            leaf = Palette.Lit("Laub", Palette.Leaf, 0f);
            meadow = Palette.Lit("Wiese", Palette.Meadow, 0f);
            blood = Palette.Lit("Blut", Palette.Blood, 0.38f);
        }

        // --- Bausteine -------------------------------------------------------

        static GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 euler = default)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localEulerAngles = euler;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        static GameObject Solid(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.03f, Vector3 euler = default)
        {
            var part = Part(parent, name, MeshFactory.Box(size, chamfer), material, position, euler);
            part.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.BatchingStatic);
            return part;
        }

        static Transform Empty(Transform parent, string name, Vector3 position = default)
        {
            var empty = new GameObject(name).transform;
            empty.SetParent(parent, false);
            empty.localPosition = position;
            return empty;
        }

        static void SetLayer(GameObject root, int layer)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }

        // --- Licht und Halle -------------------------------------------------

        static void BuildLighting()
        {
            var root = BuildMood("Stimmung");
            foreach (float z in new[] { 1f, 9f, 18f, 27f, 34f }) Lamp(root, new Vector3(0f, 4.3f, z), 13f, 38f);
            RenderSettings.skybox = GraphicsBuilder.RangeSky(root.Find("Sonne").GetComponent<Light>());
        }

        static void Lamp(Transform root, Vector3 position, float range, float intensity)
        {
            var lamp = new GameObject("Lampe").AddComponent<Light>();
            lamp.transform.SetParent(root);
            lamp.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
            lamp.type = LightType.Spot;
            lamp.spotAngle = 140f;
            lamp.innerSpotAngle = 60f;
            lamp.range = range;
            lamp.color = Palette.Lamp;
            lamp.intensity = intensity;
            lamp.shadows = LightShadows.None;
        }

        /// <summary>Tiefe Nachmittagssonne, warmes Umgebungslicht, Dunst und Farbabstimmung.</summary>
        static Transform BuildMood(string profileName) =>
            BuildMood(profileName, new Vector3(33f, 68f, 0f), Palette.Sun, 2.6f, Palette.Hex("A9B4C4"), Palette.Hex("B39F8C"), Palette.Hex("E9C79A"));

        static Transform BuildMood(string profileName, Vector3 sunAngle, Color sunColor, float sunPower, Color above, Color around, Color haze)
        {
            var root = Empty(null, "Licht");

            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(root);
            sun.transform.rotation = Quaternion.Euler(sunAngle); // tief von links durch die Fenster
            sun.type = LightType.Directional;
            sun.color = sunColor;
            sun.intensity = sunPower;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = above;
            RenderSettings.ambientEquatorColor = around;
            RenderSettings.ambientGroundColor = Palette.Hex("7D6450");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 120f;

            string path = $"Assets/_Game/Art/{profileName}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<Tonemapping>(profile, t => t.mode.Override(TonemappingMode.Neutral));
            Override<Bloom>(profile, b => { b.threshold.Override(1.1f); b.intensity.Override(0.4f); b.scatter.Override(0.68f); b.highQualityFiltering.Override(true); });
            Override<Vignette>(profile, v => { v.intensity.Override(0.22f); v.smoothness.Override(0.5f); });
            Override<ColorAdjustments>(profile, c => { c.saturation.Override(8f); c.contrast.Override(14f); });
            // Farblook: Schatten kippen ins Blaugrüne, Lichter ins Honiggelbe. Das hebt warmes Licht hervor, ohne das Bild einzufärben.
            Override<ShadowsMidtonesHighlights>(profile, g =>
            {
                g.shadows.Override(new Vector4(0.93f, 1f, 1.08f, 0f));
                g.midtones.Override(new Vector4(1.01f, 1f, 0.99f, 0f));
                g.highlights.Override(new Vector4(1.06f, 1f, 0.91f, 0f));
            });
            Override<WhiteBalance>(profile, w => w.temperature.Override(6f));
            Override<LightHaze>(profile, h => { h.density.Override(0.007f); h.reach.Override(40f); h.forward.Override(0.55f); });
            Override<MotionBlur>(profile, m => { m.mode.Override(MotionBlurMode.CameraAndObjects); m.quality.Override(MotionBlurQuality.Medium); m.clamp.Override(0.03f); });
            GraphicsBuilder.Reflections(profile);

            var volume = new GameObject("Stimmung").AddComponent<Volume>();
            volume.transform.SetParent(root);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return root;
        }

        static void Override<T>(VolumeProfile profile, System.Action<T> set) where T : VolumeComponent
        {
            var component = profile.Add<T>();
            component.name = typeof(T).Name;
            set(component);
            AssetDatabase.AddObjectToAsset(component, profile);
        }

        static void BuildHall()
        {
            var hall = Empty(null, "Halle");
            const float width = 14f, start = -4f, end = 38f, height = 5f;
            float middle = (start + end) * 0.5f, length = end - start;

            var tones = new System.Random(3);
            for (int x = 0; x < 7; x++)
                for (int z = 0; z < 21; z++)
                    Solid(hall, "Bodenplatte", new Vector3(1.98f, 0.3f, 1.98f), new Vector3(-6f + x * 2f, -0.15f, start + 1f + z * 2f), new[] { floor, floor, floorLight, floorDark }[tones.Next(4)], 0.02f);
            // Dichte Schicht unter den Fugen
            Solid(hall, "Untergrund", new Vector3(width + 1f, 0.3f, length + 1f), new Vector3(0f, -0.4f, middle), darkWood);

            Solid(hall, "Decke", new Vector3(width + 1f, 0.3f, length + 1f), new Vector3(0f, height + 0.15f, middle), wall);
            Solid(hall, "Rückwand", new Vector3(width + 1f, height, 0.4f), new Vector3(0f, height * 0.5f, start - 0.2f), wall);
            Solid(hall, "Stirnwand", new Vector3(width + 1f, height, 0.4f), new Vector3(0f, height * 0.5f, end + 0.2f), wall);
            Solid(hall, "Wand rechts", new Vector3(0.4f, height, length), new Vector3(width * 0.5f + 0.2f, height * 0.5f, middle), wall);
            Solid(hall, "Sockel rechts", new Vector3(0.12f, 1.1f, length), new Vector3(width * 0.5f - 0.06f, 0.55f, middle), teal);

            // Linke Wand mit Fensterband
            float left = -width * 0.5f - 0.2f;
            Solid(hall, "Brüstung", new Vector3(0.4f, 1.5f, length), new Vector3(left, 0.75f, middle), wall);
            Solid(hall, "Sockel links", new Vector3(0.12f, 1.1f, length), new Vector3(-width * 0.5f + 0.06f, 0.55f, middle), teal);
            Solid(hall, "Sturz", new Vector3(0.4f, 1f, length), new Vector3(left, 4.5f, middle), wall);
            for (int i = 0; i <= 14; i++)
            {
                bool wide = i % 2 == 0;
                Solid(hall, "Fensterpfosten", new Vector3(wide ? 0.4f : 0.16f, 2.5f, wide ? 0.9f : 0.1f), new Vector3(left, 2.75f, start + i * 3f), wide ? wall : darkWood);
            }
            Solid(hall, "Fenstersprosse", new Vector3(0.12f, 0.08f, length), new Vector3(left, 2.75f, middle), darkWood, 0.01f);

            for (float z = start + 3f; z < end; z += 4.5f)
            {
                Solid(hall, "Deckenbalken", new Vector3(width, 0.32f, 0.28f), new Vector3(0f, height - 0.16f, z), darkWood);
                Solid(hall, "Wandpfeiler", new Vector3(0.24f, height, 0.4f), new Vector3(width * 0.5f - 0.12f, height * 0.5f, z), darkWood);
            }
            foreach (float z in new[] { 1f, 9f, 18f, 27f, 34f })
            {
                Part(hall, "Lampenschirm", MeshFactory.Cylinder(8, 0.42f, 0.14f, 0.24f), teal, new Vector3(0f, 4.5f, z));
                Part(hall, "Leuchtmittel", MeshFactory.Ball(0.12f), Palette.Glow("Leuchtmittel", Palette.Lamp, 3f), new Vector3(0f, 4.38f, z));
            }

            DetailHall(hall, start, end, width, height);
            BuildOutside();

            // Kugelfang
            Solid(hall, "Kugelfang", new Vector3(width, 0.6f, 5.2f), new Vector3(0f, 1.1f, end - 1.6f), sand, 0.08f, new Vector3(-48f, 0f, 0f));
            Solid(hall, "Startlinie", new Vector3(width - 0.4f, 0.02f, 0.12f), new Vector3(0f, 0.005f, 1.5f), amber, 0.005f);
        }

        /// <summary>Leisten, Rohre, Heizkörper und Kabel, die der Halle Maßstab geben.</summary>
        static void DetailHall(Transform hall, float start, float end, float width, float height)
        {
            float middle = (start + end) * 0.5f, length = end - start, right = width * 0.5f;

            foreach (int side in new[] { -1, 1 })
            {
                Part(hall, "Abschlussleiste", MeshFactory.Box(new Vector3(0.18f, 0.07f, length), 0.02f), wood, new Vector3(side * (right - 0.09f), 1.13f, middle));
                Part(hall, "Fußleiste", MeshFactory.Box(new Vector3(0.17f, 0.14f, length), 0.02f), darkWood, new Vector3(side * (right - 0.085f), 0.07f, middle));
                for (float z = start + 0.75f; z < end; z += 1.5f)
                    Part(hall, "Kassette", MeshFactory.Box(new Vector3(0.03f, 0.72f, 1.2f), 0.012f), teal, new Vector3(side * (right - 0.13f), 0.6f, z));
            }

            for (float x = -6f; x <= 6f; x += 1.5f)
                Part(hall, "Deckenfuge", MeshFactory.Box(new Vector3(0.05f, 0.03f, length), 0.01f), sand, new Vector3(x, height - 0.01f, middle));

            Part(hall, "Fensterbank", MeshFactory.Box(new Vector3(0.5f, 0.06f, length), 0.02f), wood, new Vector3(-right - 0.08f, 1.52f, middle));
            for (int i = 0; i < 7; i++)
            {
                var heater = Empty(hall, "Heizkörper", new Vector3(-right + 0.2f, 0.62f, start + 3f + i * 6f));
                for (int fin = 0; fin < 11; fin++)
                    Part(heater, "Rippe", MeshFactory.Box(new Vector3(0.1f, 0.62f, 0.075f), 0.02f), cream, new Vector3(0f, 0f, (fin - 5) * 0.095f));
                Part(heater, "Ventil", MeshFactory.Cylinder(8, 0.03f, 0.03f, 0.08f), brass, new Vector3(0f, -0.2f, 0.58f), new Vector3(90f, 0f, 0f));
            }

            // Rohre und Kabelkanal an der rechten Wand
            var along = new Vector3(90f, 0f, 0f);
            Part(hall, "Rohr", MeshFactory.Cylinder(8, 0.07f, 0.07f, length), gunLight, new Vector3(right - 0.35f, 4.3f, middle), along);
            Part(hall, "Rohr dünn", MeshFactory.Cylinder(8, 0.035f, 0.035f, length), coral, new Vector3(right - 0.33f, 4.08f, middle), along);
            for (float z = start + 1.2f; z < end; z += 2.25f)
                Part(hall, "Schelle", MeshFactory.Box(new Vector3(0.24f, 0.36f, 0.04f), 0.01f), black, new Vector3(right - 0.32f, 4.2f, z));
            foreach (float z in new[] { 5.5f, 14.5f, 23.5f })
            {
                Part(hall, "Steigrohr", MeshFactory.Cylinder(8, 0.02f, 0.02f, 2.4f), gunLight, new Vector3(right - 0.03f, 2.9f, z));
                Part(hall, "Schaltkasten", MeshFactory.Box(new Vector3(0.12f, 0.42f, 0.3f), 0.02f), gunLight, new Vector3(right - 0.06f, 1.7f, z));
                Part(hall, "Schalter", MeshFactory.Box(new Vector3(0.03f, 0.08f, 0.05f), 0.008f), amber, new Vector3(right - 0.13f, 1.74f, z));
            }

            var colors = new[] { teal, coral, amber, navy };
            for (int i = 0; i < 5; i++)
            {
                var poster = Empty(hall, "Plakat", new Vector3(right - 0.02f, 2.45f, 2.6f + i * 6.75f));
                Fracture.Mark(poster);
                Part(poster, "Rahmen", MeshFactory.Box(new Vector3(0.04f, 1.1f, 0.8f), 0.01f), darkWood, Vector3.zero);
                Part(poster, "Blatt", MeshFactory.Box(new Vector3(0.02f, 1f, 0.7f), 0.004f), cream, new Vector3(-0.02f, 0f, 0f));
                Part(poster, "Motiv", MeshFactory.Cylinder(i % 2 == 0 ? 12 : 3, 0.24f, 0.24f, 0.01f), colors[i % 4], new Vector3(-0.035f, 0.08f, 0f), new Vector3(0f, 0f, 90f));
                Part(poster, "Zeile", MeshFactory.Box(new Vector3(0.01f, 0.05f, 0.5f), 0.002f), colors[(i + 1) % 4], new Vector3(-0.035f, -0.32f, 0f));
                Part(poster, "Zeile", MeshFactory.Box(new Vector3(0.01f, 0.03f, 0.36f), 0.002f), navy, new Vector3(-0.035f, -0.4f, 0f));
            }

            foreach (float z in new[] { 1f, 9f, 18f, 27f, 34f })
            {
                Part(hall, "Lampenkabel", MeshFactory.Cylinder(6, 0.012f, 0.012f, 0.4f), black, new Vector3(0f, 4.8f, z));
                Part(hall, "Lampenfassung", MeshFactory.Cylinder(8, 0.07f, 0.04f, 0.1f), brass, new Vector3(0f, 4.65f, z));
                Part(hall, "Lampenrand", MeshFactory.Cylinder(8, 0.44f, 0.44f, 0.025f), brass, new Vector3(0f, 4.385f, z));
            }
            for (float x = -6f; x <= 6f; x += 3f)
                Part(hall, "Bahnmarke", MeshFactory.Box(new Vector3(0.08f, 0.012f, 0.6f), 0.004f), amber, new Vector3(x, 0.004f, 1.1f));
        }

        /// <summary>Wiese, Hügel und Bäume hinter dem Fensterband. Ohne Schatten, damit die Sonne ungestört hereinfällt.</summary>
        static void BuildOutside()
        {
            var outside = Empty(null, "Draußen");
            var random = new System.Random(21);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();

            Part(outside, "Wiese", MeshFactory.Box(new Vector3(120f, 0.5f, 160f), 0.1f), meadow, new Vector3(-68f, -0.6f, 17f));
            for (int i = 0; i < 9; i++)
            {
                var hill = Part(outside, "Hügel", MeshFactory.Ball(1f), i % 2 == 0 ? leaf : meadow, new Vector3(Next(-85f, -55f), -3f, -35f + i * 13f), new Vector3(0f, Next(0f, 360f), 0f));
                hill.transform.localScale = new Vector3(Next(14f, 22f), Next(7f, 13f), Next(14f, 22f));
            }
            for (int i = 0; i < 34; i++)
            {
                var tree = Empty(outside, "Baum", new Vector3(Next(-46f, -13f), -0.4f, Next(-18f, 52f)));
                tree.localScale = Vector3.one * Next(0.8f, 1.5f);
                tree.localEulerAngles = new Vector3(0f, Next(0f, 360f), 0f);
                Part(tree, "Stamm", MeshFactory.Cylinder(6, 0.2f, 0.12f, 1.8f), darkWood, Vector3.up * 0.9f);
                if (i % 3 == 0)
                {
                    Part(tree, "Krone", MeshFactory.Ball(1.25f), leaf, new Vector3(0f, 2.7f, 0f));
                    Part(tree, "Krone", MeshFactory.Ball(0.85f), leaf, new Vector3(0.8f, 2.2f, 0.3f));
                    Part(tree, "Krone", MeshFactory.Ball(0.75f), leaf, new Vector3(-0.6f, 2.3f, -0.5f));
                }
                else
                {
                    for (int c = 0; c < 3; c++)
                        Part(tree, "Zweige", MeshFactory.Cylinder(7, 1.3f - c * 0.3f, 0.12f, 1.4f), leaf, Vector3.up * (1.9f + c * 0.85f), new Vector3(0f, c * 25f, 0f));
                }
            }
            foreach (var visual in outside.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;
        }

        static PerforatedPanel Panel(Transform parent, string name, Vector3 size, Vector3 position, Material surface, Material core, bool isWood, Vector3 euler = default)
        {
            var root = Empty(parent, name, position);
            root.localEulerAngles = euler;
            root.gameObject.AddComponent<BoxCollider>().size = size;
            var panel = root.gameObject.AddComponent<PerforatedPanel>();
            panel.size = size;
            panel.surface = surface;
            panel.core = core;
            panel.wood = isWood;
            panel.damageFactor = isWood ? 0.8f : 0.9f;
            panel.preview = Part(root, "Vorschau", MeshFactory.Box(size, 0.001f), surface, Vector3.zero);
            return panel;
        }

        /// <summary>Dünne Leiste, durch die Kugeln hindurchgehen.</summary>
        static void Trim(Transform parent, string name, Vector3 size, Vector3 position, Material material)
        {
            var trim = Solid(parent, name, size, position, material, 0.012f);
            trim.AddComponent<Penetrable>();
        }

        /// <summary>Geschlossene Tür mit Zarge. Mitte unten ist der Ursprung, Öffnung 1 x 2,1 m.</summary>
        static void MakeDoor(Transform parent, Vector3 position, float wallThickness)
        {
            var door = Empty(parent, "Tür", position);
            // Der Flügel dreht sich um die Scharniere links.
            const float hinge = -0.49f;
            var wing = Empty(door, "Türflügel", new Vector3(hinge, 0f, 0f));
            var lockPoint = Empty(wing, "Schloss", new Vector3(0.41f - hinge, 1.05f, 0f));
            var swing = wing.gameObject.AddComponent<Door>();
            swing.leaf = Panel(wing, "Türblatt", new Vector3(0.98f, 2.08f, 0.05f), new Vector3(-hinge, 1.05f, 0f), wood, rawWood, true);
            swing.lockPoint = lockPoint;
            float depth = wallThickness + 0.05f;
            Trim(door, "Zarge links", new Vector3(0.09f, 2.18f, depth), new Vector3(-0.54f, 1.09f, 0f), darkWood);
            Trim(door, "Zarge rechts", new Vector3(0.09f, 2.18f, depth), new Vector3(0.54f, 1.09f, 0f), darkWood);
            Trim(door, "Zarge oben", new Vector3(1.17f, 0.09f, depth), new Vector3(0f, 2.14f, 0f), darkWood);
            foreach (int side in new[] { -1, 1 })
            {
                Part(wing, "Beschlag", MeshFactory.Box(new Vector3(0.05f, 0.2f, 0.012f), 0.004f), brass, new Vector3(0.41f - hinge, 1.03f, side * 0.03f));
                Part(wing, "Klinke", MeshFactory.Box(new Vector3(0.13f, 0.024f, 0.022f), 0.006f), brass, new Vector3(0.36f - hinge, 1.06f, side * 0.065f));
                Part(wing, "Klinkenhals", MeshFactory.Cylinder(8, 0.011f, 0.011f, 0.04f), brass, new Vector3(0.41f - hinge, 1.06f, side * 0.048f), new Vector3(90f, 0f, 0f));
            }
            foreach (float y in new[] { 0.3f, 1.05f, 1.8f })
                Part(door, "Scharnier", MeshFactory.Cylinder(8, 0.014f, 0.014f, 0.11f), brass, new Vector3(-0.49f, y, -0.035f));
        }

        static void PlaceProps()
        {
            var props = Empty(null, "Einrichtung");

            // Zimmer links aus echtem Trockenbau, mit Tür. Dahinter steht jemand.
            const float back = 13.4f, thick = 0.12f;
            Panel(props, "Trockenbau links", new Vector3(0.62f, 2.7f, thick), new Vector3(-6.6f, 1.35f, back), cream, plaster, false);
            MakeDoor(props, new Vector3(-5.7f, 0f, back), thick);
            Panel(props, "Trockenbau Sturz", new Vector3(1.18f, 0.52f, thick), new Vector3(-5.7f, 2.44f, back), cream, plaster, false);
            Panel(props, "Trockenbau hinten", new Vector3(5.8f, 2.7f, thick), new Vector3(-2.21f, 1.35f, back), cream, plaster, false);
            Panel(props, "Trockenbau Seite", new Vector3(2.4f, 2.7f, thick), new Vector3(0.63f, 1.35f, 12.14f), cream, plaster, false, new Vector3(0f, 90f, 0f));
            Trim(props, "Wandleiste", new Vector3(5.8f, 0.14f, thick + 0.04f), new Vector3(-2.21f, 0.07f, back), darkWood);
            Trim(props, "Wandkrone", new Vector3(7.65f, 0.07f, thick + 0.05f), new Vector3(-3.12f, 2.73f, back), wood);

            // Freie Bahn rechts: Trockenbau mit Tür zum Testen, eine Puppe dahinter
            Panel(props, "Testwand", new Vector3(0.9f, 2.4f, thick), new Vector3(4.62f, 1.2f, 12f), cream, plaster, false);
            MakeDoor(props, new Vector3(5.66f, 0f, 12f), thick);
            Trim(props, "Testwand Leiste", new Vector3(0.9f, 0.12f, thick + 0.04f), new Vector3(4.62f, 0.06f, 12f), darkWood);

            var rug = Empty(props, "Teppich", new Vector3(-3.2f, 0f, 10.2f));
            Solid(rug, "Fläche", new Vector3(4.4f, 0.03f, 3f), new Vector3(0f, 0.01f, 0f), teal, 0.01f).AddComponent<Surface>().kind = SurfaceKind.Teppich;
            Part(rug, "Streifen", MeshFactory.Box(new Vector3(4f, 0.006f, 0.14f), 0.002f), cream, new Vector3(0f, 0.026f, 1.2f));
            Part(rug, "Streifen", MeshFactory.Box(new Vector3(4f, 0.006f, 0.14f), 0.002f), cream, new Vector3(0f, 0.026f, -1.2f));
            for (int i = -2; i <= 2; i++)
                Part(rug, "Raute", MeshFactory.Box(new Vector3(0.42f, 0.006f, 0.42f), 0.002f), amber, new Vector3(i * 0.8f, 0.026f, 0f), new Vector3(0f, 45f, 0f));
            for (int i = 0; i < 22; i++)
                foreach (int side in new[] { -1, 1 })
                    Part(rug, "Franse", MeshFactory.Box(new Vector3(0.1f, 0.01f, 0.03f), 0.003f), cream, new Vector3(side * 2.24f, 0.012f, -1.4f + i * 0.133f));

            Crate(props, new Vector3(-5.6f, 0f, 8.2f), 0.95f, 8f);
            Crate(props, new Vector3(-5.5f, 0.95f, 8.3f), 0.6f, -14f);
            Crate(props, new Vector3(-0.2f, 0f, 9f), 0.9f, 20f);
            Crate(props, new Vector3(6f, 0f, 16.8f), 1.1f, 5f);
            Crate(props, new Vector3(5.9f, 0f, 20.6f), 1.1f, -9f);
            Crate(props, new Vector3(-5.8f, 0f, 22f), 1.2f, 12f);
            Crate(props, new Vector3(-4.5f, 0f, 22.4f), 0.8f, -20f);
            Barrel(props, new Vector3(-3.4f, 0f, 21.6f), teal);
            Barrel(props, new Vector3(-2.7f, 0f, 22.2f), coral);
            Barrel(props, new Vector3(6.3f, 0f, 23.9f), teal);

            // Regal mit zerbrechlicher Deko
            var shelf = Empty(props, "Regal", new Vector3(-2.8f, 0f, back - thick * 0.5f - 0.16f));
            Fracture.Mark(shelf);
            foreach (float y in new[] { 1.25f, 1.85f })
            {
                Trim(shelf, "Brett", new Vector3(3f, 0.05f, 0.3f), new Vector3(0f, y, 0f), wood);
                foreach (float x in new[] { -1.2f, 0f, 1.2f })
                    Part(shelf, "Winkel", MeshFactory.Profile("Winkel", new[] { new Vector2(0.14f, 0f), new Vector2(-0.12f, 0f), new Vector2(0.14f, -0.2f) }, 0.03f), black, new Vector3(x, y - 0.03f, 0f));
            }
            for (int i = 0; i < 6; i++) Vase(shelf, new Vector3(-1.25f + i * 0.5f, 1.275f, 0f), i);
            for (int i = 0; i < 5; i++) Vase(shelf, new Vector3(-1f + i * 0.5f, 1.875f, 0f), i + 2);

            var table = Empty(props, "Tisch", new Vector3(3.6f, 0f, 7.6f));
            Fracture.Mark(table);
            Trim(table, "Platte", new Vector3(1.7f, 0.06f, 0.8f), new Vector3(0f, 0.87f, 0f), wood);
            Trim(table, "Zarge", new Vector3(1.5f, 0.1f, 0.04f), new Vector3(0f, 0.79f, -0.33f), darkWood);
            Trim(table, "Querstrebe", new Vector3(1.4f, 0.05f, 0.05f), new Vector3(0f, 0.25f, 0f), darkWood);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Trim(table, "Bein", new Vector3(0.08f, 0.84f, 0.08f), new Vector3(x * 0.74f, 0.42f, z * 0.32f), darkWood);
            for (int i = 0; i < 4; i++) Vase(table, new Vector3(-0.6f + i * 0.4f, 0.9f, 0f), i);

            // Stahlplatten: Funken und metallischer Klang
            for (int i = 0; i < 3; i++)
            {
                var stand = Empty(props, "Stahlplatte", new Vector3(2.6f + i * 1.1f, 0f, 22.5f));
                Solid(stand, "Pfosten", new Vector3(0.07f, 1.3f, 0.07f), new Vector3(0f, 0.65f, 0.05f), darkWood, 0.01f);
                Solid(stand, "Fuß", new Vector3(0.5f, 0.06f, 0.4f), new Vector3(0f, 0.03f, 0.05f), darkWood, 0.015f);
                Solid(stand, "Platte", new Vector3(0.46f, 0.6f, 0.05f), new Vector3(0f, 1.5f, 0f), gunLight, 0.02f).AddComponent<Surface>();
                Part(stand, "Zielring", MeshFactory.Ring(16, 0.17f, 0.13f, 0.01f), amber, new Vector3(0f, 1.5f, -0.027f));
                Part(stand, "Zielpunkt", MeshFactory.Cylinder(12, 0.05f, 0.05f, 0.01f), amber, new Vector3(0f, 1.5f, -0.027f), new Vector3(90f, 0f, 0f));
            }

            StartArea(props);
            Board(props, new Vector3(-3.7f, 0f, 3.3f), 142f);
        }

        /// <summary>Gemütliche Ecke am Start: Werkbank, Sessel, Radio, Pflanze.</summary>
        static void StartArea(Transform props)
        {
            var bench = Empty(props, "Werkbank", new Vector3(5.2f, 0f, -3.3f));
            Solid(bench, "Platte", new Vector3(3f, 0.09f, 0.75f), new Vector3(0f, 0.9f, 0f), wood, 0.02f);
            foreach (int x in new[] { -1, 1 }) Solid(bench, "Schrank", new Vector3(0.7f, 0.85f, 0.65f), new Vector3(x * 1.1f, 0.43f, 0f), teal, 0.02f);
            foreach (int x in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                {
                    Part(bench, "Schublade", MeshFactory.Box(new Vector3(0.6f, 0.23f, 0.03f), 0.01f), teal, new Vector3(x * 1.1f, 0.17f + i * 0.26f, 0.33f));
                    Part(bench, "Griff", MeshFactory.Box(new Vector3(0.16f, 0.02f, 0.03f), 0.006f), brass, new Vector3(x * 1.1f, 0.2f + i * 0.26f, 0.355f));
                }
            Part(bench, "Matte", MeshFactory.Box(new Vector3(0.9f, 0.012f, 0.45f), 0.004f), navy, new Vector3(0f, 0.95f, 0.06f));
            Armoury(bench);
            for (int i = 0; i < 2; i++)
            {
                var chest = Empty(bench, "Munitionskiste", new Vector3(0.7f + i * 0.31f, 1.035f, -0.2f));
                chest.localEulerAngles = new Vector3(0f, 4f - i * 9f, 0f);
                Part(chest, "Kasten", MeshFactory.Box(new Vector3(0.28f, 0.18f, 0.16f), 0.015f), sleeve, Vector3.zero);
                Part(chest, "Verschluss", MeshFactory.Box(new Vector3(0.05f, 0.05f, 0.02f), 0.005f), brass, new Vector3(0f, 0.035f, 0.085f));
            }
            Part(bench, "Becher", MeshFactory.Cylinder(10, 0.035f, 0.042f, 0.1f), coral, new Vector3(-0.62f, 0.995f, 0.1f));
            var radio = Empty(bench, "Radio", new Vector3(-1.05f, 1.06f, 0f));
            Part(radio, "Gehäuse", MeshFactory.Box(new Vector3(0.36f, 0.22f, 0.13f), 0.025f), leather, Vector3.zero);
            Part(radio, "Lautsprecher", MeshFactory.Cylinder(12, 0.075f, 0.075f, 0.01f), sand, new Vector3(-0.08f, 0f, 0.068f), new Vector3(90f, 0f, 0f));
            Part(radio, "Skala", MeshFactory.Box(new Vector3(0.12f, 0.05f, 0.01f), 0.003f), Palette.Glow("Skala", Palette.Amber, 1f), new Vector3(0.09f, 0.05f, 0.068f));
            foreach (float x in new[] { 0.055f, 0.125f }) Part(radio, "Knopf", MeshFactory.Cylinder(10, 0.018f, 0.018f, 0.02f), brass, new Vector3(x, -0.04f, 0.072f), new Vector3(90f, 0f, 0f));
            Part(radio, "Antenne", MeshFactory.Cylinder(6, 0.004f, 0.003f, 0.22f), gunLight, new Vector3(0.18f, 0.2f, -0.02f), new Vector3(0f, 0f, -22f));

            var chair = Empty(props, "Sessel", new Vector3(-5.2f, 0f, -2.6f));
            chair.localEulerAngles = new Vector3(0f, 38f, 0f);
            Fracture.Mark(chair);
            Solid(chair, "Sitz", new Vector3(0.8f, 0.26f, 0.75f), new Vector3(0f, 0.32f, 0f), leather, 0.06f);
            Solid(chair, "Lehne", new Vector3(0.8f, 0.75f, 0.2f), new Vector3(0f, 0.7f, -0.38f), leather, 0.07f, new Vector3(-10f, 0f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Solid(chair, "Armlehne", new Vector3(0.17f, 0.36f, 0.78f), new Vector3(side * 0.45f, 0.46f, 0f), leather, 0.05f);
                foreach (int z in new[] { -1, 1 }) Part(chair, "Fuß", MeshFactory.Cylinder(6, 0.02f, 0.035f, 0.18f), darkWood, new Vector3(side * 0.38f, 0.09f, z * 0.3f));
            }
            Part(chair, "Kissen", MeshFactory.Box(new Vector3(0.42f, 0.36f, 0.12f), 0.05f), amber, new Vector3(0.1f, 0.6f, -0.2f), new Vector3(-18f, 0f, 12f));

            var plant = Empty(props, "Pflanze", new Vector3(-6.3f, 0f, 0.6f));
            Fracture.Mark(plant);
            Solid(plant, "Topf", new Vector3(0.42f, 0.4f, 0.42f), new Vector3(0f, 0.2f, 0f), coral, 0.05f);
            Part(plant, "Erde", MeshFactory.Box(new Vector3(0.34f, 0.04f, 0.34f), 0.01f), darkWood, new Vector3(0f, 0.4f, 0f));
            for (int i = 0; i < 11; i++)
            {
                float turn = i * 137f, tilt = 18f + i % 4 * 13f;
                var rotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                var frond = Part(plant, "Blatt", MeshFactory.Diamond(new Vector3(0.075f, 0.45f, 0.012f)), leaf, new Vector3(0f, 0.42f, 0f) + rotation * Vector3.up * 0.42f);
                frond.transform.localRotation = rotation;
            }
        }

        /// <summary>Macht aus der Werkbank die Waffenwerkbank: Lochwand mit Haken für alle Waffen, Schraubstock, Putzzeug, Arbeitslampe.</summary>
        static void Armoury(Transform bench)
        {
            const float wallAt = -0.36f;
            var board = Palette.Lit("Lochwand", Palette.Hex("6E7F86"), 0.08f);
            Solid(bench, "Lochwand", new Vector3(2.9f, 1.42f, 0.03f), new Vector3(0f, 1.69f, wallAt), board, 0.006f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(bench, "Rahmen hoch", MeshFactory.Box(new Vector3(0.06f, 1.5f, 0.05f), 0.008f), darkWood, new Vector3(side * 1.47f, 1.69f, wallAt));
                Part(bench, "Rahmen quer", MeshFactory.Box(new Vector3(3f, 0.06f, 0.05f), 0.008f), darkWood, new Vector3(0f, 1.69f + side * 0.72f, wallAt));
            }
            for (int row = 0; row < 10; row++)
                for (int i = 0; i < 21; i++) Part(bench, "Loch", MeshFactory.Box(new Vector3(0.012f, 0.012f, 0.002f), 0.0005f), black, new Vector3(-1.35f + i * 0.135f, 1.1f + row * 0.135f, wallAt + 0.0155f));

            // Sechs lange Waffen in zwei Spalten, darunter die beiden kurzen. Die Mündung zeigt nach links.
            var station = bench.gameObject.AddComponent<Workbench>();
            var places = new[] { new Vector2(0.72f, 2.2f), new Vector2(-0.72f, 2.2f), new Vector2(0.72f, 1.83f), new Vector2(-0.72f, 1.83f), new Vector2(0.72f, 1.46f), new Vector2(-0.72f, 1.46f), new Vector2(0.24f, 1.2f), new Vector2(-0.24f, 1.2f) };
            station.hooks = new Transform[places.Length];
            for (int i = 0; i < places.Length; i++)
            {
                bool small = i > 5;
                station.hooks[i] = Empty(bench, "Waffenplatz", new Vector3(places[i].x, places[i].y, wallAt + 0.03f));
                station.hooks[i].localEulerAngles = new Vector3(0f, 90f, 0f);
                foreach (int side in new[] { -1, 1 })
                    Part(bench, "Haken", MeshFactory.Cylinder(6, 0.007f, 0.007f, 0.09f), brass, new Vector3(places[i].x + side * (small ? 0.05f : 0.17f), places[i].y - 0.03f, wallAt + 0.05f), new Vector3(90f, 0f, 0f));
            }

            // Schraubstock vorn rechts
            var vice = Empty(bench, "Schraubstock", new Vector3(-0.66f, 0.945f, 0.2f));
            Part(vice, "Fuß", MeshFactory.Box(new Vector3(0.16f, 0.05f, 0.18f), 0.01f), gun, new Vector3(0f, 0.025f, 0f));
            Part(vice, "Backe", MeshFactory.Box(new Vector3(0.15f, 0.1f, 0.06f), 0.01f), coral, new Vector3(0f, 0.1f, -0.045f));
            Part(vice, "Backe", MeshFactory.Box(new Vector3(0.15f, 0.1f, 0.05f), 0.01f), coral, new Vector3(0f, 0.1f, 0.055f));
            Part(vice, "Spindel", MeshFactory.Cylinder(8, 0.013f, 0.013f, 0.12f), gunLight, new Vector3(0f, 0.085f, 0.13f), new Vector3(90f, 0f, 0f));
            Part(vice, "Knebel", MeshFactory.Cylinder(6, 0.007f, 0.007f, 0.17f), gunLight, new Vector3(0f, 0.085f, 0.185f), new Vector3(0f, 0f, 78f));

            // Auf der Matte liegt, womit man gerade arbeitet.
            Part(bench, "Putzstock", MeshFactory.Cylinder(6, 0.004f, 0.004f, 0.62f), brass, new Vector3(0.02f, 0.962f, 0.22f), new Vector3(0f, 6f, 90f));
            foreach (int i in new[] { 0, 1, 2 })
            {
                Part(bench, "Schraubendreher", MeshFactory.Cylinder(6, 0.012f, 0.014f, 0.09f), i == 1 ? teal : amber, new Vector3(0.24f + i * 0.055f, 0.968f, 0.08f), new Vector3(90f, 8f - i * 7f, 0f));
                Part(bench, "Klinge", MeshFactory.Cylinder(6, 0.004f, 0.004f, 0.1f), gunLight, new Vector3(0.24f + i * 0.055f - 0.012f * (1 - i), 0.968f, -0.015f), new Vector3(90f, 8f - i * 7f, 0f));
            }
            Part(bench, "Schale", MeshFactory.Box(new Vector3(0.17f, 0.022f, 0.11f), 0.008f), gunLight, new Vector3(-0.27f, 0.966f, 0f));
            for (int i = 0; i < 6; i++) Part(bench, "Schraube", MeshFactory.Cylinder(6, 0.007f, 0.007f, 0.012f), brass, new Vector3(-0.32f + i % 3 * 0.045f, 0.982f, -0.02f + i / 3 * 0.04f));
            Part(bench, "Ölflasche", MeshFactory.Cylinder(8, 0.025f, 0.025f, 0.1f), coral, new Vector3(-0.12f, 1.005f, -0.08f));
            Part(bench, "Tülle", MeshFactory.Cylinder(6, 0.012f, 0.004f, 0.05f), cream, new Vector3(-0.12f, 1.08f, -0.08f));
            Part(bench, "Lappen", MeshFactory.Box(new Vector3(0.18f, 0.014f, 0.13f), 0.005f), cream, new Vector3(-0.3f, 0.963f, 0.17f), new Vector3(0f, 24f, 0f));

            // Leuchtleiste über der Lochwand
            Part(bench, "Leuchte", MeshFactory.Box(new Vector3(1.7f, 0.05f, 0.1f), 0.012f), black, new Vector3(0f, 2.5f, wallAt + 0.16f));
            foreach (int side in new[] { -1, 1 }) Part(bench, "Arm", MeshFactory.Box(new Vector3(0.03f, 0.03f, 0.17f), 0.005f), black, new Vector3(side * 0.6f, 2.5f, wallAt + 0.08f));
            Part(bench, "Leuchtband", MeshFactory.Box(new Vector3(1.6f, 0.012f, 0.06f), 0.003f), Palette.Glow("Werkbanklicht", Palette.Lamp, 1.8f), new Vector3(0f, 2.472f, wallAt + 0.16f));
            var light = Empty(bench, "Arbeitslicht", new Vector3(0f, 2.55f, 1.05f)).gameObject.AddComponent<Light>();
            light.transform.localEulerAngles = new Vector3(40f, 180f, 0f);
            light.type = LightType.Spot;
            light.spotAngle = 130f;
            light.innerSpotAngle = 10f;
            light.range = 4.5f;
            light.color = Palette.Lamp;
            light.intensity = 7f;
            light.shadows = LightShadows.None;
        }

        /// <summary>Einsatztafel gleich beim Start: Fotos der Einsatzorte, Notizen und Faden auf Kork. Die Vorderseite zeigt nach +Z.</summary>
        static void Board(Transform parent, Vector3 position, float turn)
        {
            // Höchstens drei Fotos je Reihe. Der Kork wächst mit der Zahl der Einsätze, damit immer alle daraufpassen.
            const float across = 0.86f, down = 0.57f, scale = 0.9f, bottom = 0.82f;
            int count = Pictures.Length, columns = Mathf.Min(count, 3), rows = (count + columns - 1) / columns, last = count - (rows - 1) * columns;
            bool full = last == columns; // dann bleibt neben den Fotos kein Platz für Zettel, sie hängen darunter
            float width = Mathf.Max(2f, columns * across + 0.14f), high = rows * down + (full ? 0.36f : 0.1f), middle = bottom + high * 0.5f, top = bottom + high;

            var board = Empty(parent, "Einsatztafel", position);
            board.localEulerAngles = new Vector3(0f, turn, 0f);
            foreach (int side in new[] { -1, 1 })
            {
                Solid(board, "Ständer", new Vector3(0.08f, top + 0.12f, 0.08f), new Vector3(side * (width * 0.5f + 0.04f), (top + 0.12f) * 0.5f, 0f), darkWood, 0.012f);
                Solid(board, "Standfuß", new Vector3(0.1f, 0.08f, 0.7f), new Vector3(side * (width * 0.5f + 0.04f), 0.04f, 0f), darkWood, 0.015f);
            }
            var cork = Palette.Lit("Kork", Palette.Hex("C99B62"), 0.02f);
            Solid(board, "Kork", new Vector3(width, high, 0.05f), new Vector3(0f, middle, 0f), cork, 0.008f);
            foreach (int side in new[] { -1, 1 }) Part(board, "Rahmen", MeshFactory.Box(new Vector3(width + 0.08f, 0.07f, 0.08f), 0.012f), wood, new Vector3(0f, middle + side * (high * 0.5f + 0.01f), 0f));
            Part(board, "Schild", MeshFactory.Box(new Vector3(0.9f, 0.16f, 0.03f), 0.01f), teal, new Vector3(0f, top + 0.12f, 0.02f));
            Part(board, "Schildstreifen", MeshFactory.Box(new Vector3(0.62f, 0.035f, 0.01f), 0.003f), amber, new Vector3(0f, top + 0.12f, 0.038f));

            var pins = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                int row = i / columns, inRow = row == rows - 1 ? last : columns, at = i % columns;
                if (row % 2 == 1) at = inRow - 1 - at; // jede zweite Reihe läuft zurück, so bleibt der Faden kurz
                var photo = Empty(board, "Foto", new Vector3(((inRow - 1) * 0.5f - at) * across, top - 0.05f - (row + 0.5f) * down, 0.032f));
                photo.localEulerAngles = new Vector3(0f, 180f, new[] { 1.6f, -1.2f, 2f, -1.8f, 1.1f }[i % 5]);
                photo.localScale = Vector3.one * scale;
                pins[i] = photo.localPosition + new Vector3(0f, 0.25f * scale, 0.018f);
                Part(photo, "Papier", MeshFactory.Box(new Vector3(0.88f, 0.55f, 0.008f), 0.002f), cream, Vector3.zero);
                Quad(photo, Pictures[i], new Vector3(0f, 0.015f, -0.006f), new Vector2(0.8f, 0.45f));
                Part(photo, "Nadel", MeshFactory.Ball(0.018f), coral, new Vector3(0f, 0.25f, -0.012f));
            }
            var notes = new[] { amber, cream, teal, coral };
            float edge = (width * 0.5f + last * across * 0.5f) * 0.5f;
            for (int i = 0; i < notes.Length; i++)
            {
                var at = full ? new Vector2((i - 1.5f) * width / 4.6f, bottom + 0.15f + i % 2 * 0.02f) : new Vector2((i % 2 == 0 ? -1f : 1f) * edge, bottom + 0.17f + i / 2 * 0.24f);
                var note = Empty(board, "Notiz", new Vector3(at.x, at.y, 0.03f));
                note.localEulerAngles = new Vector3(0f, 0f, i * 23f % 11f - 5f);
                note.localScale = new Vector3(0.9f, 0.9f, 1f);
                Part(note, "Zettel", MeshFactory.Box(new Vector3(0.24f, 0.2f, 0.006f), 0.002f), notes[i], Vector3.zero);
                for (int line = 0; line < 3; line++) Part(note, "Zeile", MeshFactory.Box(new Vector3(0.16f - line * 0.03f, 0.012f, 0.004f), 0.001f), navy, new Vector3(-0.01f, 0.05f - line * 0.045f, 0.004f));
            }
            for (int i = 1; i < count; i++)
            {
                var along = pins[i] - pins[i - 1];
                Part(board, "Faden", MeshFactory.Box(new Vector3(1f, 0.006f, 0.004f), 0.001f), coral, (pins[i] + pins[i - 1]) * 0.5f, new Vector3(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg)).transform.localScale = new Vector3(along.magnitude, 1f, 1f);
            }
            board.gameObject.AddComponent<MissionBoard>();
        }

        /// <summary>Foto als Fläche mit Textur, sichtbar von -Z.</summary>
        static void Quad(Transform parent, string picture, Vector3 position, Vector2 size)
        {
            var texture = PictureAsset(picture);
            var paper = Palette.Lit("Foto " + picture, Color.white, 0.1f);
            paper.SetTexture("_BaseMap", texture);
            string path = $"Assets/_Game/Art/Meshes/Foto.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) AssetDatabase.CreateAsset(mesh = new Mesh { name = "Foto" }, path);
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            EditorUtility.SetDirty(mesh);
            Part(parent, "Bild", mesh, paper, position).transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        static void Barrel(Transform parent, Vector3 position, Material material)
        {
            var barrel = Part(parent, "Fass", MeshFactory.Cylinder(12, 0.29f, 0.29f, 0.86f), material, position + Vector3.up * 0.44f);
            var shape = barrel.AddComponent<CapsuleCollider>();
            shape.radius = 0.29f;
            shape.height = 0.88f;
            barrel.AddComponent<Surface>();
            foreach (float y in new[] { -0.42f, -0.14f, 0.14f, 0.42f }) Part(barrel.transform, "Sicke", MeshFactory.Cylinder(12, 0.305f, 0.305f, 0.035f), material, Vector3.up * y);
            Part(barrel.transform, "Deckel", MeshFactory.Cylinder(12, 0.26f, 0.26f, 0.01f), gunLight, Vector3.up * 0.44f);
            Part(barrel.transform, "Spund", MeshFactory.Cylinder(8, 0.035f, 0.035f, 0.03f), brass, new Vector3(0.14f, 0.45f, 0f));
        }

        static void Crate(Transform parent, Vector3 position, float size, float turn)
        {
            var crate = Solid(parent, "Kiste", Vector3.one * size, position + Vector3.up * (size * 0.5f), wood, 0.02f, new Vector3(0f, turn, 0f));
            crate.AddComponent<Surface>().kind = SurfaceKind.Holz;
            float half = size * 0.5f, bar = size * 0.11f, lift = 0.012f;
            for (int side = 0; side < 4; side++)
            {
                var face = Empty(crate.transform, "Seite");
                face.localEulerAngles = new Vector3(0f, side * 90f, 0f);
                foreach (int s in new[] { -1, 1 })
                {
                    Part(face, "Rahmen quer", MeshFactory.Box(new Vector3(size * 1.03f, bar, 0.04f), 0.008f), darkWood, new Vector3(0f, s * (half - bar * 0.5f), half + lift));
                    Part(face, "Rahmen hoch", MeshFactory.Box(new Vector3(bar, size, 0.036f), 0.008f), darkWood, new Vector3(s * (half - bar * 0.5f), 0f, half + lift));
                    Part(face, "Fuge", MeshFactory.Box(new Vector3(size * 0.78f, 0.012f, 0.004f), 0.001f), darkWood, new Vector3(0f, s * size * 0.13f, half));
                    foreach (int t in new[] { -1, 1 })
                        Part(face, "Nagel", MeshFactory.Cylinder(6, 0.012f, 0.012f, 0.01f), gunLight, new Vector3(s * (half - bar * 0.5f), t * (half - bar * 0.5f), half + lift + 0.02f), new Vector3(90f, 0f, 0f));
                }
                Part(face, "Strebe", MeshFactory.Box(new Vector3(size * 1.05f, bar * 0.8f, 0.026f), 0.006f), darkWood, new Vector3(0f, 0f, half + lift * 0.7f), new Vector3(0f, 0f, 45f));
            }
        }

        static void Vase(Transform parent, Vector3 position, int variant)
        {
            var materials = new[] { teal, amber, glass, darkWood };
            var material = materials[variant % materials.Length];
            bool bottle = variant % 2 == 0;
            float height = bottle ? 0.24f : 0.17f;

            var root = Empty(parent, bottle ? "Flasche" : "Vase", position);
            if (bottle)
            {
                Part(root, "Körper", MeshFactory.Cylinder(7, 0.05f, 0.05f, 0.16f), material, Vector3.up * 0.08f);
                Part(root, "Hals", MeshFactory.Cylinder(7, 0.045f, 0.018f, 0.05f), material, Vector3.up * 0.185f);
                Part(root, "Öffnung", MeshFactory.Cylinder(7, 0.018f, 0.02f, 0.05f), material, Vector3.up * 0.235f);
            }
            else
            {
                Part(root, "Bauch", MeshFactory.Cylinder(7, 0.05f, 0.085f, 0.09f), material, Vector3.up * 0.045f);
                Part(root, "Rand", MeshFactory.Cylinder(7, 0.085f, 0.05f, 0.08f), material, Vector3.up * 0.13f);
            }
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.center = Vector3.up * (height * 0.5f);
            shape.size = new Vector3(0.15f, height, 0.15f);
            root.gameObject.layer = Layers.Target;
            root.gameObject.AddComponent<Breakable>().shardColor = material.GetColor("_BaseColor");
        }

        // --- Zielpuppe ---------------------------------------------------------

        static TargetDummy BuildDummyPrefab()
        {
            var root = Figure("Zielpuppe", jacket, jacketDark, trousers, coral, new string[0]);
            MeshMerger.Merge(root, "Zielpuppe");
            SetLayer(root, Layers.Target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/Zielpuppe.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<TargetDummy>();
        }

        /// <summary>Gelenkfigur mit Trefferflächen und Ragdoll. without lässt Kleidungsteile weg.</summary>
        static GameObject Figure(string figureName, Material jacket, Material jacketDark, Material trousers, Material hat, string[] without)
        {
            var root = new GameObject(figureName);
            var dummy = root.AddComponent<TargetDummy>();
            var bones = new List<Hitbox>();

            Hitbox Bone(string name, Transform parent, Vector3 joint, Vector3 size, Vector3 center, float mass, float damage, Material material, float taper = 1f)
            {
                var bone = Empty(parent, name);
                bone.position = joint;
                Part(bone, "Form", MeshFactory.Box(size, 0.03f, taper), material, center);
                var shape = bone.gameObject.AddComponent<BoxCollider>();
                shape.center = center;
                shape.size = size;
                var body = bone.gameObject.AddComponent<Rigidbody>();
                body.mass = mass;
                body.linearDamping = 0.05f;
                body.angularDamping = 0.25f;
                var box = bone.gameObject.AddComponent<Hitbox>();
                box.owner = dummy;
                box.body = body;
                box.damageFactor = damage;
                bones.Add(box);
                return box;
            }

            // low und high sind Drehungen des Knochens um die Achse: Hängendes schwingt bei Plus nach vorne, Aufrechtes nach hinten.
            // Unity zählt am Gelenk andersherum, deshalb werden die Grenzen getauscht.
            void Joint(Hitbox bone, Hitbox to, Vector3 axis, Vector3 swing, float low, float high, float side, float twist)
            {
                var joint = bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = to.body;
                joint.axis = axis;
                joint.swingAxis = swing;
                joint.lowTwistLimit = new SoftJointLimit { limit = -high };
                joint.highTwistLimit = new SoftJointLimit { limit = -low };
                joint.swing1Limit = new SoftJointLimit { limit = side };
                joint.swing2Limit = new SoftJointLimit { limit = twist };
                joint.enableProjection = true;
                joint.enablePreprocessing = false;
            }

            void Add(Hitbox bone, string name, Mesh mesh, Material material, Vector3 position, Vector3 euler = default)
            {
                if (!without.Contains(name)) Part(bone.transform, name, mesh, material, position, euler);
            }
            var flat = new Vector3(90f, 0f, 0f);
            var hands = without.Contains("Handschuhe") ? skin : black;

            // Die Puppe schaut entlang -Z, also zum Spieler. Vorne ist deshalb -Z.
            var pelvis = Bone("Becken", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.31f, 0.2f, 0.21f), Vector3.zero, 12f, 1f, trousers);
            Add(pelvis, "Gürtel", MeshFactory.Box(new Vector3(0.335f, 0.055f, 0.235f), 0.02f), leather, new Vector3(0f, 0.075f, 0f));
            Add(pelvis, "Schnalle", MeshFactory.Box(new Vector3(0.06f, 0.045f, 0.02f), 0.006f), brass, new Vector3(0f, 0.075f, -0.12f));
            foreach (float x in new[] { -0.12f, 0.12f }) Add(pelvis, "Gürteltasche", MeshFactory.Box(new Vector3(0.075f, 0.1f, 0.05f), 0.014f), black, new Vector3(x, 0.045f, -0.13f));
            Add(pelvis, "Holster", MeshFactory.Box(new Vector3(0.045f, 0.17f, 0.09f), 0.014f), leather, new Vector3(0.18f, -0.03f, 0f));
            Add(pelvis, "Pistolengriff", MeshFactory.Box(new Vector3(0.03f, 0.07f, 0.045f), 0.01f), black, new Vector3(0.18f, 0.08f, 0.02f), new Vector3(20f, 0f, 0f));

            var chest = Bone("Brust", pelvis.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.4f, 0.42f, 0.24f), new Vector3(0f, 0.22f, 0f), 20f, 1.15f, jacket, 1.1f);
            Add(chest, "Jackensaum", MeshFactory.Box(new Vector3(0.385f, 0.06f, 0.255f), 0.02f), jacketDark, new Vector3(0f, 0.035f, 0f));
            Add(chest, "Schultern", MeshFactory.Box(new Vector3(0.47f, 0.09f, 0.2f), 0.035f, 0.8f), jacket, new Vector3(0f, 0.41f, 0f));
            Add(chest, "Kragen", MeshFactory.Cylinder(8, 0.1f, 0.085f, 0.07f), jacketDark, new Vector3(0f, 0.465f, 0f));
            Add(chest, "Weste vorn", MeshFactory.Box(new Vector3(0.32f, 0.3f, 0.05f), 0.02f), navy, new Vector3(0f, 0.22f, -0.135f));
            Add(chest, "Weste hinten", MeshFactory.Box(new Vector3(0.32f, 0.32f, 0.05f), 0.02f), navy, new Vector3(0f, 0.22f, 0.135f));
            foreach (int side in new[] { -1, 1 })
            {
                Add(chest, "Träger", MeshFactory.Box(new Vector3(0.06f, 0.035f, 0.29f), 0.01f), navy, new Vector3(side * 0.12f, 0.435f, 0f));
                Add(chest, "Seitengurt", MeshFactory.Box(new Vector3(0.02f, 0.06f, 0.26f), 0.006f), black, new Vector3(side * 0.212f, 0.17f, 0f));
            }
            for (int i = -1; i <= 1; i++)
            {
                Add(chest, "Magazintasche", MeshFactory.Box(new Vector3(0.085f, 0.13f, 0.045f), 0.012f), black, new Vector3(i * 0.096f, 0.145f, -0.175f));
                Add(chest, "Lasche", MeshFactory.Box(new Vector3(0.09f, 0.035f, 0.052f), 0.008f), navy, new Vector3(i * 0.096f, 0.215f, -0.176f));
            }
            Add(chest, "Zielmarke", MeshFactory.Cylinder(12, 0.042f, 0.042f, 0.015f), amber, new Vector3(-0.09f, 0.305f, -0.162f), flat);
            Add(chest, "Funkgerät", MeshFactory.Box(new Vector3(0.05f, 0.1f, 0.035f), 0.008f), black, new Vector3(0.115f, 0.31f, -0.17f));
            Add(chest, "Antenne", MeshFactory.Cylinder(6, 0.005f, 0.004f, 0.15f), black, new Vector3(0.13f, 0.42f, -0.17f));
            Add(chest, "Rucksack", MeshFactory.Box(new Vector3(0.26f, 0.3f, 0.11f), 0.03f), trousers, new Vector3(0f, 0.22f, 0.2f));
            Joint(chest, pelvis, Vector3.right, Vector3.forward, -48f, 14f, 24f, 24f);

            var head = Bone("Kopf", chest.transform, new Vector3(0f, 1.52f, 0f), new Vector3(0.19f, 0.24f, 0.21f), new Vector3(0f, 0.14f, 0f), 5f, 3f, skin, 0.94f);
            head.head = true;
            Add(head, "Hals", MeshFactory.Cylinder(8, 0.06f, 0.055f, 0.1f), skin, new Vector3(0f, -0.01f, 0.01f));
            Add(head, "Halstuch", MeshFactory.Box(new Vector3(0.2f, 0.115f, 0.225f), 0.035f, 1.02f), navy, new Vector3(0f, 0.065f, -0.002f));
            Add(head, "Nase", MeshFactory.Box(new Vector3(0.03f, 0.05f, 0.03f), 0.01f, 0.6f), skin, new Vector3(0f, 0.135f, -0.112f));
            foreach (int side in new[] { -1, 1 })
            {
                Add(head, "Auge", MeshFactory.Box(new Vector3(0.036f, 0.022f, 0.01f), 0.004f), cream, new Vector3(side * 0.045f, 0.165f, -0.103f));
                Add(head, "Pupille", MeshFactory.Box(new Vector3(0.014f, 0.02f, 0.008f), 0.003f), black, new Vector3(side * 0.043f, 0.165f, -0.108f));
                Add(head, "Braue", MeshFactory.Box(new Vector3(0.05f, 0.012f, 0.016f), 0.004f), leather, new Vector3(side * 0.046f, 0.19f, -0.105f), new Vector3(0f, 0f, side * 12f));
                Add(head, "Ohr", MeshFactory.Box(new Vector3(0.02f, 0.055f, 0.035f), 0.008f), skin, new Vector3(side * 0.1f, 0.15f, 0.005f));
            }
            Add(head, "Mütze", MeshFactory.Box(new Vector3(0.215f, 0.09f, 0.235f), 0.04f, 0.72f), hat, new Vector3(0f, 0.27f, 0f));
            Add(head, "Mützenbund", MeshFactory.Box(new Vector3(0.222f, 0.045f, 0.242f), 0.018f), jacketDark, new Vector3(0f, 0.222f, 0f));
            Joint(head, chest, Vector3.right, Vector3.forward, -42f, 28f, 30f, 40f);

            foreach (int side in new[] { -1, 1 })
            {
                string label = side < 0 ? " links" : " rechts";
                var upperArm = Bone("Oberarm" + label, chest.transform, new Vector3(side * 0.262f, 1.45f, 0f), new Vector3(0.115f, 0.29f, 0.125f), new Vector3(side * 0.01f, -0.13f, 0f), 2.6f, 0.8f, jacket, 1.12f);
                Add(upperArm, "Schulterkappe", MeshFactory.Ball(0.074f), jacket, new Vector3(side * 0.005f, 0.005f, 0f));
                Add(upperArm, "Falte", MeshFactory.Box(new Vector3(0.122f, 0.03f, 0.13f), 0.014f), jacketDark, new Vector3(side * 0.01f, -0.2f, 0f), new Vector3(0f, 0f, side * 8f));
                Add(upperArm, "Abzeichen", MeshFactory.Box(new Vector3(0.012f, 0.065f, 0.055f), 0.004f), amber, new Vector3(side * 0.07f, -0.08f, 0f));
                Joint(upperArm, chest, Vector3.right, Vector3.forward, -55f, 120f, 75f, 45f);

                var lowerArm = Bone("Unterarm" + label, upperArm.transform, new Vector3(side * 0.275f, 1.17f, 0f), new Vector3(0.095f, 0.26f, 0.1f), new Vector3(0f, -0.12f, 0f), 1.8f, 0.8f, jacket, 1.15f);
                Add(lowerArm, "Ellbogenschutz", MeshFactory.Box(new Vector3(0.09f, 0.09f, 0.03f), 0.014f), black, new Vector3(0f, -0.01f, 0.058f));
                Add(lowerArm, "Ärmelbund", MeshFactory.Box(new Vector3(0.094f, 0.035f, 0.1f), 0.014f), jacketDark, new Vector3(0f, -0.235f, 0f));
                Add(lowerArm, "Handfläche", MeshFactory.Box(new Vector3(0.045f, 0.09f, 0.085f), 0.014f), hands, new Vector3(0f, -0.295f, 0f));
                Add(lowerArm, "Finger", MeshFactory.Box(new Vector3(0.036f, 0.07f, 0.075f), 0.012f), hands, new Vector3(side * -0.012f, -0.365f, -0.004f), new Vector3(0f, 0f, side * -16f));
                Add(lowerArm, "Daumen", MeshFactory.Box(new Vector3(0.026f, 0.065f, 0.024f), 0.008f), hands, new Vector3(side * -0.012f, -0.3f, -0.05f), new Vector3(-20f, 0f, 0f));
                Joint(lowerArm, upperArm, Vector3.right, Vector3.forward, -5f, 125f, 8f, 20f);

                var upperLeg = Bone("Oberschenkel" + label, pelvis.transform, new Vector3(side * 0.1f, 0.88f, 0f), new Vector3(0.155f, 0.42f, 0.17f), new Vector3(0f, -0.19f, 0f), 7f, 0.8f, trousers, 1.1f);
                Add(upperLeg, "Beintasche", MeshFactory.Box(new Vector3(0.035f, 0.14f, 0.12f), 0.012f), trousers, new Vector3(side * 0.088f, -0.2f, 0f));
                Add(upperLeg, "Taschenklappe", MeshFactory.Box(new Vector3(0.04f, 0.035f, 0.125f), 0.01f), leather, new Vector3(side * 0.089f, -0.14f, 0f));
                Add(upperLeg, "Beingurt", MeshFactory.Box(new Vector3(0.166f, 0.025f, 0.18f), 0.008f), black, new Vector3(0f, -0.08f, 0f));
                Joint(upperLeg, pelvis, Vector3.right, Vector3.forward, -12f, 108f, 34f, 22f);

                var lowerLeg = Bone("Unterschenkel" + label, upperLeg.transform, new Vector3(side * 0.1f, 0.48f, 0f), new Vector3(0.125f, 0.4f, 0.135f), new Vector3(0f, -0.19f, 0f), 4f, 0.8f, trousers, 1.12f);
                Add(lowerLeg, "Knieschoner", MeshFactory.Box(new Vector3(0.115f, 0.13f, 0.045f), 0.022f), black, new Vector3(0f, 0.01f, -0.078f));
                Add(lowerLeg, "Stiefelschaft", MeshFactory.Box(new Vector3(0.132f, 0.17f, 0.145f), 0.02f), leather, new Vector3(0f, -0.29f, 0f));
                Add(lowerLeg, "Stiefel", MeshFactory.Profile("Stiefel", new[] { new Vector2(0.085f, 0f), new Vector2(0.085f, 0.09f), new Vector2(-0.06f, 0.09f), new Vector2(-0.165f, 0.05f), new Vector2(-0.18f, 0f) }, 0.125f, 0.014f), leather, new Vector3(0f, -0.455f, 0f));
                Add(lowerLeg, "Sohle", MeshFactory.Box(new Vector3(0.135f, 0.028f, 0.285f), 0.008f), black, new Vector3(0f, -0.464f, -0.048f));
                for (int i = 0; i < 3; i++) Add(lowerLeg, "Schnürung", MeshFactory.Box(new Vector3(0.07f, 0.01f, 0.012f), 0.003f), cream, new Vector3(0f, -0.24f - i * 0.045f, -0.075f));
                Joint(lowerLeg, upperLeg, Vector3.right, Vector3.forward, -125f, 5f, 8f, 12f);
            }

            dummy.pelvis = pelvis.transform;
            dummy.chest = chest.transform;
            dummy.head = head.transform;
            dummy.arms = new[] { "Oberarm links", "Oberarm rechts", "Unterarm links", "Unterarm rechts" }.Select(n => bones.First(b => b.name == n).transform).ToArray();
            dummy.bones = bones.ToArray();
            return root;
        }

        static TargetGroup[] PlaceTargets(TargetDummy prefab)
        {
            var root = Empty(null, "Ziele");

            TargetGroup Group(string name, float delay, params Vector3[] places)
            {
                var group = Empty(root, name).gameObject.AddComponent<TargetGroup>();
                var members = new TargetDummy[places.Length];
                for (int i = 0; i < places.Length; i++)
                {
                    members[i] = (TargetDummy)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                    members[i].transform.localPosition = places[i];
                    members[i].name = $"{name} {i + 1}";
                }
                group.members = members;
                group.standUpDelay = delay;
                return group;
            }

            var room = Group("Zimmer", 6f, new Vector3(-4.6f, 0f, 9.6f), new Vector3(-2.4f, 0f, 11.4f), new Vector3(-1.4f, 0f, 8.4f));
            var railA = Group("Schiene A", 5f, new Vector3(1.9f, 0f, 16f));
            var railB = Group("Schiene B", 5f, new Vector3(1.9f, 0f, 19f));
            var far = Group("Fern", 5f, new Vector3(1.6f, 0f, 27f), new Vector3(3.4f, 0f, 31f));
            var behind = Group("Hinter der Wand", 6f, new Vector3(-5.7f, 0f, 14.6f), new Vector3(-0.4f, 0f, 14.9f), new Vector3(5.5f, 0f, 13.1f));

            AddRail(railA, new Vector3(3.4f, 0f, 0f), 6f);
            AddRail(railB, new Vector3(3f, 0f, 0f), 4f);
            return new[] { room, railA, railB, far, behind };
        }

        static void AddRail(TargetGroup group, Vector3 travel, float period)
        {
            var dummy = group.members[0];
            var mover = dummy.gameObject.AddComponent<TargetMover>();
            mover.dummy = dummy;
            mover.travel = travel;
            mover.period = period;
            Solid(group.transform, "Schiene", new Vector3(travel.x + 0.6f, 0.03f, 0.14f), dummy.transform.localPosition + travel * 0.5f + Vector3.up * 0.005f, gunLight, 0.008f);
        }

        // --- Dienste ---------------------------------------------------------------

        static void BuildGame(GameFeelConfig feel, SoundBank sounds, PlayerController player, TargetGroup[] groups)
        {
            var root = new GameObject("Spiel");
            var game = root.AddComponent<Game>();
            game.feel = feel;
            game.sounds = sounds;
            game.missions = MissionAssets();
            game.clock = root.AddComponent<TimeController>();
            game.look = player.look;
            game.nightVision = BuildNightVision(root.transform);
            game.gasMask = BuildGasMask(root.transform);
            game.sound = Empty(root.transform, "Ton").gameObject.AddComponent<AudioDirector>();
            game.sound.room = BuildRoomTone();
            game.fx = BuildFx(root.transform);

            var screen = Empty(root.transform, "Anzeige").gameObject;
            var document = screen.AddComponent<UIDocument>();
            document.panelSettings = PanelSettingsAsset();
            game.hud = screen.AddComponent<Hud>();
            game.hud.player = player;
            game.hud.look = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Game/UI/Oberflaeche.uss");
            game.hud.menuBlur = BuildMenuBlur(root.transform);
            game.hud.focusLook = BuildFocusLook(root.transform);
            game.hud.hurtLook = BuildHurtLook(root.transform);
            game.hud.bloodColor = Palette.Blood * 0.8f;
            game.hud.textColor = Palette.Cream;
            game.hud.accentColor = Palette.Amber;

            player.targetGroups = groups;
            EditorUtility.SetDirty(player);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        }

        /// <summary>Unscharfer Hintergrund, vor dem das Modell im Menü scharf steht.</summary>
        static Volume BuildMenuBlur(Transform parent)
        {
            const string path = "Assets/_Game/Art/Menü.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<DepthOfField>(profile, d =>
            {
                d.mode.Override(DepthOfFieldMode.Gaussian);
                d.gaussianStart.Override(0.8f);
                d.gaussianEnd.Override(3f);
                d.gaussianMaxRadius.Override(1.5f);
                d.highQualitySampling.Override(true);
            });
            var volume = Empty(parent, "Menüunschärfe").gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>Bildwirkung der Zeitlupe: wärmer, etwas entsättigt, dunkler Rand.</summary>
        static Volume BuildFocusLook(Transform parent)
        {
            const string path = "Assets/_Game/Art/Fokus.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<Vignette>(profile, v => { v.color.Override(Palette.Hex("1A1206")); v.intensity.Override(0.42f); v.smoothness.Override(0.65f); });
            Override<ColorAdjustments>(profile, c => { c.saturation.Override(-38f); c.contrast.Override(22f); c.colorFilter.Override(Palette.Hex("FFE2B0")); c.postExposure.Override(0.08f); });
            Override<ChromaticAberration>(profile, c => c.intensity.Override(0.22f));
            var volume = Empty(parent, "Fokusbild").gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>Nach einem eigenen Treffer: kurz unscharf, blass und am Rand dunkler. Kein Rot.</summary>
        static Volume BuildHurtLook(Transform parent)
        {
            const string path = "Assets/_Game/Art/Treffer.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<Vignette>(profile, v => { v.color.Override(Palette.Hex("0E0A08")); v.intensity.Override(0.46f); v.smoothness.Override(0.6f); });
            Override<ColorAdjustments>(profile, c => { c.saturation.Override(-52f); c.contrast.Override(14f); c.postExposure.Override(-0.18f); });
            Override<ChromaticAberration>(profile, c => c.intensity.Override(0.55f));
            Override<LensDistortion>(profile, l => l.intensity.Override(-0.12f));
            Override<DepthOfField>(profile, d =>
            {
                d.mode.Override(DepthOfFieldMode.Gaussian);
                d.gaussianStart.Override(0.6f);
                d.gaussianEnd.Override(5f);
                d.gaussianMaxRadius.Override(1.1f);
            });
            var volume = Empty(parent, "Trefferbild").gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 6f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>Grünes Restlichtbild mit Korn und rundem Rand.</summary>
        static NightVision BuildNightVision(Transform parent)
        {
            const string path = "Assets/_Game/Art/Nachtsicht.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<ColorAdjustments>(profile, c => { c.postExposure.Override(1.9f); c.contrast.Override(12f); c.saturation.Override(0f); });
            Override<ChannelMixer>(profile, m =>
            {
                m.redOutRedIn.Override(12f); m.redOutGreenIn.Override(22f); m.redOutBlueIn.Override(12f);
                m.greenOutRedIn.Override(38f); m.greenOutGreenIn.Override(70f); m.greenOutBlueIn.Override(38f);
                m.blueOutRedIn.Override(16f); m.blueOutGreenIn.Override(28f); m.blueOutBlueIn.Override(16f);
            });
            Override<WhiteBalance>(profile, w => w.temperature.Override(0f));
            Override<FilmGrain>(profile, g => { g.type.Override(FilmGrainLookup.Medium4); g.intensity.Override(0.55f); g.response.Override(0.35f); });
            Override<Vignette>(profile, v => { v.color.Override(Palette.Hex("020603")); v.intensity.Override(0.42f); v.smoothness.Override(0.24f); v.rounded.Override(true); });
            Override<Bloom>(profile, b => { b.threshold.Override(0.9f); b.intensity.Override(0.7f); b.scatter.Override(0.7f); });
            var root = Empty(parent, "Nachtsicht");
            var goggles = root.gameObject.AddComponent<NightVision>();
            var volume = root.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 4f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            goggles.image = volume;
            var infrared = Empty(root, "Infrarot").gameObject.AddComponent<Light>();
            infrared.type = LightType.Spot;
            infrared.spotAngle = 95f;
            infrared.innerSpotAngle = 40f;
            infrared.range = 26f;
            infrared.intensity = 9f;
            infrared.color = Color.white;
            infrared.shadows = LightShadows.None;
            infrared.enabled = false;
            goggles.infrared = infrared;
            return goggles;
        }

        /// <summary>Nachhall der Halle für alles außer den Schüssen, passend zu deren berechnetem Hall in SoundMixer.</summary>
        static AudioReverbZone BuildRoomTone()
        {
            var zone = new GameObject("Raumklang").AddComponent<AudioReverbZone>();
            zone.transform.position = new Vector3(0f, 2f, 17f);
            zone.minDistance = 30f;
            zone.maxDistance = 45f;
            zone.reverbPreset = AudioReverbPreset.User;
            zone.room = -1100;
            zone.roomHF = -400;
            zone.roomLF = 0;
            zone.decayTime = 1.2f;
            zone.decayHFRatio = 0.75f;
            zone.reflections = -500;
            zone.reflectionsDelay = 0.012f;
            zone.reverb = 0;
            zone.reverbDelay = 0.03f;
            zone.HFReference = 4000f;
            zone.LFReference = 250f;
            zone.diffusion = 90f;
            zone.density = 90f;
            return zone;
        }

        static PanelSettings PanelSettingsAsset()
        {
            const string theme = "Assets/_Game/UI/Theme.tss", path = "Assets/_Game/UI/PanelSettings.asset";
            if (!File.Exists(theme))
            {
                File.WriteAllText(theme, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(theme);
            }
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme);
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 1f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        static FxDirector BuildFx(Transform parent)
        {
            var fx = Empty(parent, "Effekte").gameObject.AddComponent<FxDirector>();
            fx.puffMesh = MeshFactory.Ball(1f);
            fx.dustCloud = BuildDustCloud();
            fx.rawWood = rawWood;
            fx.dropMesh = MeshFactory.Diamond(new Vector3(1f, 1f, 1.5f));
            fx.splatMeshes = new[] { MeshFactory.Splat(1, false), MeshFactory.Splat(2, false), MeshFactory.Splat(3, true), MeshFactory.Splat(4, false), MeshFactory.Splat(5, true) };
            fx.splashMeshes = new[] { MeshFactory.Splash(1), MeshFactory.Splash(2), MeshFactory.Splash(3), MeshFactory.Splash(4) };
            fx.puddleMeshes = new[] { MeshFactory.Puddle(1), MeshFactory.Puddle(2), MeshFactory.Puddle(3) };
            fx.runMesh = MeshFactory.Trickle();
            fx.splatPrefab = SavePrefab(Part(null, "Blutspritzer", fx.splatMeshes[0], blood, Vector3.zero));
            fx.scorchPrefab = SavePrefab(Part(null, "Ruß", fx.splatMeshes[0], Palette.Lit("Ruß", Palette.Hex("3A322B"), 0f), Vector3.zero));
            fx.shardMesh = MeshFactory.Diamond(new Vector3(1f, 0.35f, 0.7f));
            fx.sparkMesh = MeshFactory.Diamond(new Vector3(0.006f, 0.006f, 0.07f));
            fx.litParticle = Palette.Particle("Partikel matt", true);
            fx.glowParticle = Palette.Particle("Partikel leuchtend", false);
            fx.dustColor = Palette.Hex("EBD9BC");
            fx.smokeColor = Palette.Hex("CFC6BA");
            fx.bloodColor = Palette.Blood;
            fx.sparkColor = Palette.Hex("FFC25A") * 4f;

            fx.holePrefab = SavePrefab(Part(null, "Einschuss", MeshFactory.Cylinder(7, 0.022f, 0.016f, 0.004f), Palette.Lit("Einschuss", Palette.Hex("2B2521"), 0f), Vector3.zero));
            var tracer = Part(null, "Leuchtspur", MeshFactory.Box(new Vector3(0.014f, 0.014f, 1f), 0.004f), Palette.Glow("Leuchtspur", Palette.Hex("FFD08A"), 3f), Vector3.zero);
            fx.tracerPrefab = SavePrefab(tracer);

            var casing = Part(null, "Hülse", MeshFactory.Cylinder(8, 0.006f, 0.0052f, 0.045f), brass, Vector3.zero);
            Part(casing.transform, "Rand", MeshFactory.Cylinder(8, 0.0068f, 0.0068f, 0.004f), brass, Vector3.down * 0.021f);
            Part(casing.transform, "Öffnung", MeshFactory.Cylinder(8, 0.0042f, 0.0042f, 0.001f), black, Vector3.up * 0.0226f);
            casing.layer = Layers.Debris;
            var shape = casing.AddComponent<CapsuleCollider>();
            shape.radius = 0.007f;
            shape.height = 0.045f;
            var body = casing.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            casing.AddComponent<Casing>().body = body;
            fx.casingPrefab = SavePrefab(casing).GetComponent<Casing>();
            return fx;
        }

        static GameObject SavePrefab(GameObject source)
        {
            foreach (var visual in source.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, $"{Prefabs}/{source.name}.prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }
    }
}
