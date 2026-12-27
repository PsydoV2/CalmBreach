using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Spiegel, glatte Böden, Haut, Sonnenbahnen und Taschenlampen von nahem.</summary>
    public sealed class GraphicsPictures : PictureFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        [Category("Grafikbilder")]
        public IEnumerator Spiegel_Haut_und_Licht()
        {
            Calm();
            yield return new WaitForSecondsRealtime(1.5f);
            var gun = Look.cam.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            foreach (var part in gun) part.enabled = false;
            var mirror = Mission.sky.GetComponent<Mirror>();
            var parts = Inside(mirror).ToArray();
            foreach (var part in new[] { parts[0], parts[parts.Length / 2] })
                yield return Shot(null, part.center.x, part.center.z, part.center.x + 4f, 0.5f, part.center.z + 5f);
            var wall = mirror.panes.First(p => Mathf.Abs(p.normal.y) < 0.1f);
            var glass = wall.parts[0].center;
            float level = glass.y > 3f ? glass.y - 1.6f : 0f;
            var at = glass + wall.normal * 1.1f + Vector3.Cross(wall.normal, Vector3.up) * 0.4f;
            yield return Shot(null, at.x, at.z, glass.x, glass.y - level, glass.z, level);

            var hostage = Mission.hostages[0].transform;
            var face = hostage.position + hostage.forward * 1.1f + hostage.right * 0.5f;
            yield return Shot(null, face.x, face.z, hostage.position.x, 1.3f, hostage.position.z, hostage.position.y);
            var enemy = Mission.enemies.First(e => e.gameObject.activeInHierarchy).transform;
            face = enemy.position + enemy.forward * 1.3f + enemy.right * 0.6f;
            yield return Shot(null, face.x, face.z, enemy.position.x, 1.5f, enemy.position.z, enemy.position.y);

            foreach (var part in gun) part.enabled = true;
            yield return Shot(null, 0f, -10f, -4f, 6f, 2f);
            Mission.sky.Apply(Daytime.Tag, Weather.Nebel);
            yield return Shot(null, 0f, -10f, -4f, 4f, 2f);
            Mission.sky.Apply(Daytime.Nacht, Weather.Klar);
            foreach (var other in Mission.enemies) Mission.sky.Equip(other);
            yield return Shot(null, face.x + enemy.forward.x * 2f, face.z + enemy.forward.z * 2f, enemy.position.x, 1.3f, enemy.position.z, enemy.position.y);
            SaveSheet("grafik_nah");
        }

        /// <summary>Zeit je Bild in der Auflösung der Projektleitung: je Qualitätsstufe und ohne einzelne Effekte. Gilt nur, wenn sonst nichts läuft.</summary>
        [UnityTest]
        [Category("Bildzeit")]
        public IEnumerator Bildzeit_messen()
        {
            Calm();
            yield return new WaitForSecondsRealtime(1.5f);
            var picture = new RenderTexture(3440, 1440, 24, RenderTextureFormat.ARGB32);
            var tiny = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1);
            var mirror = Mission.sky.GetComponent<Mirror>();
            var radiance = Mission.sky.GetComponent<Radiance>();
            Stand(-1f, 3f, new Vector3(3f, 0.6f, 9f));

            IEnumerator Take(string name, RenderTexture target)
            {
                Application.targetFrameRate = -1;
                Look.cam.targetTexture = target;
                yield return new WaitForSecondsRealtime(0.6f);
                var times = new float[60];
                for (int i = 0; i < times.Length; i++)
                {
                    float start = Time.realtimeSinceStartup;
                    yield return null;
                    // Ein Bildpunkt zurück in den Speicher erzwingt, dass die Grafikkarte fertig ist.
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    RenderTexture.active = null;
                    times[i] = (Time.realtimeSinceStartup - start) * 1000f;
                }
                System.Array.Sort(times);
                Debug.Log($"Bildzeit {name}: {times[times.Length / 2]:0.0} ms");
            }

            void Choose(Quality quality)
            {
                Settings.Now.quality = quality;
                Screenwork.Apply(Settings.Now);
            }

            foreach (Quality quality in System.Enum.GetValues(typeof(Quality)))
            {
                Choose(quality);
                yield return Take(quality.ToString(), picture);
            }
            Choose(Quality.Hoch);
            yield return Take("Hoch, winziges Bild (nur Prozessor)", tiny);
            mirror.enabled = false;
            yield return Take("Hoch, winziges Bild ohne Spiegel", tiny);
            yield return Take("Hoch ohne Spiegel", picture);
            mirror.enabled = true;
            radiance.enabled = false;
            foreach (var lamp in Mission.sky.GetComponentsInChildren<Light>()) if (lamp != Mission.sky.sun) lamp.shadows = LightShadows.None;
            yield return Take("Hoch ohne Lampenschatten", picture);
            radiance.enabled = true;

            var over = new GameObject("Messung").AddComponent<Volume>();
            over.priority = 90f;
            over.profile.Add<LightHaze>().steps.Override(0);
            yield return Take("Hoch ohne Lichtnebel", picture);
            over.profile.Add<ScreenSpaceReflectionVolumeSettings>().mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
            yield return Take("Hoch ohne Lichtnebel und Bildraumspiegelung", picture);
            over.profile.Add<MotionBlur>().intensity.Override(0f);
            yield return Take("Hoch ohne Nebel, Bildraumspiegelung, Unschärfe", picture);
            Object.Destroy(over.gameObject);
            Look.cam.targetTexture = null;
        }

        /// <summary>Spiegelnde Böden im Haus, der größte zuerst.</summary>
        static System.Collections.Generic.IEnumerable<Bounds> Inside(Mirror mirror)
        {
            var house = Mission.sky.inside;
            return mirror.panes.Where(p => p.normal.y > 0.9f && Mathf.Abs(p.offset) < 0.1f).SelectMany(p => p.parts)
                .Where(p => p.center.x > house.min.x + 1f && p.center.x < house.max.x - 1f && p.center.z > house.min.z + 1f && p.center.z < house.max.z - 1f)
                .OrderByDescending(p => p.size.x * p.size.z);
        }
    }
}
