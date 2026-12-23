using UnityEngine;
using UnityEngine.Rendering;

namespace CalmBreach.EditorTools
{
    /// <summary>Hubschrauber mit offener Tür, Seil und Handschuhen für den Einsatzbeginn.</summary>
    public static partial class RangeBuilder
    {
        static Insertion BuildInsertion(string mission, Bounds inside)
        {
            var root = Empty(null, "Anflug");
            var insertion = root.gameObject.AddComponent<Insertion>();
            insertion.target = new Vector3(inside.center.x, 2f, inside.min.z + 2f);
            insertion.heli = BuildHeli(root, insertion);

            // Ein Meter Seil nach unten, wird im Spiel gestreckt
            insertion.rope = Empty(root, "Seil");
            Part(insertion.rope, "Seil", MeshFactory.Cylinder(8, 0.019f, 0.019f, 1f), black, new Vector3(0f, -0.5f, 0f));
            insertion.grip = Empty(root, "Hände am Seil");
            RopeHand(insertion.grip, 1f, 0.05f);
            RopeHand(insertion.grip, -1f, -0.16f);
            insertion.dust = BuildDust(root);
            MeshMerger.Merge(root.gameObject, mission + " Heli");
            foreach (var visual in insertion.rope.GetComponentsInChildren<MeshRenderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var visual in insertion.grip.GetComponentsInChildren<MeshRenderer>()) visual.shadowCastingMode = ShadowCastingMode.Off;
            return insertion;
        }

        /// <summary>Faust um das Seil, der Unterarm kommt von unten hinten. side 1 = rechts.</summary>
        static void RopeHand(Transform grip, float side, float y)
        {
            var hand = Empty(grip, side > 0f ? "Rechte Hand" : "Linke Hand", new Vector3(0f, y, 0f));
            Block(hand, "Handrücken", new Vector3(0.03f, 0.092f, 0.08f), new Vector3(side * 0.036f, 0f, -0.012f), glove, 0.012f);
            Block(hand, "Knöchelschutz", new Vector3(0.012f, 0.074f, 0.034f), new Vector3(side * 0.054f, 0f, 0.012f), black, 0.005f);
            for (int i = 0; i < 4; i++)
            {
                float at = 0.034f - i * 0.0225f;
                Block(hand, "Finger", new Vector3(0.058f, 0.02f, 0.024f), new Vector3(side * 0.008f, at, 0.034f), glove, 0.006f);
                Block(hand, "Fingerspitze", new Vector3(0.022f, 0.019f, 0.04f), new Vector3(side * -0.029f, at, 0.012f), glove, 0.006f);
            }
            Block(hand, "Daumen", new Vector3(0.05f, 0.022f, 0.024f), new Vector3(side * 0.004f, 0.05f, -0.022f), glove, 0.007f, new Vector3(0f, 0f, side * 12f));
            Forearm(hand, new Vector3(side * 0.045f, -0.02f, -0.045f), new Vector3(side * 0.18f, -0.235f, -0.275f), side < 0f);
        }

