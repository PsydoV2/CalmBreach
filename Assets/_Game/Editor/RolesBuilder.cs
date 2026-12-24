using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Schild des Schildträgers, Gewehr und Kleidung des Scharfschützen, Sprengfalle für verdrahtete Türen.</summary>
    public static partial class RangeBuilder
    {
        // --- Schildträger ----------------------------------------------------------------

        /// <summary>Hoher Stahlschild mit schmalem Sehschlitz. Kopf und Rumpf sind gedeckt, Unterschenkel und Füße nicht.</summary>
        static EnemyShield BuildEnemyShield(Transform parent)
        {
            var steel = Palette.Lit("Panzerung", Palette.Hex("4E5B66"), 0.35f);
            var root = Empty(parent, "Schutzschild");
            const float width = 0.56f, height = 1.08f;
            foreach (int side in new[] { -1, 1 })
            {
                var wing = Empty(root, "Flügel", new Vector3(side * 0.205f, 0f, -0.02f));
                wing.localEulerAngles = new Vector3(0f, side * 16f, 0f);
                Block(wing, "Flügelplatte", new Vector3(0.15f, height, 0.022f), Vector3.zero, steel, 0.008f);
                Block(wing, "Flügelkante", new Vector3(0.022f, height + 0.01f, 0.032f), new Vector3(side * 0.074f, 0f, 0f), black, 0.008f);
                for (int i = 0; i < 4; i++) Pipe(wing, "Niete", 0.009f, 0.008f, new Vector3(side * 0.045f, -0.42f + i * 0.28f, 0.014f), gunLight);
            }
            Block(root, "Platte unten", new Vector3(0.28f, 0.74f, 0.024f), new Vector3(0f, -0.17f, 0f), steel, 0.008f);
            Block(root, "Platte oben", new Vector3(0.28f, 0.1f, 0.024f), new Vector3(0f, 0.49f, 0f), steel, 0.008f);
            Part(root, "Sehschlitz", MeshFactory.Box(new Vector3(0.27f, 0.24f, 0.016f), 0.003f), Palette.Glass("Panzerglas", Palette.Hex("9FD8D0"), 0.1f), new Vector3(0f, 0.32f, 0f));
            foreach (float y in new[] { 0.2f, 0.44f }) Block(root, "Rahmenleiste", new Vector3(0.3f, 0.026f, 0.036f), new Vector3(0f, y, 0.002f), black, 0.006f);
            Block(root, "Streifen", new Vector3(0.27f, 0.07f, 0.005f), new Vector3(0f, 0.03f, 0.0135f), coral, 0.001f);
            foreach (float y in new[] { -0.535f, 0.535f }) Block(root, "Kante", new Vector3(0.29f, 0.024f, 0.034f), new Vector3(0f, y, 0f), black, 0.008f);
            foreach (int side in new[] { -1, 1 }) Block(root, "Griffhalter", new Vector3(0.02f, 0.024f, 0.06f), new Vector3(side * 0.075f, 0f, -0.04f), gunLight, 0.004f);
            Part(root, "Griffstange", MeshFactory.Cylinder(8, 0.013f, 0.013f, 0.17f), black, new Vector3(0f, 0f, -0.07f), new Vector3(0f, 0f, 90f));

            var shield = root.gameObject.AddComponent<EnemyShield>();
            shield.handle = Empty(root, "Griff", new Vector3(0f, 0f, -0.07f));
            var shape = root.gameObject.AddComponent<BoxCollider>();
            shape.size = new Vector3(width, height, 0.05f);
            shield.shape = shape;
            shield.body = root.gameObject.AddComponent<Rigidbody>();
            shield.body.mass = 9f;
            shield.body.isKinematic = true;
            return shield;
        }

        // --- Scharfschütze ---------------------------------------------------------------

        static EnemyGun BuildEnemySniper(Transform parent, out EnemyScope scope)
        {
            var olive = Palette.Lit("Schaft oliv", Palette.Hex("5E6445"), 0.1f);
            var gunRoot = Empty(parent, "Scharfschützengewehr");
            Block(gunRoot, "Gehäuse", new Vector3(0.044f, 0.055f, 0.3f), new Vector3(0f, 0.028f, 0.06f), gun);
            Block(gunRoot, "Schaft vorn", new Vector3(0.052f, 0.048f, 0.36f), new Vector3(0f, -0.004f, 0.27f), olive, 0.014f);
            Block(gunRoot, "Schaft hinten", new Vector3(0.042f, 0.085f, 0.28f), new Vector3(0f, -0.014f, -0.2f), olive, 0.014f, new Vector3(-5f, 0f, 0f));
            Block(gunRoot, "Backe", new Vector3(0.036f, 0.03f, 0.13f), new Vector3(0f, 0.04f, -0.19f), olive, 0.01f);
            Block(gunRoot, "Kolben", new Vector3(0.044f, 0.12f, 0.03f), new Vector3(0f, -0.028f, -0.345f), black, 0.008f);
            Block(gunRoot, "Griff", new Vector3(0.032f, 0.1f, 0.044f), new Vector3(0f, -0.06f, -0.02f), olive, 0.01f, new Vector3(18f, 0f, 0f));
            Block(gunRoot, "Magazin", new Vector3(0.03f, 0.07f, 0.09f), new Vector3(0f, -0.04f, 0.12f), black, 0.008f);
            Pipe(gunRoot, "Lauf", 0.013f, 0.46f, new Vector3(0f, 0.034f, 0.66f), gunLight);
            Pipe(gunRoot, "Bremse", 0.021f, 0.075f, new Vector3(0f, 0.034f, 0.91f), black);
            Part(gunRoot, "Kammerstängel", MeshFactory.Cylinder(8, 0.007f, 0.007f, 0.06f), gunLight, new Vector3(0.045f, 0.015f, 0.0f), new Vector3(0f, 0f, 60f));
            Pipe(gunRoot, "Fernrohr", 0.019f, 0.26f, new Vector3(0f, 0.095f, 0.06f), black);
            Pipe(gunRoot, "Objektiv", 0.029f, 0.08f, new Vector3(0f, 0.095f, 0.21f), black);
            Pipe(gunRoot, "Okular", 0.025f, 0.06f, new Vector3(0f, 0.095f, -0.08f), black);
            foreach (float z in new[] { -0.01f, 0.12f }) Block(gunRoot, "Montage", new Vector3(0.026f, 0.035f, 0.02f), new Vector3(0f, 0.07f, z), gunLight, 0.004f);

            var weapon = EnemyWeapon(gunRoot, "Scharfschützengewehr", new Vector3(0f, 0.034f, 0.96f), new Vector3(0f, 0.02f, 0.28f), new Vector3(0.06f, 0.16f, 1.3f), 1, 0.5f);
            weapon.force = 3.4f;

            var lens = Empty(gunRoot, "Linse", new Vector3(0f, 0.095f, 0.252f));
            scope = lens.gameObject.AddComponent<EnemyScope>();
            var spark = Palette.Glow("Linsenblitz", Palette.Hex("FFF1CC"), 3.4f);
            scope.glint = Empty(lens, "Blitz");
            Part(scope.glint, "Kern", MeshFactory.Diamond(new Vector3(0.05f, 0.05f, 0.012f)), spark, Vector3.zero);
            for (int i = 0; i < 2; i++) Part(scope.glint, "Strahlen", MeshFactory.Diamond(new Vector3(0.012f, 0.26f, 0.008f)), spark, Vector3.zero, new Vector3(0f, 0f, 45f + i * 90f));
            scope.beam = Empty(lens, "Zielstrahl");
            Part(scope.beam, "Strahl", MeshFactory.Box(new Vector3(0.005f, 0.005f, 1f), 0.001f), Palette.Glass("Zielstrahl", Palette.Hex("FFC98A"), 0.3f), Vector3.zero);
            foreach (var piece in lens.GetComponentsInChildren<Renderer>()) piece.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return weapon;
        }

        /// <summary>Tarnumhang über Schultern und Rücken und Kapuze: von Weitem sofort zu erkennen.</summary>
        static void DressSniper(TargetDummy dummy)
        {
            Material cloth = Palette.Lit("Umhang", Palette.Hex("6C7049"), 0.03f), dark = Palette.Lit("Umhang dunkel", Palette.Hex("4F5437"), 0.03f);
            Part(dummy.head, "Kapuze", MeshFactory.Box(new Vector3(0.27f, 0.24f, 0.25f), 0.06f, 0.75f), cloth, new Vector3(0f, 0.2f, 0.035f));
            Part(dummy.head, "Kapuzenrand", MeshFactory.Box(new Vector3(0.275f, 0.05f, 0.05f), 0.02f), dark, new Vector3(0f, 0.27f, -0.095f));
            Part(dummy.chest, "Umhang Schultern", MeshFactory.Box(new Vector3(0.53f, 0.14f, 0.32f), 0.05f, 0.75f), cloth, new Vector3(0f, 0.41f, 0.01f));
            Part(dummy.chest, "Umhang Rücken", MeshFactory.Box(new Vector3(0.44f, 0.5f, 0.05f), 0.02f, 0.85f), cloth, new Vector3(0f, 0.16f, 0.2f), new Vector3(-4f, 0f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.2f + i * 0.05f;
                Part(dummy.chest, "Zottel", MeshFactory.Box(new Vector3(0.035f, 0.13f + (i * 7 % 4) * 0.02f, 0.014f), 0.005f, 0.7f), i % 2 == 0 ? dark : cloth, new Vector3(x, -0.08f - (i * 5 % 3) * 0.02f, 0.222f), new Vector3(-6f, 0f, (i * 11 % 5 - 2) * 3f));
            }
        }

        // --- Verdrahtete Tür -------------------------------------------------------------

        static DoorTrap BuildDoorTrap()
        {
            var root = new GameObject("Sprengfalle").transform;
            var trap = root.gameObject.AddComponent<DoorTrap>();
            Material shell = Palette.Lit("Schaft oliv", Palette.Hex("5E6445"), 0.1f), copper = Palette.Lit("Draht", Palette.Hex("E08A3C"), 0.5f);

            // Gebogene Ladung auf vier Beinchen, sie zeigt zur Tür.
            trap.device = Empty(root, "Ladung");
            for (int i = -1; i <= 1; i++)
                Block(trap.device, "Gehäuse", new Vector3(0.105f, 0.15f, 0.045f), new Vector3(i * 0.095f, 0.155f, i == 0 ? 0f : -0.014f), shell, 0.01f, new Vector3(0f, i * -18f, 0f));
            Block(trap.device, "Zünder", new Vector3(0.05f, 0.05f, 0.05f), new Vector3(0f, 0.25f, 0f), black, 0.008f);
            Block(trap.device, "Aufdruck", new Vector3(0.08f, 0.03f, 0.004f), new Vector3(0f, 0.16f, -0.024f), cream, 0.001f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Part(trap.device, "Bein", MeshFactory.Cylinder(6, 0.006f, 0.006f, 0.11f), black, new Vector3(x * 0.09f, 0.045f, z * 0.03f), new Vector3(z * 22f, 0f, x * 14f));
            var signal = Part(trap.device, "Zustandslicht", MeshFactory.Cylinder(8, 0.009f, 0.007f, 0.01f), Palette.Glow("Zustandslicht", Palette.Hex("FFB347"), 2.6f), new Vector3(0f, 0.28f, 0f));
            trap.signal = signal.GetComponent<Renderer>();
            trap.signalOff = Palette.Lit("Zustandslicht aus", Palette.Hex("4A3B2A"), 0.3f);
            var shape = trap.device.gameObject.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, 0.15f, 0f);
            shape.size = new Vector3(0.3f, 0.26f, 0.09f);
            trap.shape = shape;

            trap.wire = Empty(root, "Draht");
            Part(trap.wire, "Ader", MeshFactory.Box(new Vector3(0.006f, 0.006f, 1f), 0.001f), copper, Vector3.zero);

            // Vorn: Draht um die Klinke, von dort durch den Spalt an der Zarge
            trap.clue = Empty(root, "Draht an der Klinke");
            foreach (float x in new[] { -0.055f, -0.04f, -0.025f }) Part(trap.clue, "Wicklung", MeshFactory.Frame(0.036f, 0.04f, 0.008f, 0.006f, 0.007f), copper, new Vector3(x, 0.01f, 0.008f), new Vector3(0f, 90f, 0f));
            Part(trap.clue, "Zuleitung", MeshFactory.Cylinder(6, 0.0035f, 0.0035f, 0.1f), copper, new Vector3(0.016f, 0.025f, 0.004f), new Vector3(0f, 0f, 70f));
            var end = Empty(trap.clue, "Lose Enden");
            Part(end, "Ende", MeshFactory.Cylinder(6, 0.0035f, 0.0035f, 0.08f), copper, new Vector3(-0.05f, -0.045f, -0.01f), new Vector3(20f, 0f, 14f));
            trap.cutEnd = end.gameObject;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"{Prefabs}/Sprengfalle.prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab.GetComponent<DoorTrap>();
        }
    }
}
