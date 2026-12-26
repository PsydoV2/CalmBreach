using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Revolver, Scharfschützengewehr, leichtes MG und die Tarnfarben aller Waffen.</summary>
    public static partial class RangeBuilder
    {
        delegate void AddPart(string name, AttachmentSlot slot, string title, string text, System.Action<AttachmentData> set = null);

        static void AddHeavyAttachments(AddPart add)
        {
            add("Magazin 5", AttachmentSlot.Magazin, "5 Schuss", "Flach und schnell gewechselt.");
            add("Magazin 8", AttachmentSlot.Magazin, "8 Schuss", "Drei Schuss mehr, dauert etwas länger beim Wechseln.", a => { a.magazineSize = 8; a.reloadTime = 1.15f; });
            add("Gurtkasten 100", AttachmentSlot.Magazin, "Gurt 100", "Kasten mit hundert Schuss im Gurt.");
            add("Gurtkasten 150", AttachmentSlot.Magazin, "Gurt 150", "Noch länger ohne Wechsel, dafür schwerer und träger.", a => { a.magazineSize = 150; a.reloadTime = 1.15f; a.aimTime = 1.12f; a.recoil = 0.92f; });
        }

        static void FillRevolver(WeaponData data)
        {
            data.displayName = "Revolver";
            data.automatic = false;
            data.roundsPerMinute = 170f;
            data.magazineSize = 6;
            data.damage = 88f;
            data.range = 90f;
            data.hipSpread = 0.55f;
            data.aimSpread = 0.02f;
            data.maxLayers = 3;
            data.holeRadius = 0.036f;
            data.recoilFactor = 2.9f;
            data.recoilSideFactor = 0.8f;
            data.recoilDrift = 0.25f;
            data.recoilHeat = 0.4f;
            data.recoilStay = 0.35f;
            data.recoilRecovery = 0.85f;
            data.bloom = 1.2f;
            data.kickFactor = 1.25f;
            data.kickFlip = 2.6f;
            data.kickSpeed = 0.85f;
            data.impactFactor = 1.35f;
            data.aimTimeFactor = 0.9f;
            data.casingScale = 0.85f;
            data.reloadTime = 2.2f;
            data.chargeTime = 0f;
            data.attachments = Attachments("Kimme und Korn", "Rotpunkt", "Mündung frei", "Kompensator", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("revolver_shot");
            data.shotTail = SoundBuilder.Clips("revolver_tail");
            data.shotSuppressed = data.shot;
            data.casing = SoundBuilder.Clips("casing_pistol");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("revolver_open");
            data.magIn = SoundBuilder.Clip("revolver_load");
            data.boltBack = SoundBuilder.Clip("revolver_eject");
            data.boltForward = SoundBuilder.Clip("revolver_close");
        }

        static void FillSniper(WeaponData data)
        {
            data.displayName = "Scharfschützengewehr";
            data.automatic = false;
            data.roundsPerMinute = 56f;
            data.magazineSize = 5;
            data.damage = 180f;
            data.range = 300f;
            data.hipSpread = 2.4f;
            data.aimSpread = 0f;
            data.maxLayers = 8;
            data.holeRadius = 0.05f;
            data.recoilFactor = 3.4f;
            data.recoilSideFactor = 0.5f;
            data.recoilDrift = 0.2f;
            data.recoilHeat = 0.4f;
            data.recoilStay = 0.3f;
            data.recoilRecovery = 0.6f;
            data.bloom = 0.8f;
            data.kickFactor = 2.3f;
            data.kickFlip = 1.2f;
            data.kickSpeed = 0.65f;
            data.impactFactor = 1.7f;
            data.aimTimeFactor = 1.35f;
            data.casingScale = 1.45f;
            data.speedFactor = 0.92f;
            data.reloadTime = 1.7f;
            data.chargeTime = 0.8f;
            data.attachments = Attachments("Großes Zielfernrohr", "Zielfernrohr", "Rotpunkt", "Mündungsbremse", "Schalldämpfer", "Mündung frei", "Griff frei", "Zweibein", "Magazin 5", "Magazin 8", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("sniper_shot");
            data.shotTail = SoundBuilder.Clips("sniper_tail");
            data.shotSuppressed = SoundBuilder.Clips("sniper_quiet");
            data.casing = SoundBuilder.Clips("casing_rifle");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("rifle_mag_out");
            data.magIn = SoundBuilder.Clip("rifle_mag_in");
            data.boltBack = SoundBuilder.Clip("sniper_bolt_back");
            data.boltForward = SoundBuilder.Clip("sniper_bolt_forward");
        }

        static void FillLmg(WeaponData data)
        {
            data.displayName = "Leichtes MG";
            data.automatic = true;
            data.roundsPerMinute = 640f;
            data.magazineSize = 100;
            data.damage = 50f;
            data.range = 150f;
            data.hipSpread = 1.5f;
            data.aimSpread = 0.05f;
            data.maxLayers = 5;
            data.holeRadius = 0.036f;
            data.recoilFactor = 1.3f;
            data.recoilSideFactor = 1.3f;
            data.recoilDrift = 0.35f;
            data.recoilHeat = 0.08f;
            data.recoilStay = 0.5f;
            data.recoilRecovery = 0.8f;
            data.bloom = 1.1f;
            data.kickFactor = 1.35f;
            data.kickFlip = 0.9f;
            data.kickSpeed = 0.8f;
            data.impactFactor = 1.1f;
            data.aimTimeFactor = 1.6f;
            data.casingScale = 1.05f;
            data.speedFactor = 0.86f;
            data.reloadTime = 2.9f;
            data.chargeTime = 0.75f;
            data.attachments = Attachments("Holovisier", "Rotpunkt", "Zielfernrohr", "Kimme und Korn", "Mündung frei", "Mündungsbremse", "Schalldämpfer", "Griff frei", "Senkrechter Griff", "Zweibein",
                "Gurtkasten 100", "Gurtkasten 150", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("lmg_shot");
            data.shotTail = SoundBuilder.Clips("lmg_tail");
            data.shotSuppressed = SoundBuilder.Clips("lmg_quiet");
            data.casing = SoundBuilder.Clips("casing_rifle");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("lmg_mag_out");
            data.magIn = SoundBuilder.Clip("lmg_mag_in");
            data.boltBack = SoundBuilder.Clip("rifle_bolt_back");
            data.boltForward = SoundBuilder.Clip("rifle_bolt_forward");
        }

        // --- Revolver ---------------------------------------------------------------------

        static Weapon BuildRevolver(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, -0.01f, 0.06f), distance = 0.62f };
            view.hipPosition = new Vector3(0.12f, -0.145f, 0.42f);
            view.sprintOffset = new Vector3(-0.03f, -0.05f, -0.06f);
            view.boltTravel = 0f;
            var steel = Palette.Lit("Revolverstahl", Palette.Hex("6B737B"), 0.42f, 0.25f);
            var wood = Palette.Lit("Revolvergriff", Palette.Hex("6E3F28"), 0.3f);

            // Rahmen um das Fenster der Trommel
            Shape(root, "Revolverrahmen", new[] { new Vector2(-0.05f, 0.016f), new Vector2(-0.044f, 0.002f), new Vector2(-0.012f, -0.012f), new Vector2(0.05f, -0.006f), new Vector2(0.058f, 0.004f), new Vector2(-0.004f, 0.004f) }, 0.022f, steel);
            Block(root, "Rahmenbrücke", new Vector3(0.015f, 0.0075f, 0.074f), new Vector3(0f, 0.0525f, 0.018f), steel, 0.002f);
            Shape(root, "Stoßboden", new[] { new Vector2(-0.006f, 0f), new Vector2(-0.006f, 0.0555f), new Vector2(-0.02f, 0.054f), new Vector2(-0.034f, 0.026f), new Vector2(-0.05f, 0.016f), new Vector2(-0.044f, 0.002f) }, 0.023f, steel);
            Block(root, "Rahmen vorn", new Vector3(0.018f, 0.054f, 0.012f), new Vector3(0f, 0.029f, 0.052f), steel, 0.003f);
            Block(root, "Trommelriegel", new Vector3(0.004f, 0.01f, 0.014f), new Vector3(-0.013f, 0.024f, -0.018f), gunLight, 0.0015f);
            Pin(root, -0.028f, 0.012f, 0.002f, 0.0245f);
            Pin(root, 0.03f, -0.002f, 0.002f, 0.0235f);

            Pipe(root, "Revolverlauf", 0.0092f, 0.122f, new Vector3(0f, 0.0405f, 0.117f), steel);
            Block(root, "Laufunterzug", new Vector3(0.0125f, 0.02f, 0.116f), new Vector3(0f, 0.0255f, 0.114f), steel, 0.004f);
            Block(root, "Laufschiene", new Vector3(0.0085f, 0.008f, 0.12f), new Vector3(0f, 0.0525f, 0.116f), steel, 0.0015f);
            for (int i = 0; i < 4; i++) Block(root, "Schienenloch", new Vector3(0.009f, 0.003f, 0.014f), new Vector3(0f, 0.0515f, 0.078f + i * 0.024f), black, 0.0008f);
            Pipe(root, "Laufbohrung", 0.0055f, 0.002f, new Vector3(0f, 0.0405f, 0.1775f), black);
            Block(root, "Revolverkorn", new Vector3(0.003f, 0.0082f, 0.012f), new Vector3(0f, 0.06f, 0.166f), black, 0.0006f);
            Part(root, "Kornpunkt", MeshFactory.Cylinder(10, 0.0012f, 0.0012f, 0.0008f), Palette.Glow("Kornpunkt", Palette.Amber, 1.2f), new Vector3(0f, 0.0625f, 0.1598f), new Vector3(90f, 0f, 0f));

            // Holzgriff mit Fischhaut
            Shape(root, "Revolverholz", new[] { new Vector2(-0.01f, -0.008f), new Vector2(-0.05f, 0.012f), new Vector2(-0.058f, -0.004f), new Vector2(-0.086f, -0.092f), new Vector2(-0.078f, -0.106f), new Vector2(-0.036f, -0.1f), new Vector2(-0.024f, -0.05f) }, 0.028f, wood);
            foreach (int side in new[] { -1, 1 })
            {
                Block(root, "Fischhaut", new Vector3(0.002f, 0.05f, 0.022f), new Vector3(side * 0.0142f, -0.05f, -0.049f), leather, 0.0008f, new Vector3(-14f, 0f, 0f));
                Part(root, "Griffschraube", MeshFactory.Cylinder(8, 0.004f, 0.004f, 0.002f), brass, new Vector3(side * 0.0146f, -0.018f, -0.036f), new Vector3(0f, 0f, 90f));
            }
            Block(root, "Abzugbügel unten", new Vector3(0.01f, 0.005f, 0.074f), new Vector3(0f, -0.041f, 0.011f), steel, 0.0015f);
            Block(root, "Abzugbügel vorn", new Vector3(0.01f, 0.05f, 0.005f), new Vector3(0f, -0.019f, 0.0445f), steel, 0.0015f, new Vector3(-12f, 0f, 0f));
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.005f), new Vector3(0f, -0.022f, 0.012f), gunLight, 0.0015f, new Vector3(-18f, 0f, 0f));

            view.hammer = Empty(root, "Hahn", new Vector3(0f, 0.028f, -0.026f));
            Block(view.hammer, "Hahnkörper", new Vector3(0.006f, 0.03f, 0.009f), new Vector3(0f, 0.013f, 0.004f), gunLight, 0.002f, new Vector3(10f, 0f, 0f));
            Block(view.hammer, "Hahnsporn", new Vector3(0.009f, 0.006f, 0.018f), new Vector3(0f, 0.027f, -0.007f), gunLight, 0.002f, new Vector3(-24f, 0f, 0f));

            // Trommel hängt an einem Arm, der links unten gelagert ist
            const float ring = 0.0128f;
            var pivot = new Vector3(-0.0075f, 0.006f, 0.022f);
            view.crane = Empty(root, "Trommelarm", pivot);
            var middle = new Vector3(0f, 0.0405f - ring, 0.022f);
            Block(view.crane, "Armsteg", new Vector3(0.007f, 0.024f, 0.006f), new Vector3(0.003f, 0.011f, 0.0245f), steel, 0.002f, new Vector3(0f, 0f, -18f));
            view.drum = Empty(view.crane, "Trommel", middle - pivot);
            Part(view.drum, "Trommelkörper", MeshFactory.Cylinder(12, 0.0198f, 0.0198f, 0.041f), steel, Vector3.zero, new Vector3(90f, 0f, 0f));
            Pipe(view.drum, "Ausstoßer", 0.0035f, 0.05f, new Vector3(0f, 0f, 0.04f), gunLight);
            view.cases = new GameObject[6];
            view.bullets = new GameObject[6];
            for (int i = 0; i < 6; i++)
            {
                // Die Trommel dreht im Uhrzeigersinn des Schützen: Nach Schuss i liegt Kammer i + 1 oben.
                float angle = (90f - i * 60f) * Mathf.Deg2Rad, between = angle + Mathf.PI / 6f;
                var place = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * ring;
                var notch = new Vector3(Mathf.Cos(between), Mathf.Sin(between), 0f);
                Block(view.drum, "Trommelnut", new Vector3(0.0045f, 0.007f, 0.026f), notch * 0.0192f + Vector3.forward * 0.009f, black, 0.0015f, new Vector3(0f, 0f, between * Mathf.Rad2Deg));
                Pipe(view.drum, "Kammer", 0.0046f, 0.002f, place + Vector3.back * 0.02f, black);
                Pipe(view.drum, "Kammer vorn", 0.0046f, 0.002f, place + Vector3.forward * 0.02f, black);
                var shell = Empty(view.drum, "Hülse", place + Vector3.back * 0.0215f);
                Pipe(shell, "Hülsenboden", 0.0056f, 0.0022f, Vector3.zero, brass);
                Pipe(shell, "Zündhütchen", 0.002f, 0.0006f, Vector3.back * 0.0013f, gunLight);
                view.cases[i] = shell.gameObject;
                var tip = Empty(view.drum, "Geschossspitze", place + Vector3.forward * 0.019f);
                Pipe(tip, "Spitze", 0.0042f, 0.005f, Vector3.forward * 0.001f, leather, 0.0018f);
                view.bullets[i] = tip.gameObject;
            }

            // Schnelllader mit sechs Patronen, nur beim Laden zu sehen
            var opened = pivot + Quaternion.Euler(0f, 0f, 96f) * (middle - pivot);
            var loader = Empty(root, "Schnelllader", opened + Vector3.back * 0.03f);
            Pipe(loader, "Laderscheibe", 0.0185f, 0.008f, Vector3.zero, black);
            Pipe(loader, "Laderknauf", 0.0085f, 0.02f, Vector3.back * 0.013f, gunLight);
            var load = Empty(loader, "Ladung");
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                var place = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * ring;
                Pipe(load, "Patrone", 0.0044f, 0.026f, place + Vector3.forward * 0.017f, brass);
                Pipe(load, "Geschoss", 0.0042f, 0.009f, place + Vector3.forward * 0.034f, leather, 0.0018f);
            }

            var compensator = Empty(root, "Kompensator", new Vector3(0f, 0.0405f, 0.196f));
            Pipe(compensator, "Kompensatorrohr", 0.0125f, 0.036f, Vector3.zero, gun);
            Block(compensator, "Kompensatorrücken", new Vector3(0.0085f, 0.006f, 0.036f), new Vector3(0f, 0.0125f, 0f), gun, 0.0015f);
            foreach (float z in new[] { -0.008f, 0.004f }) foreach (int side in new[] { -1, 1 })
                Block(compensator, "Kompensatorschlitz", new Vector3(0.006f, 0.004f, 0.007f), new Vector3(side * 0.0085f, 0.0088f, z), black, 0.001f, new Vector3(0f, 0f, side * -45f));
            Pipe(compensator, "Kompensatorbohrung", 0.0058f, 0.002f, new Vector3(0f, 0f, 0.0175f), black);

            var notchPart = Empty(root, "Kimme");
            foreach (int side in new[] { -1, 1 })
            {
                Block(notchPart, "Kimmenbacke", new Vector3(0.0052f, 0.0085f, 0.007f), new Vector3(side * 0.005f, 0.0602f, -0.01f), black, 0.0006f);
                Part(notchPart, "Kimmenpunkt", MeshFactory.Cylinder(10, 0.001f, 0.001f, 0.0008f), cream, new Vector3(side * 0.005f, 0.0617f, -0.0138f), new Vector3(90f, 0f, 0f));
            }
            var iron = Empty(root, "Kimmenachse", new Vector3(0f, 0.0639f, -0.01f));
            var optic = Empty(root, "Kleiner Rotpunkt", new Vector3(0f, 0.0745f, 0.012f));
            Block(optic, "Platte", new Vector3(0.022f, 0.007f, 0.044f), new Vector3(0f, -0.0155f, 0f), black, 0.0015f);
            Part(optic, "Rahmen", MeshFactory.Frame(0.0285f, 0.0255f, 0.004f, 0.0016f, 0.008f), black, new Vector3(0f, 0f, 0.012f));
            Part(optic, "Scheibe", MeshFactory.Box(new Vector3(0.0252f, 0.0222f, 0.0004f), 0.0001f), Palette.Glass("Visierglas", Palette.Hex("6FC7C0"), 0.07f), new Vector3(0f, 0f, 0.012f));

            Hold(weapon, RightHand(root, new Vector3(0f, -0.045f, -0.03f), new Vector3(0f, -0.02f, 0.012f)), SupportHand(root, eye));
            view.joinsLate = true;
            weapon.stowPosition = new Vector3(0.07f, -0.3f, -0.2f);
            weapon.stowEuler = new Vector3(58f, -4f, 6f);
            AddMuzzle(weapon, new Vector3(0f, 0.0405f, 0.18f), 1f);

            view.sight = iron;
            view.magazine = loader;
            view.round = load.gameObject;
            view.bolt = Empty(root, "Verschluss");
            view.ejector = Empty(root, "Auswurf", opened);
            view.fittings = new[]
            {
                FitSight("Kimme und Korn", notchPart, iron, null, 0f, 0.4f),
                FitSight("Rotpunkt", optic, optic, Reticle(root, ReticleStyle.Punkt), 0.0112f, 0.38f),
                Fit("Mündung frei", null), Fit("Kompensator", compensator), Fit("Seite frei", null),
                FitLamp(root, new Vector3(0f, 0.003f, 0.12f), 0.8f, 0.21f), FitLaser(weapon, motion, new Vector3(0f, 0.004f, 0.12f), 0.8f)
            };
            return weapon;
        }

        // --- Scharfschützengewehr ------------------------------------------------------------

        static Weapon BuildSniper(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0f, 0.22f), distance = 2.35f };
            view.boltTravel = 0.088f;

            // Durchgehendes Chassis, darauf ein runder Verschlusskopf
            Shape(root, "Chassis", new[] { new Vector2(-0.1f, 0.026f), new Vector2(-0.1f, -0.008f), new Vector2(-0.03f, -0.028f), new Vector2(0.17f, -0.026f), new Vector2(0.2f, 0.004f), new Vector2(0.52f, 0.01f), new Vector2(0.53f, 0.026f) }, 0.044f, gunTan);
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 5; i++) Block(root, "Chassisschlitz", new Vector3(0.004f, 0.007f, 0.034f), new Vector3(side * 0.0215f, 0.0185f, 0.25f + i * 0.054f), black, 0.0015f);
            Pipe(root, "Verschlussgehäuse", 0.0215f, 0.3f, new Vector3(0f, 0.044f, 0.05f), gun);
            Block(root, "Auswurffenster", new Vector3(0.02f, 0.017f, 0.084f), new Vector3(0.0125f, 0.052f, 0.07f), black, 0.002f);
            Rail(root, -0.1f, 0.2f);
            Pipe(root, "Laufwurzel", 0.017f, 0.06f, new Vector3(0f, 0.044f, 0.225f), gun);
            Pipe(root, "Lauf", 0.0135f, 0.62f, new Vector3(0f, 0.044f, 0.55f), gunLight, 0.0105f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Block(root, "Laufkehlung", new Vector3(0.003f, 0.0035f, 0.3f), new Vector3(Mathf.Cos(a) * 0.0118f, 0.044f + Mathf.Sin(a) * 0.0118f, 0.52f), gun, 0.001f, new Vector3(0f, 0f, i * 60f));
            }
            var brake = Empty(root, "Mündungsbremse");
            Block(brake, "Bremskörper", new Vector3(0.044f, 0.03f, 0.074f), new Vector3(0f, 0.044f, 0.893f), gun, 0.007f);
            for (int i = 0; i < 2; i++) foreach (int side in new[] { -1, 1 })
                Block(brake, "Bremskammer", new Vector3(0.012f, 0.018f, 0.016f), new Vector3(side * 0.018f, 0.044f, 0.879f + i * 0.026f), black, 0.002f, new Vector3(0f, side * -20f, 0f));
            Pipe(brake, "Bremsbohrung", 0.0065f, 0.002f, new Vector3(0f, 0.044f, 0.931f), black);

            // Schaft mit Daumenloch und verstellbarer Wange
            Shape(root, "Scharfschaft oben", new[] { new Vector2(-0.098f, 0.05f), new Vector2(-0.098f, 0.016f), new Vector2(-0.2f, 0.004f), new Vector2(-0.37f, 0.004f), new Vector2(-0.37f, 0.05f) }, 0.04f, gunTan);
            Shape(root, "Scharfschaft unten", new[] { new Vector2(-0.2f, 0.008f), new Vector2(-0.24f, -0.05f), new Vector2(-0.33f, -0.078f), new Vector2(-0.37f, -0.078f), new Vector2(-0.37f, 0.008f) }, 0.034f, gunTan);
            Block(root, "Wangenträger", new Vector3(0.012f, 0.02f, 0.06f), new Vector3(0f, 0.056f, -0.25f), gunLight, 0.003f);
            Block(root, "Wangenauflage", new Vector3(0.04f, 0.018f, 0.13f), new Vector3(0f, 0.073f, -0.25f), black, 0.008f);
            foreach (float y in new[] { 0.03f, -0.04f }) Block(root, "Schaftspalt", new Vector3(0.028f, 0.008f, 0.012f), new Vector3(0f, y, -0.375f), gunLight, 0.002f);
            Block(root, "Schaftkappe", new Vector3(0.04f, 0.142f, 0.022f), new Vector3(0f, -0.012f, -0.39f), black, 0.008f);
            GripAndTrigger(root);
            Block(root, "Magazinhalter", new Vector3(0.016f, 0.018f, 0.008f), new Vector3(0f, -0.034f, 0.046f), gunLight, 0.002f);

            // Kammerstängel rechts, dreht sich beim Öffnen um die Laufachse
            var bolt = Empty(root, "Verschluss", new Vector3(0f, 0.044f, -0.066f));
            Pipe(bolt, "Kammer", 0.0135f, 0.15f, new Vector3(0f, 0f, 0.02f), gunLight);
            Pipe(bolt, "Schlagbolzenkappe", 0.0165f, 0.03f, new Vector3(0f, 0f, -0.052f), black, 0.014f);
            var lever = new Vector3(0.05f, -0.03f, 0f);
            Part(bolt, "Kammerstängel", MeshFactory.Cylinder(8, 0.0055f, 0.0045f, lever.magnitude), gunLight, lever * 0.5f + Vector3.right * 0.006f, Quaternion.FromToRotation(Vector3.up, lever).eulerAngles);
            Part(bolt, "Kammerknauf", MeshFactory.Ball(0.0125f), black, lever + Vector3.right * 0.01f);
            view.boltKnob = lever + Vector3.right * 0.01f;

            var round = Round(root, new Vector3(0f, -0.036f, 0.1f), 1.4f, out var magazine);
            Transform Box5(string name, float height)
            {
                var mag = Empty(magazine, name);
                Block(mag, "Magazinkasten", new Vector3(0.029f, height, 0.088f), new Vector3(0f, 0.012f - height * 0.5f, 0f), gunLight, 0.004f);
                Block(mag, "Magazinboden", new Vector3(0.034f, 0.01f, 0.094f), new Vector3(0f, 0.008f - height, 0f), black, 0.003f);
                return mag;
            }

            var bipod = Bipod(root, 0.48f, 0.0f);
            Hold(weapon, RightHand(root, new Vector3(0f, -0.05f, -0.062f), new Vector3(0f, -0.032f, 0.004f)), LeftHand(root, new Vector3(-0.002f, -0.01f, 0.3f)));
            view.round = round;
            AddMuzzle(weapon, new Vector3(0f, 0.044f, 0.93f), 1.35f);

            var sights = Only(RailSights(root, new Vector3(0f, 0.126f, 0.04f), 0.18f, -0.08f), data).ToArray();
            view.sight = sights[0].sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.034f, 0.058f, 0.06f));
            view.fittings = new[]
            {
                Fit("Mündungsbremse", brake), Silencer(root, 0.82f, 0.23f), Fit("Mündung frei", null), Fit("Griff frei", null), Fit("Zweibein", bipod),
                Fit("Magazin 5", Box5("Magazin 5", 0.062f)), Fit("Magazin 8", Box5("Magazin 8", 0.098f)), Fit("Seite frei", null),
                FitLamp(root, new Vector3(-0.04f, 0.03f, 0.42f), 1f, 0.6f), FitLaser(weapon, motion, new Vector3(-0.04f, 0.03f, 0.42f), 1f)
            }.Concat(sights).ToArray();
            return weapon;
        }

        static Transform Bipod(Transform root, float z, float y)
        {
            var bipod = Empty(root, "Zweibein");
            Block(bipod, "Halter", new Vector3(0.04f, 0.022f, 0.036f), new Vector3(0f, y, z), black, 0.004f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(bipod, "Bein", MeshFactory.Cylinder(8, 0.0065f, 0.0065f, 0.17f), gunLight, new Vector3(side * 0.03f, y - 0.078f, z + 0.012f), new Vector3(-8f, 0f, side * 16f));
                Part(bipod, "Fuß", MeshFactory.Ball(0.012f), black, new Vector3(side * 0.054f, y - 0.16f, z + 0.024f));
            }
            return bipod;
        }

        // --- Leichtes MG ------------------------------------------------------------------------

        static Weapon BuildLmg(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, -0.01f, 0.14f), distance = 2f };
            view.hipPosition = new Vector3(0.15f, -0.19f, 0.32f);

            Shape(root, "MG-Kasten", new[] { new Vector2(-0.12f, 0.066f), new Vector2(-0.12f, -0.004f), new Vector2(-0.03f, -0.028f), new Vector2(0.2f, -0.028f), new Vector2(0.21f, -0.01f), new Vector2(0.21f, 0.066f) }, 0.052f, olive);
            Block(root, "Deckel", new Vector3(0.056f, 0.014f, 0.27f), new Vector3(0f, 0.069f, 0.045f), gun, 0.004f);
            for (int i = 0; i < 5; i++) Block(root, "Deckelsicke", new Vector3(0.0565f, 0.004f, 0.008f), new Vector3(0f, 0.066f, -0.05f + i * 0.045f), black, 0.001f);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.024f, 0.074f), new Vector3(0.0255f, 0.03f, 0.05f), black, 0.001f);
            Block(root, "Sicherung", new Vector3(0.005f, 0.008f, 0.026f), new Vector3(-0.0275f, 0.004f, -0.05f), gunLight, 0.002f, new Vector3(24f, 0f, 0f));
            Pin(root, -0.09f, 0.012f, 0.004f, 0.055f);
            Pin(root, 0.18f, 0.0f, 0.004f, 0.055f);
            Rail(root, -0.1f, 0.18f);

            // Handschutz unten, darüber der schwere Lauf mit Gasrohr
            Block(root, "MG-Handschutz", new Vector3(0.054f, 0.044f, 0.19f), new Vector3(0f, 0.014f, 0.304f), olive, 0.01f);
            for (int i = 0; i < 5; i++) foreach (int side in new[] { -1, 1 })
                Block(root, "Schlitz", new Vector3(0.004f, 0.02f, 0.012f), new Vector3(side * 0.0265f, 0.016f, 0.24f + i * 0.032f), black, 0.001f);
            Pipe(root, "Lauf", 0.0135f, 0.44f, new Vector3(0f, 0.05f, 0.42f), gunLight, 0.0115f);
            for (int i = 0; i < 9; i++) Pipe(root, "Kühlrippe", 0.0185f, 0.005f, new Vector3(0f, 0.05f, 0.235f + i * 0.02f), gun);
            Pipe(root, "Gasrohr", 0.0085f, 0.16f, new Vector3(0f, 0.022f, 0.47f), gun);
            Block(root, "Gasblock", new Vector3(0.026f, 0.05f, 0.026f), new Vector3(0f, 0.036f, 0.545f), gun, 0.005f);
            Block(root, "Tragegriff", new Vector3(0.018f, 0.018f, 0.12f), new Vector3(0.052f, 0.09f, 0.265f), black, 0.006f, new Vector3(-6f, 0f, 0f));
            Block(root, "Griffhalter", new Vector3(0.05f, 0.008f, 0.014f), new Vector3(0.028f, 0.076f, 0.225f), gunLight, 0.002f, new Vector3(0f, 0f, 24f));

            var brake = Empty(root, "Mündungsbremse");
            Part(brake, "Mündungsbremse", MeshFactory.Ring(8, 0.0195f, 0.009f, 0.066f), gun, new Vector3(0f, 0.05f, 0.665f));
            for (int i = 0; i < 3; i++) foreach (int side in new[] { -1, 1 })
                Block(brake, "Bremsschlitz", new Vector3(0.005f, 0.015f, 0.009f), new Vector3(side * 0.0175f, 0.05f, 0.647f + i * 0.018f), black, 0.001f);

            Shape(root, "MG-Schaft", new[] { new Vector2(-0.118f, 0.058f), new Vector2(-0.118f, 0.006f), new Vector2(-0.22f, -0.008f), new Vector2(-0.32f, -0.074f), new Vector2(-0.36f, -0.074f), new Vector2(-0.36f, 0.058f) }, 0.042f, olive);
            Block(root, "Wangenauflage", new Vector3(0.046f, 0.012f, 0.13f), new Vector3(0f, 0.06f, -0.26f), black, 0.005f);
            Block(root, "Schaftkappe", new Vector3(0.044f, 0.14f, 0.02f), new Vector3(0f, -0.008f, -0.368f), black, 0.007f);
            GripAndTrigger(root);

            var bolt = Bolt(root, new Vector3(0.0265f, 0.03f, 0.05f), 0.066f);
            view.boltTravel = 0.06f;

            // Klappe über der Zuführung und Gurt, der links aus dem Kasten kommt
            Block(root, "Zuführung", new Vector3(0.012f, 0.02f, 0.07f), new Vector3(-0.026f, 0.046f, 0.09f), black, 0.002f);
            view.cover = Empty(root, "Zuführklappe", new Vector3(-0.028f, 0.068f, 0.09f));
            Block(view.cover, "Klappenblech", new Vector3(0.005f, 0.03f, 0.084f), new Vector3(-0.009f, -0.015f, 0f), gunLight, 0.0015f, new Vector3(0f, 0f, -14f));

            var magazine = Empty(root, "Magazin", new Vector3(-0.004f, -0.04f, 0.1f));
            Transform Case(string name, float height, float width)
            {
                var box = Empty(magazine, name);
                Block(box, "Gurtkasten", new Vector3(width, height, 0.124f), new Vector3(-0.004f, -height * 0.5f + 0.006f, 0f), olive, 0.006f);
                foreach (float z in new[] { -0.036f, 0f, 0.036f }) Block(box, "Kastensicke", new Vector3(width + 0.004f, height * 0.8f, 0.008f), new Vector3(-0.004f, -height * 0.5f + 0.004f, z), gun, 0.002f);
                Block(box, "Kastendeckel", new Vector3(width + 0.004f, 0.01f, 0.13f), new Vector3(-0.004f, 0.008f, 0f), black, 0.003f);
                Block(box, "Kastenboden", new Vector3(width - 0.006f, 0.01f, 0.116f), new Vector3(-0.004f, 0.002f - height, 0f), black, 0.003f);
                return box;
            }
            view.belt = new GameObject[9];
            for (int i = 0; i < view.belt.Length; i++)
            {
                // Bogen vom Kasten nach oben in die Zuführung
                float t = i / (view.belt.Length - 1f), angle = Mathf.Lerp(12f, -4f, t);
                var place = new Vector3(-0.034f - 0.024f * Mathf.Sin(t * Mathf.PI * 0.8f), Mathf.Lerp(0.048f, -0.034f, t), 0.088f) - magazine.localPosition;
                var link = Empty(magazine, "Gurtglied", place);
                Pipe(link, "Patrone", 0.0048f, 0.04f, Vector3.zero, brass);
                Pipe(link, "Geschoss", 0.004f, 0.014f, Vector3.forward * 0.027f, leather, 0.001f);
                Block(link, "Glied", new Vector3(0.0125f, 0.011f, 0.011f), Vector3.back * 0.004f, black, 0.002f, new Vector3(0f, 0f, angle));
                view.belt[i] = link.gameObject;
            }

            Hold(weapon, RightHand(root, new Vector3(0f, -0.05f, -0.062f), new Vector3(0f, -0.032f, 0.004f)), LeftHand(root, new Vector3(-0.002f, -0.021f, 0.31f)));
            Block(root, "Spannschlitz", new Vector3(0.002f, 0.006f, 0.08f), new Vector3(-0.0265f, 0.026f, 0.0f), black, 0.0005f);
            view.handle = Empty(root, "Spannhebel", new Vector3(-0.03f, 0.026f, 0.028f));
            Block(view.handle, "Spannhebelarm", new Vector3(0.022f, 0.01f, 0.012f), new Vector3(-0.006f, 0f, 0f), gunLight, 0.003f);
            Part(view.handle, "Spannhebelknopf", MeshFactory.Ball(0.0095f), black, new Vector3(-0.02f, 0f, 0f));
            view.handleTravel = 0.06f;
            view.chargePoint = new Vector3(-0.062f, 0.012f, 0.012f);
            view.chargeEuler = Sidehand;
            AddMuzzle(weapon, new Vector3(0f, 0.05f, 0.7f), 1.15f);

            var sights = Only(RailSights(root, new Vector3(0f, 0.126f, 0.03f), 0.17f, -0.08f), data).ToArray();
            view.sight = sights[0].sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.042f, 0.032f, 0.05f));
            var silencer = Silencer(root, 0.61f, 0.2f);
            silencer.part.transform.localPosition += Vector3.up * 0.006f;
            view.fittings = new[]
            {
                Fit("Mündung frei", null), Fit("Mündungsbremse", brake), silencer, Fit("Griff frei", null), Fit("Senkrechter Griff", VerticalGrip(root, 0.36f)), Fit("Zweibein", Bipod(root, 0.5f, 0.004f)),
                Fit("Gurtkasten 100", Case("Gurtkasten 100", 0.09f, 0.066f)), Fit("Gurtkasten 150", Case("Gurtkasten 150", 0.112f, 0.08f)), Fit("Seite frei", null),
                FitLamp(root, new Vector3(-0.041f, 0.02f, 0.36f), 1f, 0.3f), FitLaser(weapon, motion, new Vector3(-0.041f, 0.02f, 0.36f), 1f)
            }.Concat(sights).ToArray();
            return weapon;
        }

        // --- Tarnfarben --------------------------------------------------------------------------

        const string CamoFolder = "Assets/_Game/Art/Tarnung";
        const float CamoSize = 0.34f; // so viele Meter deckt das Muster ab

        static readonly string[] Coated =
        {
            "Gehäuse oben", "Gehäuse unten", "Magazinschacht", "Handschutz", "Schlittenkörper", "Revolverlauf", "Revolverrahmen", "Rahmenbrücke", "Stoßboden", "Rahmen vorn", "Laufunterzug", "Trommelkörper",
            "Verschlussgehäuse", "Deckel", "Flintengehäuse"
        };

        static readonly (string name, string title, string text, string[] colors)[] Camos =
        {
            ("Tarnung Wald", "Wald", "Moos, Erde und Rinde.", new[] { "4C5A34", "6E7446", "3B3527", "8A7B55", "2C3324" }),
            ("Tarnung Wüste", "Wüste", "Sand, Lehm und Staub.", new[] { "C9AC7C", "A98A5C", "DCC79E", "8C6E48", "BFA077" }),
            ("Tarnung Winter", "Winter", "Schnee mit grauem Geäst.", new[] { "E8EBEA", "C3CBCF", "F4F4EF", "8E9AA0", "D5DCDD" }),
            ("Tarnung Stadt", "Stadt", "Beton und Asphalt.", new[] { "7C848A", "545B62", "A3A9AB", "34393F", "686F76" }),
            ("Tarnung Nachtblau", "Nachtblau", "Tiefes Blau für späte Stunden.", new[] { "1F2C44", "2E4263", "15202F", "3F5C7C", "26364F" }),
            ("Tarnung Abendrot", "Abendrot", "Warm wie der letzte Lichtstreifen.", new[] { "E8743C", "F2A54A", "B8432F", "7A2E3A", "F6CF7C" }),
            ("Tarnung Herbstlaub", "Herbstlaub", "Kastanie, Ocker und ein Rest Grün.", new[] { "8E4B24", "C98A2E", "5D3A22", "76803C", "D9A94E" }),
            ("Tarnung Morgennebel", "Morgennebel", "Blasses Rosa über kühlem Grau.", new[] { "C9C4CC", "E2CFCB", "9FA6B4", "F0E6DE", "B7AEBB" }),
            ("Tarnung Messing", "Messing", "Poliert, bis man sich darin sieht.", new[] { "C79A4B", "E0BC6E", "9C7434", "F0D79A", "B0863F" })
        };

        static void AddCamos(AddPart add)
        {
            add("Werkslack", AttachmentSlot.Tarnung, "Werkslack", "So kommt sie aus der Kiste.");
            Directory.CreateDirectory(CamoFolder);
            int seed = 7;
            foreach (var (name, title, text, colors) in Camos)
            {
                var picture = CamoTexture(name, colors.Select(Palette.Hex).ToArray(), seed++);
                var paint = Palette.Lit(name, Color.white, 0.18f);
                paint.SetTexture("_BaseMap", picture);
                EditorUtility.SetDirty(paint);
                add(name, AttachmentSlot.Tarnung, title, text);
                attachments[name].camo = paint;
                attachments[name].icon = picture;
                EditorUtility.SetDirty(attachments[name]);
            }
        }

        /// <summary>Kantige Scherben in fünf Farben, nahtlos kachelbar. Passt zu den flachen Formen.</summary>
        static Texture2D CamoTexture(string name, Color[] colors, int seed)
        {
            const int size = 256, cells = 7;
            var random = new System.Random(seed);
            var points = new Vector2[cells * cells];
            var tint = new int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2((i % cells + (float)random.NextDouble()) / cells, (i / cells + (float)random.NextDouble()) / cells);
                // Nachbarn zufällig verschmelzen lassen, das gibt unterschiedlich große Flecken.
                tint[i] = i > 0 && random.NextDouble() < 0.34 ? tint[i - 1] : random.Next(colors.Length);
            }
            var picture = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var at = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    int best = 0;
                    float near = 9f;
                    for (int i = 0; i < points.Length; i++)
                    {
                        float dx = Mathf.Abs(points[i].x - at.x), dy = Mathf.Abs(points[i].y - at.y);
                        dx = Mathf.Min(dx, 1f - dx);
                        dy = Mathf.Min(dy, 1f - dy);
                        float distance = dx * dx + dy * dy * 2.4f; // etwas in die Länge gezogen
                        if (distance >= near) continue;
                        near = distance;
                        best = i;
                    }
                    picture.SetPixel(x, y, colors[tint[best]]);
                }
            string path = $"{CamoFolder}/{name}.png";
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Gibt allen lackierten Teilen einer Waffe einen eigenen Lack und Koordinaten für das Muster und macht die Tarnfarben wählbar.</summary>
        static void Coat(Weapon weapon)
        {
            var data = weapon.data;
            var paints = new[] { attachments["Werkslack"] }.Concat(Camos.Select(c => attachments[c.name])).ToArray();
            if (paints.Any(p => !data.attachments.Contains(p)))
            {
                data.attachments = data.attachments.Except(paints).Concat(paints).ToArray();
                EditorUtility.SetDirty(data);
            }
            weapon.view.fittings = weapon.view.fittings.Concat(paints.Select(p => Fit(p.name, null))).ToArray();

            var body = new[] { gunTan, olive, teal }.ToHashSet();
            var coats = new Dictionary<Material, Material>();
            var toWeapon = weapon.transform.worldToLocalMatrix;
            foreach (var part in weapon.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (weapon.hands.Any(h => part.transform.IsChildOf(h.transform))) continue;
                var plain = part.sharedMaterial;
                if (!body.Contains(plain) && plain.name != "Flintenschaft" && !Coated.Contains(part.name)) continue;
                if (!coats.TryGetValue(plain, out var coat))
                    coats[plain] = coat = Palette.Lit("Lack " + plain.name, plain.GetColor("_BaseColor"), plain.GetFloat("_Smoothness"), plain.GetFloat("_Metallic"));
                part.sharedMaterial = coat;
                var filter = part.GetComponent<MeshFilter>();
                var mesh = Object.Instantiate(filter.sharedMesh);
                mesh.name = "Lack " + part.name;
                var matrix = toWeapon * part.transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices, normals = mesh.normals;
                var uv = new Vector2[points.Length];
                for (int i = 0; i < uv.Length; i++)
                {
                    var p = matrix.MultiplyPoint3x4(points[i]) / CamoSize;
                    var n = matrix.MultiplyVector(normals[i]);
                    float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
                    uv[i] = x >= y && x >= z ? new Vector2(p.z, p.y) : y >= z ? new Vector2(p.z, p.x + 0.4f) : new Vector2(p.x + 0.7f, p.y);
                }
                mesh.uv = uv;
                filter.sharedMesh = mesh;
            }
            weapon.view.coats = coats.Values.ToArray();
        }

        /// <summary>Einzelne lackierte Teile, die der Zusammenbau nicht vereint hat, brauchen eine eigene Datei.</summary>
        static void KeepCoats(GameObject root)
        {
            const string path = "Assets/_Game/Art/Meshes/Lackteile.asset";
            AssetDatabase.DeleteAsset(path);
            Mesh first = null;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || AssetDatabase.Contains(filter.sharedMesh)) continue;
                if (first == null) AssetDatabase.CreateAsset(first = filter.sharedMesh, path);
                else AssetDatabase.AddObjectToAsset(filter.sharedMesh, first);
            }
        }
    }
}
