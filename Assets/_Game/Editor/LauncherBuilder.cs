using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>Granatwerfer mit seinen Geschossen, Gasmaske und Stromkasten.</summary>
    public static partial class RangeBuilder
    {
        static Material GasColor => Palette.Lit("Gasgelb", Palette.Hex("C6CF5E"), 0.2f);
        static Material KindColor(GrenadeKind kind) => kind == GrenadeKind.Splitter ? coral : kind == GrenadeKind.Blend ? cream : GasColor;

        // --- Granatwerfer -----------------------------------------------------------------

        const float ChamberRing = 0.042f, DrumAxis = 0.01f, DrumAt = 0.09f;

        static Launcher BuildLauncher(Transform eye, HandMotion motion)
        {
            var root = Empty(eye, "Granatwerfer");
            var launcher = root.gameObject.AddComponent<Launcher>();
            launcher.label = "Granatwerfer";
            launcher.hint = "Splitter, Blend, Tränengas";
            launcher.eye = eye;
            launcher.motion = motion;
            launcher.inspect = new InspectPose { center = new Vector3(0f, 0.01f, 0.06f), distance = 1.25f };

            // Rahmen: hinter und über der Trommel, damit die linken Kammern zum Laden frei liegen
            Block(root, "Gehäuse", new Vector3(0.044f, 0.09f, 0.1f), new Vector3(0f, 0.02f, -0.04f), gun, 0.01f);
            Block(root, "Rückplatte", new Vector3(0.034f, 0.142f, 0.012f), new Vector3(0f, 0.014f, 0.022f), gunLight, 0.005f);
            Block(root, "Oberschiene", new Vector3(0.026f, 0.013f, 0.2f), new Vector3(0f, 0.0845f, 0.078f), gun, 0.004f);
            for (int i = 0; i < 9; i++) Block(root, "Schienenzahn", new Vector3(0.022f, 0.005f, 0.009f), new Vector3(0f, 0.0925f, -0.005f + i * 0.02f), black, 0.0015f);
            Block(root, "Frontplatte", new Vector3(0.05f, 0.142f, 0.014f), new Vector3(0f, 0.014f, 0.156f), gunLight, 0.008f);
            Block(root, "Unterzug", new Vector3(0.02f, 0.012f, 0.15f), new Vector3(0f, -0.064f, 0.09f), gun, 0.004f);
            Pin(root, -0.05f, 0.03f, 0.004f, 0.048f);
            Pin(root, -0.012f, 0.0f, 0.004f, 0.048f);

            // Kurzer weiter Lauf mit Wulst
            Pipe(root, "Lauf", 0.0255f, 0.25f, new Vector3(0f, 0.052f, 0.285f), gun);
            Part(root, "Mündungswulst", MeshFactory.Ring(14, 0.0295f, 0.021f, 0.028f), gunLight, new Vector3(0f, 0.052f, 0.406f));
            Pipe(root, "Bohrung", 0.021f, 0.004f, new Vector3(0f, 0.052f, 0.4095f), black);
            foreach (float z in new[] { 0.185f, 0.375f }) Pipe(root, "Laufring", 0.028f, 0.01f, new Vector3(0f, 0.052f, z), black);
            Block(root, "Vorderschaft", new Vector3(0.046f, 0.038f, 0.13f), new Vector3(0f, 0.016f, 0.272f), olive, 0.012f);
            for (int i = 0; i < 6; i++) Block(root, "Rille", new Vector3(0.0475f, 0.026f, 0.005f), new Vector3(0f, 0.013f, 0.226f + i * 0.0185f), black, 0.0015f);

            // Griff, Bügel und Schaft
            Shape(root, "Werfergriff", new[] { new Vector2(-0.03f, -0.016f), new Vector2(-0.08f, -0.008f), new Vector2(-0.114f, -0.106f), new Vector2(-0.07f, -0.118f) }, 0.032f, olive);
            Block(root, "Abzugbügel unten", new Vector3(0.012f, 0.005f, 0.066f), new Vector3(0f, -0.048f, -0.002f), gun, 0.002f);
            Block(root, "Abzugbügel vorn", new Vector3(0.012f, 0.03f, 0.005f), new Vector3(0f, -0.036f, 0.029f), gun, 0.002f);
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, -0.006f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));
            Shape(root, "Werferschaft", new[] { new Vector2(-0.085f, 0.058f), new Vector2(-0.085f, 0.004f), new Vector2(-0.25f, -0.055f), new Vector2(-0.285f, -0.055f), new Vector2(-0.285f, 0.05f) }, 0.036f, olive);
            Block(root, "Schaftkappe", new Vector3(0.04f, 0.112f, 0.02f), new Vector3(0f, -0.002f, -0.294f), black, 0.008f);

            // Leitervisier: hinten ein Ring, vorn ein hohes Korn
            Block(root, "Kimmenfuß", new Vector3(0.018f, 0.022f, 0.012f), new Vector3(0f, 0.104f, 0f), gun, 0.003f);
            Part(root, "Kimmenring", MeshFactory.Ring(14, 0.0155f, 0.0115f, 0.005f), gun, new Vector3(0f, 0.131f, 0f));
            Block(root, "Kornsockel", new Vector3(0.007f, 0.046f, 0.012f), new Vector3(0f, 0.1f, 0.375f), gun, 0.002f);
            Part(root, "Leuchtkorn", MeshFactory.Ball(0.0036f), Palette.Glow("Kornpunkt", Palette.Amber, 1.2f), new Vector3(0f, 0.1265f, 0.369f));

            // Trommel mit sechs Kammern. Kammer 0 liegt oben vor dem Lauf.
            var drum = Empty(root, "Trommel", new Vector3(0f, DrumAxis, DrumAt));
            Pipe(drum, "Achse", 0.012f, 0.128f, Vector3.zero, gunLight);
            Pipe(drum, "Trommelstern", 0.034f, 0.096f, Vector3.zero, gun);
            launcher.shells = new GameObject[Launcher.Chambers];
            launcher.cases = new GameObject[Launcher.Chambers];
            launcher.windows = new GameObject[Launcher.Chambers];
            for (int i = 0; i < Launcher.Chambers; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, 60f * i);
                var chamber = Empty(drum, "Kammer " + i, turn * Vector3.up * ChamberRing);
                chamber.localRotation = turn;
                Part(chamber, "Kammerrohr", MeshFactory.Ring(12, 0.0245f, 0.0205f, 0.104f), gun, Vector3.zero);
                Block(chamber, "Rastnut", new Vector3(0.008f, 0.004f, 0.022f), new Vector3(0f, 0.0235f, -0.036f), black, 0.001f);
                var paint = KindColor(Launcher.Kinds[i % 3]);
                launcher.shells[i] = Round(chamber, "Patrone", paint, true).gameObject;
                launcher.cases[i] = Round(chamber, "Hülse", paint, false).gameObject;
                // Farbstreifen außen: So sieht man von oben, was als Nächstes kommt.
                launcher.windows[i] = Empty(chamber, "Fenster").gameObject;
                Block(launcher.windows[i].transform, "Farbstreifen", new Vector3(0.013f, 0.004f, 0.05f), new Vector3(0f, 0.0236f, 0.012f), paint, 0.001f);
            }

            launcher.loose = Launcher.Kinds.Select(k =>
            {
                var round = Round(root, "Ladepatrone " + k, KindColor(k), true).gameObject;
                round.SetActive(false);
                return round;
            }).ToArray();
            launcher.rounds = Launcher.Kinds.Select(BuildShell).ToArray();
            launcher.drum = drum;
            launcher.muzzle = Empty(root, "Mündung", new Vector3(0f, 0.052f, 0.44f));
            var right = RightHand(root, new Vector3(0f, -0.048f, -0.074f), new Vector3(0f, -0.032f, -0.006f));
            var left = LeftHand(root, new Vector3(-0.002f, -0.02f, 0.272f));
            launcher.right = right.GetComponent<Hand>();
            launcher.left = left.GetComponent<Hand>();
            foreach (var hand in new[] { launcher.right, launcher.left }) if (hand == null) Debug.LogError("Werfer ohne Hand");
            launcher.hands = new[] { right.gameObject, left.gameObject };
            return launcher;
        }

        /// <summary>Dicke 40er-Patrone entlang +Z. Ohne Geschoss ist es die leere Hülse.</summary>
        static Transform Round(Transform parent, string name, Material paint, bool full)
        {
            var round = Empty(parent, name);
            Pipe(round, "Hülse", 0.0195f, 0.046f, new Vector3(0f, 0f, -0.026f), brass);
            Pipe(round, "Hülsenrand", 0.0215f, 0.005f, new Vector3(0f, 0f, -0.0505f), brass);
            Pipe(round, "Zündhütchen", 0.006f, 0.002f, new Vector3(0f, 0f, -0.0535f), full ? gunLight : black);
            if (full) Slug(round, paint);
            else Pipe(round, "Leere Öffnung", 0.0165f, 0.002f, new Vector3(0f, 0f, -0.0025f), black);
            return round;
        }

        static void Slug(Transform round, Material paint)
        {
            Pipe(round, "Führungsband", 0.0192f, 0.012f, new Vector3(0f, 0f, 0.003f), gunLight);
            Pipe(round, "Geschoss", 0.0182f, 0.02f, new Vector3(0f, 0f, 0.018f), paint);
            Pipe(round, "Spitze", 0.0182f, 0.016f, new Vector3(0f, 0f, 0.036f), paint, 0.0085f);
        }

        static Grenade BuildShell(GrenadeKind kind)
        {
            var root = new GameObject("Geschoss " + kind);
            Slug(root.transform, KindColor(kind));
            var shell = Armed(root, kind);
            shell.armed = 4.5f;
            shell.shape.GetComponent<SphereCollider>().radius = 0.022f;
            EditorUtility.SetDirty(shell.gameObject);
            return shell;
        }

        // --- Gasmaske ---------------------------------------------------------------------

        /// <summary>Gummimaske mit zwei runden Gläsern und Filter. Passt auf den Kopf der Figuren, das Gesicht zeigt nach −Z.</summary>
        static GameObject BuildMask(Transform head)
        {
            var mask = Empty(head, "Gasmaske");
            var rubber = Palette.Lit("Maskengummi", Palette.Hex("2A3035"), 0.22f);
            var lens = Palette.Lit("Maskenglas", Palette.Hex("7FB4B0"), 0.75f);
            Part(mask, "Maske", MeshFactory.Box(new Vector3(0.206f, 0.19f, 0.07f), 0.03f, 0.86f), rubber, new Vector3(0f, 0.118f, -0.098f));
            Part(mask, "Nasenteil", MeshFactory.Box(new Vector3(0.086f, 0.105f, 0.06f), 0.022f, 0.72f), rubber, new Vector3(0f, 0.082f, -0.142f));
            foreach (int side in new[] { -1, 1 })
            {
                var turn = new Vector3(90f, side * -13f, 0f);
                Part(mask, "Glasfassung", MeshFactory.Cylinder(12, 0.041f, 0.041f, 0.02f), black, new Vector3(side * 0.049f, 0.163f, -0.133f), turn);
                Part(mask, "Glas", MeshFactory.Cylinder(12, 0.033f, 0.033f, 0.006f), lens, new Vector3(side * 0.0518f, 0.163f, -0.145f), turn);
                Part(mask, "Kopfband", MeshFactory.Box(new Vector3(0.012f, 0.026f, 0.17f), 0.004f), black, new Vector3(side * 0.107f, 0.165f, -0.005f));
            }
            Part(mask, "Filter", MeshFactory.Cylinder(12, 0.036f, 0.036f, 0.046f), gunLight, new Vector3(0.034f, 0.045f, -0.182f), new Vector3(74f, -24f, 0f));
            Part(mask, "Filterrand", MeshFactory.Cylinder(12, 0.0385f, 0.0385f, 0.01f), GasColor, new Vector3(0.0405f, 0.0395f, -0.197f), new Vector3(74f, -24f, 0f));
            Part(mask, "Ausatemventil", MeshFactory.Cylinder(10, 0.017f, 0.017f, 0.016f), black, new Vector3(-0.012f, 0.052f, -0.172f), new Vector3(90f, 0f, 0f));
            mask.gameObject.SetActive(false);
            return mask.gameObject;
        }

        static GasMask BuildGasMask(Transform parent)
        {
            const string path = "Assets/_Game/Art/Tränen.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Override<Vignette>(profile, v => { v.color.Override(Palette.Hex("4A4630")); v.intensity.Override(0.4f); v.smoothness.Override(0.75f); });
            Override<ColorAdjustments>(profile, c => { c.saturation.Override(-30f); c.contrast.Override(-22f); c.postExposure.Override(0.18f); });
            Override<ChromaticAberration>(profile, c => c.intensity.Override(0.8f));
            Override<LensDistortion>(profile, l => l.intensity.Override(0.16f));
            Override<DepthOfField>(profile, d =>
            {
                d.mode.Override(DepthOfFieldMode.Gaussian);
                d.gaussianStart.Override(0.2f);
                d.gaussianEnd.Override(2.6f);
                d.gaussianMaxRadius.Override(1.5f);
            });
            var root = Empty(parent, "Gasmaske");
            var mask = root.gameObject.AddComponent<GasMask>();
            var volume = root.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            mask.tears = volume;
            return mask;
        }

        // --- Stromkasten ------------------------------------------------------------------

        /// <summary>Setzt den Kasten an die Wand, die man von from aus in Richtung way trifft.</summary>
        static FuseBox BuildFuseBox(Vector3 from, Vector3 way)
        {
            Physics.SyncTransforms();
            if (!Physics.Raycast(from, way, out var wall, 12f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
            {
                Debug.LogError($"Kein Halt für den Stromkasten bei {from}");
                return null;
            }
            var steel = Palette.Lit("Kastenblech", Palette.Hex("8D969B"), 0.3f);
            var root = Empty(null, "Stromkasten", wall.point);
            root.rotation = Quaternion.LookRotation(wall.normal);
            var box = root.gameObject.AddComponent<FuseBox>();
            Block(root, "Kasten", new Vector3(0.46f, 0.62f, 0.15f), new Vector3(0f, 0f, 0.075f), steel, 0.012f);
            Block(root, "Dach", new Vector3(0.52f, 0.025f, 0.2f), new Vector3(0f, 0.322f, 0.095f), gunLight, 0.006f, new Vector3(7f, 0f, 0f));
            Block(root, "Fach", new Vector3(0.38f, 0.5f, 0.012f), new Vector3(0f, -0.01f, 0.148f), black, 0.004f);
            // Offene Tür, sie hängt links daneben
            Block(root, "Kastentür", new Vector3(0.4f, 0.56f, 0.014f), new Vector3(0.4f, 0f, 0.255f), steel, 0.006f, new Vector3(0f, -58f, 0f));
            Block(root, "Warnschild", new Vector3(0.12f, 0.12f, 0.004f), new Vector3(0.4f, 0.1f, 0.264f), amber, 0.002f, new Vector3(0f, -58f, 45f));
            for (int i = 0; i < 4; i++)
            {
                Block(root, "Sicherung", new Vector3(0.034f, 0.075f, 0.034f), new Vector3(-0.115f + i * 0.05f, -0.17f, 0.166f), cream, 0.005f);
                Block(root, "Sicherungsknopf", new Vector3(0.016f, 0.02f, 0.016f), new Vector3(-0.115f + i * 0.05f, -0.158f, 0.188f), black, 0.003f);
            }
            Block(root, "Hebelsockel", new Vector3(0.085f, 0.15f, 0.035f), new Vector3(-0.03f, 0.055f, 0.168f), gun, 0.008f);
            Pipe(root, "Kabelrohr", 0.022f, 0.02f, new Vector3(0.13f, -0.2f, 0.158f), gunLight);
            Part(root, "Steigrohr", MeshFactory.Cylinder(8, 0.024f, 0.024f, 0.9f), gunLight, new Vector3(-0.14f, -0.76f, 0.06f));
            Part(root, "Leitung", MeshFactory.Cylinder(8, 0.018f, 0.018f, 1.1f), black, new Vector3(0.12f, 0.88f, 0.05f));

            var lever = Empty(root, "Hebel", new Vector3(-0.03f, 0.055f, 0.186f));
            Block(lever, "Hebelarm", new Vector3(0.022f, 0.022f, 0.13f), new Vector3(0f, 0f, 0.06f), gunLight, 0.005f);
            Part(lever, "Hebelgriff", MeshFactory.Cylinder(10, 0.018f, 0.018f, 0.1f), coral, new Vector3(0f, 0f, 0.128f), new Vector3(0f, 0f, 90f));
            box.lever = lever;
            box.on = Palette.Glow("Kontrolllicht an", Palette.Hex("8FE0B0"), 1.6f);
            box.off = Palette.Lit("Kontrolllicht aus", Palette.Hex("5A3A34"), 0.4f);
            box.signal = Pipe(root, "Kontrolllicht", 0.014f, 0.016f, new Vector3(0.09f, 0.1f, 0.162f), box.on).GetComponent<Renderer>();
            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, 0.08f);
            collider.size = new Vector3(0.46f, 0.62f, 0.16f);
            Flicker.Settle(root);
            MeshMerger.Merge(root.gameObject, "Stromkasten");
            return box;
        }
    }
}
