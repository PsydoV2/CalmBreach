using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>Spieler, Waffen mit Anbauteilen und Spezialgeräte.</summary>
    public static partial class RangeBuilder
    {
        static readonly Dictionary<string, AttachmentData> attachments = new Dictionary<string, AttachmentData>();

        // --- Anbauteile und Waffenwerte ------------------------------------------

        static void CreateAttachments()
        {
            Directory.CreateDirectory(Data + "/Anbauteile");
            AssetDatabase.Refresh();
            attachments.Clear();
            void Add(string name, AttachmentSlot slot, string title, string text, System.Action<AttachmentData> set = null) =>
                attachments[name] = Asset<AttachmentData>("Anbauteile/" + name, a =>
                {
                    a.slot = slot;
                    a.displayName = title;
                    a.description = text;
                    set?.Invoke(a);
                });

            Add("Holovisier", AttachmentSlot.Visier, "Holovisier", "Großes Fenster mit Ring und Punkt.");
            Add("Rotpunkt", AttachmentSlot.Visier, "Rotpunkt", "Klein und leicht, etwas schneller im Anschlag.", a => a.aimTime = 0.85f);
            Add("Zielfernrohr", AttachmentSlot.Visier, "Zielfernrohr", "Rund zweifach vergrößert, dafür langsamer im Anschlag.", a => { a.zoom = 0.55f; a.aimTime = 1.3f; });
            Add("Kimme und Korn", AttachmentSlot.Visier, "Kimme und Korn", "Nichts im Weg, am schnellsten im Anschlag.", a => a.aimTime = 0.75f);

            Add("Mündungsbremse", AttachmentSlot.Mündung, "Mündungsbremse", "Hält den Lauf ruhiger.", a => a.recoil = 0.9f);
            Add("Schalldämpfer", AttachmentSlot.Mündung, "Schalldämpfer", "Leiser, dumpfer Schuss ohne Mündungsfeuer.", a => { a.suppressed = true; a.aimTime = 1.1f; });
            Add("Mündung frei", AttachmentSlot.Mündung, "Frei", "Kurz und handlich.", a => a.aimTime = 0.95f);
            Add("Kompensator", AttachmentSlot.Mündung, "Kompensator", "Drückt die Mündung beim Schuss nach unten.", a => a.recoil = 0.7f);

            Add("Griff frei", AttachmentSlot.Griff, "Frei", "Hand direkt am Handschutz.");
            Add("Senkrechter Griff", AttachmentSlot.Griff, "Senkrechter Griff", "Deutlich weniger Rückstoß.", a => a.recoil = 0.72f);
            Add("Winkelgriff", AttachmentSlot.Griff, "Winkelgriff", "Schneller im Anschlag, etwas ruhiger.", a => { a.aimTime = 0.8f; a.recoil = 0.92f; });

            Add("Magazin 30", AttachmentSlot.Magazin, "30 Schuss", "Ausgewogen.");
            Add("Magazin 45", AttachmentSlot.Magazin, "45 Schuss", "Mehr Reserve, dauert länger beim Wechseln.", a => { a.magazineSize = 45; a.reloadTime = 1.25f; });
            Add("Pistolenmagazin 15", AttachmentSlot.Magazin, "15 Schuss", "Schließt bündig ab.");
            Add("Pistolenmagazin 21", AttachmentSlot.Magazin, "21 Schuss", "Verlängert, dauert etwas länger beim Wechseln.", a => { a.magazineSize = 21; a.reloadTime = 1.15f; });

            Add("Seite frei", AttachmentSlot.Seite, "Frei", "Nichts montiert.");
            Add("Lampe", AttachmentSlot.Seite, "Lampe", "Leuchtet dunkle Ecken aus. L schaltet.");
            Add("Laser", AttachmentSlot.Seite, "Laser", "Zeigt den Treffpunkt, viel genauer aus der Hüfte. L schaltet.", a => a.hipSpread = 0.35f);
        }

        static AttachmentData[] Attachments(params string[] names) => System.Array.ConvertAll(names, n => attachments[n]);

        static void FillRifle(WeaponData data)
        {
            data.attachments = Attachments("Holovisier", "Rotpunkt", "Zielfernrohr", "Kimme und Korn", "Mündungsbremse", "Schalldämpfer", "Mündung frei",
                "Griff frei", "Senkrechter Griff", "Winkelgriff", "Magazin 30", "Magazin 45", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("rifle_shot");
            data.shotTail = SoundBuilder.Clips("rifle_tail");
            data.shotSuppressed = SoundBuilder.Clips("rifle_quiet");
            data.casing = SoundBuilder.Clips("casing_rifle");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("rifle_mag_out");
            data.magIn = SoundBuilder.Clip("rifle_mag_in");
            data.boltBack = SoundBuilder.Clip("rifle_bolt_back");
            data.boltForward = SoundBuilder.Clip("rifle_bolt_forward");
        }

        static void FillPistol(WeaponData data)
        {
            data.displayName = "Pistole";
            data.automatic = false;
            data.roundsPerMinute = 450f;
            data.magazineSize = 15;
            data.damage = 40f;
            data.range = 80f;
            data.hipSpread = 0.6f;
            data.maxLayers = 2;
            data.holeRadius = 0.026f;
            data.recoilFactor = 0.85f;
            data.aimTimeFactor = 0.8f;
            data.casingScale = 0.6f;
            data.reloadTime = 1.05f;
            data.chargeTime = 0.22f;
            data.attachments = Attachments("Kimme und Korn", "Rotpunkt", "Mündung frei", "Schalldämpfer", "Kompensator", "Pistolenmagazin 15", "Pistolenmagazin 21", "Seite frei", "Lampe", "Laser");
            data.shot = SoundBuilder.Clips("pistol_shot");
            data.shotTail = SoundBuilder.Clips("pistol_tail");
            data.shotSuppressed = SoundBuilder.Clips("pistol_quiet");
            data.casing = SoundBuilder.Clips("casing_pistol");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("pistol_mag_out");
            data.magIn = SoundBuilder.Clip("pistol_mag_in");
            data.boltBack = SoundBuilder.Clip("pistol_slide_back");
            data.boltForward = SoundBuilder.Clip("pistol_slide_forward");
        }

        static void FillShotgun(WeaponData data)
        {
            data.displayName = "Türschrotflinte";
            data.automatic = false;
            data.roundsPerMinute = 105f;
            data.magazineSize = 5;
            data.damage = 19f;
            data.range = 40f;
            data.hipSpread = 0.3f;
            data.aimSpread = 0.05f;
            data.pellets = 9;
            data.pelletSpread = 2.2f;
            data.breachRange = 3.5f;
            data.maxLayers = 1;
            data.holeRadius = 0.034f;
            data.recoilFactor = 2.3f;
            data.impactFactor = 1.3f;
            data.casingScale = 1.7f;
            data.reloadTime = 1.35f;
            data.chargeTime = 0.6f;
            data.shot = SoundBuilder.Clips("shotgun_shot");
            data.shotTail = SoundBuilder.Clips("shotgun_tail");
            data.shotSuppressed = SoundBuilder.Clips("shotgun_shot");
            data.casing = SoundBuilder.Clips("casing_shell");
            data.dryFire = SoundBuilder.Clip("rifle_dry");
            data.magOut = SoundBuilder.Clip("rifle_mag_out");
            data.magIn = SoundBuilder.Clip("rifle_mag_in");
            data.boltBack = SoundBuilder.Clip("pump_back");
            data.boltForward = SoundBuilder.Clip("pump_forward");
            data.plasticCasing = true;
        }

        // --- Spieler -----------------------------------------------------------------

        static PlayerController BuildPlayer()
        {
            CreateAttachments();
            var rifleData = Asset<WeaponData>("Sturmgewehr", FillRifle);
            var pistolData = Asset<WeaponData>("Pistole", FillPistol);
            var shotgunData = Asset<WeaponData>("Türschrotflinte", FillShotgun);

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

            var arsenal = root.AddComponent<Arsenal>();
            var motion = root.AddComponent<HandMotion>();
            motion.motor = motor;
            motion.look = look;

            Weapon Gun(Weapon weapon)
            {
                weapon.eye = eye.transform;
                weapon.look = look;
                weapon.motor = motor;
                weapon.view.motor = motor;
                weapon.view.motion = motion;
                return weapon;
            }
            arsenal.hands = motion;
            arsenal.primary = Gun(BuildRifle(eye.transform, rifleData, motion));
            arsenal.secondary = Gun(BuildPistol(eye.transform, pistolData, motion, out var supportHand));
            arsenal.shotgun = Gun(BuildShotgun(eye.transform, shotgunData));
            arsenal.ram = BuildRam(eye.transform, motion);
            arsenal.shield = BuildShield(eye.transform, motion, arsenal.secondary, supportHand);
            arsenal.grenades = BuildGrenadeHand(eye.transform, motion);

            look.body = root.transform;
            look.cam = camera;
            look.motor = motor;
            look.arsenal = arsenal;
            motor.arsenal = arsenal;
            player.motor = motor;
            player.look = look;
            player.arsenal = arsenal;

            var health = root.AddComponent<PlayerHealth>();
            health.arsenal = arsenal;
            health.eye = eye.transform;
            player.health = health;
            var reach = root.AddComponent<Interaction>();
            reach.eye = eye.transform;
            reach.arsenal = arsenal;
            reach.motor = motor;
            reach.leg = BuildLeg(eye.transform);
            player.interaction = reach;

            IconBuilder.Build(arsenal);
            foreach (var visual in eye.GetComponentsInChildren<Renderer>(true)) visual.shadowCastingMode = ShadowCastingMode.Off;
            MeshMerger.Merge(root, "Spieler");
            SetLayer(root, Layers.Player);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, $"{Prefabs}/Spieler.prefab", InteractionMode.AutomatedAction);
            return player;
        }

        /// <summary>Stiefel und Schienbein für den Tritt. Die Sohle zeigt nach vorn.</summary>
        static Transform BuildLeg(Transform eye)
        {
            var leg = Empty(eye, "Bein");
            Block(leg, "Hosenbein", new Vector3(0.15f, 0.16f, 0.6f), new Vector3(0f, -0.02f, -0.24f), sleeve, 0.03f);
            Block(leg, "Knieschoner", new Vector3(0.13f, 0.05f, 0.15f), new Vector3(0f, 0.075f, -0.42f), black, 0.02f);
            Block(leg, "Schaft", new Vector3(0.135f, 0.15f, 0.2f), new Vector3(0f, -0.02f, 0.1f), leather, 0.025f);
            Block(leg, "Fuß", new Vector3(0.115f, 0.27f, 0.09f), new Vector3(0f, 0.05f, 0.21f), leather, 0.025f);
            Block(leg, "Sohle", new Vector3(0.125f, 0.29f, 0.03f), new Vector3(0f, 0.05f, 0.265f), black, 0.01f);
            for (int i = 0; i < 4; i++) Block(leg, "Schnürung", new Vector3(0.07f, 0.012f, 0.012f), new Vector3(0f, 0.06f, 0.05f + i * 0.035f), cream, 0.003f);
            return leg;
        }

        // --- Bausteine für Waffen -------------------------------------------------

        static GameObject Block(Transform parent, string name, Vector3 size, Vector3 position, Material material, float chamfer = 0.006f, Vector3 euler = default) =>
            Part(parent, name, MeshFactory.Box(size, chamfer), material, position, euler);

        static GameObject Pipe(Transform parent, string name, float radius, float length, Vector3 position, Material material, float front = -1f) =>
            Part(parent, name, MeshFactory.Cylinder(8, radius, front < 0f ? radius : front, length), material, position, new Vector3(90f, 0f, 0f));

        static GameObject Shape(Transform parent, string name, Vector2[] outline, float width, Material material) =>
            Part(parent, name, MeshFactory.Profile(name, outline, width, 0.003f), material, Vector3.zero);

        static void Pin(Transform parent, float z, float y, float radius = 0.0035f, float width = 0.043f) =>
            Part(parent, "Stift", MeshFactory.Cylinder(8, radius, radius, width), gunLight, new Vector3(0f, y, z), new Vector3(0f, 0f, 90f));

        /// <summary>Leere Waffe: Ursprung ist oben am Griff, der Lauf zeigt nach +Z.</summary>
        static Weapon NewWeapon(Transform eye, WeaponData data)
        {
            var root = Empty(eye, data.displayName);
            var weapon = root.gameObject.AddComponent<Weapon>();
            weapon.data = data;
            weapon.label = data.displayName;
            weapon.hint = data.automatic ? "Dauerfeuer" : "Einzelschuss";
            weapon.view = root.gameObject.AddComponent<WeaponView>();
            weapon.view.weapon = weapon;
            return weapon;
        }

        static void AddMuzzle(Weapon weapon, Vector3 position, float size)
        {
            var muzzle = Empty(weapon.transform, "Mündung", position);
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
            flash.localPosition *= size;
            foreach (Transform piece in flash) piece.localScale = Vector3.one * size;

            weapon.muzzle = muzzle;
            weapon.view.flash = flash.gameObject;
            weapon.view.flashLight = light;
        }

        static WeaponView.Fitting Fit(string name, Transform part) => new WeaponView.Fitting { data = attachments[name], part = part == null ? null : part.gameObject };

        static WeaponView.Fitting FitSight(string name, Transform part, Transform sight, Transform reticle, float radius, float distance)
        {
            var fitting = Fit(name, part);
            fitting.sight = sight;
            fitting.reticle = reticle;
            fitting.sightRadius = radius;
            fitting.aimDistance = distance;
            return fitting;
        }

        enum ReticleStyle { Holo, Punkt, Kreuz }

        /// <summary>Für 1 m Abstand gebaut. Ohne Überstrahlung, damit es scharf bleibt.</summary>
        static Transform Reticle(Transform parent, ReticleStyle style)
        {
            var red = Palette.Glow("Absehen", Palette.Hex("FF1E12"), 1f);
            var reticle = Empty(parent, "Absehen");
            float dot = style == ReticleStyle.Punkt ? 0.0034f : style == ReticleStyle.Kreuz ? 0.0013f : 0.0023f;
            Part(reticle, "Punkt", MeshFactory.Cylinder(14, dot, dot, 0.0002f), red, Vector3.zero, new Vector3(90f, 0f, 0f));
            if (style == ReticleStyle.Punkt) return reticle;
            if (style == ReticleStyle.Holo) Part(reticle, "Ring", MeshFactory.Ring(40, 0.022f, 0.0198f, 0.0002f), red, Vector3.zero);
            var tickSize = style == ReticleStyle.Holo ? new Vector3(0.002f, 0.006f, 0.0002f) : new Vector3(0.0009f, 0.03f, 0.0002f);
            for (int i = 0; i < 4; i++)
            {
                var spoke = Quaternion.Euler(0f, 0f, i * 90f);
                var tick = Part(reticle, "Strich", MeshFactory.Box(tickSize, 0.00001f), style == ReticleStyle.Holo ? red : black, spoke * Vector3.up * (style == ReticleStyle.Holo ? 0.0245f : 0.021f));
                tick.transform.localRotation = spoke;
            }
            return reticle;
        }

        static WeaponView.Fitting FitLamp(Transform root, Vector3 position, float size, float reach)
        {
            var lamp = Empty(root, "Lampe", position);
            Pipe(lamp, "Lampengehäuse", 0.0125f * size, 0.08f * size, Vector3.zero, gun);
            Pipe(lamp, "Lampenkopf", 0.0125f * size, 0.022f * size, new Vector3(0f, 0f, 0.05f * size), gun, 0.0165f * size);
            Pipe(lamp, "Lampenglas", 0.013f * size, 0.003f * size, new Vector3(0f, 0f, 0.061f * size), Palette.Glow("Lampenglas", Palette.Cream, 1.6f));
            Block(lamp, "Lampenhalter", new Vector3(0.018f, 0.014f, 0.03f) * size, new Vector3(0.0125f * size, -0.002f, -0.007f), gunLight, 0.004f * size);
            var beam = Empty(lamp, "Lichtkegel", new Vector3(0f, 0f, reach)).gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.spotAngle = 48f;
            beam.innerSpotAngle = 18f;
            beam.range = 22f;
            beam.intensity = 55f;
            beam.color = Palette.Hex("FFF1D8");
            beam.shadows = LightShadows.None;
            var fitting = Fit("Lampe", lamp);
            fitting.lamp = beam;
            return fitting;
        }

        static WeaponView.Fitting FitLaser(Weapon weapon, HandMotion motion, Vector3 position, float size)
        {
            var laser = Empty(weapon.transform, "Laser", position);
            Block(laser, "Lasergehäuse", new Vector3(0.024f, 0.022f, 0.062f) * size, Vector3.zero, black, 0.004f * size);
            Block(laser, "Laserhalter", new Vector3(0.012f, 0.012f, 0.03f) * size, new Vector3(0.015f * size, 0f, 0f), gunLight, 0.003f * size);
            Pipe(laser, "Laseröffnung", 0.005f * size, 0.004f * size, new Vector3(0f, 0f, 0.032f * size), coral);
            var red = Palette.Glow("Laserpunkt", Palette.Hex("FF2A1A"), 2.2f);
            var sight = laser.gameObject.AddComponent<LaserSight>();
            sight.weapon = weapon;
            sight.motion = motion;
            sight.dot = Empty(laser, "Laserpunkt");
            Part(sight.dot, "Punkt", MeshFactory.Cylinder(12, 0.012f, 0.012f, 0.002f), red, Vector3.zero, new Vector3(90f, 0f, 0f));
            sight.beam = Empty(laser, "Laserstrahl");
            Part(sight.beam, "Strahl", MeshFactory.Box(new Vector3(0.002f, 0.002f, 1f), 0.0004f), Palette.Glass("Laserstrahl", Palette.Hex("FF3A28"), 0.22f), Vector3.zero);
            return Fit("Laser", laser);
        }

        static Transform RightHand(Transform root, Vector3 position)
        {
            // Einzelne Finger um einen Griff
            var right = Empty(root, "Rechte Hand", position);
            Block(right, "Handrücken", new Vector3(0.05f, 0.082f, 0.046f), new Vector3(0.006f, -0.004f, -0.026f), glove, 0.014f, new Vector3(18f, 0f, 0f));
            Block(right, "Knöchelschutz", new Vector3(0.012f, 0.066f, 0.03f), new Vector3(0.031f, -0.004f, -0.006f), black, 0.005f, new Vector3(18f, 0f, 0f));
            for (int i = 0; i < 3; i++)
            {
                float y = -0.004f - i * 0.0215f, z = 0.018f - i * 0.0075f;
                Block(right, "Finger", new Vector3(0.02f, 0.019f, 0.044f), new Vector3(0.0235f, y, z - 0.012f), glove, 0.006f, new Vector3(6f, -14f, 0f));
                Block(right, "Fingerspitze", new Vector3(0.042f, 0.018f, 0.019f), new Vector3(0.002f, y, z + 0.008f), glove, 0.006f);
            }
            Block(right, "Zeigefinger", new Vector3(0.015f, 0.017f, 0.05f), new Vector3(0.0265f, 0.026f, 0.034f), glove, 0.005f, new Vector3(0f, -4f, 0f));
            Block(right, "Zeigefinger vorn", new Vector3(0.013f, 0.015f, 0.036f), new Vector3(0.0235f, 0.027f, 0.074f), glove, 0.005f, new Vector3(0f, -10f, 0f));
            Block(right, "Daumen", new Vector3(0.016f, 0.02f, 0.052f), new Vector3(-0.0235f, 0.028f, 0.004f), glove, 0.006f, new Vector3(8f, 6f, 0f));
            Forearm(right, new Vector3(0.014f, -0.026f, -0.045f), new Vector3(0.13f, -0.2f, -0.32f), false);
            return right;
        }

        /// <summary>Linke Hand von unten um Handschutz oder Vorderschaft.</summary>
        static Transform LeftHand(Transform root, Vector3 position)
        {
            var left = Empty(root, "Linke Hand", position);
            Block(left, "Handfläche", new Vector3(0.066f, 0.024f, 0.094f), new Vector3(0f, -0.004f, 0f), glove, 0.01f);
            Block(left, "Handrücken", new Vector3(0.056f, 0.012f, 0.07f), new Vector3(0f, -0.019f, -0.002f), black, 0.005f);
            for (int i = 0; i < 4; i++)
            {
                float z = -0.034f + i * 0.0228f;
                Block(left, "Finger", new Vector3(0.017f, 0.042f, 0.0205f), new Vector3(0.037f, 0.018f, z), glove, 0.006f, new Vector3(0f, 0f, 6f));
                Block(left, "Fingerspitze", new Vector3(0.016f, 0.026f, 0.019f), new Vector3(0.0335f, 0.047f, z), glove, 0.006f, new Vector3(0f, 0f, 26f));
            }
            Block(left, "Daumen", new Vector3(0.019f, 0.044f, 0.026f), new Vector3(-0.0365f, 0.016f, 0.004f), glove, 0.007f, new Vector3(0f, 0f, -6f));
            Block(left, "Daumenspitze", new Vector3(0.017f, 0.02f, 0.04f), new Vector3(-0.036f, 0.04f, 0.018f), glove, 0.006f, new Vector3(0f, 0f, -14f));
            Forearm(left, new Vector3(-0.008f, -0.022f, -0.04f), new Vector3(-0.21f, -0.25f, -0.32f), true);
            return left;
        }

        // --- Sturmgewehr --------------------------------------------------------------

        static Weapon BuildRifle(Transform eye, WeaponData data, HandMotion motion)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0f, 0.1f), distance = 1.72f };

            // Gehäuse
            Shape(root, "Gehäuse unten", new[] { new Vector2(-0.092f, 0.022f), new Vector2(-0.092f, -0.006f), new Vector2(-0.03f, -0.026f), new Vector2(0.05f, -0.024f), new Vector2(0.05f, 0.022f) }, 0.036f, gunTan);
            Shape(root, "Magazinschacht", new[] { new Vector2(0.046f, 0.022f), new Vector2(0.043f, -0.056f), new Vector2(0.121f, -0.047f), new Vector2(0.124f, 0.022f) }, 0.039f, gunTan);
            Block(root, "Schachtrand", new Vector3(0.043f, 0.009f, 0.086f), new Vector3(0f, -0.051f, 0.082f), gun, 0.003f, new Vector3(-6.5f, 0f, 0f));
            Shape(root, "Gehäuse oben", new[] { new Vector2(-0.102f, 0.022f), new Vector2(-0.102f, 0.058f), new Vector2(-0.088f, 0.071f), new Vector2(0.15f, 0.071f), new Vector2(0.157f, 0.062f), new Vector2(0.157f, 0.022f) }, 0.041f, gun);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.026f, 0.074f), new Vector3(0.0195f, 0.05f, 0.036f), black, 0.001f);
            Block(root, "Auswurfklappe", new Vector3(0.003f, 0.018f, 0.07f), new Vector3(0.0235f, 0.031f, 0.036f), gun, 0.001f, new Vector3(0f, 0f, 28f));
            Block(root, "Hülsenabweiser", new Vector3(0.012f, 0.024f, 0.014f), new Vector3(0.023f, 0.052f, -0.012f), gun, 0.004f, new Vector3(0f, -24f, 0f));
            Part(root, "Schließhilfe", MeshFactory.Cylinder(8, 0.008f, 0.008f, 0.024f), gunLight, new Vector3(0.024f, 0.047f, -0.05f), new Vector3(90f, 28f, 0f));
            Block(root, "Ladegriff", new Vector3(0.056f, 0.009f, 0.018f), new Vector3(0f, 0.066f, -0.104f), gun, 0.003f);
            Block(root, "Ladegriff Lasche", new Vector3(0.012f, 0.013f, 0.022f), new Vector3(-0.03f, 0.066f, -0.1f), gunLight, 0.003f);
            Block(root, "Sicherung", new Vector3(0.005f, 0.008f, 0.026f), new Vector3(-0.021f, 0.004f, -0.05f), gunLight, 0.002f, new Vector3(24f, 0f, 0f));
            Block(root, "Verschlussfang", new Vector3(0.005f, 0.026f, 0.012f), new Vector3(-0.0215f, 0.004f, 0.038f), gunLight, 0.002f);
            Block(root, "Magazinhalter", new Vector3(0.006f, 0.012f, 0.014f), new Vector3(0.021f, -0.008f, 0.036f), gunLight, 0.002f);
            Pin(root, -0.078f, 0.012f);
            Pin(root, -0.012f, -0.004f, 0.0028f);
            Pin(root, 0.108f, 0.012f);
            Pin(root, -0.03f, 0.008f, 0.0028f);

            // Handschutz mit Schlitzen, Schiene mit Zähnen
            Pipe(root, "Handschutz", 0.032f, 0.274f, new Vector3(0f, 0.044f, 0.306f), gunTan);
            Pipe(root, "Handschutzring", 0.034f, 0.014f, new Vector3(0f, 0.044f, 0.166f), gun);
            Pipe(root, "Handschutzende", 0.034f, 0.01f, new Vector3(0f, 0.044f, 0.446f), gun);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.196f + i * 0.043f;
                foreach (int side in new[] { -1, 1 })
                {
                    Block(root, "Schlitz", new Vector3(0.004f, 0.011f, 0.028f), new Vector3(side * 0.0288f, 0.044f, z), black, 0.0015f);
                    Block(root, "Schlitz unten", new Vector3(0.004f, 0.01f, 0.028f), new Vector3(side * 0.0208f, 0.0232f, z), black, 0.0015f, new Vector3(0f, 0f, side * 45f));
                }
            }
            Block(root, "Schiene", new Vector3(0.016f, 0.008f, 0.54f), new Vector3(0f, 0.076f, 0.175f), gun, 0.002f);
            for (int i = 0; i < 27; i++) Block(root, "Schienenzahn", new Vector3(0.021f, 0.0055f, 0.0115f), new Vector3(0f, 0.0815f, -0.085f + i * 0.02f), gun, 0.0015f);

            // Lauf und Mündungsbremse
            Pipe(root, "Lauf", 0.0088f, 0.17f, new Vector3(0f, 0.044f, 0.52f), gunLight);
            Pipe(root, "Laufabsatz", 0.0115f, 0.035f, new Vector3(0f, 0.044f, 0.468f), gun);
            var brake = Empty(root, "Mündungsbremse");
            Part(brake, "Mündungsbremse", MeshFactory.Ring(10, 0.0165f, 0.0075f, 0.068f), gun, new Vector3(0f, 0.044f, 0.622f));
            for (int i = 0; i < 3; i++)
                foreach (int side in new[] { -1, 1 })
                    Block(brake, "Bremsschlitz", new Vector3(0.004f, 0.013f, 0.008f), new Vector3(side * 0.0152f, 0.044f, 0.604f + i * 0.017f), black, 0.001f);
            Pipe(brake, "Bremsring", 0.0175f, 0.008f, new Vector3(0f, 0.044f, 0.586f), gunLight);

            // Schaft und Griff
            Pipe(root, "Schaftrohr", 0.0145f, 0.16f, new Vector3(0f, 0.041f, -0.18f), gun);
            Pipe(root, "Schaftmutter", 0.0195f, 0.014f, new Vector3(0f, 0.041f, -0.11f), gunLight);
            for (int i = 0; i < 4; i++) Block(root, "Raste", new Vector3(0.006f, 0.004f, 0.01f), new Vector3(0f, 0.025f, -0.135f - i * 0.018f), black, 0.001f);
            Shape(root, "Schaft", new[] { new Vector2(-0.2f, 0.062f), new Vector2(-0.2f, 0.012f), new Vector2(-0.3f, -0.062f), new Vector2(-0.33f, -0.062f), new Vector2(-0.33f, 0.062f) }, 0.036f, gunTan);
            Block(root, "Wangenauflage", new Vector3(0.042f, 0.014f, 0.115f), new Vector3(0f, 0.062f, -0.265f), gun, 0.006f);
            Block(root, "Schaftkappe", new Vector3(0.039f, 0.132f, 0.016f), new Vector3(0f, 0f, -0.336f), black, 0.006f);
            for (int i = 0; i < 5; i++) Block(root, "Kappenrille", new Vector3(0.04f, 0.007f, 0.008f), new Vector3(0f, -0.045f + i * 0.023f, -0.345f), gun, 0.002f);
            Shape(root, "Griff", new[] { new Vector2(-0.016f, -0.018f), new Vector2(-0.066f, -0.012f), new Vector2(-0.1f, -0.108f), new Vector2(-0.056f, -0.12f) }, 0.031f, gun);
            Block(root, "Abzugbügel unten", new Vector3(0.012f, 0.005f, 0.062f), new Vector3(0f, -0.046f, 0.012f), gun, 0.002f);
            Block(root, "Abzugbügel vorn", new Vector3(0.012f, 0.024f, 0.005f), new Vector3(0f, -0.036f, 0.042f), gun, 0.002f);
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, 0.004f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));

            var bolt = Empty(root, "Verschluss", new Vector3(0.0205f, 0.05f, 0.036f));
            Block(bolt, "Verschlussfläche", new Vector3(0.004f, 0.02f, 0.066f), Vector3.zero, gunLight, 0.001f);
            for (int i = 0; i < 4; i++) Block(bolt, "Rille", new Vector3(0.0045f, 0.016f, 0.002f), new Vector3(0.0003f, 0f, -0.024f + i * 0.007f), gun, 0.0005f);
            Block(bolt, "Ladehebel", new Vector3(0.022f, 0.009f, 0.011f), new Vector3(0.012f, 0.004f, 0.026f), gunLight, 0.003f);

            // Gebogenes Magazin mit Rippen und sichtbarer Patrone, kurz oder lang
            var magazine = Empty(root, "Magazin", new Vector3(0f, -0.045f, 0.082f));
            var round = Part(magazine, "Patrone", MeshFactory.Cylinder(8, 0.0055f, 0.0055f, 0.038f), brass, new Vector3(0f, 0.019f, 0f), new Vector3(83f, 0f, 0f));
            Part(round.transform, "Geschoss", MeshFactory.Cylinder(8, 0.0045f, 0.001f, 0.017f), leather, new Vector3(0f, 0.027f, 0f));
            Transform Curved(string name, int segments, float curve)
            {
                var mag = Empty(magazine, name);
                Vector3 place = default, tilt = default;
                for (int i = 0; i < segments; i++)
                {
                    tilt = new Vector3(-7f - i * 5f * curve, 0f, 0f);
                    place = new Vector3(0f, -0.012f - i * 0.041f, 0.004f + i * i * 0.0036f * curve + i * 0.004f);
                    Block(mag, "Segment", new Vector3(0.0255f, 0.05f, 0.061f), place, gun, 0.004f, tilt);
                    if (i == 0) continue;
                    foreach (int side in new[] { -1, 1 }) Block(mag, "Rippe", new Vector3(0.003f, 0.036f, 0.01f), place + Vector3.right * (side * 0.0135f), black, 0.001f, tilt);
                }
                Block(mag, "Magazinboden", new Vector3(0.032f, 0.014f, 0.07f), place + new Vector3(0f, -0.029f, 0.006f), gunTan, 0.004f, tilt);
                return mag;
            }

            // Visiere, alle auf derselben Höhe
            var axis = new Vector3(0f, 0.126f, 0.04f);
            // Holovisier: Gehäuse mit Haube, getöntem Glas und Absehen aus Ring und Punkt
            var sight = Empty(root, "Visier", new Vector3(0f, 0.126f, 0.04f));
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
                Block(housing, "Klappkorn", new Vector3(0.018f, 0.009f, 0.034f), new Vector3(0f, 0.088f, 0.415f) - axis, gun, 0.003f);
                Block(housing, "Klappkimme", new Vector3(0.02f, 0.009f, 0.03f), new Vector3(0f, 0.088f, -0.07f) - axis, gun, 0.003f);
            }

            var irons = Empty(root, "Kimme und Korn");
            var rear = Empty(irons, "Kimmenachse", new Vector3(0f, axis.y, -0.07f));
            Part(irons, "Kimmenring", MeshFactory.Ring(14, 0.0095f, 0.0068f, 0.004f), gun, rear.localPosition);
            Block(irons, "Kimmenfuß", new Vector3(0.012f, 0.032f, 0.008f), new Vector3(0f, 0.102f, -0.07f), gun, 0.002f);
            Block(irons, "Kornfuß", new Vector3(0.018f, 0.018f, 0.012f), new Vector3(0f, 0.095f, 0.415f), gun, 0.002f);
            Block(irons, "Korn", new Vector3(0.0028f, 0.0235f, 0.003f), new Vector3(0f, axis.y - 0.01175f, 0.415f), black, 0.0004f);
            Block(irons, "Kornpunkt", new Vector3(0.0022f, 0.003f, 0.001f), new Vector3(0f, axis.y - 0.0022f, 0.413f), amber, 0.0002f);
            foreach (int side in new[] { -1, 1 }) Block(irons, "Kornschutz", new Vector3(0.0025f, 0.03f, 0.008f), new Vector3(side * 0.0115f, axis.y - 0.011f, 0.415f), gun, 0.0008f, new Vector3(0f, 0f, side * -8f));

            // Mündung, Griffe
            var suppressor = Empty(root, "Schalldämpfer", new Vector3(0f, 0.044f, 0f));
            Pipe(suppressor, "Dämpfer", 0.0195f, 0.17f, new Vector3(0f, 0f, 0.655f), black);
            foreach (float z in new[] { 0.578f, 0.615f, 0.652f, 0.689f, 0.733f }) Pipe(suppressor, "Dämpferring", 0.0208f, 0.007f, new Vector3(0f, 0f, z), gun);

            var vertical = Empty(root, "Senkrechter Griff", new Vector3(0f, 0f, 0.375f));
            Block(vertical, "Fuß", new Vector3(0.026f, 0.012f, 0.044f), new Vector3(0f, 0.01f, 0f), gun, 0.003f);
            Part(vertical, "Säule", MeshFactory.Cylinder(8, 0.0155f, 0.0125f, 0.076f), gun, new Vector3(0f, -0.032f, 0f));
            for (int i = 0; i < 3; i++) Part(vertical, "Rille", MeshFactory.Cylinder(8, 0.0158f, 0.0158f, 0.004f), black, new Vector3(0f, -0.022f - i * 0.016f, 0f));

            var angled = Empty(root, "Winkelgriff");
            Shape(angled, "Keil", new[] { new Vector2(0.352f, 0.014f), new Vector2(0.37f, -0.034f), new Vector2(0.384f, -0.036f), new Vector2(0.436f, 0.014f) }, 0.024f, gun);

            var right = RightHand(root, new Vector3(0f, -0.05f, -0.062f));
            var left = LeftHand(root, new Vector3(-0.002f, 0.004f, 0.3f));
            weapon.hands = new[] { right.gameObject, left.gameObject };

            AddMuzzle(weapon, new Vector3(0f, 0.044f, 0.66f), 1f);
            var quiet = Fit("Schalldämpfer", suppressor);
            quiet.muzzle = Empty(suppressor, "Dämpfermündung", new Vector3(0f, 0f, 0.745f));

            view.sight = sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.leftHand = left;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.036f, 0.055f, 0.036f));
            view.fittings = new[]
            {
                FitSight("Holovisier", sight, sight, Reticle(sight, ReticleStyle.Holo), 0.021f, 0.29f),
                FitSight("Rotpunkt", dot, dot, Reticle(dot, ReticleStyle.Punkt), 0.0202f, 0.25f),
                FitSight("Zielfernrohr", scope, scope, Reticle(scope, ReticleStyle.Kreuz), 0.028f, 0.2f),
                FitSight("Kimme und Korn", irons, rear, null, 0f, 0.21f),
                Fit("Mündungsbremse", brake), quiet, Fit("Mündung frei", null),
                Fit("Griff frei", null), Fit("Senkrechter Griff", vertical), Fit("Winkelgriff", angled),
                Fit("Magazin 30", Curved("Magazin 30", 4, 1f)), Fit("Magazin 45", Curved("Magazin 45", 6, 0.62f)),
                Fit("Seite frei", null),
                FitLamp(root, new Vector3(-0.049f, 0.05f, 0.385f), 1f, 0.38f),
                FitLaser(weapon, motion, new Vector3(-0.049f, 0.05f, 0.385f), 1f)
            };
            return weapon;
        }

        // --- Pistole --------------------------------------------------------------------

        static Weapon BuildPistol(Transform eye, WeaponData data, HandMotion motion, out GameObject supportHand)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, -0.015f, 0.08f), distance = 0.58f };
            view.hipPosition = new Vector3(0.12f, -0.145f, 0.42f);
            view.sprintOffset = new Vector3(-0.03f, -0.05f, -0.06f);
            view.boltTravel = 0.034f;

            // Griffstück
            Shape(root, "Pistolenrahmen", new[] { new Vector2(-0.058f, 0.014f), new Vector2(-0.058f, 0.004f), new Vector2(-0.02f, -0.012f), new Vector2(0.128f, -0.004f), new Vector2(0.13f, 0.014f) }, 0.025f, gunTan);
            Shape(root, "Pistolengriff", new[] { new Vector2(-0.008f, -0.006f), new Vector2(-0.056f, 0.004f), new Vector2(-0.078f, -0.098f), new Vector2(-0.03f, -0.106f) }, 0.027f, gunTan);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++) Block(root, "Griffrille", new Vector3(0.002f, 0.007f, 0.034f), new Vector3(side * 0.0138f, -0.03f - i * 0.013f, -0.037f - i * 0.0028f), gun, 0.0006f, new Vector3(-12f, 0f, 0f));
                Block(root, "Schiene unten", new Vector3(0.0015f, 0.004f, 0.04f), new Vector3(side * 0.0128f, 0.003f, 0.1f), gun, 0.0005f);
            }
            Block(root, "Abzugbügel unten", new Vector3(0.01f, 0.004f, 0.05f), new Vector3(0f, -0.038f, 0.02f), gunTan, 0.0015f);
            Block(root, "Abzugbügel vorn", new Vector3(0.01f, 0.034f, 0.004f), new Vector3(0f, -0.022f, 0.046f), gunTan, 0.0015f, new Vector3(-10f, 0f, 0f));
            Block(root, "Abzug", new Vector3(0.005f, 0.02f, 0.005f), new Vector3(0f, -0.02f, 0.012f), gunLight, 0.0015f, new Vector3(-14f, 0f, 0f));
            Block(root, "Schlittenfang", new Vector3(0.003f, 0.006f, 0.026f), new Vector3(-0.0135f, 0.009f, 0.018f), gunLight, 0.001f);
            Block(root, "Magazinknopf", new Vector3(0.004f, 0.007f, 0.007f), new Vector3(-0.0135f, -0.014f, -0.006f), gunLight, 0.0015f);
            Pin(root, 0.04f, 0.005f, 0.002f, 0.0265f);
            Pin(root, -0.03f, 0.003f, 0.002f, 0.0265f);
            Pipe(root, "Pistolenlauf", 0.0066f, 0.17f, new Vector3(0f, 0.031f, 0.054f), gunLight);
            Pipe(root, "Laufbohrung", 0.004f, 0.002f, new Vector3(0f, 0.031f, 0.1395f), black);

            // Schlitten läuft beim Schuss zurück
            var slide = Empty(root, "Schlitten", new Vector3(0f, 0.03f, 0.036f));
            Block(slide, "Schlittenkörper", new Vector3(0.0262f, 0.03f, 0.194f), Vector3.zero, gun, 0.0045f);
            Block(slide, "Schlittenfenster", new Vector3(0.004f, 0.015f, 0.036f), new Vector3(0.0118f, 0.006f, 0.014f), gunLight, 0.001f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++) Block(slide, "Griffrille", new Vector3(0.0015f, 0.021f, 0.0028f), new Vector3(side * 0.0131f, 0f, -0.086f + i * 0.0065f), black, 0.0005f, new Vector3(10f, 0f, 0f));
                for (int i = 0; i < 3; i++) Block(slide, "Griffrille", new Vector3(0.0015f, 0.021f, 0.0028f), new Vector3(side * 0.0131f, 0f, 0.07f + i * 0.0065f), black, 0.0005f, new Vector3(10f, 0f, 0f));
            }
            Block(slide, "Pistolenkorn", new Vector3(0.0032f, 0.009f, 0.007f), new Vector3(0f, 0.0185f, 0.088f), black, 0.0006f);
            Part(slide, "Kornpunkt", MeshFactory.Cylinder(10, 0.0012f, 0.0012f, 0.0008f), Palette.Glow("Kornpunkt", Palette.Amber, 1.2f), new Vector3(0f, 0.0205f, 0.0842f), new Vector3(90f, 0f, 0f));

            var notch = Empty(slide, "Kimme");
            foreach (int side in new[] { -1, 1 })
            {
                Block(notch, "Kimmenbacke", new Vector3(0.0058f, 0.009f, 0.007f), new Vector3(side * 0.0056f, 0.0185f, -0.088f), black, 0.0006f);
                Part(notch, "Kimmenpunkt", MeshFactory.Cylinder(10, 0.001f, 0.001f, 0.0008f), cream, new Vector3(side * 0.0055f, 0.0195f, -0.0918f), new Vector3(90f, 0f, 0f));
            }
            var iron = Empty(root, "Kimmenachse", new Vector3(0f, 0.0528f, -0.052f));

            var optic = Empty(slide, "Kleiner Rotpunkt", new Vector3(0f, 0.031f, -0.06f));
            Block(optic, "Platte", new Vector3(0.025f, 0.006f, 0.04f), new Vector3(0f, -0.0145f, 0f), black, 0.0015f);
            Part(optic, "Rahmen", MeshFactory.Frame(0.0285f, 0.0255f, 0.004f, 0.0016f, 0.008f), black, new Vector3(0f, 0f, 0.012f));
            Part(optic, "Scheibe", MeshFactory.Box(new Vector3(0.0252f, 0.0222f, 0.0004f), 0.0001f), Palette.Glass("Visierglas", Palette.Hex("6FC7C0"), 0.07f), new Vector3(0f, 0f, 0.012f));
            var opticAxis = Empty(root, "Rotpunktachse", new Vector3(0f, 0.062f, -0.012f));

            // Magazin steckt im Griff
            var magazine = Empty(root, "Magazin", new Vector3(0f, -0.05f, -0.045f));
            magazine.localEulerAngles = new Vector3(12f, 0f, 0f);
            Block(magazine, "Hülle", new Vector3(0.019f, 0.1f, 0.031f), new Vector3(0f, 0f, 0f), gunLight, 0.003f);
            var flush = Empty(magazine, "Kurzer Boden");
            Block(flush, "Boden", new Vector3(0.027f, 0.009f, 0.046f), new Vector3(0f, -0.056f, 0.002f), black, 0.003f);
            var extended = Empty(magazine, "Langer Boden");
            Block(extended, "Verlängerung", new Vector3(0.025f, 0.032f, 0.041f), new Vector3(0f, -0.067f, 0.002f), gun, 0.003f);
            Block(extended, "Boden", new Vector3(0.028f, 0.009f, 0.047f), new Vector3(0f, -0.086f, 0.002f), black, 0.003f);

            // Mündungsteile
            var suppressor = Empty(root, "Schalldämpfer", new Vector3(0f, 0.031f, 0f));
            Pipe(suppressor, "Dämpfer", 0.0165f, 0.13f, new Vector3(0f, 0f, 0.215f), black);
            foreach (float z in new[] { 0.154f, 0.185f, 0.274f }) Pipe(suppressor, "Dämpferring", 0.0176f, 0.006f, new Vector3(0f, 0f, z), gun);
            var compensator = Empty(root, "Kompensator", new Vector3(0f, 0.026f, 0.153f));
            Block(compensator, "Kompensatorblock", new Vector3(0.0262f, 0.037f, 0.032f), Vector3.zero, gunLight, 0.004f);
            foreach (float z in new[] { -0.006f, 0.006f }) Block(compensator, "Kompensatorschlitz", new Vector3(0.014f, 0.003f, 0.006f), new Vector3(0f, 0.0178f, z), black, 0.001f);
            Pipe(compensator, "Kompensatorbohrung", 0.006f, 0.002f, new Vector3(0f, 0.005f, 0.016f), black);

            var right = RightHand(root, new Vector3(0f, -0.045f, -0.03f));
            var left = Empty(root, "Linke Hand", new Vector3(-0.014f, -0.058f, -0.004f));
            Block(left, "Handrücken", new Vector3(0.03f, 0.082f, 0.056f), new Vector3(-0.018f, 0f, -0.018f), glove, 0.012f, new Vector3(16f, 12f, 0f));
            Block(left, "Knöchelschutz", new Vector3(0.012f, 0.062f, 0.034f), new Vector3(-0.034f, 0.002f, -0.006f), black, 0.005f, new Vector3(16f, 12f, 0f));
            for (int i = 0; i < 4; i++)
                Block(left, "Finger", new Vector3(0.05f, 0.0185f, 0.022f), new Vector3(0.012f, 0.03f - i * 0.0205f, 0.028f - i * 0.0055f), glove, 0.006f, new Vector3(0f, 10f, 0f));
            Block(left, "Daumen", new Vector3(0.017f, 0.019f, 0.066f), new Vector3(-0.006f, 0.056f, 0.012f), glove, 0.006f, new Vector3(-4f, 4f, 0f));
            Forearm(left, new Vector3(-0.022f, -0.026f, -0.045f), new Vector3(-0.2f, -0.2f, -0.33f), true);
            supportHand = left.gameObject;
            weapon.hands = new[] { right.gameObject, supportHand };

            AddMuzzle(weapon, new Vector3(0f, 0.031f, 0.145f), 0.75f);
            var quiet = Fit("Schalldämpfer", suppressor);
            quiet.muzzle = Empty(suppressor, "Dämpfermündung", new Vector3(0f, 0f, 0.285f));

            view.sight = iron;
            view.magazine = magazine;
            view.bolt = slide;
            view.leftHand = left;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.022f, 0.04f, 0.05f));
            view.fittings = new[]
            {
                FitSight("Kimme und Korn", notch, iron, null, 0f, 0.4f),
                FitSight("Rotpunkt", optic, opticAxis, Reticle(root, ReticleStyle.Punkt), 0.0112f, 0.38f),
                Fit("Mündung frei", null), quiet, Fit("Kompensator", compensator),
                Fit("Pistolenmagazin 15", flush), Fit("Pistolenmagazin 21", extended),
                Fit("Seite frei", null),
                FitLamp(root, new Vector3(0f, -0.017f, 0.092f), 0.8f, 0.21f),
                FitLaser(weapon, motion, new Vector3(0f, -0.016f, 0.092f), 0.8f)
            };
            return weapon;
        }

        // --- Türschrotflinte ---------------------------------------------------------------

        static Weapon BuildShotgun(Transform eye, WeaponData data)
        {
            var weapon = NewWeapon(eye, data);
            var view = weapon.view;
            var root = weapon.transform;
            weapon.inspect = new InspectPose { center = new Vector3(0f, 0f, 0.04f), distance = 1.42f };
            view.aimDistance = 0.27f;
            view.hipPosition = new Vector3(0.14f, -0.165f, 0.33f);

            Shape(root, "Flintengehäuse", new[] { new Vector2(-0.09f, 0.056f), new Vector2(-0.09f, 0f), new Vector2(-0.04f, -0.022f), new Vector2(0.14f, -0.022f), new Vector2(0.15f, 0.066f), new Vector2(-0.066f, 0.066f) }, 0.04f, gun);
            Block(root, "Auswurffenster", new Vector3(0.004f, 0.024f, 0.076f), new Vector3(0.019f, 0.044f, 0.05f), black, 0.001f);
            Block(root, "Magazinschacht", new Vector3(0.044f, 0.03f, 0.084f), new Vector3(0f, -0.034f, 0.088f), gun, 0.004f);
            Pin(root, -0.05f, 0.012f);
            Pin(root, 0.02f, -0.008f);
            Block(root, "Sicherung", new Vector3(0.044f, 0.008f, 0.008f), new Vector3(0f, -0.006f, -0.016f), coral, 0.002f);
            for (int i = 0; i < 4; i++) Block(root, "Patronenschlaufe", new Vector3(0.012f, 0.052f, 0.019f), new Vector3(-0.026f, 0.028f, -0.046f + i * 0.025f), leather, 0.003f);
            for (int i = 0; i < 4; i++)
            {
                Part(root, "Schrotpatrone", MeshFactory.Cylinder(8, 0.0088f, 0.0088f, 0.05f), coral, new Vector3(-0.033f, 0.034f, -0.046f + i * 0.025f));
                Part(root, "Patronenboden", MeshFactory.Cylinder(8, 0.0094f, 0.0094f, 0.012f), brass, new Vector3(-0.033f, 0.003f, -0.046f + i * 0.025f));
            }

            // Kurzer Lauf mit Zackenkrone, die auf dem Schloss aufsetzt
            Pipe(root, "Flintenlauf", 0.0135f, 0.3f, new Vector3(0f, 0.045f, 0.3f), gunLight);
            Pipe(root, "Röhrenmagazin", 0.0125f, 0.24f, new Vector3(0f, 0.012f, 0.27f), gun);
            Pipe(root, "Röhrenkappe", 0.015f, 0.016f, new Vector3(0f, 0.012f, 0.396f), gunLight);
            Block(root, "Laufschelle", new Vector3(0.02f, 0.06f, 0.014f), new Vector3(0f, 0.029f, 0.375f), gun, 0.004f);
            Part(root, "Türkrone", MeshFactory.Ring(12, 0.0205f, 0.0125f, 0.05f), gun, new Vector3(0f, 0.045f, 0.468f));
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, i * 60f);
                Block(root, "Zacke", new Vector3(0.009f, 0.007f, 0.018f), new Vector3(0f, 0.045f, 0.499f) + turn * Vector3.up * 0.0168f, gun, 0.002f, new Vector3(0f, 0f, i * 60f));
                Block(root, "Kronenschlitz", new Vector3(0.006f, 0.002f, 0.024f), new Vector3(0f, 0.045f, 0.466f) + turn * Vector3.up * 0.0202f, black, 0.0005f, new Vector3(0f, 0f, i * 60f));
            }

            var pump = Empty(root, "Vorderschaft", new Vector3(0f, 0.014f, 0.275f));
            Part(pump, "Schaftholz", MeshFactory.Box(new Vector3(0.042f, 0.042f, 0.12f), 0.011f), darkWood, Vector3.zero);
            for (int i = 0; i < 6; i++) Block(pump, "Rille", new Vector3(0.0435f, 0.03f, 0.005f), new Vector3(0f, -0.003f, -0.045f + i * 0.018f), black, 0.0015f);

            Shape(root, "Flintengriff", new[] { new Vector2(-0.03f, -0.016f), new Vector2(-0.08f, -0.008f), new Vector2(-0.114f, -0.106f), new Vector2(-0.07f, -0.118f) }, 0.032f, darkWood);
            Block(root, "Abzugbügel unten", new Vector3(0.012f, 0.005f, 0.066f), new Vector3(0f, -0.048f, 0.002f), gun, 0.002f);
            Block(root, "Abzugbügel vorn", new Vector3(0.012f, 0.028f, 0.005f), new Vector3(0f, -0.036f, 0.034f), gun, 0.002f);
            Block(root, "Abzug", new Vector3(0.006f, 0.022f, 0.006f), new Vector3(0f, -0.032f, -0.006f), gunLight, 0.002f, new Vector3(-16f, 0f, 0f));
            Shape(root, "Flintenschaft", new[] { new Vector2(-0.085f, 0.052f), new Vector2(-0.085f, 0.008f), new Vector2(-0.25f, -0.06f), new Vector2(-0.29f, -0.06f), new Vector2(-0.29f, 0.044f) }, 0.036f, darkWood);
            Block(root, "Schaftkappe", new Vector3(0.038f, 0.108f, 0.016f), new Vector3(0f, -0.008f, -0.296f), black, 0.006f);

            // Lochkimme und Messingkorn
            var sight = Empty(root, "Visier", new Vector3(0f, 0.093f, -0.03f));
            Part(sight, "Kimmenring", MeshFactory.Ring(14, 0.0115f, 0.008f, 0.005f), gun, Vector3.zero);
            Block(sight, "Kimmenfuß", new Vector3(0.016f, 0.02f, 0.012f), new Vector3(0f, -0.019f, 0f), gun, 0.002f);
            Block(root, "Kornsockel", new Vector3(0.008f, 0.032f, 0.02f), new Vector3(0f, 0.074f, 0.42f), gun, 0.002f);
            Part(root, "Messingkorn", MeshFactory.Ball(0.003f), Palette.Glow("Kornpunkt", Palette.Amber, 1.2f), new Vector3(0f, 0.0918f, 0.411f));

            var bolt = Empty(root, "Verschluss", new Vector3(0.0205f, 0.044f, 0.05f));
            Block(bolt, "Verschlussfläche", new Vector3(0.0035f, 0.019f, 0.07f), Vector3.zero, gunLight, 0.001f);

            var magazine = Empty(root, "Magazin", new Vector3(0f, -0.05f, 0.088f));
            Block(magazine, "Kasten", new Vector3(0.034f, 0.11f, 0.068f), new Vector3(0f, -0.04f, 0f), gun, 0.006f);
            for (int i = 0; i < 3; i++)
                foreach (int side in new[] { -1, 1 }) Block(magazine, "Sicke", new Vector3(0.002f, 0.008f, 0.05f), new Vector3(side * 0.0172f, -0.02f - i * 0.022f, 0f), black, 0.0008f);
            Block(magazine, "Boden", new Vector3(0.04f, 0.012f, 0.076f), new Vector3(0f, -0.098f, 0f), coral, 0.004f);

            var right = RightHand(root, new Vector3(0f, -0.048f, -0.074f));
            var left = LeftHand(root, new Vector3(-0.002f, -0.022f, 0.275f));
            weapon.hands = new[] { right.gameObject, left.gameObject };
            AddMuzzle(weapon, new Vector3(0f, 0.045f, 0.515f), 1.45f);

            view.sight = sight;
            view.magazine = magazine;
            view.bolt = bolt;
            view.pump = pump;
            view.leftHand = left;
            view.ejector = Empty(root, "Auswurf", new Vector3(0.036f, 0.05f, 0.05f));
            return weapon;
        }

        // --- Ramme, Schild, Granaten -------------------------------------------------------

        static Ram BuildRam(Transform eye, HandMotion motion)
        {
            var root = Empty(eye, "Ramme");
            var ram = root.gameObject.AddComponent<Ram>();
            ram.label = "Ramme";
            ram.hint = "Klick stößt zu";
            ram.eye = eye;
            ram.motion = motion;
            ram.inspect = new InspectPose { center = new Vector3(0f, 0.02f, 0.01f), distance = 0.82f, turn = -14f };

            Part(root, "Rohr", MeshFactory.Cylinder(12, 0.056f, 0.056f, 0.5f), gun, Vector3.zero, new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { -0.21f, -0.02f, 0.17f }) Part(root, "Schelle", MeshFactory.Cylinder(12, 0.061f, 0.061f, 0.026f), black, new Vector3(0f, 0f, z), new Vector3(90f, 0f, 0f));
            Part(root, "Warnring", MeshFactory.Cylinder(12, 0.0585f, 0.0585f, 0.045f), amber, new Vector3(0f, 0f, 0.115f), new Vector3(90f, 0f, 0f));
            Part(root, "Kopfplatte", MeshFactory.Cylinder(12, 0.085f, 0.085f, 0.03f), gunLight, new Vector3(0f, 0f, 0.268f), new Vector3(90f, 0f, 0f));
            Part(root, "Kopfrand", MeshFactory.Cylinder(12, 0.06f, 0.085f, 0.03f), gun, new Vector3(0f, 0f, 0.238f), new Vector3(90f, 0f, 0f));
            Part(root, "Endkappe", MeshFactory.Cylinder(12, 0.048f, 0.056f, 0.02f), black, new Vector3(0f, 0f, -0.26f), new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { -0.12f, 0.06f })
            {
                foreach (int end in new[] { -1, 1 }) Block(root, "Griffstütze", new Vector3(0.018f, 0.06f, 0.016f), new Vector3(0f, 0.078f, z + end * 0.052f), gunLight, 0.004f);
                Pipe(root, "Griffstange", 0.0125f, 0.12f, new Vector3(0f, 0.108f, z), black);
            }

            GameObject Grip(string name, float z, bool isLeft)
            {
                var hand = Empty(root, name, new Vector3(0f, 0.108f, z));
                float outer = isLeft ? -1f : 1f;
                Block(hand, "Handrücken", new Vector3(0.05f, 0.028f, 0.088f), new Vector3(outer * 0.012f, 0.02f, 0f), glove, 0.011f, new Vector3(0f, 0f, outer * -20f));
                Block(hand, "Knöchelschutz", new Vector3(0.036f, 0.01f, 0.07f), new Vector3(outer * 0.02f, 0.033f, 0f), black, 0.004f, new Vector3(0f, 0f, outer * -20f));
                for (int i = 0; i < 4; i++)
                {
                    Block(hand, "Finger", new Vector3(0.02f, 0.04f, 0.0195f), new Vector3(outer * -0.021f, 0.004f, -0.033f + i * 0.022f), glove, 0.006f);
                    Block(hand, "Fingerspitze", new Vector3(0.028f, 0.017f, 0.0185f), new Vector3(outer * -0.008f, -0.019f, -0.033f + i * 0.022f), glove, 0.005f);
                }
                Forearm(hand, new Vector3(outer * 0.03f, 0.012f, -0.035f), isLeft ? new Vector3(-0.3f, -0.16f, -0.26f) : new Vector3(0.2f, -0.06f, -0.34f), isLeft);
                return hand.gameObject;
            }
            ram.hands = new[] { Grip("Rechte Hand", -0.12f, false), Grip("Linke Hand", 0.06f, true) };
            return ram;
        }

        static Shield BuildShield(Transform eye, HandMotion motion, Weapon pistol, GameObject supportHand)
        {
            var root = Empty(eye, "Schild");
            var shield = root.gameObject.AddComponent<Shield>();
            shield.label = "Schild und Pistole";
            shield.hint = "F stößt zu";
            shield.pistol = pistol;
            shield.pistolLeftHand = supportHand;
            shield.eye = eye;
            shield.motion = motion;
            shield.inspect = new InspectPose { center = Vector3.zero, distance = 1.55f, turn = -62f };

            // Drei Bahnen, die äußeren leicht angewinkelt, oben ein Panzerglasfenster
            for (int i = -1; i <= 1; i++)
            {
                float width = i == 0 ? 0.22f : 0.12f;
                var strip = Empty(root, "Bahn", new Vector3(i * 0.162f, 0f, i == 0 ? 0f : -0.017f));
                strip.localEulerAngles = new Vector3(0f, i * 17f, 0f);
                Block(strip, "Platte unten", new Vector3(width, 0.44f, 0.018f), new Vector3(0f, -0.18f, 0f), navy, 0.005f);
                Block(strip, "Platte oben", new Vector3(width, 0.08f, 0.018f), new Vector3(0f, 0.36f, 0f), navy, 0.005f);
                Block(strip, "Kante unten", new Vector3(width + 0.004f, 0.022f, 0.026f), new Vector3(0f, -0.4f, 0f), black, 0.006f);
                Block(strip, "Kante oben", new Vector3(width + 0.004f, 0.022f, 0.026f), new Vector3(0f, 0.4f, 0f), black, 0.006f);
                if (i == 0) continue;
                Block(strip, "Seitenteil", new Vector3(width, 0.28f, 0.018f), new Vector3(0f, 0.18f, 0f), navy, 0.005f);
                Block(strip, "Kante außen", new Vector3(0.02f, 0.8f, 0.026f), new Vector3(i * 0.06f, 0f, 0f), black, 0.006f);
            }
            Part(root, "Panzerglas", MeshFactory.Box(new Vector3(0.216f, 0.276f, 0.012f), 0.002f), Palette.Glass("Panzerglas", Palette.Hex("9FD8D0"), 0.1f), new Vector3(0f, 0.18f, 0f));
            Part(root, "Fensterrahmen", MeshFactory.Frame(0.236f, 0.296f, 0.02f, 0.014f, 0.03f), black, new Vector3(0f, 0.18f, 0f));
            Block(root, "Streifen", new Vector3(0.21f, 0.045f, 0.004f), new Vector3(0f, -0.06f, 0.01f), amber, 0.001f);
            foreach (int x in new[] { -1, 1 })
                foreach (float y in new[] { -0.36f, -0.12f, 0.0f, 0.37f })
                    Pipe(root, "Schraube", 0.007f, 0.008f, new Vector3(x * 0.09f, y, 0.011f), gunLight);
            foreach (int x in new[] { -1, 1 }) Block(root, "Griffstütze", new Vector3(0.018f, 0.022f, 0.06f), new Vector3(x * 0.065f, -0.09f, -0.036f), gunLight, 0.004f);
            Part(root, "Griffstange", MeshFactory.Cylinder(8, 0.0125f, 0.0125f, 0.15f), black, new Vector3(0f, -0.09f, -0.066f), new Vector3(0f, 0f, 90f));
            Block(root, "Armpolster", new Vector3(0.09f, 0.16f, 0.02f), new Vector3(0f, -0.24f, -0.02f), leather, 0.007f);

            var hand = Empty(root, "Linke Hand", new Vector3(0f, -0.09f, -0.066f));
            Block(hand, "Handrücken", new Vector3(0.088f, 0.046f, 0.028f), new Vector3(0f, -0.006f, -0.02f), glove, 0.011f);
            Block(hand, "Knöchelschutz", new Vector3(0.07f, 0.032f, 0.01f), new Vector3(0f, 0.004f, -0.034f), black, 0.004f);
            for (int i = 0; i < 4; i++) Block(hand, "Finger", new Vector3(0.0195f, 0.022f, 0.044f), new Vector3(-0.033f + i * 0.022f, 0.02f, 0.002f), glove, 0.006f);
            Forearm(hand, new Vector3(0f, -0.032f, -0.024f), new Vector3(-0.07f, -0.28f, -0.2f), true);
            shield.hands = new[] { hand.gameObject };
            return shield;
        }

        static GameObject GrenadeModel(GrenadeKind kind)
        {
            var root = new GameObject(kind == GrenadeKind.Splitter ? "Splittergranate" : "Blendgranate");
            var model = root.transform;
            if (kind == GrenadeKind.Splitter)
            {
                var olive = Palette.Lit("Granate", Palette.Hex("56653F"), 0.25f);
                Part(model, "Körper", MeshFactory.Ball(0.033f), olive, Vector3.zero);
                foreach (float y in new[] { -0.012f, 0.004f }) Part(model, "Naht", MeshFactory.Cylinder(10, 0.0322f, 0.0322f, 0.003f), black, Vector3.up * y);
                Part(model, "Markierung", MeshFactory.Cylinder(10, 0.026f, 0.023f, 0.006f), amber, Vector3.up * 0.021f);
            }
            else
            {
                Part(model, "Körper", MeshFactory.Cylinder(10, 0.024f, 0.024f, 0.085f), gunLight, Vector3.down * 0.012f);
                foreach (float y in new[] { -0.056f, 0.03f }) Part(model, "Rand", MeshFactory.Cylinder(10, 0.0275f, 0.0275f, 0.011f), black, Vector3.up * y);
                Part(model, "Band", MeshFactory.Cylinder(10, 0.0246f, 0.0246f, 0.014f), cream, Vector3.down * 0.03f);
                for (int i = 0; i < 10; i++)
                {
                    var turn = Quaternion.Euler(0f, i * 36f, 0f);
                    Part(model, "Loch", MeshFactory.Cylinder(8, 0.0045f, 0.0045f, 0.003f), black, turn * Vector3.forward * 0.0228f + Vector3.up * (i % 2 == 0 ? 0.012f : -0.006f), new Vector3(90f, i * 36f, 0f));
                }
            }
            Part(model, "Zünder", MeshFactory.Cylinder(8, 0.011f, 0.009f, 0.026f), gunLight, Vector3.up * 0.043f);
            Block(model, "Bügel", new Vector3(0.011f, 0.004f, 0.026f), new Vector3(0f, 0.057f, 0.009f), gunTan, 0.0015f);
            Block(model, "Bügel lang", new Vector3(0.011f, 0.06f, 0.004f), new Vector3(0f, 0.028f, 0.03f), gunTan, 0.0015f, new Vector3(-10f, 0f, 0f));
            Part(model, "Ring", MeshFactory.Ring(12, 0.0115f, 0.009f, 0.002f), brass, new Vector3(-0.02f, 0.046f, 0f), new Vector3(0f, 20f, 0f));
            return root;
        }

        static Grenade BuildGrenadePrefab(GrenadeKind kind)
        {
            var root = GrenadeModel(kind);
            var bounce = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Data + "/Granate.physicMaterial");
            if (bounce == null)
            {
                bounce = new PhysicsMaterial { bounciness = 0.32f, dynamicFriction = 0.6f, staticFriction = 0.6f };
                AssetDatabase.CreateAsset(bounce, Data + "/Granate.physicMaterial");
            }
            var shape = root.AddComponent<SphereCollider>();
            shape.radius = 0.034f;
            shape.sharedMaterial = bounce;
            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            body.angularDamping = 2.5f;
            body.linearDamping = 0.12f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grenade = root.AddComponent<Grenade>();
            grenade.kind = kind;
            grenade.body = body;
            if (kind == GrenadeKind.Blend)
            {
                grenade.fuse = 1.6f;
                grenade.radius = 8f;
            }
            MeshMerger.Merge(root, root.name);
            SetLayer(root, Layers.Debris);
            return SavePrefab(root).GetComponent<Grenade>();
        }

        static GrenadeHand BuildGrenadeHand(Transform eye, HandMotion motion)
        {
            var root = Empty(eye, "Granatenhand");
            var hand = root.gameObject.AddComponent<GrenadeHand>();
            hand.label = "Granaten";
            hand.eye = eye;
            hand.motion = motion;
            hand.inspect = new InspectPose { center = Vector3.zero, distance = 0.36f, turn = -20f };
            hand.fragPrefab = BuildGrenadePrefab(GrenadeKind.Splitter);
            hand.flashPrefab = BuildGrenadePrefab(GrenadeKind.Blend);
            hand.fragModel = GrenadeModel(GrenadeKind.Splitter);
            hand.flashModel = GrenadeModel(GrenadeKind.Blend);
            foreach (var model in new[] { hand.fragModel, hand.flashModel }) model.transform.SetParent(root, false);

            var palm = Empty(root, "Rechte Hand");
            Block(palm, "Handfläche", new Vector3(0.026f, 0.076f, 0.07f), new Vector3(0.042f, -0.004f, -0.012f), glove, 0.01f, new Vector3(0f, 14f, 0f));
            Block(palm, "Knöchelschutz", new Vector3(0.01f, 0.058f, 0.044f), new Vector3(0.056f, 0f, -0.006f), black, 0.004f, new Vector3(0f, 14f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float y = 0.027f - i * 0.0205f;
                Block(palm, "Finger", new Vector3(0.04f, 0.0185f, 0.019f), new Vector3(0.026f, y, 0.036f), glove, 0.006f, new Vector3(0f, 28f, 0f));
                Block(palm, "Fingerspitze", new Vector3(0.03f, 0.0175f, 0.018f), new Vector3(-0.003f, y, 0.04f), glove, 0.006f, new Vector3(0f, -16f, 0f));
            }
            Block(palm, "Daumen", new Vector3(0.046f, 0.02f, 0.02f), new Vector3(0.012f, 0.018f, -0.038f), glove, 0.007f, new Vector3(0f, -18f, 14f));
            Forearm(palm, new Vector3(0.042f, -0.034f, -0.04f), new Vector3(0.15f, -0.26f, -0.28f), false);
            hand.hands = new[] { palm.gameObject };
            return hand;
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
    }
}
