using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Zeichnet die Grundrisse für die Einsatzauswahl direkt aus der fertigen Karte ab, solange noch jedes Teil einzeln steht.</summary>
    public static partial class RangeBuilder
    {
        const int PlanDots = 10; // Bildpunkte je Meter

        static readonly Color32 PlanNothing = new Color32(24, 31, 38, 0), PlanFloor = new Color32(52, 63, 73, 255), PlanWall = new Color32(236, 224, 200, 255), PlanGlass = new Color32(110, 178, 176, 255),
            PlanThing = new Color32(80, 93, 104, 255), PlanStep = new Color32(150, 146, 134, 255), PlanDoor = new Color32(196, 150, 66, 255);

        static void DrawPlans(MissionInfo info, string asset, Bounds inside, int floors)
        {
            Physics.SyncTransforms();
            var fuse = Object.FindAnyObjectByType<FuseBox>().transform.position;
            info.fuseBox = new Vector2(fuse.x, fuse.z);
            info.house = Rect.MinMaxRect(inside.min.x - 0.4f, inside.min.z - 0.4f, inside.max.x + 0.4f, inside.max.z + 0.4f);
            var grounds = info.house;
            foreach (var at in info.starts.Select(s => new Vector2(s.position.x, s.position.z)).Append(info.fuseBox))
                grounds = Rect.MinMaxRect(Mathf.Min(grounds.xMin, at.x - 1.6f), Mathf.Min(grounds.yMin, at.y - 1.6f), Mathf.Max(grounds.xMax, at.x + 1.6f), Mathf.Max(grounds.yMax, at.y + 1.6f));
            info.grounds = grounds;

            // Türen und Tore in der Außenwand
            bool Outside(Vector3 p) => p.y < 1.6f && (Mathf.Abs(p.x - inside.min.x) < 0.7f || Mathf.Abs(p.x - inside.max.x) < 0.7f || Mathf.Abs(p.z - inside.min.z) < 0.7f || Mathf.Abs(p.z - inside.max.z) < 0.7f);
            var ways = Object.FindObjectsByType<Door>().Select(d => d.leaf.GetComponentInChildren<Renderer>().bounds.center).ToList();
            ways.AddRange(Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("Rolltor ")).Select(t => t.position + Vector3.up));
            info.entrances = ways.Where(Outside).Select(p => new Vector2(p.x, p.z)).ToArray();

            info.plans = Enumerable.Range(0, floors).Select(f => DrawFloor($"{asset} Grundriss {f}", f == 0 ? info.grounds : info.house, f * Storey)).ToArray();
        }

        static Texture2D DrawFloor(string name, Rect area, float level)
        {
            int width = Mathf.RoundToInt(area.width * PlanDots), height = Mathf.RoundToInt(area.height * PlanDots);
            var dots = new Color32[width * height];
            var near = new Collider[24];
            var below = new RaycastHit[24];
            int mask = ~((1 << Layers.Target) | (1 << Layers.Player) | (1 << Layers.Debris));
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var at = new Vector3(area.xMin + (x + 0.5f) / PlanDots, level, area.yMin + (y + 0.5f) / PlanDots);
                    dots[y * width + x] = DotAt(at, near, below, mask);
                }
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.SetPixels32(dots);
            string path = $"Assets/_Game/UI/Einsätze/{name}.png";
            System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color32 DotAt(Vector3 at, Collider[] near, RaycastHit[] below, int mask)
        {
            var half = Vector3.one * 0.05f;
            bool thing = false, door = false, glass = false;
            foreach (float up in new[] { 1.5f, 0.5f })
            {
                int count = Physics.OverlapBoxNonAlloc(at + Vector3.up * up, half, near, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var hit = near[i];
                    if (hit.GetComponentInParent<Door>()) door = true;
                    else if (hit.GetComponentInParent<GlassWall>() || hit.GetComponentInParent<Breakable>() is { glass: true }) glass = true;
                    else if (Indoors(hit.transform)) thing = true;
                    else if (up > 1f && Built(hit.transform) && !Climbs(hit.transform)) return PlanWall;
                }
            }
            if (door) return PlanDoor;
            if (glass) return PlanGlass;
            bool floor = false;
            int hits = Physics.RaycastNonAlloc(at + Vector3.up * (Storey - 0.35f), Vector3.down, below, Storey, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var part = below[i].transform;
                float height = below[i].point.y - at.y;
                if (Climbs(part) is { } stairs && height > 0.06f) return Mathf.Repeat(stairs.InverseTransformPoint(at).z, 0.4f) < 0.2f ? PlanStep : PlanFloor;
                if (Mathf.Abs(height) < 0.3f && (Built(part) || Indoors(part))) floor = true;
            }
            return thing && floor ? PlanThing : floor ? PlanFloor : PlanNothing;
        }

        static bool Indoors(Transform part) => part.root.name == "Einrichtung";
        static bool Built(Transform part) => part.root.name is "Haus" or "Hotel" or "Kontor" or "Halle" or "Institut";

        static Transform Climbs(Transform part)
        {
            for (; part != null; part = part.parent)
                if (part.name == "Treppe") return part;
            return null;
        }
    }
}
