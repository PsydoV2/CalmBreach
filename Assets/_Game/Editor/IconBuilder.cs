using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>Fotografiert die echten Modelle als Symbole für Anzeige und Ausrüstungsmenü.</summary>
    public static class IconBuilder
    {
        const string Folder = "Assets/_Game/UI/Symbole";
        const int StudioLayer = 31;
        static readonly Vector3 Studio = new Vector3(0f, 500f, 0f);

        public static void Build(Arsenal arsenal)
        {
            Directory.CreateDirectory(Folder);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(l => l.type == LightType.Directional && l.enabled).ToArray();
            foreach (var light in lights) light.enabled = false;

            var key = new GameObject("Studiolicht").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(38f, 28f, 0f);
            key.intensity = 1.5f;
            key.color = Palette.Hex("FFF1DC");

            var done = new System.Collections.Generic.HashSet<AttachmentData>();
            foreach (var gun in arsenal.primaries.Concat(arsenal.secondaries).Append(arsenal.shotgun))
            {
                gun.icon = Item(gun, gun.name);
                gun.hudIcon = Outline(gun, gun.name);
                foreach (var fitting in gun.view.fittings)
                    if (fitting.part != null && done.Add(fitting.data))
                    {
                        fitting.data.icon = Photograph(gun, fitting.part, "Teil " + fitting.data.name, 256, 176, new Vector3(-14f, -52f, 0f), false);
                        EditorUtility.SetDirty(fitting.data);
                    }
            }
            foreach (var item in new HeldItem[] { arsenal.ram, arsenal.shield, arsenal.launcher })
            {
                item.icon = Item(item, item.name);
                item.hudIcon = Outline(item, item.name);
            }
            var outfit = arsenal.outfit;
            var front = new Vector3(-6f, 24f, 0f);
            outfit.vestIcons = outfit.vests.Select((v, i) => Photograph(outfit, v, "Weste " + (Vest)i, 256, 256, front, false)).ToArray();
            outfit.helmetIcons = outfit.helmets.Select((h, i) => Photograph(outfit, h, "Helm " + (Helmet)i, 256, 256, front, false)).ToArray();
            outfit.maskIcon = Photograph(outfit, outfit.mask, "Gasmaske", 256, 256, new Vector3(-6f, 58f, 0f), false);
            var hand = arsenal.grenades;
            hand.fragIcon = Photograph(hand, hand.fragModel, "Splittergranate", 160, 200, new Vector3(-8f, -60f, 0f), false);
            hand.flashIcon = Photograph(hand, hand.flashModel, "Blendgranate", 160, 200, new Vector3(-8f, -60f, 0f), false);
            hand.fragHudIcon = Photograph(hand, hand.fragModel, "Splittergranate Anzeige", 160, 200, new Vector3(0f, -90f, 0f), true);
            hand.smokeIcon = Photograph(hand, hand.smokeModel, "Rauchgranate", 160, 200, new Vector3(-8f, -60f, 0f), false);
            hand.smokeHudIcon = Photograph(hand, hand.smokeModel, "Rauchgranate Anzeige", 160, 200, new Vector3(0f, -90f, 0f), true);
            var charge = arsenal.charge;
            charge.icon = Photograph(charge, charge.pack, charge.name, 512, 224, new Vector3(-8f, 158f, 0f), false);
            charge.hudIcon = Photograph(charge, charge.pack, charge.name + " Anzeige", 384, 168, new Vector3(0f, 180f, 0f), true);
            hand.flashHudIcon = Photograph(hand, hand.flashModel, "Blendgranate Anzeige", 160, 200, new Vector3(0f, -90f, 0f), true);

            Object.DestroyImmediate(key.gameObject);
            foreach (var light in lights) light.enabled = true;
            RenderSettings.fog = fog;
        }

        static Texture2D Item(HeldItem item, string name) => Photograph(item, null, name, 512, 224, new Vector3(-6f, item is Shield ? -150f : -78f, 0f), false);
        static Texture2D Outline(HeldItem item, string name) => Photograph(item, null, name + " Anzeige", 384, 168, new Vector3(0f, item is Shield ? -150f : -90f, 0f), true);

        /// <summary>only: nur dieses Teil zeigen. flat: helle Graustufen, die sich in der Anzeige einfärben lassen.</summary>
        static Texture2D Photograph(HeldItem item, GameObject only, string name, int width, int height, Vector3 euler, bool flat)
        {
            var hidden = item.hands.Where(h => h != null).ToList();
            if (item is Weapon gun)
            {
                hidden.Add(gun.view.flash);
                foreach (var fitting in gun.view.fittings)
                {
                    if (fitting.reticle != null) hidden.Add(fitting.reticle.gameObject);
                    bool standard = gun.data.attachments.First(a => a.slot == fitting.data.slot) == fitting.data;
                    if (fitting.part != null && fitting.part != only && (only != null || !standard)) hidden.Add(fitting.part);
                }
                foreach (var laser in gun.GetComponentsInChildren<LaserSight>(true))
                {
                    hidden.Add(laser.dot.gameObject);
                    hidden.Add(laser.beam.gameObject);
                }
            }

            var stage = new GameObject("Studio").transform;
            var bounds = new Bounds();
            bool any = false;
            var turn = Quaternion.Euler(euler);
            foreach (var filter in item.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.transform;
                if (only != null && !source.IsChildOf(only.transform) || hidden.Any(h => source.IsChildOf(h.transform))) continue;
                var copy = new GameObject(filter.name) { layer = StudioLayer };
                copy.transform.SetParent(stage, false);
                var local = item.transform.worldToLocalMatrix * source.localToWorldMatrix;
                copy.transform.SetLocalPositionAndRotation(local.GetColumn(3), local.rotation);
                copy.transform.localScale = local.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            }
            if (only != null && item is not Outfit) KeepMainCluster(stage);
            stage.SetPositionAndRotation(Studio, turn);
            foreach (var renderer in stage.GetComponentsInChildren<MeshRenderer>())
            {
                if (any) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                any = true;
            }

            var camera = new GameObject("Studiokamera").AddComponent<Camera>();
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 1f);
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x * height / width) * 1.06f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4f;
            camera.cullingMask = 1 << StudioLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            var extra = camera.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            extra.renderShadows = false;

            var target = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });

            RenderTexture.active = target;
            var large = new Texture2D(width * 2, height * 2, TextureFormat.RGBA32, false);
            large.ReadPixels(new Rect(0, 0, width * 2, height * 2), 0, 0);
            RenderTexture.active = null;
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.SetPixels(Halve(large.GetPixels(), width, height, flat));

            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, image.EncodeToPNG());
            foreach (var trash in new Object[] { camera.gameObject, stage.gameObject, large, image, target }) Object.DestroyImmediate(trash);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.alphaIsTransparency || !importer.mipmapEnabled)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Entfernt abseits sitzende Kleinteile, etwa das Korn weit vor der Kimme. Sonst wird das Symbol winzig.</summary>
        static void KeepMainCluster(Transform stage)
        {
            var rest = stage.GetComponentsInChildren<MeshRenderer>().OrderByDescending(r => r.bounds.size.sqrMagnitude).ToList();
            if (rest.Count == 0) return;
            var cluster = rest[0].bounds;
            rest.RemoveAt(0);
            while (rest.FirstOrDefault(r => Near(cluster, r.bounds)) is { } next)
            {
                cluster.Encapsulate(next.bounds);
                rest.Remove(next);
            }
            foreach (var far in rest) Object.DestroyImmediate(far.gameObject);
        }

        static bool Near(Bounds cluster, Bounds other)
        {
            cluster.Expand(0.02f);
            return cluster.Intersects(other);
        }

        static Color[] Halve(Color[] large, int width, int height, bool flat)
        {
            var result = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var sum = Vector4.zero;
                    foreach (int at in new[] { 0, 1, width * 2, width * 2 + 1 })
                    {
                        var c = large[y * 2 * width * 2 + x * 2 + at];
                        sum += new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                    if (sum.w < 0.01f) continue;
                    var color = new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, sum.w / 4f);
                    if (flat)
                    {
                        // Umriss mit angedeuteten Kanten
                        float light = Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(color.grayscale * 2.2f));
                        color = new Color(light, light, light, color.a);
                    }
                    else
                    {
                        // Dunkler Stahl soll sich vom dunklen Menü abheben.
                        color.r = Mathf.Pow(color.r, 0.72f);
                        color.g = Mathf.Pow(color.g, 0.72f);
                        color.b = Mathf.Pow(color.b, 0.72f);
                    }
                    result[y * width + x] = color;
                }
            return result;
        }
    }
}
