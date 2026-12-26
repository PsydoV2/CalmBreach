using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Maschinenpistole, Präzisionsgewehr, gemeinsame Anbauten für Waffen mit Schiene und die Figur mit Helm und Weste.</summary>
    public static partial class RangeBuilder
    {
        static void FillSmg(WeaponData data)
        {
            data.displayName = "Maschinenpistole";
            data.roundsPerMinute = 880f;
            data.magazineSize = 32;
            data.damage = 34f;
            data.range = 70f;
            data.hipSpread = 0.4f;
            data.aimSpread = 0.05f;
            data.maxLayers = 2;
            data.holeRadius = 0.026f;
            data.recoilFactor = 0.58f;
            data.recoilSideFactor = 1.5f;
            data.recoilDrift = -0.25f;
            data.recoilHeat = 0.1f;
            data.recoilStay = 0.45f;
            data.recoilRecovery = 1.25f;
            data.bloom = 1.1f;
            data.kickFactor = 0.75f;
            data.kickFlip = 0.85f;
            data.kickSpeed = 1.25f;
            data.impactFactor = 0.8f;
            data.aimTimeFactor = 0.72f;
            data.casingScale = 0.6f;
            data.speedFactor = 1.05f;
            data.reloadTime = 1.1f;
            data.chargeTime = 0.42f;
            data.attachments = Attachments("Rotpunkt", "Holovisier", "Kimme und Korn", "Mündung frei", "Schalldämpfer", "Kompensator",
                "Griff frei", "Senkrechter Griff", "MP-Magazin 32", "Trommel 60", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("smg_shot");
            data.shotTail = SoundBuilder.Clips("smg_tail");
            data.shotSuppressed = SoundBuilder.Clips("smg_quiet");
            data.casing = SoundBuilder.Clips("casing_pistol");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("pistol_mag_out");
            data.magIn = SoundBuilder.Clip("rifle_mag_in");
            data.boltBack = SoundBuilder.Clip("rifle_bolt_back");
            data.boltForward = SoundBuilder.Clip("rifle_bolt_forward");
        }

        static void FillMarksman(WeaponData data)
        {
            data.displayName = "Präzisionsgewehr";
            data.automatic = false;
            data.roundsPerMinute = 260f;
            data.magazineSize = 10;
            data.damage = 95f;
            data.range = 220f;
            data.hipSpread = 1.4f;
            data.aimSpread = 0f;
            data.maxLayers = 6;
            data.holeRadius = 0.042f;
            data.recoilFactor = 2.6f;
            data.recoilSideFactor = 0.6f;
            data.recoilDrift = 0.2f;
            data.recoilHeat = 0.38f;
            data.recoilStay = 0.55f;
            data.recoilRecovery = 0.65f;
            data.bloom = 1.2f;
            data.kickFactor = 1.8f;
            data.kickFlip = 1.1f;
            data.kickSpeed = 0.75f;
            data.impactFactor = 1.4f;
            data.aimTimeFactor = 1.2f;
            data.casingScale = 1.25f;
            data.speedFactor = 0.96f;
            data.reloadTime = 1.4f;
            data.chargeTime = 0.55f;
            data.attachments = Attachments("Zielfernrohr", "Großes Zielfernrohr", "Holovisier", "Kimme und Korn", "Mündungsbremse", "Schalldämpfer", "Mündung frei",
                "Griff frei", "Winkelgriff", "Zweibein", "Magazin 10", "Magazin 20", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("dmr_shot");
            data.shotTail = SoundBuilder.Clips("dmr_tail");
            data.shotSuppressed = SoundBuilder.Clips("dmr_quiet");
            data.casing = SoundBuilder.Clips("casing_rifle");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("rifle_mag_out");
            data.magIn = SoundBuilder.Clip("rifle_mag_in");
            data.boltBack = SoundBuilder.Clip("rifle_bolt_back");
            data.boltForward = SoundBuilder.Clip("rifle_bolt_forward");
        }

        // --- Gemeinsame Teile ----------------------------------------------------------

        /// <summary>Alle Visiere für eine Waffe mit Schiene. front und rear: Lage von Korn und Kimme.</summary>
        static WeaponView.Fitting[] RailSights(Transform root, Vector3 axis, float front, float rearAt)
        {
            // Visiere, alle auf derselben Höhe
            // Holovisier: Gehäuse mit Haube, getöntem Glas und Absehen aus Ring und Punkt
            var sight = Empty(root, "Visier", axis);
            Block(sight, "Montage", new Vector3(0.028f, 0.012f, 0.082f), new Vector3(0f, -0.038f, -0.004f), gun, 0.003f);
            Block(sight, "Klemmhebel", new Vector3(0.008f, 0.011f, 0.034f), new Vector3(0.018f, -0.039f, 0.01f), gunLight, 0.003f);
            Block(sight, "Sockel", new Vector3(0.04f, 0.016f, 0.074f), new Vector3(0f, -0.028f, -0.006f), gun, 0.004f);
            foreach (int side in new[] { -1, 1 }) Block(sight, "Taste", new Vector3(0.011f, 0.007f, 0.004f), new Vector3(side * 0.0095f, -0.0275f, -0.0445f), gunLight, 0.0015f);
            Part(sight, "Haube", MeshFactory.Frame(0.053f, 0.046f, 0.008f, 0.0028f, 0.034f), gun, new Vector3(0f, 0f, 0.006f));
            Part(sight, "Dichtung", MeshFactory.Frame(0.0478f, 0.0408f, 0.006f, 0.0014f, 0.004f), black, new Vector3(0f, 0f, 0.012f));
            foreach (int side in new[] { -1, 1 })
            {
                Block(sight, "Haubenschutz", new Vector3(0.003f, 0.028f, 0.024f), new Vector3(side * 0.028f, -0.003f, 0.006f), gunTan, 0.001f);
                Part(sight, "Haubenschraube", MeshFactory.Cylinder(6, 0.0032f, 0.0032f, 0.003f), gunLight, new Vector3(side * 0.03f, -0.016f, 0.006f), new Vector3(0f, 0f, 90f));
            }
            Part(sight, "Glas", MeshFactory.Box(new Vector3(0.0465f, 0.0395f, 0.0006f), 0.0001f), Palette.Glass("Visierglas", Palette.Hex("6FC7C0"), 0.07f), new Vector3(0f, 0f, 0.014f));

            var dot = Empty(root, "Rotpunkt", axis);
            Block(dot, "Montage", new Vector3(0.026f, 0.016f, 0.05f), new Vector3(0f, -0.036f, 0f), gun, 0.003f);
            Block(dot, "Steg", new Vector3(0.014f, 0.01f, 0.026f), new Vector3(0f, -0.0268f, 0f), gun, 0.003f);
            Part(dot, "Röhre", MeshFactory.Ring(16, 0.0228f, 0.0208f, 0.03f), gun, Vector3.zero);
            foreach (int end in new[] { -1, 1 }) Part(dot, "Röhrenrand", MeshFactory.Ring(16, 0.024f, 0.0205f, 0.005f), gunLight, new Vector3(0f, 0f, end * 0.0135f));
            Part(dot, "Drehknopf", MeshFactory.Cylinder(10, 0.009f, 0.009f, 0.012f), black, new Vector3(0.028f, 0f, 0f), new Vector3(0f, 0f, 90f));

            // Sitzt etwas höher, damit Schiene und Korn nicht im Bild stehen
            var scope = Empty(root, "Zielfernrohr", axis + Vector3.up * 0.012f);
            foreach (float z in new[] { -0.014f, 0.014f }) Block(scope, "Montage", new Vector3(0.024f, 0.026f, 0.012f), new Vector3(0f, -0.044f, z), gunLight, 0.003f);
            Part(scope, "Rohr", MeshFactory.Ring(20, 0.0305f, 0.0285f, 0.044f), gun, Vector3.zero);
            Part(scope, "Okular", MeshFactory.Ring(20, 0.0318f, 0.028f, 0.012f), black, new Vector3(0f, 0f, -0.02f));
            Part(scope, "Objektiv", MeshFactory.Ring(20, 0.0318f, 0.028f, 0.01f), gunTan, new Vector3(0f, 0f, 0.02f));
            Part(scope, "Höhenturm", MeshFactory.Cylinder(10, 0.011f, 0.01f, 0.014f), gunLight, new Vector3(0f, 0.0385f, 0f));
            Part(scope, "Seitenturm", MeshFactory.Cylinder(10, 0.011f, 0.01f, 0.014f), gunLight, new Vector3(0.0385f, 0f, 0f), new Vector3(0f, 0f, 90f));

            // Zu Holovisier und Rotpunkt liegt die mechanische Visierung eingeklappt auf der Schiene.
            foreach (var housing in new[] { sight, dot })
            {
                Block(housing, "Klappkorn", new Vector3(0.018f, 0.009f, 0.034f), new Vector3(0f, 0.088f, front) - axis, gun, 0.003f);
                Block(housing, "Klappkimme", new Vector3(0.02f, 0.009f, 0.03f), new Vector3(0f, 0.088f, rearAt) - axis, gun, 0.003f);
            }

            var irons = Empty(root, "Kimme und Korn");
            var rear = Empty(irons, "Kimmenachse", new Vector3(0f, axis.y, rearAt));
            Part(irons, "Kimmenring", MeshFactory.Ring(14, 0.0095f, 0.0068f, 0.004f), gun, rear.localPosition);
            Block(irons, "Kimmenfuß", new Vector3(0.012f, 0.032f, 0.008f), new Vector3(0f, 0.102f, rearAt), gun, 0.002f);
            Block(irons, "Kornfuß", new Vector3(0.018f, 0.018f, 0.012f), new Vector3(0f, 0.095f, front), gun, 0.002f);
            Block(irons, "Korn", new Vector3(0.0028f, 0.0235f, 0.003f), new Vector3(0f, axis.y - 0.01175f, front), black, 0.0004f);
            Block(irons, "Kornpunkt", new Vector3(0.0022f, 0.003f, 0.001f), new Vector3(0f, axis.y - 0.0022f, front - 0.002f), amber, 0.0002f);
            foreach (int side in new[] { -1, 1 }) Block(irons, "Kornschutz", new Vector3(0.0025f, 0.03f, 0.008f), new Vector3(side * 0.0115f, axis.y - 0.011f, front), gun, 0.0008f, new Vector3(0f, 0f, side * -8f));


            // Langes Rohr mit weitem Objektiv
            var large = Empty(root, "Großes Zielfernrohr", axis + Vector3.up * 0.016f);
            foreach (float z in new[] { -0.03f, 0.035f }) Block(large, "Montage", new Vector3(0.024f, 0.03f, 0.014f), new Vector3(0f, -0.046f, z), gunLight, 0.003f);
            Part(large, "Rohr", MeshFactory.Ring(20, 0.0315f, 0.0295f, 0.11f), gun, new Vector3(0f, 0f, 0.012f));
            Part(large, "Okular", MeshFactory.Ring(20, 0.0345f, 0.029f, 0.022f), black, new Vector3(0f, 0f, -0.05f));
            Part(large, "Objektiv", MeshFactory.Ring(20, 0.038f, 0.0325f, 0.034f), gun, new Vector3(0f, 0f, 0.082f));
            Part(large, "Objektivring", MeshFactory.Ring(20, 0.0392f, 0.0325f, 0.006f), olive, new Vector3(0f, 0f, 0.098f));
            Part(large, "Höhenturm", MeshFactory.Cylinder(10, 0.013f, 0.012f, 0.02f), black, new Vector3(0f, 0.041f, 0.01f));
            Part(large, "Seitenturm", MeshFactory.Cylinder(10, 0.013f, 0.012f, 0.02f), black, new Vector3(0.041f, 0f, 0.01f), new Vector3(0f, 0f, 90f));

            return new[]
            {
                FitSight("Holovisier", sight, sight, Reticle(sight, ReticleStyle.Holo), 0.021f, 0.29f),
                FitSight("Rotpunkt", dot, dot, Reticle(dot, ReticleStyle.Punkt), 0.0202f, 0.25f),
                FitSight("Zielfernrohr", scope, scope, Reticle(scope, ReticleStyle.Kreuz), 0.028f, 0.2f),
                FitSight("Kimme und Korn", irons, rear, null, 0f, 0.21f),
                FitSight("Großes Zielfernrohr", large, large, Reticle(large, ReticleStyle.Kreuz), 0.029f, 0.2f)
            };
        }

        /// <summary>Behält nur Visiere, die an dieser Waffe wählbar sind.</summary>
        static IEnumerable<WeaponView.Fitting> Only(WeaponView.Fitting[] fittings, WeaponData data)
        {
            foreach (var fitting in fittings)
                if (data.attachments.Contains(fitting.data)) yield return fitting;
                else Object.DestroyImmediate(fitting.part);
        }

        static void GripAndTrigger(Transform root)
        {
            Shape(root, "Griff", new[] { new Vector2(-0.016f, -0.018f), new Vector2(-0.066f, -0.012f), new Vector2(-0.1f, -0.108f), new Vector2(-0.056f, -0.12f) }, 0.031f, gun);
            Block(root, "Abzugbügel unten", new Vector3(0.012f, 0.005f, 0.062f), new Vector3(0f, -0.046f, 0.012f), gun, 0.002f);
            Block(root, "Abzugbügel vorn", new Vector3(0.012f, 0.024f, 0.005f), new Vector3(0f, -0.036f, 0.042f), gun, 0.002f);
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, 0.004f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));
        }

        static Transform VerticalGrip(Transform root, float z)
        {
            var vertical = Empty(root, "Senkrechter Griff", new Vector3(0f, 0f, z));
            Block(vertical, "Fuß", new Vector3(0.026f, 0.012f, 0.044f), new Vector3(0f, 0.01f, 0f), gun, 0.003f);
            Part(vertical, "Säule", MeshFactory.Cylinder(8, 0.0155f, 0.0125f, 0.076f), gun, new Vector3(0f, -0.032f, 0f));
            for (int i = 0; i < 3; i++) Part(vertical, "Rille", MeshFactory.Cylinder(8, 0.0158f, 0.0158f, 0.004f), black, new Vector3(0f, -0.022f - i * 0.016f, 0f));
            return vertical;
        }

        static WeaponView.Fitting Silencer(Transform root, float from, float length)
        {
            var suppressor = Empty(root, "Schalldämpfer", new Vector3(0f, 0.044f, 0f));
            Pipe(suppressor, "Dämpfer", 0.0195f, length, new Vector3(0f, 0f, from + length * 0.5f), black);
            for (int i = 0; i < 4; i++) Pipe(suppressor, "Dämpferring", 0.0208f, 0.007f, new Vector3(0f, 0f, from + length * (0.05f + i * 0.3f)), gun);
            var fitting = Fit("Schalldämpfer", suppressor);
            fitting.muzzle = Empty(suppressor, "Dämpfermündung", new Vector3(0f, 0f, from + length + 0.005f));
            return fitting;
        }

        /// <summary>Schiene mit Zähnen von from bis to.</summary>
        static void Rail(Transform root, float from, float to)
        {
            Block(root, "Schiene", new Vector3(0.016f, 0.008f, to - from), new Vector3(0f, 0.076f, (from + to) * 0.5f), gun, 0.002f);
            for (float z = from + 0.01f; z < to - 0.005f; z += 0.02f) Block(root, "Schienenzahn", new Vector3(0.021f, 0.0055f, 0.0115f), new Vector3(0f, 0.0815f, z), gun, 0.0015f);
        }

        static GameObject Round(Transform root, Vector3 position, float size, out Transform magazine)
        {
            magazine = Empty(root, "Magazin", position);
            var round = Part(magazine, "Patrone", MeshFactory.Cylinder(8, 0.0055f * size, 0.0055f * size, 0.034f * size), brass, new Vector3(0f, 0.017f, 0f), new Vector3(86f, 0f, 0f));
            Part(round.transform, "Geschoss", MeshFactory.Cylinder(8, 0.0045f * size, 0.001f, 0.015f * size), leather, new Vector3(0f, 0.024f * size, 0f));
            return round;
        }

        static Transform Bolt(Transform root, Vector3 position, float length)
        {
            var bolt = Empty(root, "Verschluss", position);
            Block(bolt, "Verschlussfläche", new Vector3(0.004f, 0.018f, length), Vector3.zero, gunLight, 0.001f);
            Block(bolt, "Ladehebel", new Vector3(0.024f, 0.009f, 0.011f), new Vector3(0.012f, 0.004f, length * 0.4f), gunLight, 0.003f);
            return bolt;
        }

        // --- Maschinenpistole ------------------------------------------------------------

        static Weapon BuildSmg(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0f, 0.03f), distance = 1.3f };
            view.hipPosition = new Vector3(0.135f, -0.17f, 0.36f);
            view.boltTravel = 0.045f;

            Shape(root, "Gehäuse unten", new[] { new Vector2(-0.092f, 0.022f), new Vector2(-0.092f, -0.006f), new Vector2(-0.03f, -0.024f), new Vector2(0.045f, -0.022f), new Vector2(0.045f, 0.022f) }, 0.034f, gun);
            Shape(root, "Magazinschacht", new[] { new Vector2(0.046f, 0.022f), new Vector2(0.05f, -0.05f), new Vector2(0.104f, -0.046f), new Vector2(0.11f, 0.022f) }, 0.034f, gun);
            Shape(root, "Gehäuse oben", new[] { new Vector2(-0.108f, 0.022f), new Vector2(-0.108f, 0.06f), new Vector2(-0.096f, 0.071f), new Vector2(0.13f, 0.071f), new Vector2(0.136f, 0.06f), new Vector2(0.136f, 0.022f) }, 0.038f, gun);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.022f, 0.05f), new Vector3(0.018f, 0.05f, 0.04f), black, 0.001f);
            Block(root, "Sicherung", new Vector3(0.005f, 0.008f, 0.024f), new Vector3(-0.0195f, 0.004f, -0.05f), gunLight, 0.002f, new Vector3(24f, 0f, 0f));
            Block(root, "Magazinhalter", new Vector3(0.012f, 0.02f, 0.012f), new Vector3(0f, -0.036f, 0.042f), gunLight, 0.003f);
            Pin(root, -0.078f, 0.012f, 0.0035f, 0.0375f);
            Pin(root, 0.03f, 0.008f, 0.003f, 0.0375f);
            Rail(root, -0.1f, 0.26f);

            // Kurzer, kantiger Handschutz mit farbigem Einsatz
            Block(root, "Handschutz", new Vector3(0.05f, 0.056f, 0.15f), new Vector3(0f, 0.042f, 0.208f), gun, 0.012f);
            foreach (int side in new[] { -1, 1 })
            {
                Block(root, "Handschutzschale", new Vector3(0.004f, 0.03f, 0.12f), new Vector3(side * 0.025f, 0.04f, 0.208f), teal, 0.0015f);
                for (int i = 0; i < 4; i++) Block(root, "Schlitz", new Vector3(0.003f, 0.018f, 0.009f), new Vector3(side * 0.0265f, 0.04f, 0.166f + i * 0.028f), black, 0.001f);
            }
            Block(root, "Handstopp", new Vector3(0.03f, 0.028f, 0.014f), new Vector3(0f, 0.004f, 0.276f), gun, 0.004f, new Vector3(-14f, 0f, 0f));
            Pipe(root, "Lauf", 0.0085f, 0.075f, new Vector3(0f, 0.044f, 0.315f), gunLight);
            Pipe(root, "Laufmutter", 0.0125f, 0.018f, new Vector3(0f, 0.044f, 0.292f), gun);

            // Klappschaft aus zwei Streben
            foreach (float y in new[] { 0.05f, 0.022f }) Pipe(root, "Strebe", 0.0055f, 0.16f, new Vector3(0f, y, -0.185f), gunLight);
            Block(root, "Schaftgelenk", new Vector3(0.03f, 0.044f, 0.02f), new Vector3(0f, 0.036f, -0.115f), black, 0.004f);
            Block(root, "Schaftkappe", new Vector3(0.034f, 0.115f, 0.018f), new Vector3(0f, 0.012f, -0.272f), black, 0.006f);
            Block(root, "Wangenauflage", new Vector3(0.026f, 0.012f, 0.08f), new Vector3(0f, 0.06f, -0.21f), teal, 0.005f);
            GripAndTrigger(root);

            var bolt = Bolt(root, new Vector3(0.019f, 0.05f, 0.04f), 0.046f);
            var round = Round(root, new Vector3(0f, -0.045f, 0.077f), 0.8f, out var magazine);
            var slim = Empty(magazine, "MP-Magazin 32");
            var windows = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                var place = new Vector3(0f, -0.014f - i * 0.04f, 0.002f + i * i * 0.0022f);
                Block(slim, "Segment", new Vector3(0.022f, 0.046f, 0.038f), place, gunLight, 0.004f, new Vector3(-3f - i * 3f, 0f, 0f));
                Block(slim, "Fensterschlitz", new Vector3(0.0228f, 0.014f, 0.007f), place + new Vector3(0f, 0f, -0.007f), black, 0.001f, new Vector3(-3f - i * 3f, 0f, 0f));
                windows[3 - i] = Block(slim, "Sichtfenster", new Vector3(0.0235f, 0.012f, 0.005f), place + new Vector3(0f, 0f, -0.007f), brass, 0.001f, new Vector3(-3f - i * 3f, 0f, 0f));
            }
            Block(slim, "Magazinboden", new Vector3(0.028f, 0.012f, 0.046f), new Vector3(0f, -0.16f, 0.024f), black, 0.003f, new Vector3(-12f, 0f, 0f));
            var drum = Empty(magazine, "Trommel 60");
            Block(drum, "Hals", new Vector3(0.022f, 0.06f, 0.038f), new Vector3(0f, -0.018f, 0.002f), gunLight, 0.004f);
            var across = new Vector3(0f, 0f, 90f);
            Part(drum, "Trommel", MeshFactory.Cylinder(16, 0.06f, 0.06f, 0.05f), gun, new Vector3(0f, -0.092f, 0.008f), across);
            Part(drum, "Deckel", MeshFactory.Cylinder(16, 0.046f, 0.046f, 0.056f), black, new Vector3(0f, -0.092f, 0.008f), across);
            Part(drum, "Nabe", MeshFactory.Cylinder(8, 0.012f, 0.012f, 0.062f), gunLight, new Vector3(0f, -0.092f, 0.008f), across);

            var compensator = Empty(root, "Kompensator");
            Block(compensator, "Kompensator", new Vector3(0.028f, 0.03f, 0.044f), new Vector3(0f, 0.045f, 0.37f), black, 0.004f);
            foreach (float z in new[] { 0.362f, 0.378f }) Block(compensator, "Öffnung", new Vector3(0.014f, 0.004f, 0.007f), new Vector3(0f, 0.0595f, z), gunLight, 0.001f);

            Hold(weapon, RightHand(root, new Vector3(0f, -0.05f, -0.062f), new Vector3(0f, -0.032f, 0.004f)), LeftHand(root, new Vector3(-0.002f, 0.004f, 0.212f)));
            // Spannhebel links am Gehäuse, läuft in einem Schlitz
            Block(root, "Spannschlitz", new Vector3(0.002f, 0.006f, 0.066f), new Vector3(-0.0195f, 0.058f, 0.088f), black, 0.0005f);
            view.handle = Empty(root, "Spannhebel", new Vector3(-0.022f, 0.058f, 0.112f));
            Block(view.handle, "Spannhebelarm", new Vector3(0.018f, 0.009f, 0.011f), new Vector3(-0.006f, 0f, 0f), gunLight, 0.003f);
            Part(view.handle, "Spannhebelknopf", MeshFactory.Ball(0.0085f), black, new Vector3(-0.018f, 0f, 0f));
            view.handleTravel = 0.045f;
            view.chargePoint = new Vector3(-0.05f, 0.046f, 0.095f);
            view.chargeEuler = Sidehand;
            view.round = round;
            view.gauge = windows;
            AddMuzzle(weapon, new Vector3(0f, 0.044f, 0.37f), 0.8f);

            var sights = Only(RailSights(root, new Vector3(0f, 0.126f, 0.03f), 0.235f, -0.075f), data).ToArray();
            view.sight = sights[0].sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.034f, 0.055f, 0.04f));
            view.fittings = new[]
            {
                Fit("Mündung frei", null), Silencer(root, 0.33f, 0.15f), Fit("Kompensator", compensator),
                Fit("Griff frei", null), Fit("Senkrechter Griff", VerticalGrip(root, 0.25f)),
                Fit("MP-Magazin 32", slim), Fit("Trommel 60", drum), Fit("Seite frei", null),
                FitLamp(root, new Vector3(-0.043f, 0.05f, 0.24f), 1f, 0.2f), FitLaser(weapon, motion, new Vector3(-0.043f, 0.05f, 0.24f), 1f)
            }.Concat(sights).ToArray();
            return weapon;
        }

        // --- Präzisionsgewehr --------------------------------------------------------------

        static Weapon BuildMarksman(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0.01f, 0.18f), distance = 2.05f };

            Shape(root, "Gehäuse unten", new[] { new Vector2(-0.096f, 0.022f), new Vector2(-0.096f, -0.006f), new Vector2(-0.03f, -0.028f), new Vector2(0.05f, -0.028f), new Vector2(0.05f, 0.022f) }, 0.038f, gun);
            Shape(root, "Magazinschacht", new[] { new Vector2(0.046f, 0.022f), new Vector2(0.046f, -0.05f), new Vector2(0.136f, -0.05f), new Vector2(0.14f, 0.022f) }, 0.042f, gun);
            Shape(root, "Gehäuse oben", new[] { new Vector2(-0.11f, 0.022f), new Vector2(-0.11f, 0.058f), new Vector2(-0.094f, 0.071f), new Vector2(0.17f, 0.071f), new Vector2(0.178f, 0.062f), new Vector2(0.178f, 0.022f) }, 0.044f, gun);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.028f, 0.086f), new Vector3(0.021f, 0.048f, 0.044f), black, 0.001f);
            var handle = Empty(root, "Ladegriff", new Vector3(0f, 0.066f, -0.112f));
            Block(handle, "Ladegriff quer", new Vector3(0.06f, 0.009f, 0.018f), Vector3.zero, gunLight, 0.003f);
            Block(handle, "Ladestange", new Vector3(0.012f, 0.006f, 0.06f), new Vector3(0f, 0f, 0.036f), gun, 0.002f);
            Block(root, "Sicherung", new Vector3(0.005f, 0.008f, 0.026f), new Vector3(-0.022f, 0.004f, -0.05f), gunLight, 0.002f, new Vector3(-20f, 0f, 0f));
            Pin(root, -0.078f, 0.012f, 0.0038f, 0.046f);
            Pin(root, 0.12f, 0.012f, 0.0038f, 0.046f);
            Rail(root, -0.1f, 0.54f);

            // Langer schlanker Handschutz, schwerer Lauf
            Pipe(root, "Handschutz", 0.031f, 0.36f, new Vector3(0f, 0.044f, 0.358f), olive);
            Pipe(root, "Handschutzring", 0.034f, 0.016f, new Vector3(0f, 0.044f, 0.186f), gun);
            Pipe(root, "Handschutzende", 0.033f, 0.012f, new Vector3(0f, 0.044f, 0.54f), gun);
            for (int i = 0; i < 6; i++)
                foreach (int side in new[] { -1, 1 })
                    Block(root, "Schlitz", new Vector3(0.004f, 0.012f, 0.036f), new Vector3(side * 0.0278f, 0.044f, 0.222f + i * 0.054f), black, 0.0015f);
            Pipe(root, "Lauf", 0.0115f, 0.2f, new Vector3(0f, 0.044f, 0.64f), gunLight);
            for (int i = 0; i < 3; i++) Pipe(root, "Laufrille", 0.0125f, 0.006f, new Vector3(0f, 0.044f, 0.6f + i * 0.03f), gun);
            var brake = Empty(root, "Mündungsbremse");
            Part(brake, "Mündungsbremse", MeshFactory.Ring(10, 0.021f, 0.009f, 0.07f), gun, new Vector3(0f, 0.044f, 0.765f));
            for (int i = 0; i < 2; i++)
                foreach (int side in new[] { -1, 1 })
                    Block(brake, "Bremsschlitz", new Vector3(0.006f, 0.02f, 0.014f), new Vector3(side * 0.019f, 0.044f, 0.752f + i * 0.026f), black, 0.001f);

            // Durchbrochener Schaft mit hoher Wange
            Shape(root, "Schaft oben", new[] { new Vector2(-0.1f, 0.06f), new Vector2(-0.1f, 0.026f), new Vector2(-0.35f, 0.02f), new Vector2(-0.35f, 0.06f) }, 0.036f, olive);
            Shape(root, "Schaft unten", new[] { new Vector2(-0.19f, 0.024f), new Vector2(-0.215f, 0.024f), new Vector2(-0.325f, -0.05f), new Vector2(-0.35f, -0.05f), new Vector2(-0.35f, -0.066f), new Vector2(-0.31f, -0.066f) }, 0.032f, olive);
            Block(root, "Schaftsteg", new Vector3(0.032f, 0.1f, 0.026f), new Vector3(0f, -0.015f, -0.34f), olive, 0.004f);
            Block(root, "Wangenauflage", new Vector3(0.04f, 0.022f, 0.12f), new Vector3(0f, 0.07f, -0.26f), black, 0.008f);
            Block(root, "Schaftkappe", new Vector3(0.04f, 0.14f, 0.02f), new Vector3(0f, -0.002f, -0.362f), black, 0.007f);
            GripAndTrigger(root);

            var bolt = Bolt(root, new Vector3(0.0225f, 0.048f, 0.044f), 0.078f);
            var round = Round(root, new Vector3(0f, -0.042f, 0.091f), 1.25f, out var magazine);
            Transform Straight(string name, float height)
            {
                var mag = Empty(magazine, name);
                Block(mag, "Magazinkasten", new Vector3(0.028f, height, 0.076f), new Vector3(0f, 0.01f - height * 0.5f, 0f), gunLight, 0.004f);
                foreach (int side in new[] { -1, 1 })
                    foreach (float z in new[] { -0.02f, 0.012f }) Block(mag, "Rippe", new Vector3(0.003f, height * 0.7f, 0.008f), new Vector3(side * 0.0145f, 0.004f - height * 0.55f, z), black, 0.001f);
                Block(mag, "Magazinboden", new Vector3(0.034f, 0.012f, 0.084f), new Vector3(0f, 0.004f - height, 0f), black, 0.004f);
                return mag;
            }

            var angled = Empty(root, "Winkelgriff");
            Shape(angled, "Keil", new[] { new Vector2(0.4f, 0.014f), new Vector2(0.418f, -0.034f), new Vector2(0.432f, -0.036f), new Vector2(0.484f, 0.014f) }, 0.024f, gun);
            var bipod = Empty(root, "Zweibein");
            Block(bipod, "Halter", new Vector3(0.04f, 0.022f, 0.036f), new Vector3(0f, 0.004f, 0.5f), black, 0.004f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(bipod, "Bein", MeshFactory.Cylinder(8, 0.0065f, 0.0065f, 0.17f), gunLight, new Vector3(side * 0.03f, -0.074f, 0.512f), new Vector3(-8f, 0f, side * 16f));
                Part(bipod, "Fuß", MeshFactory.Ball(0.012f), black, new Vector3(side * 0.054f, -0.156f, 0.524f));
            }

            Hold(weapon, RightHand(root, new Vector3(0f, -0.05f, -0.062f), new Vector3(0f, -0.032f, 0.004f)), LeftHand(root, new Vector3(-0.002f, 0.004f, 0.33f)));
            view.handle = handle;
            view.chargePoint = new Vector3(-0.058f, 0.03f, -0.12f);
            view.chargeEuler = Sidehand;
            view.round = round;
            AddMuzzle(weapon, new Vector3(0f, 0.044f, 0.8f), 1.2f);

            var sights = Only(RailSights(root, new Vector3(0f, 0.126f, 0.04f), 0.51f, -0.07f), data).ToArray();
            view.sight = sights[0].sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.038f, 0.055f, 0.044f));
            view.fittings = new[]
            {
                Fit("Mündungsbremse", brake), Silencer(root, 0.72f, 0.2f), Fit("Mündung frei", null),
                Fit("Griff frei", null), Fit("Winkelgriff", angled), Fit("Zweibein", bipod),
                Fit("Magazin 10", Straight("Magazin 10", 0.085f)), Fit("Magazin 20", Straight("Magazin 20", 0.15f)), Fit("Seite frei", null),
                FitLamp(root, new Vector3(-0.048f, 0.05f, 0.45f), 1f, 0.44f), FitLaser(weapon, motion, new Vector3(-0.048f, 0.05f, 0.45f), 1f)
            }.Concat(sights).ToArray();
            return weapon;
        }

        // --- Eigene Figur ------------------------------------------------------------------

        /// <summary>Steht nur im Ausrüstungsmenü. Die Gelenkfigur verliert dafür Trefferflächen und Physik.</summary>
        static Outfit BuildOutfit(Transform eye, HandMotion motion)
        {
            var figure = Figure("Eigene Figur", sleeve, leather, trousers, black, new[]
            {
                "Weste vorn", "Weste hinten", "Träger", "Seitengurt", "Magazintasche", "Lasche", "Zielmarke", "Funkgerät", "Antenne", "Rucksack", "Mütze", "Mützenbund", "Ohr"
            });
            var dummy = figure.GetComponent<TargetDummy>();
            Transform chest = dummy.chest, head = dummy.head;
            foreach (int i in new[] { 0, 1 }) dummy.arms[i].localEulerAngles = new Vector3(0f, 0f, i == 0 ? -7f : 7f);
            foreach (int i in new[] { 2, 3 }) dummy.arms[i].localEulerAngles = new Vector3(18f, 0f, 0f);
            foreach (var type in new[] { typeof(Joint), typeof(Hitbox), typeof(Collider), typeof(Rigidbody), typeof(TargetDummy) })
                foreach (var part in figure.GetComponentsInChildren(type, true)) Object.DestroyImmediate(part);
            figure.transform.SetParent(eye, false);

            var outfit = figure.AddComponent<Outfit>();
            outfit.label = "Schutz";
            outfit.motion = motion;
            outfit.hands = new GameObject[0];
            outfit.inspect = new InspectPose { center = new Vector3(0f, 1.1f, 0f), distance = 3.1f, turn = 108f };

            void Slab(Transform to, string name, Vector3 size, Vector3 at, Material material, float chamfer = 0.02f, Vector3 euler = default) => Part(to, name, MeshFactory.Box(size, chamfer), material, at, euler);
            void Pouches(Transform vest, float z)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Slab(vest, "Magazintasche", new Vector3(0.085f, 0.13f, 0.045f), new Vector3(i * 0.096f, 0.145f, z), black, 0.012f);
                    Slab(vest, "Lasche", new Vector3(0.09f, 0.035f, 0.052f), new Vector3(i * 0.096f, 0.215f, z - 0.001f), navy, 0.008f);
                }
            }

            var light = Empty(chest, "Leichte Weste");
            foreach (int side in new[] { -1, 1 })
            {
                Slab(light, "Träger", new Vector3(0.045f, 0.035f, 0.29f), new Vector3(side * 0.12f, 0.435f, 0f), leather, 0.01f);
                foreach (int face in new[] { -1, 1 }) Slab(light, "Gurt", new Vector3(0.045f, 0.24f, 0.02f), new Vector3(side * 0.12f, 0.31f, face * 0.137f), leather, 0.006f);
            }
            Slab(light, "Bauchgurt", new Vector3(0.44f, 0.075f, 0.29f), new Vector3(0f, 0.15f, 0f), leather, 0.02f);
            Pouches(light, -0.162f);

            var standard = Empty(chest, "Standardweste");
            Slab(standard, "Weste vorn", new Vector3(0.33f, 0.31f, 0.055f), new Vector3(0f, 0.22f, -0.135f), navy);
            Slab(standard, "Weste hinten", new Vector3(0.33f, 0.32f, 0.055f), new Vector3(0f, 0.22f, 0.135f), navy);
            foreach (int side in new[] { -1, 1 })
            {
                Slab(standard, "Träger", new Vector3(0.07f, 0.04f, 0.3f), new Vector3(side * 0.12f, 0.437f, 0f), navy, 0.012f);
                Slab(standard, "Seitengurt", new Vector3(0.022f, 0.08f, 0.27f), new Vector3(side * 0.213f, 0.17f, 0f), black, 0.006f);
            }
            Pouches(standard, -0.178f);
            Slab(standard, "Funkgerät", new Vector3(0.05f, 0.1f, 0.035f), new Vector3(0.115f, 0.31f, -0.172f), black, 0.008f);
            Part(standard, "Antenne", MeshFactory.Cylinder(6, 0.005f, 0.004f, 0.15f), black, new Vector3(0.13f, 0.42f, -0.172f));

            var steel = Palette.Lit("Panzerung", Palette.Hex("4E5B66"), 0.35f);
            var heavy = Empty(chest, "Schwere Weste");
            foreach (int face in new[] { -1, 1 })
            {
                Slab(heavy, "Platte", new Vector3(0.38f, 0.38f, 0.075f), new Vector3(0f, 0.225f, face * 0.145f), steel, 0.028f);
                Slab(heavy, "Kragenplatte", new Vector3(0.26f, 0.1f, 0.035f), new Vector3(0f, 0.455f, face * 0.118f), steel, 0.014f, new Vector3(face * 14f, 0f, 0f));
                Slab(heavy, "Schulterplatte", new Vector3(0.17f, 0.15f, 0.19f), new Vector3(face * 0.285f, 0.375f, 0f), steel, 0.045f, new Vector3(0f, 0f, face * -10f));
                Slab(heavy, "Seitenplatte", new Vector3(0.03f, 0.2f, 0.24f), new Vector3(face * 0.216f, 0.16f, 0f), steel, 0.01f);
            }
            Slab(heavy, "Schürze", new Vector3(0.24f, 0.17f, 0.04f), new Vector3(0f, -0.055f, -0.15f), steel, 0.018f);
            Pouches(heavy, -0.198f);

            // Alle Helme teilen sich die Schale.
            Transform Shell(string name, Material shell)
            {
                var helmet = Empty(head, name);
                Part(helmet, "Helm", MeshFactory.Box(new Vector3(0.268f, 0.16f, 0.295f), 0.06f, 0.76f), shell, new Vector3(0f, 0.264f, 0.006f));
                Slab(helmet, "Helmrand", new Vector3(0.278f, 0.028f, 0.303f), new Vector3(0f, 0.198f, 0.006f), black, 0.012f);
                foreach (int side in new[] { -1, 1 })
                {
                    Slab(helmet, "Seitenschiene", new Vector3(0.012f, 0.022f, 0.15f), new Vector3(side * 0.13f, 0.235f, 0.01f), black, 0.004f);
                    Slab(helmet, "Kinnriemen", new Vector3(0.012f, 0.17f, 0.022f), new Vector3(side * 0.104f, 0.115f, -0.02f), black, 0.004f, new Vector3(0f, 0f, side * -5f));
                }
                return helmet;
            }
            var night = Shell("Nachtsichthelm", olive);
            Slab(night, "Sockel", new Vector3(0.05f, 0.05f, 0.03f), new Vector3(0f, 0.262f, -0.148f), black, 0.008f);
            Slab(night, "Arm", new Vector3(0.03f, 0.03f, 0.075f), new Vector3(0f, 0.232f, -0.182f), black, 0.006f, new Vector3(-20f, 0f, 0f));
            Slab(night, "Batterie", new Vector3(0.09f, 0.05f, 0.04f), new Vector3(0f, 0.25f, 0.163f), black, 0.01f);
            foreach (int side in new[] { -1, 1 })
            {
                Pipe(night, "Röhre", 0.026f, 0.085f, new Vector3(side * 0.036f, 0.172f, -0.182f), gun);
                Pipe(night, "Röhrenring", 0.029f, 0.014f, new Vector3(side * 0.036f, 0.172f, -0.224f), black);
                Pipe(night, "Linse", 0.021f, 0.004f, new Vector3(side * 0.036f, 0.172f, -0.232f), Palette.Glow("Nachtsichtlinse", Palette.Hex("63E08C"), 0.9f));
            }

            var visor = Shell("Visierhelm", steel);
            Part(visor, "Visierscheibe", MeshFactory.Box(new Vector3(0.262f, 0.215f, 0.016f), 0.006f), Palette.Glass("Helmvisier", Palette.Hex("8FD6E0"), 0.34f), new Vector3(0f, 0.105f, -0.172f), new Vector3(-7f, 0f, 0f));
            Slab(visor, "Visierrahmen", new Vector3(0.278f, 0.026f, 0.03f), new Vector3(0f, 0.214f, -0.16f), black, 0.008f);
            foreach (int side in new[] { -1, 1 })
            {
                Slab(visor, "Visierarm", new Vector3(0.012f, 0.03f, 0.15f), new Vector3(side * 0.141f, 0.21f, -0.09f), black, 0.004f);
                Slab(visor, "Wangenschutz", new Vector3(0.03f, 0.13f, 0.12f), new Vector3(side * 0.122f, 0.13f, 0.02f), steel, 0.014f);
            }

            var ears = Shell("Horchhelm", navy);
            foreach (int side in new[] { -1, 1 })
            {
                Part(ears, "Ohrmuschel", MeshFactory.Cylinder(10, 0.058f, 0.05f, 0.045f), amber, new Vector3(side * 0.132f, 0.135f, 0.01f), new Vector3(0f, 0f, side * -90f));
                Part(ears, "Polster", MeshFactory.Cylinder(10, 0.056f, 0.056f, 0.022f), black, new Vector3(side * 0.11f, 0.135f, 0.01f), new Vector3(0f, 0f, 90f));
                Slab(ears, "Halter", new Vector3(0.014f, 0.08f, 0.02f), new Vector3(side * 0.142f, 0.2f, 0.01f), black, 0.004f);
            }
            Slab(ears, "Mikrofonarm", new Vector3(0.01f, 0.01f, 0.15f), new Vector3(-0.118f, 0.082f, -0.07f), black, 0.003f, new Vector3(0f, 22f, 0f));
            Part(ears, "Mikrofon", MeshFactory.Ball(0.015f), black, new Vector3(-0.088f, 0.082f, -0.142f));

            // Am linken Bein griffbereit
            outfit.mask = BuildMask(chest);
            outfit.mask.transform.SetLocalPositionAndRotation(new Vector3(0.185f, -0.27f, -0.05f), Quaternion.Euler(6f, -34f, 8f));
            outfit.mask.transform.localScale = Vector3.one * 0.86f;
            Slab(outfit.mask.transform, "Tasche", new Vector3(0.17f, 0.2f, 0.08f), new Vector3(0f, 0.1f, -0.03f), leather, 0.02f);
            outfit.mask.SetActive(true);

            outfit.vests = new[] { light.gameObject, standard.gameObject, heavy.gameObject };
            outfit.helmets = new[] { night.gameObject, visor.gameObject, ears.gameObject };
            return outfit;
        }
    }
}
