using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Rechnet aus Rauschen sechzehn nahtlose Oberflächen (Putz, Holz, Stoff …) und ordnet jedem Material seine zu.
    /// Je Bildpunkt: Rot und Grün = Neigung, Blau = Ton und Rauheit, Alpha = Verschattung in Vertiefungen. Der Shader steht in Art/Oberflaeche.shader.
    /// </summary>
    public static class SurfaceMixer
    {
        const string Atlas = "Assets/_Game/Art/Oberflaechen.png";
        const int Size = 512, Side = 4;

        enum Look { Putz, Holz, Beton, Klinker, Stoff, Leder, Metall, Kunststoff, Haut, Teppich, Wiese, Asphalt, Terrazzo, Pappe, Fliese, Wasser }

        /// <summary>Wiederholungen je Meter, Tiefe, Einfluss auf Rauheit, Farbe und Verschattung, Unterschied von Stück zu Stück, Faserrichtung.</summary>
        sealed class Recipe
        {
            public Look look;
            public float dense, relief, rough, tint, hollow = 0.6f, piece, shine, flow;
            public bool grain, mirror;
            public Color scatter;
            public string[] words;
        }

        static Recipe Of(Look look, float dense, float relief, float rough, float tint, string words) =>
            new Recipe { look = look, dense = dense, relief = relief, rough = rough, tint = tint, words = words.Split(',') };

        /// <summary>Der erste Eintrag, dessen Wort im Namen des Materials steckt, gilt.</summary>
        static readonly Recipe[] Recipes = Build();

        static Recipe[] Build()
        {
            Recipe With(Recipe r, Action<Recipe> set) { set(r); return r; }
            return new[]
            {
                With(Of(Look.Wasser, 0.11f, 0.16f, 0f, 0.05f, "Hafenwasser"), r => { r.mirror = true; r.flow = 0.012f; r.hollow = 0f; r.shine = 0.08f; }),
                With(Of(Look.Fliese, 0.5f, 0.004f, 0.02f, 0f, "Spiegel"), r => { r.mirror = true; r.hollow = 0f; }),
                With(Of(Look.Haut, 14f, 0.035f, 0.07f, 0.04f, "Haut"), r => { r.scatter = new Color(0.5f, 0.19f, 0.11f, 0.14f); r.shine = 0.22f; }),
                With(Of(Look.Wiese, 1.3f, 0.5f, 0.05f, 0.2f, "Laub,Hecke"), r => { r.scatter = new Color(0.35f, 0.5f, 0.12f, 0.8f); r.piece = 0.12f; r.shine = 0.15f; }),
                With(Of(Look.Wiese, 0.8f, 0.5f, 0.04f, 0.24f, "Wiese"), r => { r.scatter = new Color(0.25f, 0.32f, 0.08f, 0.25f); r.shine = 0.06f; }),
                With(Of(Look.Terrazzo, 1.6f, 0.012f, 0.05f, 0.13f, "Terrazzo"), r => { r.mirror = true; r.shine = 0.36f; r.piece = 0.025f; }),
                With(Of(Look.Fliese, 0.9f, 0.02f, 0.05f, 0.06f, "Fliese hell,Fliese dunkel"), r => { r.mirror = true; r.shine = 0.43f; r.piece = 0.05f; }),
                With(Of(Look.Teppich, 2.8f, 0.45f, 0f, 0.16f, "Teppich,Filz"), r => r.piece = 0.04f),
                With(Of(Look.Holz, 1.1f, 0.1f, 0.14f, 0.2f, "Diele"), r => { r.grain = true; r.piece = 0.09f; r.shine = 0.16f; }),
                With(Of(Look.Holz, 1.2f, 0.16f, 0.1f, 0.2f, "Zeder,Schindel"), r => { r.grain = true; r.piece = 0.08f; r.shine = 0.08f; }),
                With(Of(Look.Holz, 1.6f, 0.11f, 0.12f, 0.18f, "Holz,Eiche,schaft,Schaft,Revolvergriff"), r => { r.grain = true; r.piece = 0.05f; r.shine = 0.12f; }),
                // Einzelne Ziersteine liegen auf der gemauerten Wand, sie haben selbst keine Fugen.
                With(Of(Look.Beton, 1.6f, 0.25f, 0.05f, 0.16f, "Klinker hell"), r => { r.piece = 0.08f; r.shine = 0.06f; }),
                With(Of(Look.Klinker, 1f, 0.45f, 0.06f, 0.2f, "Klinker"), r => { r.hollow = 0.9f; r.shine = 0.06f; }),
                With(Of(Look.Beton, 1.2f, 0.3f, 0.05f, 0.16f, "Dachziegel"), r => { r.piece = 0.12f; r.shine = 0.1f; }),
                With(Of(Look.Beton, 0.55f, 0.13f, 0.12f, 0.13f, "Beton,Wegplatte,Boden"), r => { r.piece = 0.035f; r.shine = 0.14f; }),
                With(Of(Look.Asphalt, 1.5f, 0.45f, 0.06f, 0.2f, "Asphalt"), r => r.shine = 0.1f),
                Of(Look.Putz, 0.9f, 0.07f, 0.03f, 0.022f, "Putz,Wand,Gips,Fassade,Tapete"),
                With(Of(Look.Leder, 9f, 0.2f, 0.1f, 0.1f, "Leder,Handschuh"), r => r.shine = 0.1f),
                Of(Look.Stoff, 14f, 0.24f, 0f, 0.07f, "Jacke,Hose,Hemd,Blaumann,Umhang,Ärmel,Leinen,Sackleinen,Haar,Ziel Weste"),
                With(Of(Look.Pappe, 1.5f, 0.12f, 0.03f, 0.09f, "Pappe,Kork,Foto"), r => r.piece = 0.05f),
                With(Of(Look.Metall, 1.9f, 0.07f, 0.16f, 0.12f, "Metall,Edelstahl,Messing,stahl,Stahl,blech,Blech,Draht"), r => { r.grain = true; r.shine = 0.08f; }),
                With(Of(Look.Kunststoff, 22f, 0.1f, 0.07f, 0.05f, "Waffe,Lack,Tarnung,Schwarz,Oliv,Granate,Panzerung,Anthrazit,gummi,Heli Bauch,Rauchdose"), r => r.shine = 0.06f),
                Of(Look.Fliese, 0.7f, 0.02f, 0.06f, 0.02f, "Glas,glas,Heli,Folie,Blut,Ölfleck,Emaille,Wellenkamm"),
                Of(Look.Beton, 0.3f, 0.05f, 0.02f, 0.1f, "Fern,Festland,Ufer"),
                // Alles Übrige ist lackiert: glatt, mit leichten Wellen und Gebrauchsspuren.
                With(Of(Look.Fliese, 1.4f, 0.05f, 0.12f, 0.06f, ""), r => r.shine = 0.12f)
            };
        }

        static readonly int Structures = Shader.PropertyToID("_Strukturen"), Structure = Shader.PropertyToID("_Struktur"), Effect = Shader.PropertyToID("_Wirkung"),
            Kind = Shader.PropertyToID("_Art"), Scatter = Shader.PropertyToID("_Streufarbe");

        /// <summary>Gibt dem Material seine Oberfläche. Die Farbe bleibt, wie sie im Baukasten steht.</summary>
        public static void Dress(Material material, string name)
        {
            var r = Recipes.First(x => x.words.Any(name.Contains));
            // Diese Netze bringen eigene Texturkoordinaten mit, dort steht kein Zufallswert je Stück.
            bool pictured = name.StartsWith("Foto") || name.StartsWith("Tarnung") || name.StartsWith("Lack");
            material.SetTexture(Structures, AssetDatabase.LoadAssetAtPath<Texture2DArray>(Atlas));
            material.SetVector(Structure, new Vector4((int)r.look, r.dense, r.relief, r.flow));
            material.SetVector(Effect, new Vector4(r.rough, r.tint, pictured ? 0f : r.piece, r.hollow));
            material.SetVector(Kind, new Vector4(r.grain ? 1f : 0f, pictured ? 0f : 1f, 0f, 0f));
            material.SetColor(Scatter, r.scatter);
            material.SetFloat("_Smoothness", Mathf.Min(0.95f, material.GetFloat("_Smoothness") + r.shine));
            Keyword(material, "_STREUUNG", r.scatter.maxColorComponent > 0f);
            Keyword(material, "_SPIEGEL", r.mirror);
        }

        static void Keyword(Material material, string word, bool on)
        {
            if (on) material.EnableKeyword(word);
            else material.DisableKeyword(word);
        }

        // --- Rechnen ----------------------------------------------------------------

        /// <summary>Mischt den Bogen neu. Bei gleichem Ergebnis bleibt die Datei unberührt.</summary>
        public static void Mix()
        {
            var sheet = new Color32[Size * Side * Size * Side];
            foreach (Look look in Enum.GetValues(typeof(Look)))
            {
                int at = (int)look, left = at % Side * Size, bottom = (Side - 1 - at / Side) * Size;
                var layer = Layer(look);
                for (int y = 0; y < Size; y++) Array.Copy(layer, y * Size, sheet, (bottom + y) * Size * Side + left, Size);
            }
            var image = new Texture2D(Size * Side, Size * Side, TextureFormat.RGBA32, false, true);
            image.SetPixels32(sheet);
            var bytes = image.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(image);
            if (!File.Exists(Atlas) || !File.ReadAllBytes(Atlas).SequenceEqual(bytes)) File.WriteAllBytes(Atlas, bytes);
            AssetDatabase.ImportAsset(Atlas);

            var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.textureShape == TextureImporterShape.Texture2DArray && settings.flipbookRows == Side && !settings.sRGBTexture) return;
            settings.textureShape = TextureImporterShape.Texture2DArray;
            settings.flipbookColumns = settings.flipbookRows = Side;
            settings.sRGBTexture = false;
            settings.alphaIsTransparency = false;
            settings.mipmapEnabled = true;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.filterMode = FilterMode.Trilinear;
            settings.aniso = 8;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = Size * Side;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        static Color32[] Layer(Look look)
        {
            var height = new float[Size * Size];
            var tone = new float[Size * Size];
            var open = new float[Size * Size];
            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                    (height[y * Size + x], tone[y * Size + x], open[y * Size + x]) = Sample(look, (x + 0.5f) / Size, (y + 0.5f) / Size);
            });

            // Neigung und Ton auf den vollen Bereich strecken, dann bedeuten die Stärken im Rezept überall dasselbe.
            var slopeX = new float[Size * Size];
            var slopeY = new float[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    slopeX[y * Size + x] = height[y * Size + (x + 1) % Size] - height[y * Size + (x + Size - 1) % Size];
                    slopeY[y * Size + x] = height[(y + 1) % Size * Size + x] - height[(y + Size - 1) % Size * Size + x];
                }
            float steep = High(slopeX.Concat(slopeY)), middle = tone.Average(), wide = High(tone.Select(t => t - middle));
            byte Signed(float v, float most) => (byte)Mathf.Round((Mathf.Clamp(v / most, -1f, 1f) * 0.5f + 0.5f) * 255f);
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(Signed(slopeX[i], steep), Signed(slopeY[i], steep), Signed(tone[i] - middle, wide), (byte)Mathf.Round(Mathf.Clamp01(open[i]) * 255f));
            return pixels;
        }

        /// <summary>Nur zwei von hundert Werten liegen darüber.</summary>
        static float High(System.Collections.Generic.IEnumerable<float> values)
        {
            var sorted = values.Select(Mathf.Abs).ToArray();
            Array.Sort(sorted);
            return Mathf.Max(1e-5f, sorted[(int)(sorted.Length * 0.98f)]);
        }

        /// <summary>Höhe, Ton und Offenheit (1 = frei, 0 = tief verschattet). u läuft bei Holz und Metall mit der Faser.</summary>
        static (float height, float tone, float open) Sample(Look look, float u, float v)
        {
            switch (look)
            {
                case Look.Putz:
                {
                    float h = Fbm(u, v, 18, 18, 4, 1);
                    return (h, Fbm(u, v, 2, 2, 5, 2), 1f + Mathf.Min(0f, h) * 0.6f);
                }
                case Look.Holz:
                {
                    float bend = Fbm(u, v, 1, 3, 4, 3), ring = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Mathf.PI * 2f * (v * 7f + bend * 3.2f)), 3f);
                    float fibre = Fbm(u, v, 3, 90, 3, 4), pore = Mathf.Clamp01(Perlin(u, v, 9, 170, 5) * 2.6f - 0.7f);
                    return (fibre * 0.35f - ring * 0.25f - pore * 0.6f, fibre * 0.45f - ring * 0.6f - pore * 0.4f + Fbm(u, v, 1, 3, 3, 6) * 0.7f, 1f - pore * 0.6f);
                }
                case Look.Beton:
                {
                    var (near, _, id) = Cells(u, v, 24, 7);
                    float pore = id > 0.62f ? Mathf.Clamp01(1f - near * (4f + id * 6f)) : 0f;
                    return (Fbm(u, v, 9, 9, 5, 8) * 0.35f - pore * 0.5f, Fbm(u, v, 2, 2, 6, 9) + Fbm(u, v, 40, 40, 2, 10) * 0.25f - pore * 0.4f, 1f - pore * 0.75f);
                }
                case Look.Klinker:
                {
                    int row = Mathf.FloorToInt(v * 12f);
                    float x = u * 4f + (row % 2) * 0.5f, fx = Mathf.Repeat(x, 1f), fy = Mathf.Repeat(v * 12f, 1f);
                    float edge = Mathf.Min(Mathf.Min(fx, 1f - fx) * 3f, Mathf.Min(fy, 1f - fy)) + Perlin(u, v, 60, 60, 11) * 0.02f;
                    float brick = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.13f, edge)), id = Hash(Mathf.FloorToInt(x) % 4, row, 12);
                    float rough = Fbm(u, v, 30, 30, 3, 13);
                    return (brick * 0.55f + rough * 0.12f, brick > 0.5f ? (id - 0.5f) * 1.1f + rough * 0.35f : 0.5f + rough * 0.3f, 0.55f + brick * 0.45f);
                }
                case Look.Stoff:
                {
                    const int threads = 56;
                    float a = u * threads, b = v * threads, across = 1f - Mathf.Pow(Mathf.Abs(Mathf.Repeat(a, 1f) * 2f - 1f), 2f), along = 1f - Mathf.Pow(Mathf.Abs(Mathf.Repeat(b, 1f) * 2f - 1f), 2f);
                    bool over = ((int)a + (int)b) % 2 == 0;
                    float h = over ? across * (0.55f + 0.45f * along) : along * (0.55f + 0.45f * across);
                    float thread = Hash(over ? (int)a : (int)b, over ? 1 : 2, 14) - 0.5f;
                    return (h, h * 0.5f + thread * 0.5f + Fbm(u, v, 3, 3, 4, 15) * 0.9f, 0.55f + h * 0.45f);
                }
                case Look.Leder:
                {
                    var (near, second, id) = Cells(u + Perlin(u, v, 12, 12, 16) * 0.01f, v, 38, 17);
                    float crease = Mathf.Clamp01((second - near) * 2.6f);
                    return (crease * 0.8f + Fbm(u, v, 5, 5, 3, 18) * 0.4f, Fbm(u, v, 3, 3, 4, 19) + (id - 0.5f) * 0.3f + crease * 0.25f, 0.6f + crease * 0.4f);
                }
                case Look.Metall:
                {
                    float brush = Fbm(u, v, 2, 150, 2, 20), wear = Fbm(u, v, 3, 3, 5, 21);
                    return (brush, brush * 0.5f + wear, 1f);
                }
                case Look.Kunststoff:
                {
                    var (near, _, id) = Cells(u, v, 60, 22);
                    float grit = Mathf.Clamp01(1f - near * 1.5f) * (0.5f + id * 0.5f);
                    return (grit, Fbm(u, v, 3, 3, 5, 23) + grit * 0.2f, 0.85f + grit * 0.15f);
                }
                case Look.Haut:
                {
                    var (near, second, _) = Cells(u + Perlin(u, v, 14, 14, 24) * 0.012f, v, 52, 25);
                    float cell = Mathf.Clamp01((second - near) * 2f);
                    return (cell * 0.5f + Fbm(u, v, 8, 8, 3, 26) * 0.5f, Fbm(u, v, 4, 4, 5, 27), 0.8f + cell * 0.2f);
                }
                case Look.Teppich:
                {
                    float loop = Fbm(u, v, 75, 75, 2, 28);
                    return (loop, loop * 0.7f + Fbm(u, v, 3, 3, 4, 29) * 0.6f, 0.75f + loop * 0.5f);
                }
                case Look.Wiese:
                {
                    float blade = Mathf.Max(Perlin(u, v, 90, 16, 30), Perlin(u, v, 16, 90, 31), Perlin(u + v, v - u, 60, 12, 32));
                    return (blade, blade * 0.6f + Fbm(u, v, 3, 3, 5, 33), 0.55f + Mathf.Clamp01(blade) * 0.9f);
                }
                case Look.Asphalt:
                {
                    var (near, _, id) = Cells(u, v, 64, 34);
                    float stone = Mathf.Clamp01(1.1f - near * 1.4f);
                    return (stone * (0.6f + id * 0.4f), (id - 0.5f) * 0.9f + Fbm(u, v, 2, 2, 5, 35) * 0.9f, 0.55f + stone * 0.55f);
                }
                case Look.Terrazzo:
                {
                    var (near, second, id) = Cells(u + Perlin(u, v, 30, 30, 36) * 0.006f, v + Perlin(u, v, 30, 30, 37) * 0.006f, 26, 38);
                    bool chip = id > 0.22f && second - near > 0.16f;
                    float cloud = Fbm(u, v, 3, 3, 3, 39) * 0.25f;
                    return (Fbm(u, v, 6, 6, 2, 40) + (chip ? 0.02f : 0f), chip ? (id - 0.6f) * 2.2f + cloud : cloud, 1f);
                }
                case Look.Pappe:
                {
                    float fibre = Fbm(u, v, 14, 70, 3, 41);
                    return (Mathf.Sin(Mathf.PI * 2f * v * 80f) * 0.12f + fibre * 0.5f, fibre * 0.6f + Fbm(u, v, 3, 3, 4, 42) * 0.7f, 1f);
                }
                case Look.Fliese:
                    return (Fbm(u, v, 5, 5, 2, 43), Fbm(u, v, 3, 3, 6, 44), 1f);
                default:
                {
                    float swell = Fbm(u, v, 5, 5, 5, 45), sway = 1f - Mathf.Abs(Fbm(u, v, 7, 4, 4, 46)) * 2f;
                    return (swell + sway * 0.5f, swell, 1f);
                }
            }
        }

        // --- Rauschen, das sich nahtlos wiederholt ------------------------------------

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }

        static int Wrap(int i, int period) => (i % period + period) % period;

        static float Perlin(float u, float v, int periodX, int periodY, int seed)
        {
            float x = u * periodX, y = v * periodY;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float Corner(int cx, int cy)
            {
                float turn = Hash(Wrap(ix + cx, periodX), Wrap(iy + cy, periodY), seed) * Mathf.PI * 2f;
                return Mathf.Cos(turn) * (fx - cx) + Mathf.Sin(turn) * (fy - cy);
            }
            float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            return Mathf.Lerp(Mathf.Lerp(Corner(0, 0), Corner(1, 0), sx), Mathf.Lerp(Corner(0, 1), Corner(1, 1), sx), sy) * 1.41f;
        }

        static float Fbm(float u, float v, int periodX, int periodY, int octaves, int seed)
        {
            float sum = 0f, power = 0.5f;
            for (int i = 0; i < octaves; i++, power *= 0.5f, periodX *= 2, periodY *= 2) sum += Perlin(u, v, periodX, periodY, seed * 31 + i) * power;
            return sum;
        }

        /// <summary>Abstand zum nächsten und übernächsten Zellkern und ein Zufallswert der Zelle.</summary>
        static (float near, float second, float id) Cells(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period, near = 9f, second = 9f, id = 0f;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            for (int cy = -1; cy <= 1; cy++)
                for (int cx = -1; cx <= 1; cx++)
                {
                    int wx = Wrap(ix + cx, period), wy = Wrap(iy + cy, period);
                    float dx = ix + cx + Hash(wx, wy, seed) - x, dy = iy + cy + Hash(wx, wy, seed + 500) - y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < near) (second, near, id) = (near, d, Hash(wx, wy, seed + 900));
                    else if (d < second) second = d;
                }
            return (near, second, id);
        }
    }
}