        /// <summary>Nase entlang +Z, Kabinenboden auf Höhe 0.</summary>
        static Transform BuildHeli(Transform parent, Insertion insertion)
        {
            var heli = Empty(parent, "Heli");
            var paint = Palette.Lit("Heli Lack", Palette.Hex("4C5A5E"), 0.3f);
            var belly = Palette.Lit("Heli Bauch", Palette.Hex("3B464B"), 0.25f);
            var pane = Palette.Lit("Heli Scheibe", Palette.Hex("1F2D38"), 0.8f);
            void Hull(string name, float width, Material material, params Vector2[] outline) => Part(heli, name, MeshFactory.Profile("Heli " + name, outline, width, 0.05f), material, Vector3.zero);
            GameObject Panel(string name, Vector3 size, Vector3 at, Material material, float chamfer = 0.03f, Vector3 euler = default) => Part(heli, name, MeshFactory.Box(size, chamfer), material, at, euler);

            // Kabine: links offen, rechts geschlossen
            Panel("Boden", new Vector3(2.3f, 0.14f, 3.6f), new Vector3(0f, -0.07f, 0f), belly);
            Panel("Bodenbelag", new Vector3(2.1f, 0.02f, 3.3f), new Vector3(0f, 0.008f, 0f), black, 0.005f);
            Panel("Dach", new Vector3(2.3f, 0.2f, 3.7f), new Vector3(0f, 1.85f, 0f), paint, 0.06f);
            Panel("Himmel", new Vector3(2.1f, 0.03f, 3.4f), new Vector3(0f, 1.74f, 0f), sand, 0.005f);
            Panel("Rückwand", new Vector3(2.26f, 1.8f, 0.1f), new Vector3(0f, 0.87f, -1.76f), paint);
            Panel("Trennwand", new Vector3(2.2f, 1.1f, 0.06f), new Vector3(0f, 0.55f, 1.72f), belly);
            Panel("Seitenwand", new Vector3(0.08f, 1.8f, 3.5f), new Vector3(1.11f, 0.87f, 0f), paint);
            Panel("Seitenfenster", new Vector3(0.1f, 0.62f, 1.5f), new Vector3(1.11f, 1.15f, 0f), pane);
            foreach (float z in new[] { -1.68f, 1.68f }) Panel("Türpfosten", new Vector3(0.12f, 1.8f, 0.16f), new Vector3(-1.09f, 0.87f, z), paint);
            Panel("Schiebetür", new Vector3(0.05f, 1.62f, 1.35f), new Vector3(-1.2f, 0.88f, -2.35f), paint);
            Panel("Türfenster", new Vector3(0.06f, 0.55f, 0.85f), new Vector3(-1.205f, 1.18f, -2.35f), pane);
            Panel("Türschiene", new Vector3(0.05f, 0.05f, 3.6f), new Vector3(-1.17f, 1.76f, -1.2f), black, 0.01f);
            // Sitzbank und Gurte
            Panel("Bank", new Vector3(0.5f, 0.07f, 2.6f), new Vector3(0.75f, 0.45f, 0f), olive);
            Panel("Banklehne", new Vector3(0.07f, 0.7f, 2.6f), new Vector3(1.02f, 0.85f, 0f), olive);
            for (int i = -1; i <= 1; i++) Panel("Gurt", new Vector3(0.02f, 0.66f, 0.05f), new Vector3(0.975f, 0.86f, i * 0.8f), black, 0.005f);
            Panel("Kiste", new Vector3(0.55f, 0.4f, 0.8f), new Vector3(0.2f, 0.21f, -1.25f), navy);

            // Cockpit
            Hull("Nase", 2.24f, paint, new Vector2(1.7f, 1f), new Vector2(1.7f, -0.12f), new Vector2(3.2f, -0.1f), new Vector2(3.85f, 0.18f), new Vector2(3.85f, 0.55f), new Vector2(3.3f, 0.95f));
            Hull("Kanzel", 2.12f, pane, new Vector2(1.7f, 1.86f), new Vector2(1.7f, 0.94f), new Vector2(3.28f, 0.92f), new Vector2(2.45f, 1.8f));
            foreach (int side in new[] { -1, 0, 1 }) Panel("Holm", new Vector3(0.07f, 0.06f, 1.24f), new Vector3(side * 1.02f, 1.37f, 2.88f), paint, 0.015f, new Vector3(46.5f, 0f, 0f));
            Panel("Cockpitpfosten", new Vector3(2.16f, 0.95f, 0.09f), new Vector3(0f, 1.38f, 2.3f), paint, 0.02f);
            Panel("Sensor", new Vector3(0.3f, 0.26f, 0.3f), new Vector3(0f, -0.2f, 3.25f), black, 0.08f);

            // Triebwerke, Ausleger, Leitwerk
            Hull("Triebwerk", 1.5f, belly, new Vector2(-2.3f, 2.3f), new Vector2(-2.5f, 1.9f), new Vector2(1.7f, 1.9f), new Vector2(1.2f, 2.35f), new Vector2(0.4f, 2.5f), new Vector2(-1.4f, 2.5f));
            foreach (int side in new[] { -1, 1 })
            {
                Part(heli, "Einlass", MeshFactory.Ring(12, 0.22f, 0.15f, 0.12f), black, new Vector3(side * 0.45f, 2.15f, 1.5f));
                Part(heli, "Auspuff", MeshFactory.Cylinder(10, 0.16f, 0.19f, 0.5f), black, new Vector3(side * 0.62f, 2.2f, -2.3f), new Vector3(-90f, side * 14f, 0f));
            }
            Hull("Heck", 1.5f, paint, new Vector2(-3.4f, 1.8f), new Vector2(-3.4f, 0.42f), new Vector2(-1.75f, -0.05f), new Vector2(-1.75f, 1.92f));
            Hull("Ausleger", 0.62f, paint, new Vector2(-8.2f, 1.6f), new Vector2(-8.2f, 1.2f), new Vector2(-3.3f, 0.62f), new Vector2(-3.3f, 1.74f));
            Hull("Seitenflosse", 0.13f, belly, new Vector2(-9f, 3f), new Vector2(-8.3f, 1.2f), new Vector2(-7.4f, 1.4f), new Vector2(-8.4f, 3f));
            Panel("Höhenflosse", new Vector3(2.7f, 0.07f, 0.62f), new Vector3(0f, 1.45f, -7.5f), belly, 0.02f);
            Panel("Streifen", new Vector3(0.66f, 0.42f, 0.35f), new Vector3(0f, 1.32f, -6.3f), amber, 0.02f);

            // Kufen
            foreach (int side in new[] { -1, 1 })
            {
                Part(heli, "Kufe", MeshFactory.Cylinder(8, 0.05f, 0.05f, 3.9f), black, new Vector3(side * 1.02f, -0.78f, 0.2f), new Vector3(90f, 0f, 0f));
                Part(heli, "Kufenspitze", MeshFactory.Cylinder(8, 0.05f, 0.04f, 0.4f), black, new Vector3(side * 1.02f, -0.7f, 2.27f), new Vector3(58f, 0f, 0f));
                foreach (float z in new[] { -1f, 1.2f }) Part(heli, "Strebe", MeshFactory.Cylinder(8, 0.045f, 0.045f, 0.74f), black, new Vector3(side * 0.9f, -0.43f, z), new Vector3(0f, 0f, side * 18f));
            }
            // Ausleger für das Seil über der Tür
            Panel("Seilarm", new Vector3(1.1f, 0.09f, 0.1f), new Vector3(-1.5f, 1.76f, 0f), black, 0.015f);
            Panel("Seilrolle", new Vector3(0.12f, 0.16f, 0.14f), new Vector3(-1.97f, 1.72f, 0f), amber, 0.03f);

            // Haupt- und Heckrotor: Blätter plus ein Hauch von Scheibe
            Part(heli, "Mast", MeshFactory.Cylinder(8, 0.13f, 0.1f, 0.5f), black, new Vector3(0f, 2.65f, 0f));
            var blur = Palette.Glass("Rotorscheibe", Palette.Hex("8C9498"), 0.09f);
            insertion.rotor = Empty(heli, "Rotor", new Vector3(0f, 2.9f, 0f));
            Part(insertion.rotor, "Nabe", MeshFactory.Cylinder(8, 0.26f, 0.2f, 0.16f), black, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                var arm = Empty(insertion.rotor, "Blatthalter");
                arm.localEulerAngles = new Vector3(0f, i * 90f, 0f);
                Part(arm, "Blatt", MeshFactory.Box(new Vector3(0.3f, 0.035f, 5f), 0.012f), black, new Vector3(0f, 0f, 2.75f), new Vector3(0f, 0f, 5f));
                Part(arm, "Blattspitze", MeshFactory.Box(new Vector3(0.31f, 0.037f, 0.35f), 0.012f), amber, new Vector3(0f, 0f, 5.05f), new Vector3(0f, 0f, 5f));
            }
            Part(insertion.rotor, "Scheibe", MeshFactory.Cylinder(28, 5.3f, 5.3f, 0.01f), blur, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            insertion.tailRotor = Empty(heli, "Heckrotor", new Vector3(0.2f, 2.35f, -8.45f));
            Part(insertion.tailRotor, "Nabe", MeshFactory.Cylinder(8, 0.09f, 0.09f, 0.22f), black, Vector3.zero, new Vector3(0f, 0f, 90f));
            foreach (float turn in new[] { 0f, 90f }) Part(insertion.tailRotor, "Blatt", MeshFactory.Box(new Vector3(0.025f, 2f, 0.16f), 0.008f), black, new Vector3(0.09f, 0f, 0f), new Vector3(turn, 0f, 0f));

            // Ruhige Dauerlichter statt Blinken
            Part(heli, "Positionslicht", MeshFactory.Ball(0.07f), Palette.Glow("Positionslicht warm", Palette.Lamp, 2f), new Vector3(0f, 1.35f, -8.25f));
            Part(heli, "Positionslicht", MeshFactory.Ball(0.06f), Palette.Glow("Positionslicht grün", Palette.Hex("63E08C"), 1.6f), new Vector3(1.18f, 0.2f, 1.6f));
            var lamp = Empty(heli, "Kabinenlicht", new Vector3(0.1f, 1.55f, 0f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = Palette.Hex("FFD29A");
            lamp.intensity = 1.6f;
            lamp.range = 3.2f;
            lamp.shadows = LightShadows.None;
            return heli;
        }

        /// <summary>Der Rotorwind treibt Staub und Halme flach nach außen.</summary>
        static ParticleSystem BuildDust(Transform parent)
        {
            var system = Empty(parent, "Rotorwind", new Vector3(0f, 0.15f, 0f)).gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Hex("C9B98F"), Palette.Hex("7F9A5A"));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var emission = system.emission;
            emission.rateOverTime = 130f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.6f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var visual = system.GetComponent<ParticleSystemRenderer>();
            visual.sharedMaterial = Palette.Particle("Partikel matt", true);
            visual.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }
    }
}
