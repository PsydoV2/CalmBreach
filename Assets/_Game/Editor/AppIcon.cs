using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Symbol der EXE: eine aufgestoßene Tür, warmes Licht fällt in den dunklen Raum.</summary>
    static class AppIcon
    {
        const string Path = "Assets/_Game/Art/Programmsymbol.png";
        const int Size = 256, Fine = 4;

        static readonly Color night = new Color32(0x17, 0x20, 0x2E, 255), wall = new Color32(0x24, 0x31, 0x45, 255), frame = new Color32(0x0E, 0x14, 0x1E, 255),
            bright = new Color32(0xFF, 0xE3, 0xA6, 255), warm = new Color32(0xF2, 0x8C, 0x3A, 255), leaf = new Color32(0x2F, 0x8F, 0x89, 255), leafDark = new Color32(0x1D, 0x5E, 0x60, 255);

        public static void Apply()
        {
            Draw();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            var icons = new Texture2D[PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = texture;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
        }

        static void Draw()
        {
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var sum = Color.clear;
                    for (int s = 0; s < Fine * Fine; s++)
                    {
                        var c = At(new Vector2((x + (s % Fine + 0.5f) / Fine) / Size, (y + (s / Fine + 0.5f) / Fine) / Size));
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                    float a = sum.a / (Fine * Fine);
                    pixels[y * Size + x] = a <= 0f ? Color.clear : new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, a);
                }
            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            image.SetPixels(pixels);
            File.WriteAllBytes(Path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(Path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            if (importer.alphaIsTransparency && importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>Farbe an einer Stelle, unten links ist 0, 0.</summary>
        static Color At(Vector2 p)
        {
            const float edge = 0.03f, round = 0.2f, floor = 0.2f, left = 0.33f, right = 0.67f, top = 0.84f;
            var corner = new Vector2(Mathf.Max(Mathf.Abs(p.x - 0.5f) - (0.5f - edge - round), 0f), Mathf.Max(Mathf.Abs(p.y - 0.5f) - (0.5f - edge - round), 0f));
            if (corner.magnitude > round) return Color.clear;

            // Türblatt: links angeschlagen, steht in den Raum hinein und wird nach vorn größer.
            float open = (left - p.x) / 0.17f;
            if (open >= 0f && open <= 1f && p.y > Mathf.Lerp(floor, floor - 0.09f, open) && p.y < Mathf.Lerp(top, top + 0.06f, open))
            {
                if ((p - new Vector2(0.195f, 0.49f)).magnitude < 0.022f) return bright;
                return Color.Lerp(leaf, leafDark, open);
            }
            if (p.x > left && p.x < right && p.y > floor && p.y < top)
                return Color.Lerp(bright, warm, Mathf.Clamp01((p - new Vector2(0.5f, 0.46f)).magnitude * 2.1f));
            if (p.x > left - 0.035f && p.x < right + 0.035f && p.y > floor && p.y < top + 0.035f) return frame;
            if (p.y < floor)
            {
                // Lichtkegel auf dem Boden
                float down = (floor - p.y) / floor;
                bool lit = p.x > left - down * 0.05f && p.x < right + down * 0.3f;
                return lit ? Color.Lerp(warm, night, 0.15f + down * 0.75f) : night;
            }
            return Color.Lerp(wall, night, Mathf.Clamp01((p - new Vector2(0.55f, 0.5f)).magnitude * 1.5f - 0.1f));
        }
    }
}
