using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>Rauchgranate, Sprengladung und Türkamera.</summary>
    public static partial class RangeBuilder
    {
        // --- Rauch -----------------------------------------------------------------

        /// <summary>Schlanke Dose mit Petrolband und Austrittslöchern oben.</summary>
        static void SmokeCan(Transform model, Material band)
        {
            Part(model, "Körper", MeshFactory.Cylinder(12, 0.026f, 0.026f, 0.092f), Palette.Lit("Rauchdose", Palette.Hex("8E9489"), 0.3f), Vector3.down * 0.016f);
            foreach (float y in new[] { -0.062f, 0.03f }) Part(model, "Rand", MeshFactory.Cylinder(12, 0.0275f, 0.0275f, 0.006f), gunLight, Vector3.up * y);
            Part(model, "Band", MeshFactory.Cylinder(12, 0.0266f, 0.0266f, 0.026f), band, Vector3.down * 0.026f);
            Part(model, "Streifen", MeshFactory.Cylinder(12, 0.0268f, 0.0268f, 0.004f), cream, Vector3.down * 0.008f);
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0f, i * 60f, 0f);
                Part(model, "Austritt", MeshFactory.Cylinder(8, 0.0042f, 0.0042f, 0.003f), black, turn * Vector3.forward * 0.0256f + Vector3.up * 0.014f, new Vector3(90f, i * 60f, 0f));
            }
        }

        static SmokeCloud BuildSmokeCloud() => SaveCloud("Rauchwolke", c => { });

        /// <summary>Tränengas: dünner als Rauch und gelblich, man sieht noch hindurch.</summary>
        static SmokeCloud BuildGasCloud() => SaveCloud("Gaswolke", c => { c.gas = true; c.veil = 0.2f; c.cells = 460; c.holdTime = 16f; c.color = new Color(0.9f, 0.87f, 0.66f); });

        static SmokeCloud BuildDustCloud() => SaveCloud("Staubwolke", c => { c.holdTime = 0.35f; c.fadeTime = 2.6f; c.swell = 9f; });

        static SmokeCloud SaveCloud(string name, System.Action<SmokeCloud> tune)
        {
            var cloud = new GameObject(name).AddComponent<SmokeCloud>();
            // Die Kanten des Zwanzigflächners müssen die Kugel umschließen, sonst schnitte er den weichen Rand ab.
            cloud.shape = MeshFactory.Ball(1.27f);
            cloud.outside = Palette.Smoke("Rauch", false);
            cloud.inside = Palette.Smoke("Rauch innen", true);
            tune(cloud);
            return SavePrefab(cloud.gameObject).GetComponent<SmokeCloud>();
        }

        // --- Sprengladung --------------------------------------------------------------

        static Charge BuildCharge(Transform eye, HandMotion motion)
        {
            var root = Empty(eye, "Sprengladung");
            var charge = root.gameObject.AddComponent<Charge>();
            charge.label = "Sprengladung";
            charge.hint = "Klick halten bringt sie an";
            charge.eye = eye;
            charge.motion = motion;
            charge.inspect = new InspectPose { center = Vector3.zero, distance = 0.95f, turn = -118f };

            // Rahmenladung: Schaumträger mit umlaufendem Sprengstreifen, Klebeecken und Zündkapsel. Vorn ist +Z, hinten klebt sie.
            var carried = Empty(root, "In der Hand");
            var pack = Empty(carried, "Ladung");
            Block(pack, "Träger", new Vector3(0.27f, 0.36f, 0.016f), new Vector3(0f, 0f, 0.008f), olive, 0.008f);
            Block(pack, "Rückenfolie", new Vector3(0.262f, 0.352f, 0.004f), Vector3.zero, black, 0.001f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(pack, "Streifen", new Vector3(0.024f, 0.33f, 0.018f), new Vector3(side * 0.113f, 0f, 0.022f), cream, 0.006f);
                Block(pack, "Querstreifen", new Vector3(0.206f, 0.024f, 0.018f), new Vector3(0f, side * 0.153f, 0.022f), cream, 0.006f);
                foreach (int top in new[] { -1, 1 })
                {
                    Block(pack, "Klebeecke", new Vector3(0.062f, 0.028f, 0.003f), new Vector3(side * 0.122f, top * 0.166f, 0.033f), amber, 0.001f, new Vector3(0f, 0f, side * top * -45f));
                }
            }
            Block(pack, "Kapselhalter", new Vector3(0.07f, 0.095f, 0.022f), new Vector3(0f, 0.012f, 0.027f), gun, 0.005f);
            Block(pack, "Aufkleber", new Vector3(0.05f, 0.026f, 0.002f), new Vector3(0f, -0.012f, 0.0385f), coral, 0.0005f);
            Part(pack, "Zündkapsel", MeshFactory.Cylinder(8, 0.0075f, 0.0075f, 0.05f), brass, new Vector3(0f, 0.034f, 0.041f), new Vector3(0f, 0f, 90f));
            foreach (int side in new[] { -1, 1 }) Block(pack, "Zündschnur", new Vector3(0.082f, 0.006f, 0.006f), new Vector3(side * 0.063f, 0.034f, 0.036f), coral, 0.002f);
            Part(pack, "Antenne", MeshFactory.Cylinder(6, 0.0025f, 0.0018f, 0.09f), black, new Vector3(0.026f, 0.1f, 0.034f));

            var right = Empty(carried, "Rechte Hand");
            var left = Empty(carried, "Linke Hand");
            foreach (var (hand, side) in new[] { (right, -1f), (left, 1f) })
            {
                // Die Ladung schaut zum Spieler, rechts und links sind deshalb vertauscht.
                Block(hand, "Handfläche", new Vector3(0.03f, 0.084f, 0.042f), new Vector3(side * 0.15f, -0.045f, 0.012f), glove, 0.01f);
                Block(hand, "Knöchelschutz", new Vector3(0.01f, 0.064f, 0.03f), new Vector3(side * 0.167f, -0.045f, 0.01f), black, 0.004f);
                for (int i = 0; i < 4; i++) Block(hand, "Finger", new Vector3(0.05f, 0.018f, 0.018f), new Vector3(side * 0.132f, -0.013f - i * 0.021f, -0.012f), glove, 0.006f, new Vector3(0f, side * -8f, 0f));
                Block(hand, "Daumen", new Vector3(0.046f, 0.02f, 0.019f), new Vector3(side * 0.128f, -0.022f, 0.034f), glove, 0.007f, new Vector3(0f, side * 14f, side * 10f));
                Arm(hand, eye, new Vector3(side * 0.16f, -0.085f, 0.03f), -side);
            }

            // Zünder: Griff mit Kipphebel und Sicherungsbügel
            var detonator = Empty(root, "Zünder");
            Block(detonator, "Zündergriff", new Vector3(0.034f, 0.105f, 0.038f), Vector3.zero, gun, 0.009f);
            Block(detonator, "Zünderkopf", new Vector3(0.042f, 0.034f, 0.056f), new Vector3(0f, 0.064f, 0.004f), gunLight, 0.007f);
            Block(detonator, "Zünderstreifen", new Vector3(0.0425f, 0.008f, 0.0565f), new Vector3(0f, 0.055f, 0.004f), amber, 0.002f);
            Part(detonator, "Zünderantenne", MeshFactory.Cylinder(6, 0.0035f, 0.0025f, 0.1f), black, new Vector3(-0.012f, 0.13f, 0.016f));
            Part(detonator, "Bereitlicht", MeshFactory.Cylinder(8, 0.0035f, 0.0035f, 0.004f), Palette.Glow("Bereitlicht", Palette.Hex("8FE0B0"), 1.1f), new Vector3(0.01f, 0.0825f, -0.008f));
            var lever = Empty(detonator, "Hebel", new Vector3(0f, 0.074f, 0.034f));
            Block(lever, "Hebelplatte", new Vector3(0.024f, 0.092f, 0.007f), new Vector3(0f, -0.046f, 0.008f), coral, 0.003f, new Vector3(-9f, 0f, 0f));
            var fist = Empty(detonator, "Zünderhand", new Vector3(0f, 0.004f, 0f));
            Block(fist, "Handfläche", new Vector3(0.026f, 0.086f, 0.062f), new Vector3(0.03f, -0.002f, -0.012f), glove, 0.01f);
            Block(fist, "Knöchelschutz", new Vector3(0.01f, 0.066f, 0.04f), new Vector3(0.045f, 0f, -0.008f), black, 0.004f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.032f - i * 0.0215f;
                Block(fist, "Finger", new Vector3(0.03f, 0.019f, 0.019f), new Vector3(0.027f, y, 0.034f), glove, 0.006f, new Vector3(0f, 22f, 0f));
                Block(fist, "Fingerspitze", new Vector3(0.032f, 0.018f, 0.018f), new Vector3(0f, y, 0.043f), glove, 0.006f, new Vector3(0f, -8f, 0f));
            }
            Block(fist, "Daumen", new Vector3(0.042f, 0.021f, 0.021f), new Vector3(0.004f, 0.034f, -0.031f), glove, 0.007f, new Vector3(0f, -12f, 12f));
            Arm(fist, eye, new Vector3(0.03f, -0.042f, -0.034f), 1f);

            charge.carried = carried.gameObject;
            charge.pack = pack.gameObject;
            charge.detonator = detonator.gameObject;
            charge.lever = lever;
            charge.hands = new[] { right.gameObject, left.gameObject, fist.gameObject };
            return charge;
        }

        // --- Türkamera --------------------------------------------------------------------

        static void BuildDoorCamera(PlayerController player, Camera main)
        {
            const string path = "Assets/_Game/Art/Türkamera.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<ColorAdjustments>(profile, c => c.postExposure.Override(0.3f));

            var root = Empty(player.transform, "Türkamera");
            var device = root.gameObject.AddComponent<DoorCamera>();
            device.interaction = player.interaction;
            device.health = player.health;
            device.view = Empty(root, "Linse").gameObject.AddComponent<Camera>();
            device.view.enabled = false;
            device.view.nearClipPlane = 0.015f;
            device.view.farClipPlane = main.farClipPlane;
            device.view.clearFlags = main.clearFlags;
            device.view.backgroundColor = main.backgroundColor;
            device.view.cullingMask = ~(1 << Layers.Player);
            device.view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            device.image = root.gameObject.AddComponent<Volume>();
            device.image.isGlobal = true;
            device.image.priority = 3f;
            device.image.weight = 0f;
            device.image.sharedProfile = profile;
            device.glow = Empty(device.view.transform, "Schein", new Vector3(0f, 0.6f, 1.1f)).gameObject.AddComponent<Light>();
            device.glow.type = LightType.Point;
            device.glow.range = 6.5f;
            device.glow.color = Palette.Hex("DCE6F0");
            device.glow.shadows = LightShadows.None;
            device.glow.enabled = false;
            player.interaction.doorCamera = device;
        }
    }
}
