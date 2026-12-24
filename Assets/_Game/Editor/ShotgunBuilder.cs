using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Taktische Pumpflinte als Hauptwaffe.</summary>
    public static partial class RangeBuilder
    {
        static WeaponData MainShotgunData()
        {
            var data = Asset<WeaponData>("Schrotflinte", FillMainShotgun);
            // Immer neu zuordnen: Eigene Klänge ersetzen die der Türschrotflinte, sobald es sie gibt.
            MainShotgunSounds(data);
            EditorUtility.SetDirty(data);
            return data;
        }

        static void FillMainShotgun(WeaponData data)
        {
            data.displayName = "Schrotflinte";
            data.automatic = false;
            data.roundsPerMinute = 82f;
            data.magazineSize = 7;
            data.damage = 17f;
            data.range = 45f;
            data.hipSpread = 0.35f;
            data.aimSpread = 0.05f;
            data.pellets = 9;
            data.pelletSpread = 1.7f;
            data.breachRange = 2.6f;
            data.maxLayers = 1;
            data.holeRadius = 0.034f;
            data.recoilFactor = 1.9f;
            data.impactFactor = 1.35f;
            data.aimTimeFactor = 1.08f;
            data.casingScale = 1.7f;
            data.speedFactor = 0.98f;
            data.shellTime = 0.56f;
            data.chargeTime = 0.6f;
            data.plasticCasing = true;
            data.attachments = Attachments("Kimme und Korn", "Rotpunkt", "Holovisier", "Mündung frei", "Choke", "Schalldämpfer", "Griff frei", "Senkrechter Griff",
                "Rohr 7", "Rohr 9", "Seite frei", "Lampe", "Laser");
        }

        static void MainShotgunSounds(WeaponData data)
        {
            static AudioClip[] Many(params string[] names) => SoundBuilder.Clips(names.FirstOrDefault(n => File.Exists($"{SoundBuilder.Folder}/{n}_0.wav")) ?? names.Last());
            static AudioClip One(params string[] names) => names.Select(SoundBuilder.Clip).FirstOrDefault(c => c != null);

            data.shot = Many("shotgun_main_shot", "shotgun_shot");
            data.shotTail = Many("shotgun_main_tail", "shotgun_tail");
            data.shotSuppressed = Many("shotgun_main_quiet", "dmr_quiet");
            data.casing = Many("shotgun_main_casing", "casing_shell");
            data.dryFire = One("shotgun_main_dry", "rifle_dry");
            data.magOut = One("shotgun_main_mag_out", "rifle_mag_out");
            data.magIn = One("shotgun_main_shell", "shotgun_main_shell_in", "shotgun_main_mag_in", "rifle_mag_in");
            data.boltBack = One("shotgun_main_pump_back", "shotgun_main_bolt_back", "pump_back");
            data.boltForward = One("shotgun_main_pump_forward", "shotgun_main_bolt_forward", "pump_forward");
        }

        static Weapon BuildMainShotgun(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.hint = "Pumpflinte";
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0.01f, 0.14f), distance = 1.9f };
            view.hipPosition = new Vector3(0.14f, -0.172f, 0.33f);
            view.boltTravel = 0.06f;
            var rust = Palette.Lit("Flintenschaft", Palette.Hex("8C5A3C"), 0.22f);

            // Gehäuse mit Fenster, Zubringer und Seitenhalter
            Shape(root, "Flintengehäuse", new[] { new Vector2(-0.1f, 0.052f), new Vector2(-0.1f, 0.002f), new Vector2(-0.05f, -0.022f), new Vector2(0.128f, -0.022f), new Vector2(0.15f, -0.008f), new Vector2(0.15f, 0.066f), new Vector2(-0.07f, 0.07f) }, 0.042f, gun);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.026f, 0.086f), new Vector3(0.02f, 0.044f, 0.07f), black, 0.001f);
            Block(root, "Fensterrand", new Vector3(0.003f, 0.004f, 0.094f), new Vector3(0.0215f, 0.0285f, 0.07f), gunLight, 0.001f);
            Block(root, "Zubringer", new Vector3(0.024f, 0.004f, 0.086f), new Vector3(0f, -0.0225f, 0.074f), black, 0.001f);
            Block(root, "Verschlusslöser", new Vector3(0.006f, 0.012f, 0.016f), new Vector3(-0.0215f, -0.012f, 0.026f), gunLight, 0.002f);
            Block(root, "Sicherung", new Vector3(0.046f, 0.008f, 0.008f), new Vector3(0f, -0.006f, -0.03f), coral, 0.002f);
            Pin(root, -0.06f, 0.012f, 0.0035f, 0.045f);
            Pin(root, 0.004f, -0.006f, 0.0035f, 0.045f);
            Pin(root, 0.118f, 0.002f, 0.003f, 0.045f);
            Rail(root, -0.085f, 0.145f);
            Block(root, "Patronenhalter", new Vector3(0.007f, 0.036f, 0.136f), new Vector3(-0.0235f, 0.02f, 0.052f), black, 0.002f);
            for (int i = 0; i < 5; i++)
            {
                float z = -0.002f + i * 0.0265f;
                Part(root, "Schrotpatrone", MeshFactory.Cylinder(8, 0.0092f, 0.0092f, 0.05f), coral, new Vector3(-0.0345f, 0.03f, z));
                Part(root, "Patronenboden", MeshFactory.Cylinder(8, 0.0098f, 0.0098f, 0.012f), brass, new Vector3(-0.0345f, 0.001f, z));
                Block(root, "Halteklammer", new Vector3(0.012f, 0.01f, 0.0235f), new Vector3(-0.0335f, 0.028f, z), black, 0.003f);
            }

            // Langer Lauf mit Hitzeschutz, Kornträger und Röhrenmagazin
            Pipe(root, "Flintenlauf", 0.0135f, 0.51f, new Vector3(0f, 0.045f, 0.405f), gunLight);
            Pipe(root, "Laufmündung", 0.0152f, 0.012f, new Vector3(0f, 0.045f, 0.656f), gun);
            Block(root, "Hitzeschutz", new Vector3(0.026f, 0.008f, 0.27f), new Vector3(0f, 0.0615f, 0.295f), gun, 0.003f);
            for (int i = 0; i < 7; i++) Block(root, "Lüftungsschlitz", new Vector3(0.012f, 0.0015f, 0.02f), new Vector3(0f, 0.0658f, 0.184f + i * 0.037f), black, 0.0005f);
            foreach (float z in new[] { 0.17f, 0.42f }) Block(root, "Schutzschelle", new Vector3(0.031f, 0.026f, 0.01f), new Vector3(0f, 0.052f, z), gun, 0.004f);
            Pipe(root, "Röhrenmagazin", 0.0128f, 0.32f, new Vector3(0f, 0.012f, 0.305f), gun);
            Block(root, "Laufschelle", new Vector3(0.022f, 0.062f, 0.018f), new Vector3(0f, 0.029f, 0.456f), gun, 0.004f);
            Block(root, "Riemenöse", new Vector3(0.006f, 0.014f, 0.014f), new Vector3(0.014f, 0.006f, 0.456f), gunLight, 0.003f);
            Block(root, "Kornträger", new Vector3(0.014f, 0.03f, 0.03f), new Vector3(0f, 0.072f, 0.6f), gun, 0.004f);

            var pump = Empty(root, "Vorderschaft", new Vector3(0f, 0.012f, 0.325f));
            Part(pump, "Schaftrohr", MeshFactory.Cylinder(10, 0.0245f, 0.0245f, 0.17f), rust, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 7; i++) Part(pump, "Rippe", MeshFactory.Cylinder(10, 0.0268f, 0.0268f, 0.01f), rust, new Vector3(0f, 0f, -0.06f + i * 0.02f), new Vector3(90f, 0f, 0f));
            foreach (int end in new[] { -1, 1 }) Part(pump, "Schaftring", MeshFactory.Cylinder(10, 0.028f, 0.028f, 0.008f), black, new Vector3(0f, 0f, end * 0.084f), new Vector3(90f, 0f, 0f));
            foreach (int side in new[] { -1, 1 }) Block(pump, "Schubstange", new Vector3(0.003f, 0.008f, 0.12f), new Vector3(side * 0.0165f, 0.008f, -0.13f), gunLight, 0.001f);

            // Pistolengriff und Schaft mit Gummikappe
            Shape(root, "Flintengriff", new[] { new Vector2(-0.03f, -0.014f), new Vector2(-0.086f, -0.004f), new Vector2(-0.114f, -0.106f), new Vector2(-0.07f, -0.118f) }, 0.033f, rust);
            for (int i = 0; i < 4; i++) Block(root, "Griffrille", new Vector3(0.0345f, 0.004f, 0.026f), new Vector3(0f, -0.044f - i * 0.015f, -0.074f - i * 0.0042f), black, 0.001f, new Vector3(14f, 0f, 0f));
            Block(root, "Abzugbügel unten", new Vector3(0.013f, 0.005f, 0.072f), new Vector3(0f, -0.05f, 0.002f), gun, 0.002f);
            Block(root, "Abzugbügel vorn", new Vector3(0.013f, 0.03f, 0.005f), new Vector3(0f, -0.036f, 0.037f), gun, 0.002f);
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, -0.006f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));
            Shape(root, "Flintenschaft", new[] { new Vector2(-0.095f, 0.05f), new Vector2(-0.095f, 0.008f), new Vector2(-0.2f, -0.022f), new Vector2(-0.27f, -0.066f), new Vector2(-0.335f, -0.07f), new Vector2(-0.335f, 0.046f) }, 0.038f, rust);
            Block(root, "Wangenauflage", new Vector3(0.034f, 0.014f, 0.13f), new Vector3(0f, 0.052f, -0.24f), black, 0.006f);
            Block(root, "Schaftkappe", new Vector3(0.041f, 0.122f, 0.02f), new Vector3(0f, -0.011f, -0.344f), black, 0.007f);
            Block(root, "Kappenring", new Vector3(0.0395f, 0.118f, 0.005f), new Vector3(0f, -0.011f, -0.332f), gunLight, 0.005f);

            var choke = Empty(root, "Choke");
            Part(choke, "Chokerohr", MeshFactory.Ring(12, 0.0185f, 0.0108f, 0.062f), gun, new Vector3(0f, 0.045f, 0.688f));
            Part(choke, "Chokering", MeshFactory.Ring(12, 0.0198f, 0.0108f, 0.008f), amber, new Vector3(0f, 0.045f, 0.664f));
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, i * 60f);
                Block(choke, "Chokeschlitz", new Vector3(0.006f, 0.002f, 0.03f), new Vector3(0f, 0.045f, 0.692f) + turn * Vector3.up * 0.018f, black, 0.0005f, new Vector3(0f, 0f, i * 60f));
            }
            var silencer = Empty(root, "Schalldämpfer", new Vector3(0f, 0.04f, 0f));
            Block(silencer, "Dämpferkasten", new Vector3(0.046f, 0.058f, 0.21f), new Vector3(0f, 0f, 0.765f), black, 0.013f);
            for (int i = 0; i < 4; i++) Block(silencer, "Dämpferring", new Vector3(0.048f, 0.06f, 0.006f), new Vector3(0f, 0f, 0.69f + i * 0.05f), gun, 0.013f);

            var seven = Empty(root, "Rohr 7");
            Pipe(seven, "Röhrenkappe", 0.0155f, 0.022f, new Vector3(0f, 0.012f, 0.476f), gunLight);
            var nine = Empty(root, "Rohr 9");
            Pipe(nine, "Rohrverlängerung", 0.0128f, 0.15f, new Vector3(0f, 0.012f, 0.54f), gun);
            Pipe(nine, "Kupplung", 0.0158f, 0.022f, new Vector3(0f, 0.012f, 0.476f), gunLight);
            Pipe(nine, "Röhrenkappe", 0.0155f, 0.018f, new Vector3(0f, 0.012f, 0.622f), amber);
            Block(nine, "Rohrschelle", new Vector3(0.02f, 0.056f, 0.012f), new Vector3(0f, 0.029f, 0.6f), gun, 0.004f);

            var bolt = Empty(root, "Verschluss", new Vector3(0.0212f, 0.044f, 0.07f));
            Block(bolt, "Verschlussfläche", new Vector3(0.0035f, 0.021f, 0.08f), Vector3.zero, gunLight, 0.001f);

            // Die Patrone, die beim Laden in der linken Hand liegt. In Ruhe steckt sie im Gehäuse.
            var shell = Empty(root, "Ladepatrone", new Vector3(0f, 0.012f, 0.07f));
            Pipe(shell, "Schrotpatrone", 0.0095f, 0.046f, new Vector3(0f, 0f, 0.006f), coral);
            Pipe(shell, "Patronenboden", 0.0102f, 0.014f, new Vector3(0f, 0f, -0.022f), brass);

            var right = RightHand(root, new Vector3(0f, -0.048f, -0.076f));
            var left = LeftHand(root, new Vector3(-0.002f, -0.022f, 0.322f));
            weapon.hands = new[] { right.gameObject, left.gameObject };
            AddMuzzle(weapon, new Vector3(0f, 0.045f, 0.67f), 1.5f);

            var grip = VerticalGrip(root, 0.35f);
            grip.SetParent(pump, true);
            grip.localPosition += Vector3.down * 0.026f;
            var sights = Only(RailSights(root, new Vector3(0f, 0.126f, 0.03f), 0.6f, -0.07f), data).ToArray();
            var quiet = Fit("Schalldämpfer", silencer);
            quiet.muzzle = Empty(silencer, "Dämpfermündung", new Vector3(0f, 0.005f, 0.88f));
            var rail = new Vector3(-0.036f, 0.048f, 0.47f);
            view.sight = sights[0].sight;
            view.magazine = shell;
            view.bolt = bolt;
            view.pump = pump;
            view.leftHand = left;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.038f, 0.05f, 0.07f));
            view.fittings = new[]
            {
                Fit("Mündung frei", null), Fit("Choke", choke), quiet, Fit("Griff frei", null), Fit("Senkrechter Griff", grip), Fit("Rohr 7", seven), Fit("Rohr 9", nine),
                Fit("Seite frei", null), FitLamp(root, rail, 1f, 0.24f), FitLaser(weapon, motion, rail, 1f)
            }.Concat(sights).ToArray();
            return weapon;
        }
    }
}
