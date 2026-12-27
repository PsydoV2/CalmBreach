using System.IO;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Look: Trainingshalle am späten Nachmittag. Flache Low-Poly-Formen mit gebrochenen Kanten,
    /// honigfarbenes Holz, Petrol als Gegenton, Ziele immer in Koralle.
    /// </summary>
    public static class Palette
    {
        const string Folder = "Assets/_Game/Art/Materials";

        public static readonly Color Floor = Hex("8C7A66"), Wall = Hex("E6D3B3"), Wood = Hex("B98350"), DarkWood = Hex("7A5236");
        public static readonly Color Teal = Hex("3F7F7D"), Sand = Hex("D9B27C"), Coral = Hex("F2603A"), Cream = Hex("F6E6C8"), Navy = Hex("2C3B4C");
        public static readonly Color Amber = Hex("F5B73B"), Gun = Hex("33383F"), GunLight = Hex("5B636C"), GunTan = Hex("B79A6E"), Glove = Hex("3D4A41"), Sleeve = Hex("596A58"), Brass = Hex("E0A83C");
        public static readonly Color Blood = Hex("7E0A0D"), Skin = Hex("D9A27A"), Jacket = Hex("D9552F"), Trousers = Hex("4A4238"), Leather = Hex("5A3B28"), Plaster = Hex("F2EEE6"), RawWood = Hex("D9B07A"), Leaf = Hex("7E9A4E"), Meadow = Hex("A9A85C");
        public static readonly Color Sky = Hex("FFDCA6"), Sun = Hex("FFD9A0"), Lamp = Hex("FFC98A");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        public static Material Lit(string name, Color color, float smoothness = 0.15f, float metallic = 0f)
        {
            var material = Load(name, "CalmBreach/Oberflaeche");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            SurfaceMixer.Dress(material, name);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Leuchtend: Farbwerte über 1 lösen Bloom aus.</summary>
        public static Material Glow(string name, Color color, float intensity)
        {
            var material = Load(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color * intensity);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Echte Scheiben spiegeln Licht und Umgebung. Milchglas, Strahlen und Splitter leuchten gleichmäßig.</summary>
        static readonly string[] Panes = { "Fensterglas", "Glaswand", "Panzerglas", "Vorratsglas", "Aquarium", "Helmvisier" };

        public static Material Glass(string name, Color color, float alpha)
        {
            bool pane = System.Linq.Enumerable.Any(Panes, name.StartsWith);
            var material = Load(name, pane ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
            if (pane)
            {
                material.SetFloat("_Smoothness", 0.96f);
                material.SetFloat("_BlendModePreserveSpecular", 1f);
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            color.a = alpha;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)(pane ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Weicher Rauchballen, von außen oder mit der Kamera darin.</summary>
        public static Material Smoke(string name, bool within)
        {
            var material = Load(name, "CalmBreach/Rauch");
            material.SetFloat("_Cull", (float)(within ? UnityEngine.Rendering.CullMode.Front : UnityEngine.Rendering.CullMode.Back));
            material.SetFloat("_ZTest", (float)(within ? UnityEngine.Rendering.CompareFunction.Always : UnityEngine.Rendering.CompareFunction.LessEqual));
            material.enableInstancing = true;
            material.renderQueue = within ? 3021 : 3020;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Particle(string name, bool lit)
        {
            var material = Load(name, lit ? "Universal Render Pipeline/Particles/Simple Lit" : "Universal Render Pipeline/Particles/Unlit");
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Load(string name, string shaderName)
        {
            Directory.CreateDirectory(Folder);
            string path = $"{Folder}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Shader fehlt: " + shaderName);

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            return material;
        }
    }
}
