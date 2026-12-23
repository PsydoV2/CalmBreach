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
            if (asset != null) return asset; // Eigene Einstellungen bleiben beim Neuaufbau erhalten.

            asset = ScriptableObject.CreateInstance<T>();
            fillNew?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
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
            bank.slowMotion = SoundSynth.Clip("slow_motion");
            bank.casing = Clips("casing", 3);
            bank.impact = Clips("impact", 3);
            bank.impactMetal = Clips("impact_metal", 2);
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

            for (int x = 0; x < 7; x++)
                for (int z = 0; z < 21; z++)
                    Solid(hall, "Bodenplatte", new Vector3(1.98f, 0.3f, 1.98f), new Vector3(-6f + x * 2f, -0.15f, start + 1f + z * 2f), floor, 0.02f);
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

            // Kugelfang
            Solid(hall, "Kugelfang", new Vector3(width, 0.6f, 5.2f), new Vector3(0f, 1.1f, end - 1.6f), sand, 0.08f, new Vector3(-48f, 0f, 0f));
            Solid(hall, "Startlinie", new Vector3(width - 0.4f, 0.02f, 0.12f), new Vector3(0f, 0.005f, 1.5f), amber, 0.005f);
        }

        static void PlaceProps()
        {
            var props = Empty(null, "Einrichtung");

            // Kulissenzimmer links: Rückwand und Seitenwand mit Durchgang
            Solid(props, "Kulisse hinten", new Vector3(7.6f, 2.7f, 0.18f), new Vector3(-3.1f, 1.35f, 13.4f), cream);
            Solid(props, "Kulisse hinten Leiste", new Vector3(7.6f, 0.16f, 0.24f), new Vector3(-3.1f, 0.08f, 13.4f), darkWood, 0.02f);
            Solid(props, "Kulisse Seite", new Vector3(0.18f, 2.7f, 2.4f), new Vector3(0.7f, 1.35f, 12.2f), cream);
            Solid(props, "Teppich", new Vector3(4.4f, 0.03f, 3f), new Vector3(-3.2f, 0.01f, 10.2f), teal, 0.01f);

            Crate(props, new Vector3(-5.6f, 0f, 8.2f), 0.95f, 8f);
            Crate(props, new Vector3(-5.5f, 0.95f, 8.3f), 0.6f, -14f);
            Crate(props, new Vector3(-0.2f, 0f, 9f), 0.9f, 20f);
            Crate(props, new Vector3(6f, 0f, 13f), 1.1f, 5f);
            Crate(props, new Vector3(5.9f, 0f, 20.6f), 1.1f, -9f);
            Crate(props, new Vector3(-5.8f, 0f, 22f), 1.2f, 12f);
            Crate(props, new Vector3(-4.5f, 0f, 22.4f), 0.8f, -20f);

            // Regal und Tisch mit zerbrechlicher Deko
            var shelf = Empty(props, "Regal", new Vector3(-3.3f, 0f, 13.1f));
            foreach (float y in new[] { 1.25f, 1.85f }) Solid(shelf, "Brett", new Vector3(3f, 0.06f, 0.3f), new Vector3(0f, y, 0f), wood, 0.015f);
            for (int i = 0; i < 6; i++) Vase(shelf, new Vector3(-1.25f + i * 0.5f, 1.28f, 0f), i);
            for (int i = 0; i < 5; i++) Vase(shelf, new Vector3(-1f + i * 0.5f, 1.88f, 0f), i + 2);

            var table = Empty(props, "Tisch", new Vector3(3.9f, 0f, 8f));
            Solid(table, "Platte", new Vector3(1.7f, 0.08f, 0.8f), new Vector3(0f, 0.86f, 0f), wood, 0.02f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Solid(table, "Bein", new Vector3(0.09f, 0.82f, 0.09f), new Vector3(x * 0.74f, 0.41f, z * 0.3f), darkWood, 0.015f);
            for (int i = 0; i < 4; i++) Vase(table, new Vector3(-0.6f + i * 0.4f, 0.9f, 0f), i);

            // Stahlplatten auf der freien Bahn: Funken und metallischer Klang
            for (int i = 0; i < 3; i++)
            {
                var stand = Empty(props, "Stahlplatte", new Vector3(3.2f + i * 1.1f, 0f, 22.5f));
                Solid(stand, "Pfosten", new Vector3(0.07f, 1.3f, 0.07f), new Vector3(0f, 0.65f, 0.05f), darkWood, 0.01f);
                Solid(stand, "Platte", new Vector3(0.46f, 0.6f, 0.05f), new Vector3(0f, 1.5f, 0f), gunLight, 0.02f).AddComponent<Surface>();
            }

            // Werkbank am Start als Hintergrund
            Solid(props, "Bank", new Vector3(3f, 0.1f, 0.6f), new Vector3(5.2f, 0.5f, -3.4f), wood, 0.02f);
            Solid(props, "Bankfuß", new Vector3(0.12f, 0.45f, 0.5f), new Vector3(4f, 0.22f, -3.4f), darkWood);
            Solid(props, "Bankfuß", new Vector3(0.12f, 0.45f, 0.5f), new Vector3(6.4f, 0.22f, -3.4f), darkWood);
        }

        static void Crate(Transform parent, Vector3 position, float size, float turn)
        {
            var crate = Solid(parent, "Kiste", Vector3.one * size, position + Vector3.up * (size * 0.5f), wood, 0.03f, new Vector3(0f, turn, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                Part(crate.transform, "Leiste", MeshFactory.Box(new Vector3(size * 1.03f, size * 0.12f, size * 1.03f), 0.015f), darkWood, Vector3.up * (side * size * 0.43f));
            }
        }

        static void Vase(Transform parent, Vector3 position, int variant)
        {
            var materials = new[] { teal, amber, glass, cream };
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
                body.angularDamping = 0.6f;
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

            // Die Puppe schaut entlang -Z, also zum Spieler. Vorne ist deshalb -Z.
            var pelvis = Bone("Becken", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.31f, 0.2f, 0.21f), Vector3.zero, 12f, 1f, navy);
            var chest = Bone("Brust", pelvis.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.42f, 0.42f, 0.25f), new Vector3(0f, 0.22f, 0f), 20f, 1.15f, coral, 1.08f);
            Part(chest.transform, "Weste", MeshFactory.Box(new Vector3(0.36f, 0.32f, 0.29f), 0.03f), navy, new Vector3(0f, 0.2f, 0f));
            Part(chest.transform, "Zielmarke", MeshFactory.Cylinder(8, 0.075f, 0.075f, 0.02f), amber, new Vector3(0f, 0.23f, -0.15f), new Vector3(90f, 0f, 0f));
            Joint(chest, pelvis, Vector3.right, Vector3.forward, -25f, 25f, 18f, 12f);

            var head = Bone("Kopf", chest.transform, new Vector3(0f, 1.52f, 0f), new Vector3(0.21f, 0.25f, 0.23f), new Vector3(0f, 0.14f, 0f), 5f, 3f, cream, 0.92f);
            head.head = true;
            Part(head.transform, "Hals", MeshFactory.Cylinder(8, 0.06f, 0.055f, 0.1f), cream, new Vector3(0f, -0.01f, 0f));
            Part(head.transform, "Mütze", MeshFactory.Box(new Vector3(0.24f, 0.1f, 0.26f), 0.03f, 0.85f), coral, new Vector3(0f, 0.25f, 0f));
            Part(head.transform, "Visier", MeshFactory.Box(new Vector3(0.17f, 0.05f, 0.03f), 0.01f), navy, new Vector3(0f, 0.15f, -0.115f));
            Joint(head, chest, Vector3.right, Vector3.forward, -35f, 25f, 25f, 20f);

            foreach (int side in new[] { -1, 1 })
            {
                string label = side < 0 ? " links" : " rechts";
                var upperArm = Bone("Oberarm" + label, chest.transform, new Vector3(side * 0.265f, 1.45f, 0f), new Vector3(0.115f, 0.29f, 0.125f), new Vector3(side * 0.01f, -0.13f, 0f), 2.6f, 0.8f, coral);
                Joint(upperArm, chest, Vector3.right, Vector3.forward, -70f, 60f, 60f, 25f);
                var lowerArm = Bone("Unterarm" + label, upperArm.transform, new Vector3(side * 0.275f, 1.17f, 0f), new Vector3(0.095f, 0.28f, 0.1f), new Vector3(0f, -0.13f, 0f), 1.8f, 0.8f, cream);
                Part(lowerArm.transform, "Hand", MeshFactory.Box(new Vector3(0.09f, 0.12f, 0.11f), 0.025f), navy, new Vector3(0f, -0.31f, 0f));
                Joint(lowerArm, upperArm, Vector3.right, Vector3.forward, -5f, 110f, 5f, 5f);

                var upperLeg = Bone("Oberschenkel" + label, pelvis.transform, new Vector3(side * 0.1f, 0.88f, 0f), new Vector3(0.155f, 0.42f, 0.17f), new Vector3(0f, -0.19f, 0f), 7f, 0.8f, navy);
                Joint(upperLeg, pelvis, Vector3.right, Vector3.forward, -30f, 80f, 30f, 10f);
                var lowerLeg = Bone("Unterschenkel" + label, upperLeg.transform, new Vector3(side * 0.1f, 0.48f, 0f), new Vector3(0.12f, 0.4f, 0.13f), new Vector3(0f, -0.19f, 0f), 4f, 0.8f, coral);
                Part(lowerLeg.transform, "Schuh", MeshFactory.Box(new Vector3(0.13f, 0.1f, 0.26f), 0.03f), navy, new Vector3(0f, -0.4f, -0.05f));
                Joint(lowerLeg, upperLeg, Vector3.right, Vector3.forward, -110f, 5f, 5f, 5f);
            }

            dummy.pelvis = pelvis.transform;
            dummy.chest = chest.transform;
            dummy.bones = bones.ToArray();
            SetLayer(root, Layers.Target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/Zielpuppe.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<TargetDummy>();
        }

        static TargetGroup[] PlaceTargets(TargetDummy prefab)
        {
            var root = Empty(null, "Ziele");

            TargetGroup Group(string name, bool slow, float delay, params Vector3[] places)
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
                group.slowMotionOnClear = slow;
                group.standUpDelay = delay;
                return group;
            }

            var room = Group("Zimmer", true, 3f, new Vector3(-4.6f, 0f, 9.6f), new Vector3(-2.4f, 0f, 11.4f), new Vector3(-1.4f, 0f, 8.4f));
            var railA = Group("Schiene A", false, 2.5f, new Vector3(1.9f, 0f, 16f));
            var railB = Group("Schiene B", false, 2.5f, new Vector3(1.9f, 0f, 19f));
            var far = Group("Fern", false, 2.5f, new Vector3(2.4f, 0f, 27f), new Vector3(4.8f, 0f, 31f));

            AddRail(railA, new Vector3(3.4f, 0f, 0f), 6f);
            AddRail(railB, new Vector3(3f, 0f, 0f), 4f);
            return new[] { room, railA, railB, far };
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

            Block("Gehäuse oben", new Vector3(0.042f, 0.05f, 0.25f), new Vector3(0f, 0.047f, 0.03f), gun);
            Block("Gehäuse unten", new Vector3(0.038f, 0.042f, 0.2f), new Vector3(0f, 0.008f, 0.015f), gunTan);
            Block("Magazinschacht", new Vector3(0.036f, 0.05f, 0.075f), new Vector3(0f, -0.02f, 0.085f), gunTan, 0.006f, new Vector3(-6f, 0f, 0f));
            Block("Handschutz", new Vector3(0.05f, 0.054f, 0.27f), new Vector3(0f, 0.043f, 0.292f), gunTan, 0.012f);
            for (int i = 0; i < 4; i++) Block("Lüftung", new Vector3(0.054f, 0.014f, 0.034f), new Vector3(0f, 0.045f, 0.205f + i * 0.058f), gun, 0.004f);
            Block("Schiene", new Vector3(0.02f, 0.012f, 0.5f), new Vector3(0f, 0.077f, 0.165f), gun, 0.003f);
            Pipe("Lauf", 0.0095f, 0.16f, new Vector3(0f, 0.045f, 0.5f), gunLight);
            Pipe("Mündungsbremse", 0.016f, 0.065f, new Vector3(0f, 0.045f, 0.585f), gun, 0.014f);
            Block("Korn", new Vector3(0.008f, 0.03f, 0.012f), new Vector3(0f, 0.09f, 0.4f), gun, 0.002f);

            Pipe("Schaftrohr", 0.014f, 0.13f, new Vector3(0f, 0.04f, -0.15f), gun);
            Block("Schaft", new Vector3(0.034f, 0.085f, 0.12f), new Vector3(0f, 0.018f, -0.235f), gunTan, 0.01f);
            Block("Schaftkappe", new Vector3(0.036f, 0.115f, 0.02f), new Vector3(0f, 0.006f, -0.3f), gun, 0.006f);
            Block("Griff", new Vector3(0.032f, 0.105f, 0.042f), new Vector3(0f, -0.055f, -0.045f), gun, 0.009f, new Vector3(18f, 0f, 0f));
            Block("Abzugbügel", new Vector3(0.012f, 0.006f, 0.06f), new Vector3(0f, -0.036f, 0.01f), gun, 0.002f);
            Block("Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.022f, 0.005f), gunLight, 0.002f);

            var bolt = Empty(root, "Verschluss", new Vector3(0.022f, 0.052f, 0.035f));
            Block("Verschlussfläche", new Vector3(0.004f, 0.02f, 0.06f), Vector3.zero, gunLight, 0.001f, default, bolt);
            Block("Ladehebel", new Vector3(0.022f, 0.01f, 0.012f), new Vector3(0.011f, 0.004f, 0.026f), gunLight, 0.003f, default, bolt);

            var magazine = Empty(root, "Magazin", new Vector3(0f, -0.045f, 0.09f));
            Block("Magazin oben", new Vector3(0.026f, 0.085f, 0.06f), new Vector3(0f, -0.03f, 0.002f), gun, 0.005f, new Vector3(-8f, 0f, 0f), magazine);
            Block("Magazin unten", new Vector3(0.026f, 0.08f, 0.06f), new Vector3(0f, -0.1f, 0.018f), gun, 0.005f, new Vector3(-19f, 0f, 0f), magazine);
            Block("Magazinboden", new Vector3(0.031f, 0.014f, 0.066f), new Vector3(0f, -0.139f, 0.033f), gunTan, 0.004f, new Vector3(-19f, 0f, 0f), magazine);

            // Leuchtpunktvisier: offener Rahmen, der Punkt sitzt auf der Schusslinie
            var sight = Empty(root, "Visier", new Vector3(0f, 0.128f, 0.045f));
            Block("Visierfuß", new Vector3(0.028f, 0.02f, 0.06f), new Vector3(0f, -0.036f, 0f), gun, 0.004f, default, sight);
            Block("Rahmen links", new Vector3(0.005f, 0.054f, 0.026f), new Vector3(-0.0275f, 0f, 0f), gun, 0.0015f, default, sight);
            Block("Rahmen rechts", new Vector3(0.005f, 0.054f, 0.026f), new Vector3(0.0275f, 0f, 0f), gun, 0.0015f, default, sight);
            Block("Rahmen oben", new Vector3(0.06f, 0.005f, 0.026f), new Vector3(0f, 0.027f, 0f), gun, 0.0015f, default, sight);
            Block("Rahmen unten", new Vector3(0.06f, 0.005f, 0.026f), new Vector3(0f, -0.027f, 0f), gun, 0.0015f, default, sight);
            var dot = Part(sight, "Leuchtpunkt", MeshFactory.Diamond(new Vector3(0.00085f, 0.00085f, 0.0002f)), Palette.Glow("Leuchtpunkt", Palette.Hex("FF4A2E"), 5f), Vector3.zero);

            // Hände und Unterarme
            var right = Empty(root, "Rechte Hand", new Vector3(0.004f, -0.05f, -0.05f));
            Block("Handfläche", new Vector3(0.052f, 0.078f, 0.066f), new Vector3(0.004f, 0f, -0.008f), glove, 0.014f, new Vector3(18f, 0f, 0f), right);
            Block("Finger", new Vector3(0.05f, 0.056f, 0.03f), new Vector3(-0.004f, -0.006f, 0.036f), glove, 0.01f, new Vector3(18f, 0f, 0f), right);
            Block("Zeigefinger", new Vector3(0.014f, 0.016f, 0.06f), new Vector3(0.02f, 0.036f, 0.048f), glove, 0.005f, default, right);
            Forearm(right, new Vector3(0.012f, -0.03f, -0.03f), new Vector3(0.12f, -0.2f, -0.3f));

            var left = Empty(root, "Linke Hand", new Vector3(-0.004f, 0.005f, 0.3f));
            Block("Handfläche", new Vector3(0.07f, 0.03f, 0.085f), new Vector3(0f, -0.002f, 0f), glove, 0.012f, default, left);
            Block("Daumen", new Vector3(0.016f, 0.046f, 0.03f), new Vector3(0.036f, 0.028f, 0f), glove, 0.006f, new Vector3(0f, 0f, 8f), left);
            Block("Finger", new Vector3(0.016f, 0.05f, 0.08f), new Vector3(-0.036f, 0.028f, 0f), glove, 0.006f, new Vector3(0f, 0f, -8f), left);
            Forearm(left, new Vector3(-0.005f, -0.02f, -0.03f), new Vector3(-0.2f, -0.24f, -0.3f));

            var muzzle = Empty(root, "Mündung", new Vector3(0f, 0.045f, 0.625f));
            var flash = Empty(muzzle, "Mündungsfeuer", new Vector3(0f, 0f, 0.05f));
            var fire = Palette.Glow("Mündungsfeuer", Palette.Hex("FFC46B"), 6f);
            Part(flash, "Kern", MeshFactory.Diamond(new Vector3(0.03f, 0.03f, 0.13f)), fire, new Vector3(0f, 0f, 0.05f));
            for (int i = 0; i < 3; i++) Part(flash, "Zacke", MeshFactory.Diamond(new Vector3(0.012f, 0.085f, 0.02f)), fire, Vector3.zero, new Vector3(0f, 0f, i * 60f));
            var light = Empty(muzzle, "Mündungslicht", new Vector3(0f, 0.02f, 0.15f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Palette.Hex("FFB866");
            light.intensity = 14f;
            light.range = 9f;
            light.shadows = LightShadows.None;

            var ejector = Empty(root, "Auswurf", new Vector3(0.036f, 0.055f, 0.035f));

            foreach (var visual in root.GetComponentsInChildren<Renderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;

            weapon.muzzle = muzzle;
            view.sight = sight;
            view.sightDot = dot.transform;
            view.magazine = magazine;
            view.bolt = bolt;
            view.leftHand = left;
            view.ejector = ejector;
            view.flash = flash.gameObject;
            view.flashLight = light;
            return weapon;
        }

        static void Forearm(Transform hand, Vector3 wrist, Vector3 elbow)
        {
            var direction = elbow - wrist;
            var arm = Part(hand, "Unterarm", MeshFactory.Cylinder(8, 0.034f, 0.05f, direction.magnitude), sleeve, (wrist + elbow) * 0.5f);
            arm.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            var cuff = Part(hand, "Bündchen", MeshFactory.Cylinder(8, 0.038f, 0.038f, 0.03f), glove, wrist + direction * 0.06f);
            cuff.transform.localRotation = arm.transform.localRotation;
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
            fx.shardMesh = MeshFactory.Diamond(new Vector3(1f, 0.35f, 0.7f));
            fx.sparkMesh = MeshFactory.Diamond(new Vector3(0.006f, 0.006f, 0.07f));
            fx.litParticle = Palette.Particle("Partikel matt", true);
            fx.glowParticle = Palette.Particle("Partikel leuchtend", false);
            fx.dustColor = Palette.Hex("EBD9BC");
            fx.smokeColor = Palette.Hex("CFC6BA");
            fx.sparkColor = Palette.Hex("FFC25A") * 4f;

            fx.holePrefab = SavePrefab(Part(null, "Einschuss", MeshFactory.Cylinder(7, 0.022f, 0.016f, 0.004f), Palette.Lit("Einschuss", Palette.Hex("2B2521"), 0f), Vector3.zero));
            var tracer = Part(null, "Leuchtspur", MeshFactory.Box(new Vector3(0.014f, 0.014f, 1f), 0.004f), Palette.Glow("Leuchtspur", Palette.Hex("FFD08A"), 3f), Vector3.zero);
            fx.tracerPrefab = SavePrefab(tracer);

            var casing = Part(null, "Hülse", MeshFactory.Cylinder(6, 0.0065f, 0.0055f, 0.045f), brass, Vector3.zero);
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
