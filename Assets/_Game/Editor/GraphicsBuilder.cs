using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Alles, was die Grafik über Netze und Materialien hinaus braucht: Oberflächen mischen, Renderer einrichten, Himmel des Schießstands.
    /// Findet in jeder fertigen Karte die Räume für Spiegelungen und die glatten Flächen, in denen man sich wirklich spiegelt.
    /// </summary>
    public static class GraphicsBuilder
    {
        const string Settings = "Assets/Settings/", Art = "Assets/_Game/Art/";
        const int MostRooms = 14, Grains = 1100;

        [MenuItem("CalmBreach/Nur Grafik einrichten")]
        public static void Prepare()
        {
            SurfaceMixer.Mix();
            var main = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings + "PC_Renderer.asset");
            Add<ScreenSpaceReflectionRendererFeature>(main, "Spiegelungen im Bild");
            Add<LightHazeFeature>(main, "Lichtnebel").shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "Lichtnebel.shader");
            var occlusion = new SerializedObject(main.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().First());
            occlusion.FindProperty("m_Settings.Intensity").floatValue = 1.1f;
            occlusion.FindProperty("m_Settings.Radius").floatValue = 0.45f;
            occlusion.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            occlusion.FindProperty("m_Settings.Falloff").floatValue = 60f;
            occlusion.ApplyModifiedPropertiesWithoutUndo();
            List(main);

            // Der Spiegel zeichnet den Raum ein zweites Mal, dort genügt das Nötigste.
            const string plainPath = Settings + "Spiegel_Renderer.asset";
            var plain = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(plainPath);
            if (plain == null)
            {
                plain = Object.Instantiate(main);
                plain.rendererFeatures.Clear();
                AssetDatabase.CreateAsset(plain, plainPath);
                List(plain);
            }

            var pipeline = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Settings + "PC_RPAsset.asset"));
            var renderers = pipeline.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = main;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = plain;
            pipeline.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            pipeline.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            pipeline.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 512;
            pipeline.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static T Add<T>(UniversalRendererData data, string name) where T : ScriptableRendererFeature
        {
            var feature = data.rendererFeatures.OfType<T>().FirstOrDefault();
            if (feature != null) return feature;
            feature = ScriptableObject.CreateInstance<T>();
            feature.name = name;
            AssetDatabase.AddObjectToAsset(feature, data);
            data.rendererFeatures.Add(feature);
            return feature;
        }

        /// <summary>Unity merkt sich die Zusätze ein zweites Mal als Nummern, beide Listen müssen passen.</summary>
        static void List(UniversalRendererData data)
        {
            foreach (var feature in data.rendererFeatures) EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            var list = new SerializedObject(data);
            var map = list.FindProperty("m_RendererFeatureMap");
            map.arraySize = data.rendererFeatures.Count;
            for (int i = 0; i < map.arraySize; i++)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out _, out long id);
                map.GetArrayElementAtIndex(i).longValue = id;
            }
            list.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Glänzende Flächen spiegeln, was im Bild zu sehen ist. Nur Glattes, sonst flimmert es.</summary>
        public static void Reflections(VolumeProfile profile)
        {
            var mirror = profile.Add<ScreenSpaceReflectionVolumeSettings>();
            mirror.name = "Spiegelungen";
            mirror.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly);
            mirror.minimumSmoothness.Override(0.38f);
            mirror.smoothnessFadeStart.Override(0.6f);
            mirror.normalFade.Override(0.1f);
            mirror.screenEdgeFadeDistance.Override(0.25f);
            mirror.clampReflectedColor.Override(true);
            mirror.maxColorValue.Override(6f);
            AssetDatabase.AddObjectToAsset(mirror, profile);
        }

        /// <summary>Der Schießstand hat kein Wetter, sein Himmel ist immer der klare Abend.</summary>
        public static Material RangeSky(Light sun)
        {
            const string path = Art + "Materials/Himmel Schießstand.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Art + "Himmel.shader")), path);
            sky.SetColor("_Top", Palette.Hex("8FA9C8"));
            sky.SetColor("_Horizon", Palette.Sky);
            sky.SetColor("_DiscColor", sun.color * 1.6f);
            sky.SetVector("_DiscDir", -sun.transform.forward);
            sky.SetFloat("_DiscSize", 2.3f);
            sky.SetFloat("_Halo", 0.4f);
            sky.SetFloat("_Clouds", 0.36f);
            sky.SetColor("_CloudColor", Color.Lerp(Palette.Sky, Color.white, 0.6f));
            EditorUtility.SetDirty(sky);
            return sky;
        }

        // --- Fertige Karte ----------------------------------------------------------

        /// <summary>Zuletzt, wenn alle Wände stehen.</summary>
        public static void Finish(Transform lights, Bounds inside)
        {
            Physics.SyncTransforms();
            var radiance = lights.gameObject.AddComponent<Radiance>();
            radiance.rooms = Rooms(inside);
            radiance.grains = Dust();
            const string path = Art + "Materials/Schwebstaub.mat";
            radiance.dust = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (radiance.dust == null) AssetDatabase.CreateAsset(radiance.dust = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Art + "Schwebstaub.shader")), path);
            var mirror = lights.gameObject.AddComponent<Mirror>();
            mirror.panes = Panes();
            Debug.Log($"Grafik: {radiance.rooms.Length} Räume, {mirror.panes.Length} Spiegelebenen mit {mirror.panes.Sum(p => p.parts.Length)} Teilen");
        }

        static Mesh Dust()
        {
            const string path = Art + "Meshes/Schwebstaub.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var random = new System.Random(11);
            var points = new List<Vector3>();
            var corners = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i < Grains; i++)
            {
                var at = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                int first = points.Count;
                for (int c = 0; c < 4; c++)
                {
                    points.Add(at);
                    corners.Add(new Vector2(c % 3 == 0 ? -1f : 1f, c < 2 ? -1f : 1f));
                }
                faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            mesh = new Mesh { name = "Schwebstaub" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(faces, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12f); // der Shader verteilt die Körner um die Kamera
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        const int Walls = Layers.ShotMask & ~(1 << Layers.Target);

        /// <summary>Tastet das Haus knapp über Türhöhe ab. Möbel stören dort nicht, und der Sturz schließt offene Türen.</summary>
        static Bounds[] Rooms(Bounds inside)
        {
            const float grid = 1.1f, above = 2.2f, farthest = 45f;
            var found = new List<Bounds>();
            for (float y = inside.min.y + 1f; y < inside.max.y; y += 1.4f)
                for (float x = inside.min.x + grid * 0.5f; x < inside.max.x; x += grid)
                    for (float z = inside.min.z + grid * 0.5f; z < inside.max.z; z += grid)
                    {
                        if (!Physics.Raycast(new Vector3(x, y, z), Vector3.down, out var floor, 1.6f, Walls, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.95f) continue;
                        var eye = floor.point + Vector3.up * above;
                        if (Physics.CheckSphere(eye, 0.1f, Walls, QueryTriggerInteraction.Ignore)) continue;
                        if (!Physics.Raycast(eye, Vector3.up, out var ceiling, 14f, Walls, QueryTriggerInteraction.Ignore)) continue;
                        float Wall(Vector3 way)
                        {
                            var side = Vector3.Cross(way, Vector3.up) * 0.35f;
                            float reach = farthest;
                            for (int i = -1; i <= 1; i++)
                                if (Physics.Raycast(eye + side * i, way, out var hit, farthest, Walls, QueryTriggerInteraction.Ignore)) reach = Mathf.Min(reach, hit.distance);
                            return reach;
                        }
                        var low = new Vector3(Mathf.Max(inside.min.x, x - Wall(Vector3.left)), floor.point.y, Mathf.Max(inside.min.z, z - Wall(Vector3.back)));
                        var high = new Vector3(Mathf.Min(inside.max.x, x + Wall(Vector3.right)), ceiling.point.y, Mathf.Min(inside.max.z, z + Wall(Vector3.forward)));
                        if (low.x >= high.x || low.z >= high.z) continue;
                        var room = new Bounds();
                        room.SetMinMax(low, high);
                        found.Add(room);
                    }
            float Size(Bounds b) => b.size.x * b.size.y * b.size.z;
            // Derselbe Raum wird oft gefunden. Was am häufigsten vorkommt und am größten ist, zählt zuerst.
            var ranked = found.GroupBy(b => (Mathf.RoundToInt(b.min.x * 2f), Mathf.RoundToInt(b.min.y * 2f), Mathf.RoundToInt(b.min.z * 2f), Mathf.RoundToInt(b.max.x * 2f), Mathf.RoundToInt(b.max.z * 2f)))
                .Select(g => (box: g.First(), votes: g.Count())).Where(r => r.votes > 1 && r.box.size.x * r.box.size.z > 4f).OrderByDescending(r => r.votes);
            var rooms = new List<Bounds>();
            foreach (var (box, _) in ranked)
            {
                bool known = rooms.Any(r =>
                {
                    var shared = new Bounds();
                    shared.SetMinMax(Vector3.Max(r.min, box.min), Vector3.Min(r.max, box.max));
                    var s = shared.size;
                    return s.x > 0f && s.y > 0f && s.z > 0f && Size(shared) > Size(box) * 0.45f;
                });
                if (!known) rooms.Add(box);
                if (rooms.Count == MostRooms) break;
            }
            return rooms.OrderByDescending(Size).ToArray();
        }

        /// <summary>Ebene Flächen aus spiegelndem Material, nach Ebenen sortiert und in Felder von drei Metern geteilt.</summary>
        static Mirror.Pane[] Panes()
        {
            const float cell = 3f;
            var planes = new Dictionary<(int, int, int, int), (Vector3 normal, float offset, float area, Dictionary<(int, int, int), Bounds> parts)>();
            foreach (var view in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (view.sharedMaterial == null || !view.sharedMaterial.IsKeywordEnabled("_SPIEGEL") || !view.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                bool glass = view.sharedMaterial.name == "Spiegel";
                var points = filter.sharedMesh.vertices.Select(view.transform.TransformPoint).ToArray();
                var faces = filter.sharedMesh.triangles;
                for (int i = 0; i < faces.Length; i += 3)
                {
                    Vector3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]], cross = Vector3.Cross(b - a, c - a);
                    float area = cross.magnitude * 0.5f;
                    if (area < 0.02f) continue;
                    var normal = cross / (area * 2f);
                    if (glass ? Mathf.Abs(normal.y) > 0.1f : normal.y < 0.99f) continue;
                    if (glass && Physics.CheckSphere((a + b + c) / 3f + normal * 0.06f, 0.01f, Walls, QueryTriggerInteraction.Ignore)) continue; // Rückseite an der Wand
                    float offset = -Vector3.Dot(normal, a);
                    var key = (Mathf.RoundToInt(normal.x * 20f), Mathf.RoundToInt(normal.y * 20f), Mathf.RoundToInt(normal.z * 20f), Mathf.RoundToInt(offset * 25f));
                    if (!planes.TryGetValue(key, out var plane)) plane = (normal, offset, 0f, new Dictionary<(int, int, int), Bounds>());
                    var middle = (a + b + c) / 3f;
                    var field = (Mathf.FloorToInt(middle.x / cell), Mathf.FloorToInt(middle.y / cell), Mathf.FloorToInt(middle.z / cell));
                    if (!plane.parts.TryGetValue(field, out var part)) part = new Bounds(a, Vector3.zero);
                    part.Encapsulate(a);
                    part.Encapsulate(b);
                    part.Encapsulate(c);
                    plane.parts[field] = part;
                    plane.area += area;
                    planes[key] = plane;
                }
            }
            return planes.Values.Where(p => p.area > (p.normal.y > 0.9f ? 2.5f : 0.3f))
                .Select(p => new Mirror.Pane { normal = p.normal, offset = p.offset, parts = p.parts.Values.ToArray() }).ToArray();
        }
    }
}
