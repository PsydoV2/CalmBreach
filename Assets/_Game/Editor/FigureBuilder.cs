using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach.EditorTools
{
    /// <summary>Gegner mit Waffe und Geiseln, beide auf Grundlage der Gelenkfigur des Schießstands.</summary>
    public static partial class RangeBuilder
    {
        static readonly string[] Civil =
        {
            "Gürteltasche", "Holster", "Pistolengriff", "Weste vorn", "Weste hinten", "Träger", "Seitengurt", "Magazintasche", "Lasche", "Zielmarke", "Funkgerät",
            "Antenne", "Rucksack", "Halstuch", "Mützenbund", "Ellbogenschutz", "Abzeichen", "Beintasche", "Taschenklappe", "Beingurt", "Knieschoner", "Handschuhe"
        };

        static Transform[] BonesOf(TargetDummy dummy, params string[] names) => names.Select(n => dummy.bones.First(b => b.name == n).transform).ToArray();

        /// <summary>Hängt die Figur so ein, dass der Gegner selbst entlang +Z schaut.</summary>
        static TargetDummy Mount(GameObject root, GameObject figure)
        {
            figure.transform.SetParent(root.transform, false);
            figure.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            return figure.GetComponent<TargetDummy>();
        }

        /// <summary>Zielperson: Bordeauxrote Jacke, kein Hut, keine Weste. Schon von Weitem kein Bewacher.</summary>
        static Enemy BuildTargetPersonPrefab() => BuildEnemyPrefab("Gegner Zielperson", false, false, true);

        /// <summary>armored = Helm und schwere Weste. Hält auf die Brust einen Treffer mehr aus, ein Kopftreffer genügt weiter.</summary>
        static Enemy BuildEnemyPrefab(string label, bool rifle, bool armored = false, bool person = false, Role role = Role.Wache)
        {
            var root = new GameObject(label);
            var wine = Palette.Lit("Jacke Zielperson", Palette.Hex("7B2F45"), 0.1f);
            var dummy = Mount(root, person ? Figure("Figur", wine, Palette.Lit("Jacke Zielperson dunkel", Palette.Hex("54202F"), 0.1f), black, Palette.Lit("Haar grau", Palette.Hex("B9B4AC"), 0.1f), Civil) : Figure("Figur", jacket, jacketDark, trousers, coral, armored ? new[] { "Zielmarke", "Holster", "Pistolengriff", "Mütze", "Mützenbund", "Weste vorn", "Weste hinten", "Funkgerät", "Antenne" } : role == Role.Scharfschütze ? new[] { "Zielmarke", "Holster", "Pistolengriff", "Mütze", "Mützenbund", "Rucksack" } : rifle ? new[] { "Zielmarke", "Holster", "Pistolengriff" } : new[] { "Zielmarke", "Rucksack", "Magazintasche", "Lasche" }));

            if (armored)
            {
                dummy.maxHealth = 130f;
                var steel = Palette.Lit("Panzerung", Palette.Hex("4E5B66"), 0.35f);
                Part(dummy.head, "Helm", MeshFactory.Box(new Vector3(0.265f, 0.15f, 0.29f), 0.055f, 0.78f), steel, new Vector3(0f, 0.262f, 0.005f));
                Part(dummy.head, "Helmrand", MeshFactory.Box(new Vector3(0.28f, 0.03f, 0.305f), 0.012f), black, new Vector3(0f, 0.2f, 0.005f));
                Part(dummy.head, "Helmstreifen", MeshFactory.Box(new Vector3(0.05f, 0.155f, 0.294f), 0.02f, 0.8f), coral, new Vector3(0f, 0.263f, 0.005f));
                foreach (int side in new[] { -1, 1 })
                {
                    Part(dummy.head, "Ohrenschutz", MeshFactory.Box(new Vector3(0.03f, 0.1f, 0.1f), 0.012f), steel, new Vector3(side * 0.122f, 0.15f, 0.01f));
                    Part(dummy.arms[side < 0 ? 0 : 1], "Schulterplatte", MeshFactory.Box(new Vector3(0.15f, 0.13f, 0.17f), 0.04f, 0.8f), steel, new Vector3(side * 0.015f, -0.02f, 0f));
                    Part(dummy.chest, "Platte", MeshFactory.Box(new Vector3(0.36f, 0.36f, 0.065f), 0.025f), steel, new Vector3(0f, 0.225f, side * 0.142f));
                    Part(dummy.chest, "Kragenplatte", MeshFactory.Box(new Vector3(0.24f, 0.09f, 0.03f), 0.014f), steel, new Vector3(0f, 0.45f, side * 0.115f), new Vector3(side * 14f, 0f, 0f));
                }
            }

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.28f;
            agent.height = 1.8f;
            agent.speed = 2f;
            agent.acceleration = 14f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 0.05f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.areaMask = NavMesh.AllAreas & ~(1 << NavMeshHolder.Outside);
            agent.enabled = false;

            // Kabelbinder an den Handgelenken, erst nach der Festnahme zu sehen
            var ties = BonesOf(dummy, "Unterarm links", "Unterarm rechts").Select(arm =>
            {
                var tie = Empty(arm, "Kabelbinder");
                Part(tie, "Band", MeshFactory.Box(new Vector3(0.104f, 0.02f, 0.112f), 0.007f), cream, new Vector3(0f, -0.248f, 0f));
                Part(tie, "Schloss", MeshFactory.Box(new Vector3(0.026f, 0.03f, 0.02f), 0.005f), cream, new Vector3(0f, -0.248f, 0.06f));
                return tie.gameObject;
            }).ToArray();

            bool sniper = role == Role.Scharfschütze, bearer = role == Role.Schildträger;
            if (sniper) DressSniper(dummy);
            EnemyScope scope = null;
            var weapon = sniper ? BuildEnemySniper(root.transform, out scope) : rifle ? BuildEnemyRifle(root.transform) : BuildEnemyPistol(root.transform);
            var shield = bearer ? BuildEnemyShield(root.transform) : null;
            var body = root.AddComponent<EnemyBody>();
            body.dummy = dummy;
            body.gun = weapon.transform;
            body.magazine = weapon.transform.Find("Magazin").gameObject;
            body.supportGrip = rifle ? new Vector3(0f, -0.01f, 0.3f) : new Vector3(0.025f, -0.075f, 0.015f);
            body.hold = rifle ? new Vector3(-0.13f, 0.4f, -0.27f) : new Vector3(-0.04f, 0.43f, -0.46f);
            body.legs = BonesOf(dummy, "Oberschenkel links", "Oberschenkel rechts", "Unterschenkel links", "Unterschenkel rechts");
            body.oneHanded = !rifle && !bearer;
            if (bearer)
            {
                body.hold = new Vector3(-0.27f, 0.36f, -0.42f);
                body.shield = shield;
            }
            body.ties = ties;

            var enemy = root.AddComponent<Enemy>();
            enemy.dummy = dummy;
            enemy.body = body;
            enemy.gun = weapon;
            enemy.agent = agent;
            enemy.evasive = person;
            enemy.role = role;
            enemy.shield = shield;
            enemy.scope = scope;
            enemy.viewRange = sniper ? 42f : 24f;
            if (shield != null) shield.enemy = enemy;
            if (!person) enemy.mask = BuildMask(dummy.head);
            root.AddComponent<Arrest>().enemy = enemy;
            enemy.places = enemy.patrol = enemy.covers = new Transform[0];

            MeshMerger.Merge(root, label);
            SetLayer(dummy.gameObject, Layers.Target);
            SetLayer(weapon.gameObject, Layers.Debris);
            if (shield != null) SetLayer(shield.gameObject, Layers.Target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{label}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Enemy>();
        }

        static EnemyGun BuildEnemyRifle(Transform parent)
        {
            var gunRoot = Empty(parent, "Karabiner");
            Block(gunRoot, "Gehäuse", new Vector3(0.045f, 0.07f, 0.28f), new Vector3(0f, 0.02f, 0.07f), gun);
            Block(gunRoot, "Deckel", new Vector3(0.036f, 0.025f, 0.24f), new Vector3(0f, 0.062f, 0.05f), gunLight);
            Block(gunRoot, "Handschutz", new Vector3(0.046f, 0.052f, 0.2f), new Vector3(0f, 0.022f, 0.31f), wood, 0.012f);
            Block(gunRoot, "Schaft", new Vector3(0.036f, 0.065f, 0.24f), new Vector3(0f, -0.005f, -0.18f), wood, 0.012f, new Vector3(-6f, 0f, 0f));
            Block(gunRoot, "Kolben", new Vector3(0.04f, 0.11f, 0.03f), new Vector3(0f, -0.022f, -0.3f), black, 0.008f);
            Block(gunRoot, "Griff", new Vector3(0.03f, 0.1f, 0.042f), new Vector3(0f, -0.06f, 0f), wood, 0.01f, new Vector3(14f, 0f, 0f));
            Block(gunRoot, "Magazin", new Vector3(0.026f, 0.16f, 0.06f), new Vector3(0f, -0.075f, 0.14f), gunLight, 0.01f, new Vector3(-16f, 0f, 0f));
            Pipe(gunRoot, "Lauf", 0.011f, 0.2f, new Vector3(0f, 0.03f, 0.5f), gunLight);
            Pipe(gunRoot, "Bremse", 0.017f, 0.05f, new Vector3(0f, 0.03f, 0.6f), black);
            Block(gunRoot, "Korn", new Vector3(0.008f, 0.05f, 0.012f), new Vector3(0f, 0.06f, 0.52f), black, 0.002f);
            Pipe(gunRoot, "Lampengehäuse", 0.016f, 0.09f, new Vector3(-0.036f, 0.022f, 0.38f), black);
            var weapon = EnemyWeapon(gunRoot, "Sturmgewehr", new Vector3(0f, 0.03f, 0.63f), new Vector3(0f, 0f, 0.13f), new Vector3(0.05f, 0.14f, 0.9f), 3, 0.13f);
            var lamp = Empty(gunRoot, "Lampe", new Vector3(-0.036f, 0.022f, 0.43f));
            weapon.lampGlass = Pipe(lamp, "Lampenglas", 0.0155f, 0.004f, Vector3.zero, Palette.Glow("Lampenglas Gegner", Palette.Hex("FFE9C4"), 3.2f));
            weapon.lamp = lamp.gameObject.AddComponent<Light>();
            weapon.lamp.type = LightType.Spot;
            weapon.lamp.spotAngle = 46f;
            weapon.lamp.innerSpotAngle = 16f;
            weapon.lamp.range = 13f;
            weapon.lamp.intensity = 40f;
            weapon.lamp.color = Palette.Hex("FFE2B4");
            weapon.lamp.shadows = LightShadows.None;
            weapon.lamp.enabled = false;
            return weapon;
        }

        static EnemyGun BuildEnemyPistol(Transform parent)
        {
            var gunRoot = Empty(parent, "Pistole");
            Block(gunRoot, "Schlitten", new Vector3(0.03f, 0.036f, 0.2f), new Vector3(0f, 0.035f, 0.06f), gunLight);
            Block(gunRoot, "Rahmen", new Vector3(0.027f, 0.022f, 0.17f), new Vector3(0f, 0.008f, 0.06f), gun);
            Block(gunRoot, "Griff", new Vector3(0.03f, 0.11f, 0.045f), new Vector3(0f, -0.05f, -0.005f), gun, 0.01f, new Vector3(12f, 0f, 0f));
            Block(gunRoot, "Magazin", new Vector3(0.024f, 0.05f, 0.038f), new Vector3(0f, -0.1f, -0.016f), gunLight, 0.006f, new Vector3(12f, 0f, 0f));
            return EnemyWeapon(gunRoot, "Pistole", new Vector3(0f, 0.036f, 0.17f), new Vector3(0f, 0f, 0.05f), new Vector3(0.04f, 0.14f, 0.22f), 2, 0.3f);
        }

        static EnemyGun EnemyWeapon(Transform root, string data, Vector3 muzzleAt, Vector3 center, Vector3 size, int burst, float interval)
        {
            var weapon = root.gameObject.AddComponent<EnemyGun>();
            weapon.data = AssetDatabase.LoadAssetAtPath<WeaponData>($"{Data}/{data}.asset");
            weapon.burst = burst;
            weapon.interval = interval;
            weapon.muzzle = Empty(root, "Mündung", muzzleAt);
            var fire = Palette.Glow("Mündungsfeuer Gegner", Palette.Hex("FFB55A"), 2.4f);
            var flash = Empty(weapon.muzzle, "Mündungsfeuer", new Vector3(0f, 0f, 0.05f));
            Part(flash, "Kern", MeshFactory.Diamond(new Vector3(0.035f, 0.035f, 0.15f)), fire, new Vector3(0f, 0f, 0.04f));
            for (int i = 0; i < 3; i++) Part(flash, "Zacke", MeshFactory.Diamond(new Vector3(0.014f, 0.095f, 0.025f)), fire, Vector3.zero, new Vector3(0f, 0f, i * 60f));
            var light = flash.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Palette.Hex("FFC27A");
            light.range = 5f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
            weapon.flash = flash.gameObject;
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.center = center;
            shape.size = size;
            weapon.shape = shape;
            weapon.body = root.gameObject.AddComponent<Rigidbody>();
            weapon.body.mass = 3f;
            weapon.body.isKinematic = true;
            weapon.body.interpolation = RigidbodyInterpolation.None;
            return weapon;
        }

        static Hostage BuildHostagePrefab(string label, Material shirt, Material shirtDark, Material legs, Material hair)
        {
            var root = new GameObject(label);
            var dummy = Mount(root, Figure("Figur", shirt, shirtDark, legs, hair, Civil));
            dummy.friendly = true;
            dummy.maxHealth = 160f;
            dummy.focusColor = new Color(0.35f, 1.9f, 1.7f);
            var hostage = root.AddComponent<Hostage>();
            hostage.dummy = dummy;
            hostage.legs = BonesOf(dummy, "Oberschenkel links", "Oberschenkel rechts", "Unterschenkel links", "Unterschenkel rechts");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.25f;
            agent.height = 1.8f;
            agent.acceleration = 9f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 0.08f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.enabled = false;
            var escort = root.AddComponent<Escort>();
            escort.hostage = hostage;
            escort.agent = agent;
            hostage.escort = escort;

            // Seile um Brust und Oberarme: Gefesselte sind auf den ersten Blick keine Gegner.
            var ropes = Empty(dummy.chest, "Fesseln");
            for (int i = 0; i < 5; i++)
                Part(ropes, "Seil", MeshFactory.Box(new Vector3(0.485f, 0.02f, 0.285f), 0.009f), amber, new Vector3(0f, 0.12f + i * 0.033f, 0f), new Vector3(0f, 0f, i % 2 == 0 ? 2.5f : -2f));
            hostage.ropes = ropes.gameObject;

            MeshMerger.Merge(root, label);
            SetLayer(root, Layers.Target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{label}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Hostage>();
        }
    }
}
