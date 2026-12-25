#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Setzt Schriftzüge für Shop-Bilder und Trailer.</summary>
    public abstract class PrintFixture
    {
        const string Blend = "Shader \"Hidden/Print\" { Properties { _MainTex(\"\", 2D) = \"black\" {} _Strength(\"\", Float) = 1 } SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha CGPROGRAM\n#pragma vertex vert_img\n#pragma fragment frag\n#include \"UnityCG.cginc\"\nsampler2D _MainTex; float _Strength; fixed4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv) * _Strength; } ENDCG } } }";
        public static readonly Color Cream = new Color32(0xF7, 0xEB, 0xD3, 255), Amber = new Color32(0xF5, 0xA9, 0x3C, 255), Night = new Color32(0x12, 0x19, 0x24, 255);

        static Material blend;
        public static Material Over => blend != null ? blend : blend = new Material(ShaderUtil.CreateShaderAsset(Blend, true));

        public static RenderTexture Sheet(int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear };
            target.Create();
            return target;
        }

        public static void Lay(Texture over, RenderTexture onto, Material with, float strength)
        {
            with.SetFloat("_Strength", strength);
            Graphics.Blit(over, onto, with);
        }

        /// <summary>Malt eine Oberfläche einmal auf eine durchsichtige Fläche.</summary>
        public static IEnumerator Print(RenderTexture onto, Action<VisualElement> fill)
        {
            var panel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Game/UI/PanelSettings.asset"));
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1f;
            panel.targetTexture = onto;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            var holder = new GameObject("Druck");
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.rootVisualElement.style.flexGrow = 1f;
            fill(document.rootVisualElement);
            for (int i = 0; i < 4; i++) yield return null;
            UnityEngine.Object.Destroy(holder);
            yield return null;
            UnityEngine.Object.Destroy(panel);
        }

        public static Label Words(string text, float size, Color color, float track = 0f, bool strong = true)
        {
            var label = new Label(text);
            var s = label.style;
            s.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>(strong ? "Schrift/Barlow-SemiBold" : "Schrift/Barlow-Regular"));
            s.fontSize = size;
            s.color = color;
            s.letterSpacing = track;
            s.whiteSpace = WhiteSpace.NoWrap;
            s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0f;
            s.textShadow = new TextShadow { offset = new Vector2(0f, size * 0.03f), blurRadius = size * 0.12f, color = new Color(0f, 0f, 0f, 0.55f) };
            return label;
        }

        /// <summary>CALM hell, BREACH bernstein. stacked = zwei Zeilen.</summary>
        public static VisualElement Logo(float size, bool stacked = false)
        {
            var box = new VisualElement();
            box.style.flexDirection = stacked ? FlexDirection.Column : FlexDirection.Row;
            box.style.alignItems = stacked ? Align.FlexStart : Align.Center;
            var calm = Words("CALM", size, Cream, size * 0.12f);
            var breach = Words("BREACH", size, Amber, size * 0.12f);
            if (stacked) breach.style.marginTop = -size * 0.28f;
            else breach.style.marginLeft = size * 0.22f;
            box.Add(calm);
            box.Add(breach);
            return box;
        }

        /// <summary>Weicher dunkler Verlauf von einem Rand her, damit Schrift überall lesbar bleibt.</summary>
        public static VisualElement Shade(Vector2 from, Vector2 to, float strength)
        {
            const int n = 64;
            var image = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var way = to - from;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x / (n - 1f), 1f - y / (n - 1f)) - from, way) / way.sqrMagnitude);
                    image.SetPixel(x, y, new Color(Night.r, Night.g, Night.b, strength * Mathf.SmoothStep(1f, 0f, t)));
                }
            image.Apply();
            var box = new VisualElement();
            box.style.position = Position.Absolute;
            box.style.left = box.style.right = box.style.top = box.style.bottom = 0f;
            box.style.backgroundImage = image;
            return box;
        }
    }

    [Category("SchnittEn")]
    public sealed class EnglishTrailer : FilmCut
    {
        protected override bool German => false;
    }

    [Category("SchnittDe")]
    public sealed class GermanTrailer : FilmCut
    {
        protected override bool German => true;
    }

    /// <summary>Schneidet die aufgenommenen Szenen auf den Schlag der Musik zu einem Trailer. Die Aufnahmen beider Sprachen liegen nebeneinander in de und en, CALM_FILM zeigt auf eine davon.</summary>
    public abstract class FilmCut : PrintFixture
    {
        const int Wide = 1920, High = 1080, Fps = 60, Rate = 48000;
        const double Beat = 60.0 / 76.0;

        protected abstract bool German { get; }

        sealed class Shot
        {
            public string Clip, Line;
            public int From, Beats;
            public float Loud = 1f;
            /// <summary>Schrift oben, oder klein am rechten Rand, wenn das Spiel unten links selbst etwas anzeigt.</summary>
            public bool High, Aside;
        }

        static readonly (Shot shot, string german)[] Plan =
        {
            (new Shot { Clip = "anflug", From = 12, Beats = 8, High = true, Line = "One operator. One building." }, "Ein Mensch. Ein Haus."),
            (new Shot { Clip = "tuer", From = 1, Beats = 5 }, null),
            (new Shot { Clip = "ausruestung", From = 20, Beats = 5, Aside = true, Line = "Pack what you need." }, "Pack ein, was du brauchst."),
            (new Shot { Clip = "sprengung", From = 84, Beats = 4 }, null),
            (new Shot { Clip = "glas", From = 14, Beats = 3 }, null),
            (new Shot { Clip = "wurf", From = 40, Beats = 4 }, null),
            (new Shot { Clip = "fokus", From = 48, Beats = 6, Line = "Slow everything down." }, "Lass alles langsamer werden."),
            (new Shot { Clip = "nacht", From = 14, Beats = 6, Line = "Cut the power." }, "Schalte den Strom ab."),
            (new Shot { Clip = "aufgeben", From = 14, Beats = 5, Line = "Let them give up." }, "Lass sie aufgeben."),
            (new Shot { Clip = "geisel", From = 20, Beats = 6, Line = "Bring everyone home." }, "Bring alle nach Hause.")
        };

        const int EndBeats = 9;

        [UnityTest, Timeout(560000)]
        public IEnumerator Trailer()
        {
            string folder = Path.Combine(Path.GetDirectoryName(FilmFixture.Folder.TrimEnd('/', '\\')) ?? "", German ? "de" : "en"), target = $"TestResults/Trailer {(German ? "Deutsch" : "English")}.mp4";
            var cards = new List<RenderTexture>();
            foreach (var (shot, german) in Plan)
            {
                string line = German ? german : shot.Line;
                if (line == null) { cards.Add(null); continue; }
                var card = Sheet(Wide, High);
                yield return Print(card, root =>
                {
                    if (!shot.Aside) root.Add(shot.High ? Shade(new Vector2(0f, 0f), new Vector2(0.42f, 0.5f), 0.7f) : Shade(new Vector2(0f, 1f), new Vector2(0.42f, 0.5f), 0.7f));
                    var words = Words(line, shot.Aside ? 44f : 68f, Cream, 1f);
                    words.style.position = Position.Absolute;
                    if (shot.Aside) words.style.right = 40f; else words.style.left = 96f;
                    if (shot.High) words.style.top = 84f; else words.style.bottom = shot.Aside ? 110f : 150f;
                    root.Add(words);
                });
                cards.Add(card);
            }
            var end = Sheet(Wide, High);
            yield return Print(end, root =>
            {
                root.style.justifyContent = Justify.Center;
                root.Add(Shade(new Vector2(0f, 0.5f), new Vector2(0.75f, 0.5f), 0.7f));
                var holder = new VisualElement();
                holder.style.marginLeft = 120f;
                root.Add(holder);
                holder.Add(Logo(210f, true));
                var sub = Words(German ? "Bald im Early Access auf Steam" : "Coming soon to Early Access on Steam", 46f, Cream, 1f, false);
                sub.style.marginTop = 6f;
                holder.Add(sub);
            });

            var music = Read("Assets/_Game/Audio/music_range.wav", out int musicRate);
            int beats = EndBeats;
            foreach (var (shot, _) in Plan) beats += shot.Beats;
            int total = Frame(beats);
            var sound = new float[total * (Rate / Fps) * 2];
            Mix(folder, sound);
            Lead(music, musicRate, sound);

            var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            var output = new Texture2D(Wide, High, TextureFormat.RGBA32, false);
            var mixed = Sheet(Wide, High);
            Texture2D back = null;
            string backPath = Path.Combine(Path.GetDirectoryName(folder.TrimEnd('/', '\\')) ?? "", "ende.png");
            if (File.Exists(backPath)) { back = new Texture2D(2, 2); back.LoadImage(File.ReadAllBytes(backPath)); }

            var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
            {
                frameRate = new MediaRational(Fps), width = Wide, height = High, targetBitRate = 13_000_000
            };
            var audio = new AudioTrackAttributes { sampleRate = new MediaRational(Rate), channelCount = 2, language = German ? "de" : "en" };
            const int cell = 480, tall = 270;
            var page = new Texture2D(cell * 4, tall * 10, TextureFormat.RGBA32, false);
            var tiny = Sheet(cell, tall);
            int shown = 0;
            using (var encoder = new MediaEncoder(target, video, audio))
            {
                int at = 0, beatAt = 0;
                for (int s = 0; s <= Plan.Length; s++)
                {
                    bool last = s == Plan.Length;
                    var shot = last ? null : Plan[s].shot;
                    beatAt += last ? EndBeats : shot.Beats;
                    int until = Frame(beatAt), begin = at;
                    for (; at < until; at++)
                    {
                        int k = at - begin;
                        float t = k / (float)Fps, left = (until - at) / (float)Fps;
                        if (last)
                        {
                            if (back != null) Graphics.Blit(back, mixed);
                            else { RenderTexture.active = mixed; GL.Clear(false, true, Night); }
                            Lay(end, mixed, Over, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                            if (left < 0.8f || t < 0.35f)
                            {
                                RenderTexture.active = mixed;
                                Dim(Mathf.Min(Mathf.Clamp01(left / 0.8f), Mathf.Clamp01(t / 0.35f)), mixed);
                            }
                        }
                        else
                        {
                            string file = Path.Combine(folder, shot.Clip, $"f{shot.From + k:0000}.jpg");
                            Assert.IsTrue(File.Exists(file), $"{shot.Clip} ist zu kurz: {shot.From + k}");
                            picture.LoadImage(File.ReadAllBytes(file));
                            Graphics.Blit(picture, mixed);
                            if (cards[s] != null) Lay(cards[s], mixed, Over, Mathf.SmoothStep(0f, 1f, Mathf.Min((t - 0.25f) / 0.35f, (left - 0.1f) / 0.3f)));
                            if (at < 30) Dim(at / 30f, mixed);
                        }
                        RenderTexture.active = mixed;
                        output.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
                        output.Apply(false);
                        Assert.IsTrue(encoder.AddFrame(output));
                        int from = at * (Rate / Fps) * 2;
                        using (var part = new NativeArray<float>(Rate / Fps * 2, Allocator.Temp))
                        {
                            NativeArray<float>.Copy(sound, from, part, 0, part.Length);
                            Assert.IsTrue(encoder.AddSamples(part));
                        }
                        if (at % (total / 40 + 1) == 40 && shown < 40)
                        {
                            Graphics.Blit(mixed, tiny);
                            RenderTexture.active = tiny;
                            page.ReadPixels(new Rect(0, 0, cell, tall), shown % 4 * cell, (9 - shown / 4) * tall);
                            shown++;
                        }
                        if (at % 20 == 0) yield return null;
                    }
                }
            }
            RenderTexture.active = null;
            File.WriteAllBytes($"TestResults/trailer_{(German ? "de" : "en")}.png", page.EncodeToPNG());
            Debug.Log($"Trailer: {total} Bilder, {total / (float)Fps:0.0}s, {new FileInfo(target).Length / 1048576f:0.0} MB, Spitze {Peak(sound):0.00}");
        }

        static int Frame(int beats) => (int)Math.Round(beats * Beat * Fps);

        Material black;
        void Dim(float light, RenderTexture onto)
        {
            if (black == null)
            {
                black = new Material(Over);
                full = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                full.SetPixel(0, 0, Color.black);
                full.Apply();
            }
            Lay(full, onto, black, 1f - light);
        }
        Texture2D full;

        static float Peak(float[] all) { float top = 0f; foreach (float v in all) top = Mathf.Max(top, Mathf.Abs(v)); return top; }

        /// <summary>Originalton der Szenen, an den Schnitten kurz überblendet.</summary>
        static void Mix(string folder, float[] sound)
        {
            int beatAt = 0;
            const int fade = Rate / 12;
            foreach (var (shot, _) in Plan)
            {
                var raw = File.ReadAllBytes(Path.Combine(folder, shot.Clip, "ton.raw"));
                var clip = new float[raw.Length / 4];
                Buffer.BlockCopy(raw, 0, clip, 0, raw.Length);
                int begin = Frame(beatAt) * (Rate / Fps), length = (Frame(beatAt + shot.Beats) - Frame(beatAt)) * (Rate / Fps) + fade, skip = (shot.From - 1) * (Rate / Fps);
                for (int i = 0; i < length; i++)
                {
                    int from = (skip + i) * 2, to = (begin + i) * 2;
                    if (from + 1 >= clip.Length || to + 1 >= sound.Length) break;
                    float gain = shot.Loud * Mathf.Min(1f, i / (float)fade, (length - i) / (float)fade);
                    sound[to] += clip[from] * gain;
                    sound[to + 1] += clip[from + 1] * gain;
                }
                beatAt += shot.Beats;
            }
        }

        /// <summary>Musik darunter. Sie weicht kurz aus, wenn es im Bild laut wird.</summary>
        static void Lead(float[] music, int rate, float[] sound)
        {
            float loud = 0f;
            int frames = sound.Length / 2;
            for (int i = 0; i < frames; i++)
            {
                double at = i * (double)rate / Rate;
                int a = (int)at;
                float mix = (float)(at - a);
                if (a * 2 + 3 >= music.Length) break;
                float now = Mathf.Max(Mathf.Abs(sound[i * 2]), Mathf.Abs(sound[i * 2 + 1]));
                loud = now > loud ? Mathf.Lerp(loud, now, 0.004f) : Mathf.Lerp(loud, now, 0.00006f);
                float gain = 0.62f * (1f - 0.55f * Mathf.Clamp01(loud * 2.5f)) * Mathf.Min(1f, i / (Rate * 0.4f), (frames - i) / (Rate * 2.2f));
                for (int c = 0; c < 2; c++)
                {
                    float v = sound[i * 2 + c] * 0.9f + Mathf.Lerp(music[a * 2 + c], music[a * 2 + 2 + c], mix) * gain, size = Mathf.Abs(v);
                    // Ab 0,7 weich begrenzt, nichts übersteuert.
                    if (size > 0.7f) v = Mathf.Sign(v) * (0.7f + 0.27f * (float)Math.Tanh((size - 0.7f) / 0.27f));
                    sound[i * 2 + c] = v;
                }
            }
        }

        static float[] Read(string path, out int rate)
        {
            var raw = File.ReadAllBytes(path);
            rate = BitConverter.ToInt32(raw, 24);
            Assert.AreEqual(2, BitConverter.ToInt16(raw, 22));
            Assert.AreEqual(16, BitConverter.ToInt16(raw, 34));
            int at = 12;
            while (BitConverter.ToInt32(raw, at) != 0x61746164) at += 8 + BitConverter.ToInt32(raw, at + 4);
            int count = Math.Min(BitConverter.ToInt32(raw, at + 4), raw.Length - at - 8) / 2;
            var all = new float[count];
            for (int i = 0; i < count; i++) all[i] = BitConverter.ToInt16(raw, at + 8 + i * 2) / 32768f;
            return all;
        }
    }
}
#endif
