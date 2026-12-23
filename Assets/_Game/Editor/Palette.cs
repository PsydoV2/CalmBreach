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
        public static readonly Color Sky = Hex("FFDCA6"), Sun = Hex("FFD9A0"), Lamp = Hex("FFC98A");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        public static Material Lit(string name, Color color, float smoothness = 0.15f, float metallic = 0f)
        {
            var material = Load(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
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
