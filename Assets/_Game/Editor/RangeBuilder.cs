using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace CalmBreach.EditorTools
{
    /// <summary>Baut Waffe, Puppe, Spieler und die Schießstand-Szene aus Platzhaltern.</summary>
    public static class RangeBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Schiessstand.unity";
        const string Data = "Assets/_Game/Data";
        const string Prefabs = "Assets/_Game/Prefabs";

        static Material floor, wall, wood, darkWood, teal, sand, coral, cream, navy, amber, gun, gunLight, gunTan, glove, sleeve, brass, glass;
        static Material floorLight, floorDark, skin, jacket, jacketDark, trousers, leather, black, plaster, rawWood, leaf, meadow, blood;

        [MenuItem("CalmBreach/Schießstand neu bauen")]
        public static void Build()
        {
            foreach (var folder in new[] { Data, Prefabs, "Assets/_Game/Scenes", "Assets/_Game/UI" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            MeshFactory.Begin();
            CreateMaterials();

            var feel = Asset<GameFeelConfig>("GameFeelConfig", null);
            var sounds = Asset<SoundBank>("SoundBank", FillSounds);
            var rifle = Asset<WeaponData>("Sturmgewehr", FillRifle);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLighting();
            BuildHall();

            var dummy = BuildDummyPrefab();
            var groups = PlaceTargets(dummy);
            PlaceProps();

            var player = BuildPlayer(rifle);
            BuildGame(feel, sounds, player, groups);

            foreach (var root in new[] { "Halle", "Draußen", "Einrichtung" }) MeshMerger.Merge(GameObject.Find(root), root);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Schießstand gebaut");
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
                bool empty = value == null || value is Object reference && reference == null || value is AudioClip[] clips && (clips.Length == 0 || clips[0] == null);
                if (empty) field.SetValue(asset, field.GetValue(fresh));
            }
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(asset);
        }

        static AudioClip[] Clips(string prefix, int count)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = SoundSynth.Clip($"{prefix}_{i}");
            return clips;
        }

        static void FillSounds(SoundBank bank)
        {
            bank.hit = Clips("hit", 2);
            bank.headshot = SoundSynth.Clip("headshot");
            bank.kill = SoundSynth.Clip("kill");
            bank.casing = Clips("casing", 3);
            bank.impact = Clips("impact", 3);
            bank.impactMetal = Clips("impact_metal", 2);
            bank.impactDrywall = Clips("impact_drywall", 3);
            bank.impactWood = Clips("impact_wood", 3);
            bank.impactBody = Clips("impact_body", 2);
            bank.shatter = Clips("shatter", 2);
            bank.bodyFall = Clips("body_fall", 2);
            bank.footstep = Clips("footstep", 4);
            bank.ambience = SoundSynth.Clip("ambience");
        }

        static void FillRifle(WeaponData data)
        {
            data.shot = Clips("rifle_shot", 3);
            data.shotTail = SoundSynth.Clip("rifle_tail");
            data.dryFire = SoundSynth.Clip("rifle_dry");
            data.magOut = SoundSynth.Clip("rifle_mag_out");
            data.magIn = SoundSynth.Clip("rifle_mag_in");
            data.boltBack = SoundSynth.Clip("rifle_bolt_back");
            data.boltForward = SoundSynth.Clip("rifle_bolt_forward");
        }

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
            blood = Palette.Lit("Blut", Palette.Blood, 0.15f);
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
            var root = Empty(null, "Licht");

            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(root);
            sun.transform.rotation = Quaternion.Euler(33f, 68f, 0f); // tief von links durch die Fenster
            sun.type = LightType.Directional;
            sun.color = Palette.Sun;
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            foreach (float z in new[] { 1f, 9f, 18f, 27f, 34f })
            {
                var lamp = new GameObject("Lampe").AddComponent<Light>();
                lamp.transform.SetParent(root);
                lamp.transform.SetPositionAndRotation(new Vector3(0f, 4.3f, z), Quaternion.Euler(90f, 0f, 0f));
                lamp.type = LightType.Spot;
                lamp.spotAngle = 140f;
                lamp.innerSpotAngle = 60f;
                lamp.range = 13f;
                lamp.color = Palette.Lamp;
                lamp.intensity = 38f;
                lamp.shadows = LightShadows.None;
            }

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("A9B4C4");
            RenderSettings.ambientEquatorColor = Palette.Hex("B39F8C");
            RenderSettings.ambientGroundColor = Palette.Hex("7D6450");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Hex("E9C79A");
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 120f;

            string path = "Assets/_Game/Art/Stimmung.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<Tonemapping>(profile, t => t.mode.Override(TonemappingMode.Neutral));
            Override<Bloom>(profile, b => { b.threshold.Override(1.1f); b.intensity.Override(0.35f); b.scatter.Override(0.6f); });
            Override<Vignette>(profile, v => { v.intensity.Override(0.22f); v.smoothness.Override(0.5f); });
            Override<ColorAdjustments>(profile, c => { c.saturation.Override(10f); c.contrast.Override(8f); });
            Override<WhiteBalance>(profile, w => w.temperature.Override(6f));

            var volume = new GameObject("Stimmung").AddComponent<Volume>();
            volume.transform.SetParent(root);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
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
        static void Door(Transform parent, Vector3 position, float wallThickness)
        {
            var door = Empty(parent, "Tür", position);
            Panel(door, "Türblatt", new Vector3(0.98f, 2.08f, 0.05f), new Vector3(0f, 1.05f, 0f), wood, rawWood, true);
            float depth = wallThickness + 0.05f;
            Trim(door, "Zarge links", new Vector3(0.09f, 2.18f, depth), new Vector3(-0.54f, 1.09f, 0f), darkWood);
            Trim(door, "Zarge rechts", new Vector3(0.09f, 2.18f, depth), new Vector3(0.54f, 1.09f, 0f), darkWood);
            Trim(door, "Zarge oben", new Vector3(1.17f, 0.09f, depth), new Vector3(0f, 2.14f, 0f), darkWood);
            foreach (int side in new[] { -1, 1 })
            {
                Part(door, "Beschlag", MeshFactory.Box(new Vector3(0.05f, 0.2f, 0.012f), 0.004f), brass, new Vector3(0.41f, 1.03f, side * 0.03f));
                Part(door, "Klinke", MeshFactory.Box(new Vector3(0.13f, 0.024f, 0.022f), 0.006f), brass, new Vector3(0.36f, 1.06f, side * 0.065f));
                Part(door, "Klinkenhals", MeshFactory.Cylinder(8, 0.011f, 0.011f, 0.04f), brass, new Vector3(0.41f, 1.06f, side * 0.048f), new Vector3(90f, 0f, 0f));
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
            Door(props, new Vector3(-5.7f, 0f, back), thick);
            Panel(props, "Trockenbau Sturz", new Vector3(1.18f, 0.52f, thick), new Vector3(-5.7f, 2.44f, back), cream, plaster, false);
            Panel(props, "Trockenbau hinten", new Vector3(5.8f, 2.7f, thick), new Vector3(-2.21f, 1.35f, back), cream, plaster, false);
            Panel(props, "Trockenbau Seite", new Vector3(2.4f, 2.7f, thick), new Vector3(0.63f, 1.35f, 12.14f), cream, plaster, false, new Vector3(0f, 90f, 0f));
            Trim(props, "Wandleiste", new Vector3(5.8f, 0.14f, thick + 0.04f), new Vector3(-2.21f, 0.07f, back), darkWood);
            Trim(props, "Wandkrone", new Vector3(7.65f, 0.07f, thick + 0.05f), new Vector3(-3.12f, 2.73f, back), wood);

            // Freie Bahn rechts: Trockenbau mit Tür zum Testen, eine Puppe dahinter
            Panel(props, "Testwand", new Vector3(0.9f, 2.4f, thick), new Vector3(4.62f, 1.2f, 12f), cream, plaster, false);
            Door(props, new Vector3(5.66f, 0f, 12f), thick);
            Trim(props, "Testwand Leiste", new Vector3(0.9f, 0.12f, thick + 0.04f), new Vector3(4.62f, 0.06f, 12f), darkWood);

            var rug = Empty(props, "Teppich", new Vector3(-3.2f, 0f, 10.2f));
            Solid(rug, "Fläche", new Vector3(4.4f, 0.03f, 3f), new Vector3(0f, 0.01f, 0f), teal, 0.01f);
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
            foreach (float y in new[] { 1.25f, 1.85f })
            {
                Trim(shelf, "Brett", new Vector3(3f, 0.05f, 0.3f), new Vector3(0f, y, 0f), wood);
                foreach (float x in new[] { -1.2f, 0f, 1.2f })
                    Part(shelf, "Winkel", MeshFactory.Profile("Winkel", new[] { new Vector2(0.14f, 0f), new Vector2(-0.12f, 0f), new Vector2(0.14f, -0.2f) }, 0.03f), black, new Vector3(x, y - 0.03f, 0f));
            }
            for (int i = 0; i < 6; i++) Vase(shelf, new Vector3(-1.25f + i * 0.5f, 1.275f, 0f), i);
            for (int i = 0; i < 5; i++) Vase(shelf, new Vector3(-1f + i * 0.5f, 1.875f, 0f), i + 2);

            var table = Empty(props, "Tisch", new Vector3(3.6f, 0f, 7.6f));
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
            Part(bench, "Matte", MeshFactory.Box(new Vector3(0.9f, 0.012f, 0.45f), 0.004f), navy, new Vector3(0f, 0.95f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Part(bench, "Munitionskiste", MeshFactory.Box(new Vector3(0.28f, 0.18f, 0.16f), 0.015f), sleeve, new Vector3(0.8f + i * 0.02f, 1.035f + i * 0.185f, -0.12f), new Vector3(0f, i * 9f, 0f));
                Part(bench, "Verschluss", MeshFactory.Box(new Vector3(0.05f, 0.05f, 0.02f), 0.005f), brass, new Vector3(0.8f, 1.07f + i * 0.185f, -0.03f));
            }
            Part(bench, "Becher", MeshFactory.Cylinder(10, 0.035f, 0.042f, 0.1f), coral, new Vector3(-0.62f, 0.995f, 0.1f));
            var radio = Empty(bench, "Radio", new Vector3(-1.05f, 1.06f, 0f));
            Part(radio, "Gehäuse", MeshFactory.Box(new Vector3(0.36f, 0.22f, 0.13f), 0.025f), leather, Vector3.zero);
            Part(radio, "Lautsprecher", MeshFactory.Cylinder(12, 0.075f, 0.075f, 0.01f), sand, new Vector3(-0.08f, 0f, 0.068f), new Vector3(90f, 0f, 0f));
            Part(radio, "Skala", MeshFactory.Box(new Vector3(0.12f, 0.05f, 0.01f), 0.003f), Palette.Glow("Skala", Palette.Amber, 1f), new Vector3(0.09f, 0.05f, 0.068f));
            foreach (float x in new[] { 0.055f, 0.125f }) Part(radio, "Knopf", MeshFactory.Cylinder(10, 0.018f, 0.018f, 0.02f), brass, new Vector3(x, -0.04f, 0.072f), new Vector3(90f, 0f, 0f));
            Part(radio, "Antenne", MeshFactory.Cylinder(6, 0.004f, 0.003f, 0.4f), gunLight, new Vector3(0.18f, 0.26f, -0.02f), new Vector3(0f, 0f, -22f));

            var chair = Empty(props, "Sessel", new Vector3(-5.2f, 0f, -2.6f));
            chair.localEulerAngles = new Vector3(0f, 38f, 0f);
            Solid(chair, "Sitz", new Vector3(0.8f, 0.26f, 0.75f), new Vector3(0f, 0.32f, 0f), leather, 0.06f);
            Solid(chair, "Lehne", new Vector3(0.8f, 0.75f, 0.2f), new Vector3(0f, 0.7f, -0.38f), leather, 0.07f, new Vector3(-10f, 0f, 0f));
            foreach (int side in new[] { -1, 1 })
            {
                Solid(chair, "Armlehne", new Vector3(0.17f, 0.36f, 0.78f), new Vector3(side * 0.45f, 0.46f, 0f), leather, 0.05f);
                foreach (int z in new[] { -1, 1 }) Part(chair, "Fuß", MeshFactory.Cylinder(6, 0.02f, 0.035f, 0.18f), darkWood, new Vector3(side * 0.38f, 0.09f, z * 0.3f));
            }
            Part(chair, "Kissen", MeshFactory.Box(new Vector3(0.42f, 0.36f, 0.12f), 0.05f), amber, new Vector3(0.1f, 0.6f, -0.2f), new Vector3(-18f, 0f, 12f));

            var plant = Empty(props, "Pflanze", new Vector3(-6.3f, 0f, 0.6f));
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
            var root = new GameObject("Zielpuppe");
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

            void Joint(Hitbox bone, Hitbox to, Vector3 axis, Vector3 swing, float low, float high, float side, float twist)
            {
                var joint = bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = to.body;
                joint.axis = axis;
                joint.swingAxis = swing;
                joint.lowTwistLimit = new SoftJointLimit { limit = low };
                joint.highTwistLimit = new SoftJointLimit { limit = high };
                joint.swing1Limit = new SoftJointLimit { limit = side };
                joint.swing2Limit = new SoftJointLimit { limit = twist };
                joint.enableProjection = true;
                joint.enablePreprocessing = false;
            }

            void Add(Hitbox bone, string name, Mesh mesh, Material material, Vector3 position, Vector3 euler = default) => Part(bone.transform, name, mesh, material, position, euler);
            var flat = new Vector3(90f, 0f, 0f);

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
            Joint(chest, pelvis, Vector3.right, Vector3.forward, -30f, 40f, 25f, 25f);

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
            Add(head, "Mütze", MeshFactory.Box(new Vector3(0.215f, 0.09f, 0.235f), 0.04f, 0.72f), coral, new Vector3(0f, 0.27f, 0f));
            Add(head, "Mützenbund", MeshFactory.Box(new Vector3(0.222f, 0.045f, 0.242f), 0.018f), jacketDark, new Vector3(0f, 0.222f, 0f));
            Joint(head, chest, Vector3.right, Vector3.forward, -45f, 35f, 35f, 35f);

            foreach (int side in new[] { -1, 1 })
            {
                string label = side < 0 ? " links" : " rechts";
                var upperArm = Bone("Oberarm" + label, chest.transform, new Vector3(side * 0.262f, 1.45f, 0f), new Vector3(0.115f, 0.29f, 0.125f), new Vector3(side * 0.01f, -0.13f, 0f), 2.6f, 0.8f, jacket, 1.12f);
                Add(upperArm, "Schulterkappe", MeshFactory.Ball(0.074f), jacket, new Vector3(side * 0.005f, 0.005f, 0f));
                Add(upperArm, "Falte", MeshFactory.Box(new Vector3(0.122f, 0.03f, 0.13f), 0.014f), jacketDark, new Vector3(side * 0.01f, -0.2f, 0f), new Vector3(0f, 0f, side * 8f));
                Add(upperArm, "Abzeichen", MeshFactory.Box(new Vector3(0.012f, 0.065f, 0.055f), 0.004f), amber, new Vector3(side * 0.07f, -0.08f, 0f));
                Joint(upperArm, chest, Vector3.right, Vector3.forward, -80f, 80f, 75f, 45f);

                var lowerArm = Bone("Unterarm" + label, upperArm.transform, new Vector3(side * 0.275f, 1.17f, 0f), new Vector3(0.095f, 0.26f, 0.1f), new Vector3(0f, -0.12f, 0f), 1.8f, 0.8f, jacket, 1.15f);
                Add(lowerArm, "Ellbogenschutz", MeshFactory.Box(new Vector3(0.09f, 0.09f, 0.03f), 0.014f), black, new Vector3(0f, -0.01f, 0.058f));
                Add(lowerArm, "Ärmelbund", MeshFactory.Box(new Vector3(0.094f, 0.035f, 0.1f), 0.014f), jacketDark, new Vector3(0f, -0.235f, 0f));
                Add(lowerArm, "Handfläche", MeshFactory.Box(new Vector3(0.045f, 0.09f, 0.085f), 0.014f), black, new Vector3(0f, -0.295f, 0f));
                Add(lowerArm, "Finger", MeshFactory.Box(new Vector3(0.036f, 0.07f, 0.075f), 0.012f), black, new Vector3(side * -0.012f, -0.365f, -0.004f), new Vector3(0f, 0f, side * -16f));
                Add(lowerArm, "Daumen", MeshFactory.Box(new Vector3(0.026f, 0.065f, 0.024f), 0.008f), black, new Vector3(side * -0.012f, -0.3f, -0.05f), new Vector3(-20f, 0f, 0f));
                Joint(lowerArm, upperArm, Vector3.right, Vector3.forward, -5f, 125f, 8f, 20f);

                var upperLeg = Bone("Oberschenkel" + label, pelvis.transform, new Vector3(side * 0.1f, 0.88f, 0f), new Vector3(0.155f, 0.42f, 0.17f), new Vector3(0f, -0.19f, 0f), 7f, 0.8f, trousers, 1.1f);
                Add(upperLeg, "Beintasche", MeshFactory.Box(new Vector3(0.035f, 0.14f, 0.12f), 0.012f), trousers, new Vector3(side * 0.088f, -0.2f, 0f));
                Add(upperLeg, "Taschenklappe", MeshFactory.Box(new Vector3(0.04f, 0.035f, 0.125f), 0.01f), leather, new Vector3(side * 0.089f, -0.14f, 0f));
                Add(upperLeg, "Beingurt", MeshFactory.Box(new Vector3(0.166f, 0.025f, 0.18f), 0.008f), black, new Vector3(0f, -0.08f, 0f));
                Joint(upperLeg, pelvis, Vector3.right, Vector3.forward, -35f, 95f, 40f, 25f);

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
            dummy.bones = bones.ToArray();
            MeshMerger.Merge(root, "Zielpuppe");
            SetLayer(root, Layers.Target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/Zielpuppe.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<TargetDummy>();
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

        // --- Spieler und Waffe ----------------------------------------------------

        static PlayerController BuildPlayer(WeaponData rifle)
        {
            var root = new GameObject("Spieler") { tag = "Player" };
            root.transform.position = new Vector3(0f, 0.05f, -1f);
            var body = root.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = Vector3.up * 0.9f;
            body.stepOffset = 0.35f;

            var eye = new GameObject("Kamera") { tag = "MainCamera" };
            eye.transform.SetParent(root.transform, false);
            eye.transform.localPosition = Vector3.up * 1.68f;
            var camera = eye.AddComponent<Camera>();
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 150f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Sky;
            eye.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var motor = root.AddComponent<PlayerMotor>();
            var look = root.AddComponent<PlayerLook>();
            var player = root.AddComponent<PlayerController>();

            var weapon = BuildRifle(eye.transform, rifle, out var view);
            weapon.eye = eye.transform;
            weapon.look = look;
            view.motor = motor;
            view.look = look;
            look.body = root.transform;
            look.cam = camera;
            look.weapon = weapon;
            player.motor = motor;
            player.look = look;
            player.weapon = weapon;

            MeshMerger.Merge(root, "Spieler");
            SetLayer(root, Layers.Player);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, $"{Prefabs}/Spieler.prefab", InteractionMode.AutomatedAction);
            return player;
        }

        /// <summary>Gewehr aus Einzelteilen. Ursprung ist oben am Griff, Lauf zeigt nach +Z.</summary>
        static Weapon BuildRifle(Transform eye, WeaponData data, out WeaponView view)
        {
            var root = Empty(eye, "Sturmgewehr");
            var weapon = root.gameObject.AddComponent<Weapon>();
            view = root.gameObject.AddComponent<WeaponView>();
            weapon.data = data;
            view.weapon = weapon;
            root.localPosition = view.hipPosition;

            GameObject Block(string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.006f, Vector3 euler = default, Transform parent = null) =>
                Part(parent != null ? parent : root, name, MeshFactory.Box(size, chamfer), material, position, euler);

            GameObject Pipe(string name, float radius, float length, Vector3 position, Material material, float front = -1f) =>
                Part(root, name, MeshFactory.Cylinder(8, radius, front < 0f ? radius : front, length), material, position, new Vector3(90f, 0f, 0f));

            GameObject Shape(string name, Vector2[] outline, float width, Material material) =>
                Part(root, name, MeshFactory.Profile(name, outline, width, 0.003f), material, Vector3.zero);
            void Pin(float z, float y, float radius = 0.0035f, float width = 0.043f) =>
                Part(root, "Stift", MeshFactory.Cylinder(8, radius, radius, width), gunLight, new Vector3(0f, y, z), new Vector3(0f, 0f, 90f));

            // Gehäuse
            Shape("Gehäuse unten", new[] { new Vector2(-0.092f, 0.022f), new Vector2(-0.092f, -0.006f), new Vector2(-0.03f, -0.026f), new Vector2(0.05f, -0.024f), new Vector2(0.05f, 0.022f) }, 0.036f, gunTan);
            Shape("Magazinschacht", new[] { new Vector2(0.046f, 0.022f), new Vector2(0.043f, -0.056f), new Vector2(0.121f, -0.047f), new Vector2(0.124f, 0.022f) }, 0.039f, gunTan);
            Block("Schachtrand", new Vector3(0.043f, 0.009f, 0.086f), new Vector3(0f, -0.051f, 0.082f), gun, 0.003f, new Vector3(-6.5f, 0f, 0f));
            Shape("Gehäuse oben", new[] { new Vector2(-0.102f, 0.022f), new Vector2(-0.102f, 0.058f), new Vector2(-0.088f, 0.071f), new Vector2(0.15f, 0.071f), new Vector2(0.157f, 0.062f), new Vector2(0.157f, 0.022f) }, 0.041f, gun);
            Block("Auswurffenster", new Vector3(0.004f, 0.026f, 0.074f), new Vector3(0.0195f, 0.05f, 0.036f), black, 0.001f);
            Block("Auswurfklappe", new Vector3(0.003f, 0.018f, 0.07f), new Vector3(0.0235f, 0.031f, 0.036f), gun, 0.001f, new Vector3(0f, 0f, 28f));
            Block("Hülsenabweiser", new Vector3(0.012f, 0.024f, 0.014f), new Vector3(0.023f, 0.052f, -0.012f), gun, 0.004f, new Vector3(0f, -24f, 0f));
            Part(root, "Schließhilfe", MeshFactory.Cylinder(8, 0.008f, 0.008f, 0.024f), gunLight, new Vector3(0.024f, 0.047f, -0.05f), new Vector3(90f, 28f, 0f));
            Block("Ladegriff", new Vector3(0.056f, 0.009f, 0.018f), new Vector3(0f, 0.066f, -0.104f), gun, 0.003f);
            Block("Ladegriff Lasche", new Vector3(0.012f, 0.013f, 0.022f), new Vector3(-0.03f, 0.066f, -0.1f), gunLight, 0.003f);
            Block("Sicherung", new Vector3(0.005f, 0.008f, 0.026f), new Vector3(-0.021f, 0.004f, -0.05f), gunLight, 0.002f, new Vector3(24f, 0f, 0f));
            Block("Verschlussfang", new Vector3(0.005f, 0.026f, 0.012f), new Vector3(-0.0215f, 0.004f, 0.038f), gunLight, 0.002f);
            Block("Magazinhalter", new Vector3(0.006f, 0.012f, 0.014f), new Vector3(0.021f, -0.008f, 0.036f), gunLight, 0.002f);
            Pin(-0.078f, 0.012f);
            Pin(-0.012f, -0.004f, 0.0028f);
            Pin(0.108f, 0.012f);
            Pin(-0.03f, 0.008f, 0.0028f);

            // Handschutz mit Schlitzen, Schiene mit Zähnen
            Pipe("Handschutz", 0.032f, 0.274f, new Vector3(0f, 0.044f, 0.306f), gunTan);
            Pipe("Handschutzring", 0.034f, 0.014f, new Vector3(0f, 0.044f, 0.166f), gun);
            Pipe("Handschutzende", 0.034f, 0.01f, new Vector3(0f, 0.044f, 0.446f), gun);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.196f + i * 0.043f;
                foreach (int side in new[] { -1, 1 })
                {
                    Block("Schlitz", new Vector3(0.004f, 0.011f, 0.028f), new Vector3(side * 0.0288f, 0.044f, z), black, 0.0015f);
                    Block("Schlitz unten", new Vector3(0.004f, 0.01f, 0.028f), new Vector3(side * 0.0208f, 0.0232f, z), black, 0.0015f, new Vector3(0f, 0f, side * 45f));
                }
            }
            Block("Schiene", new Vector3(0.016f, 0.008f, 0.54f), new Vector3(0f, 0.076f, 0.175f), gun, 0.002f);
            for (int i = 0; i < 27; i++) Block("Schienenzahn", new Vector3(0.021f, 0.0055f, 0.0115f), new Vector3(0f, 0.0815f, -0.085f + i * 0.02f), gun, 0.0015f);
            Block("Klappkorn", new Vector3(0.018f, 0.009f, 0.034f), new Vector3(0f, 0.088f, 0.415f), gun, 0.003f);
            Block("Klappkimme", new Vector3(0.02f, 0.009f, 0.03f), new Vector3(0f, 0.088f, -0.07f), gun, 0.003f);

            // Lauf und Mündungsbremse
            Pipe("Lauf", 0.0088f, 0.17f, new Vector3(0f, 0.044f, 0.52f), gunLight);
            Pipe("Laufabsatz", 0.0115f, 0.035f, new Vector3(0f, 0.044f, 0.468f), gun);
            Part(root, "Mündungsbremse", MeshFactory.Ring(10, 0.0165f, 0.0075f, 0.068f), gun, new Vector3(0f, 0.044f, 0.622f));
            for (int i = 0; i < 3; i++)
                foreach (int side in new[] { -1, 1 })
                    Block("Bremsschlitz", new Vector3(0.004f, 0.013f, 0.008f), new Vector3(side * 0.0152f, 0.044f, 0.604f + i * 0.017f), black, 0.001f);
            Pipe("Bremsring", 0.0175f, 0.008f, new Vector3(0f, 0.044f, 0.586f), gunLight);

            // Schaft und Griff
            Pipe("Schaftrohr", 0.0145f, 0.16f, new Vector3(0f, 0.041f, -0.18f), gun);
            Pipe("Schaftmutter", 0.0195f, 0.014f, new Vector3(0f, 0.041f, -0.11f), gunLight);
            for (int i = 0; i < 4; i++) Block("Raste", new Vector3(0.006f, 0.004f, 0.01f), new Vector3(0f, 0.025f, -0.135f - i * 0.018f), black, 0.001f);
            Shape("Schaft", new[] { new Vector2(-0.2f, 0.062f), new Vector2(-0.2f, 0.012f), new Vector2(-0.3f, -0.062f), new Vector2(-0.33f, -0.062f), new Vector2(-0.33f, 0.062f) }, 0.036f, gunTan);
            Block("Wangenauflage", new Vector3(0.042f, 0.014f, 0.115f), new Vector3(0f, 0.062f, -0.265f), gun, 0.006f);
            Block("Schaftkappe", new Vector3(0.039f, 0.132f, 0.016f), new Vector3(0f, 0f, -0.336f), black, 0.006f);
            for (int i = 0; i < 5; i++) Block("Kappenrille", new Vector3(0.04f, 0.007f, 0.008f), new Vector3(0f, -0.045f + i * 0.023f, -0.345f), gun, 0.002f);
            Shape("Griff", new[] { new Vector2(-0.016f, -0.018f), new Vector2(-0.066f, -0.012f), new Vector2(-0.1f, -0.108f), new Vector2(-0.056f, -0.12f) }, 0.031f, gun);
            Block("Abzugbügel unten", new Vector3(0.012f, 0.005f, 0.062f), new Vector3(0f, -0.046f, 0.012f), gun, 0.002f);
            Block("Abzugbügel vorn", new Vector3(0.012f, 0.024f, 0.005f), new Vector3(0f, -0.036f, 0.042f), gun, 0.002f);
            Block("Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, 0.004f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));

            // Lampe seitlich am Handschutz
            Pipe("Lampe", 0.0125f, 0.08f, new Vector3(-0.049f, 0.05f, 0.385f), gun);
            Pipe("Lampenkopf", 0.0125f, 0.022f, new Vector3(-0.049f, 0.05f, 0.435f), gun, 0.0165f);
            Pipe("Lampenglas", 0.013f, 0.003f, new Vector3(-0.049f, 0.05f, 0.446f), glass);
            Block("Lampenhalter", new Vector3(0.016f, 0.014f, 0.03f), new Vector3(-0.036f, 0.048f, 0.378f), gunLight, 0.004f);

            var bolt = Empty(root, "Verschluss", new Vector3(0.0205f, 0.05f, 0.036f));
            Block("Verschlussfläche", new Vector3(0.004f, 0.02f, 0.066f), Vector3.zero, gunLight, 0.001f, default, bolt);
            for (int i = 0; i < 4; i++) Block("Rille", new Vector3(0.0045f, 0.016f, 0.002f), new Vector3(0.0003f, 0f, -0.024f + i * 0.007f), gun, 0.0005f, default, bolt);
            Block("Ladehebel", new Vector3(0.022f, 0.009f, 0.011f), new Vector3(0.012f, 0.004f, 0.026f), gunLight, 0.003f, default, bolt);

            // Gebogenes Magazin mit Rippen und sichtbarer Patrone
            var magazine = Empty(root, "Magazin", new Vector3(0f, -0.045f, 0.082f));
            for (int i = 0; i < 4; i++)
            {
                float bend = i * i * 0.0036f;
                var tilt = new Vector3(-7f - i * 5f, 0f, 0f);
                Block("Segment", new Vector3(0.0255f, 0.05f, 0.061f), new Vector3(0f, -0.012f - i * 0.041f, 0.004f + bend + i * 0.004f), gun, 0.004f, tilt, magazine);
                if (i > 0)
                    foreach (int side in new[] { -1, 1 })
                        Block("Rippe", new Vector3(0.003f, 0.036f, 0.01f), new Vector3(side * 0.0135f, -0.012f - i * 0.041f, 0.004f + bend + i * 0.004f), black, 0.001f, tilt, magazine);
            }
            Block("Magazinboden", new Vector3(0.032f, 0.014f, 0.07f), new Vector3(0f, -0.164f, 0.054f), gunTan, 0.004f, new Vector3(-24f, 0f, 0f), magazine);
            var round = Part(magazine, "Patrone", MeshFactory.Cylinder(8, 0.0055f, 0.0055f, 0.038f), brass, new Vector3(0f, 0.019f, 0f), new Vector3(83f, 0f, 0f));
            Part(round.transform, "Geschoss", MeshFactory.Cylinder(8, 0.0045f, 0.001f, 0.017f), leather, new Vector3(0f, 0.027f, 0f));

            // Holovisier: Gehäuse mit Haube, getöntem Glas und Absehen aus Ring und Punkt
            var sight = Empty(root, "Visier", new Vector3(0f, 0.126f, 0.04f));
            Block("Montage", new Vector3(0.028f, 0.012f, 0.082f), new Vector3(0f, -0.038f, -0.004f), gun, 0.003f, default, sight);
            Block("Klemmhebel", new Vector3(0.008f, 0.011f, 0.034f), new Vector3(0.018f, -0.039f, 0.01f), gunLight, 0.003f, default, sight);
            Block("Sockel", new Vector3(0.04f, 0.016f, 0.074f), new Vector3(0f, -0.028f, -0.006f), gun, 0.004f, default, sight);
            foreach (int side in new[] { -1, 1 }) Block("Taste", new Vector3(0.011f, 0.007f, 0.004f), new Vector3(side * 0.0095f, -0.0275f, -0.0445f), gunLight, 0.0015f, default, sight);
            Part(sight, "Haube", MeshFactory.Frame(0.053f, 0.046f, 0.008f, 0.0028f, 0.034f), gun, new Vector3(0f, 0f, 0.006f));
            Part(sight, "Dichtung", MeshFactory.Frame(0.0478f, 0.0408f, 0.006f, 0.0014f, 0.004f), black, new Vector3(0f, 0f, 0.012f));
            foreach (int side in new[] { -1, 1 })
            {
                Block("Haubenschutz", new Vector3(0.003f, 0.028f, 0.024f), new Vector3(side * 0.028f, -0.003f, 0.006f), gunTan, 0.001f, default, sight);
                Part(sight, "Haubenschraube", MeshFactory.Cylinder(6, 0.0032f, 0.0032f, 0.003f), gunLight, new Vector3(side * 0.03f, -0.016f, 0.006f), new Vector3(0f, 0f, 90f));
            }
            Part(sight, "Glas", MeshFactory.Box(new Vector3(0.0465f, 0.0395f, 0.0006f), 0.0001f), Palette.Glass("Visierglas", Palette.Hex("6FC7C0"), 0.07f), new Vector3(0f, 0f, 0.014f));

            // Für 1 m Abstand gebaut: Ring 2,5 Grad, Punkt 0,26 Grad. Ohne Überstrahlung, damit es scharf bleibt.
            var red = Palette.Glow("Absehen", Palette.Hex("FF1E12"), 1f);
            var reticle = Empty(sight, "Absehen");
            Part(reticle, "Ring", MeshFactory.Ring(40, 0.022f, 0.0198f, 0.0002f), red, Vector3.zero);
            Part(reticle, "Punkt", MeshFactory.Cylinder(14, 0.0023f, 0.0023f, 0.0002f), red, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var spoke = Quaternion.Euler(0f, 0f, i * 90f);
                var tick = Part(reticle, "Strich", MeshFactory.Box(new Vector3(0.002f, 0.006f, 0.0002f), 0.00001f), red, spoke * Vector3.up * 0.0245f);
                tick.transform.localRotation = spoke;
            }

            // Hände mit einzelnen Fingern
            var right = Empty(root, "Rechte Hand", new Vector3(0f, -0.05f, -0.062f));
            Block("Handrücken", new Vector3(0.05f, 0.082f, 0.046f), new Vector3(0.006f, -0.004f, -0.026f), glove, 0.014f, new Vector3(18f, 0f, 0f), right);
            Block("Knöchelschutz", new Vector3(0.012f, 0.066f, 0.03f), new Vector3(0.031f, -0.004f, -0.006f), black, 0.005f, new Vector3(18f, 0f, 0f), right);
            for (int i = 0; i < 3; i++)
            {
                float y = -0.004f - i * 0.0215f, z = 0.018f - i * 0.0075f;
                Block("Finger", new Vector3(0.02f, 0.019f, 0.044f), new Vector3(0.0235f, y, z - 0.012f), glove, 0.006f, new Vector3(6f, -14f, 0f), right);
                Block("Fingerspitze", new Vector3(0.042f, 0.018f, 0.019f), new Vector3(0.002f, y, z + 0.008f), glove, 0.006f, default, right);
            }
            Block("Zeigefinger", new Vector3(0.015f, 0.017f, 0.05f), new Vector3(0.0265f, 0.026f, 0.034f), glove, 0.005f, new Vector3(0f, -4f, 0f), right);
            Block("Zeigefinger vorn", new Vector3(0.013f, 0.015f, 0.036f), new Vector3(0.0235f, 0.027f, 0.074f), glove, 0.005f, new Vector3(0f, -10f, 0f), right);
            Block("Daumen", new Vector3(0.016f, 0.02f, 0.052f), new Vector3(-0.0235f, 0.028f, 0.004f), glove, 0.006f, new Vector3(8f, 6f, 0f), right);
            Forearm(right, new Vector3(0.014f, -0.026f, -0.045f), new Vector3(0.13f, -0.2f, -0.32f), false);

            var left = Empty(root, "Linke Hand", new Vector3(-0.002f, 0.004f, 0.3f));
            Block("Handfläche", new Vector3(0.066f, 0.024f, 0.094f), new Vector3(0f, -0.004f, 0f), glove, 0.01f, default, left);
            Block("Handrücken", new Vector3(0.056f, 0.012f, 0.07f), new Vector3(0f, -0.019f, -0.002f), black, 0.005f, default, left);
            for (int i = 0; i < 4; i++)
            {
                float z = -0.034f + i * 0.0228f;
                Block("Finger", new Vector3(0.017f, 0.042f, 0.0205f), new Vector3(0.037f, 0.018f, z), glove, 0.006f, new Vector3(0f, 0f, 6f), left);
                Block("Fingerspitze", new Vector3(0.016f, 0.026f, 0.019f), new Vector3(0.0335f, 0.047f, z), glove, 0.006f, new Vector3(0f, 0f, 26f), left);
            }
            Block("Daumen", new Vector3(0.019f, 0.044f, 0.026f), new Vector3(-0.0365f, 0.016f, 0.004f), glove, 0.007f, new Vector3(0f, 0f, -6f), left);
            Block("Daumenspitze", new Vector3(0.017f, 0.02f, 0.04f), new Vector3(-0.036f, 0.04f, 0.018f), glove, 0.006f, new Vector3(0f, 0f, -14f), left);
            Forearm(left, new Vector3(-0.008f, -0.022f, -0.04f), new Vector3(-0.21f, -0.25f, -0.32f), true);

            var muzzle = Empty(root, "Mündung", new Vector3(0f, 0.044f, 0.66f));
            var flash = Empty(muzzle, "Mündungsfeuer", new Vector3(0f, 0f, 0.045f));
            var fire = Palette.Glow("Mündungsfeuer", Palette.Hex("FFA24A"), 1.15f);
            Part(flash, "Kern", MeshFactory.Diamond(new Vector3(0.03f, 0.03f, 0.13f)), fire, new Vector3(0f, 0f, 0.05f));
            for (int i = 0; i < 3; i++) Part(flash, "Zacke", MeshFactory.Diamond(new Vector3(0.012f, 0.085f, 0.02f)), fire, Vector3.zero, new Vector3(0f, 0f, i * 60f));
            var light = Empty(muzzle, "Mündungslicht", new Vector3(0f, 0.02f, 0.15f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Palette.Hex("FFB866");
            light.intensity = 14f;
            light.range = 9f;
            light.shadows = LightShadows.None;

            var ejector = Empty(root, "Auswurf", new Vector3(0.036f, 0.055f, 0.036f));

            foreach (var visual in root.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;

            weapon.muzzle = muzzle;
            view.sight = sight;
            view.reticle = reticle;
            view.magazine = magazine;
            view.bolt = bolt;
            view.leftHand = left;
            view.ejector = ejector;
            view.flash = flash.gameObject;
            view.flashLight = light;
            return weapon;
        }

        /// <summary>Ärmel aus mehreren Ringen für Falten, dazu Bündchen und links eine Uhr.</summary>
        static void Forearm(Transform hand, Vector3 wrist, Vector3 elbow, bool watch)
        {
            var direction = elbow - wrist;
            float length = direction.magnitude;
            var arm = Empty(hand, "Unterarm", wrist);
            arm.localRotation = Quaternion.FromToRotation(Vector3.up, direction);

            Part(arm, "Handgelenk", MeshFactory.Cylinder(8, 0.026f, 0.029f, 0.07f), glove, Vector3.up * 0.02f);
            Part(arm, "Klettband", MeshFactory.Cylinder(8, 0.031f, 0.031f, 0.018f), black, Vector3.up * 0.03f);
            Part(arm, "Bündchen", MeshFactory.Cylinder(8, 0.036f, 0.037f, 0.022f), black, Vector3.up * 0.085f);
            const int folds = 6;
            float step = (length - 0.09f) / folds;
            for (int i = 0; i < folds; i++)
            {
                float wide = 0.036f + i * 0.0035f;
                Part(arm, "Ärmel", MeshFactory.Cylinder(8, wide + 0.0045f, wide, step * 1.1f), sleeve, new Vector3((i % 2 == 0 ? 0.001f : -0.001f), 0.095f + step * (i + 0.5f), 0f), new Vector3(0f, i * 11f, i % 2 == 0 ? 2.5f : -2.5f));
            }
            if (!watch) return;
            Part(arm, "Uhrband", MeshFactory.Cylinder(8, 0.0335f, 0.0335f, 0.016f), leather, Vector3.up * 0.055f);
            Part(arm, "Uhr", MeshFactory.Cylinder(10, 0.016f, 0.015f, 0.01f), black, new Vector3(-0.024f, 0.055f, 0.024f), new Vector3(90f, -45f, 0f));
            Part(arm, "Zifferblatt", MeshFactory.Cylinder(10, 0.012f, 0.012f, 0.002f), Palette.Glow("Zifferblatt", Palette.Hex("7FE0D0"), 0.9f), new Vector3(-0.0285f, 0.055f, 0.0285f), new Vector3(90f, -45f, 0f));
        }

        // --- Dienste ---------------------------------------------------------------

        static void BuildGame(GameFeelConfig feel, SoundBank sounds, PlayerController player, TargetGroup[] groups)
        {
            var root = new GameObject("Spiel");
            var game = root.AddComponent<Game>();
            game.feel = feel;
            game.sounds = sounds;
            game.clock = root.AddComponent<TimeController>();
            game.look = player.look;
            game.sound = Empty(root.transform, "Ton").gameObject.AddComponent<AudioDirector>();
            game.fx = BuildFx(root.transform);

            var screen = Empty(root.transform, "Anzeige").gameObject;
            var document = screen.AddComponent<UIDocument>();
            document.panelSettings = PanelSettingsAsset();
            game.hud = screen.AddComponent<Hud>();
            game.hud.weapon = player.weapon;
            game.hud.motor = player.motor;
            game.hud.textColor = Palette.Cream;
            game.hud.accentColor = Palette.Amber;

            player.targetGroups = groups;
            EditorUtility.SetDirty(player);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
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
            fx.dropMesh = MeshFactory.Diamond(new Vector3(1f, 1f, 1.5f));
            fx.splatMeshes = new[] { MeshFactory.Splat(1, false), MeshFactory.Splat(2, false), MeshFactory.Splat(3, true), MeshFactory.Splat(4, false), MeshFactory.Splat(5, true) };
            fx.splatPrefab = SavePrefab(Part(null, "Blutspritzer", fx.splatMeshes[0], blood, Vector3.zero));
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
