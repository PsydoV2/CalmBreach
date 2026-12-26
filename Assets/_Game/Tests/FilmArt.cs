#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Titelmotiv: ein Mann in Einsatzkleidung steht in der aufgestoßenen Tür, hinter ihm das Abendlicht.</summary>
    public abstract class ArtFixture : FilmFixture
    {
        protected static readonly Color Olive = new Color32(0x4C, 0x5B, 0x45, 255), Dark = new Color32(0x2B, 0x36, 0x33, 255);

        /// <summary>Zieht einem Gepanzerten die eigene Einsatzkleidung an.</summary>
        protected Enemy Operator(Vector3 at, float yaw)
        {
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            var figure = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Gegner Gepanzert.prefab"), at, Quaternion.Euler(0f, yaw, 0f)).GetComponent<Enemy>();
            figure.patrol = new Transform[0];
            figure.enabled = false;
            foreach (var part in figure.GetComponentsInChildren<Renderer>(true))
            {
                var own = part.materials;
                foreach (var material in own)
                {
                    if (!material.HasProperty("_BaseColor")) continue;
                    var color = material.GetColor("_BaseColor");
                    Color.RGBToHSV(color, out float hue, out float full, out float light);
                    if ((hue < 0.09f || hue > 0.94f) && full > 0.55f) material.SetColor("_BaseColor", light > 0.62f ? Olive : Dark);
                }
                part.materials = own;
            }
            return figure;
        }

        protected IEnumerator Bare()
        {
            yield return Open();
            Player.motor.Held = true;
            Look.enabled = false;
            Arsenal.Current.gameObject.SetActive(false);
            Arsenal.enabled = false;
            Hud.gameObject.SetActive(false);
        }

        /// <summary>Bild ohne Oberfläche. shift verschiebt den Ausschnitt, ohne die Fluchten zu kippen: 1 = eine halbe Bildbreite.</summary>
        protected IEnumerator Paint(string name, int width, int height, Vector3 from, Vector3 to, float fov, Vector2 shift = default, int fine = 2, float logo = 0f, bool high = false)
        {
            var cam = Look.cam;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.fieldOfView = fov;
            var big = new RenderTexture(width * fine, height * fine, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear };
            var small = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = big;
            cam.ResetProjectionMatrix();
            var lens = Matrix4x4.Perspective(fov, width / (float)height, cam.nearClipPlane, cam.farClipPlane);
            lens.m02 = shift.x;
            lens.m12 = shift.y;
            cam.projectionMatrix = lens;
            for (int i = 0; i < 4; i++) yield return null;
            Graphics.Blit(big, small);
            if (logo > 0f)
            {
                var print = PrintFixture.Sheet(width, height);
                yield return PrintFixture.Print(print, root =>
                {
                    root.Add(high ? PrintFixture.Shade(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.42f), 0.85f) : PrintFixture.Shade(new Vector2(0f, 0.5f), new Vector2(0.75f, 0.5f), 0.7f));
                    var words = PrintFixture.Logo(height * logo, !high);
                    words.style.position = Position.Absolute;
                    if (high) { words.style.left = words.style.right = 0f; words.style.top = height * 0.06f; words.style.justifyContent = Justify.Center; }
                    else { words.style.left = width * 0.06f; words.style.top = words.style.bottom = 0f; words.style.justifyContent = Justify.Center; }
                    root.Add(words);
                });
                PrintFixture.Lay(print, small, PrintFixture.Over, 1f);
                print.Release();
            }
            RenderTexture.active = small;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("TestResults");
            File.WriteAllBytes($"TestResults/{name}.png", image.EncodeToPNG());
            cam.targetTexture = null;
            cam.ResetProjectionMatrix();
            big.Release();
            small.Release();
        }
    }

    /// <summary>Titelmotiv und alle Bildgrößen, die Steam verlangt. Ergebnis in TestResults, von dort nach Shop/Bilder.</summary>
    [Category("Kunst")]
    public sealed class KeyArt : ArtFixture
    {
        protected override string Scene => Game.HouseScene;

        static Light Lamp(LightType type, Vector3 at, Vector3 to, Color color, float strength, float range, float angle = 60f)
        {
            var lamp = new GameObject("Bildlicht").AddComponent<Light>();
            lamp.type = type;
            lamp.transform.position = at;
            lamp.transform.rotation = Quaternion.LookRotation(to - at);
            lamp.color = color;
            lamp.intensity = strength;
            lamp.range = range;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * 0.6f;
            lamp.shadows = type == LightType.Spot ? LightShadows.Soft : LightShadows.None;
            return lamp;
        }

        [UnityTest]
        public IEnumerator Titelmotiv()
        {
            yield return Bare();
            Operator(new Vector3(-0.02f, 0f, 0.75f), 6f);
            DoorNear(0f, 0f).Use(Vector3.forward);
            Mission.sky.Switch(false);
            Lamp(LightType.Spot, At(0.5f, 3.1f, -5f), At(-0.1f, 0.2f, 2.6f), new Color(1f, 0.72f, 0.4f), 120f, 14f, 50f);
            Lamp(LightType.Point, At(-1.3f, 2.1f, 3f), At(0f, 1f, 0f), new Color(1f, 0.78f, 0.55f), 2.4f, 6f);
            Lamp(LightType.Spot, At(-0.9f, 1.7f, 3.2f), At(0f, 1.25f, 0.75f), new Color(1f, 0.84f, 0.66f), 9f, 5f, 64f).innerSpotAngle = 8f;
            Lamp(LightType.Point, At(1.4f, 1.6f, 3.4f), At(0f, 1f, 0f), new Color(0.45f, 0.7f, 0.85f), 0.9f, 6f);
            yield return new WaitForSeconds(1.3f);
            Vector3 eye = At(-0.35f, 0.75f, 4.3f), to = At(-0.02f, 1.12f, 0.75f);
            foreach (var (name, width, height, fov, shift, logo, high) in Sizes)
            {
                yield return Paint(name, width, height, eye, to, fov, shift, width > 2000 ? 2 : 3, logo, high);
            }
        }

        /// <summary>Name, Breite, Höhe, Bildwinkel, Verschiebung, Schriftgröße im Verhältnis zur Höhe (0 = ohne), Schrift oben statt links.</summary>
        static readonly (string, int, int, float, Vector2, float, bool)[] Sizes =
        {
            ("header_capsule_920x430", 920, 430, 29f, new Vector2(-0.52f, 0.06f), 0.27f, false),
            ("small_capsule_462x174", 462, 174, 22f, new Vector2(-0.68f, 0.12f), 0.36f, false),
            ("main_capsule_1232x706", 1232, 706, 40f, new Vector2(-0.42f, 0.04f), 0.2f, false),
            ("vertical_capsule_748x896", 748, 896, 47f, new Vector2(-0.04f, 0.2f), 0.098f, true),
            ("library_capsule_600x900", 600, 900, 47f, new Vector2(-0.04f, 0.2f), 0.078f, true),
            ("library_header_920x430", 920, 430, 29f, new Vector2(-0.52f, 0.06f), 0.27f, false),
            ("library_hero_3840x1240", 3840, 1240, 38f, new Vector2(-0.3f, 0.06f), 0f, false),
            ("page_background_1438x810", 1438, 810, 48f, new Vector2(0f, 0.04f), 0f, false),
            ("ende", 1920, 1080, 40f, new Vector2(-0.45f, 0.04f), 0f, false)
        };

        [UnityTest]
        public IEnumerator Schriftzug()
        {
            yield return null;
            var sheet = PrintFixture.Sheet(1280, 300);
            yield return PrintFixture.Print(sheet, root =>
            {
                root.style.alignItems = Align.Center;
                root.style.justifyContent = Justify.Center;
                root.Add(PrintFixture.Logo(148f));
            });
            RenderTexture.active = sheet;
            var image = new Texture2D(1280, 300, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, 1280, 300), 0, 0);
            RenderTexture.active = null;
            var all = image.GetPixels();
            for (int i = 0; i < all.Length; i++) if (all[i].a > 0f) all[i] = new Color(all[i].r / all[i].a, all[i].g / all[i].a, all[i].b / all[i].a, all[i].a);
            image.SetPixels(all);
            Directory.CreateDirectory("TestResults");
            File.WriteAllBytes("TestResults/library_logo_1280.png", image.EncodeToPNG());
        }
    }
}
#endif
