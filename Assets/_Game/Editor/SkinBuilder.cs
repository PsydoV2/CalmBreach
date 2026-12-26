using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Findet Kollisionen, die deutlich von dem abweichen, was man sieht, und gibt ihnen die sichtbare Form mit (Skin).</summary>
    public static class SkinBuilder
    {
        const int Samples = 90;
        const float Slack = 0.025f, Tolerated = 0.03f;

        /// <summary>Vor dem Zusammenfassen der Meshes aufrufen, danach gibt es die Teile einzeln nicht mehr.</summary>
        public static void Mark(GameObject root)
        {
            Physics.SyncTransforms();
            var views = root.GetComponentsInChildren<MeshRenderer>().Where(v => v.enabled && v.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null).ToArray();
            var boxes = views.Select(v => v.bounds).ToArray();
            var random = new System.Random(5);
            foreach (var shape in root.GetComponentsInChildren<Collider>())
            {
                if (!shape.enabled || shape.isTrigger || shape.attachedRigidbody != null || ((1 << shape.gameObject.layer) & Layers.ShotMask) == 0 || shape.gameObject.layer == Layers.Target) continue;
                if (shape.TryGetComponent<PerforatedPanel>(out _) || shape.TryGetComponent<Skin>(out _) || shape.GetComponentInParent<IHittable>() != null) continue;
                var own = shape.GetComponent<MeshFilter>();
                if (own != null && own.sharedMesh != null && (shape is BoxCollider && own.sharedMesh.name.StartsWith("Box_") || shape is MeshCollider exact && !exact.convex && exact.sharedMesh == own.sharedMesh)) continue;

                var around = shape.bounds;
                around.Expand(2f * Slack);
                var parts = new List<Skin.Part>();
                for (int i = 0; i < views.Length; i++)
                    if (boxes[i].Intersects(around)) parts.Add(new Skin.Part { mesh = views[i].GetComponent<MeshFilter>().sharedMesh, pose = shape.transform.worldToLocalMatrix * views[i].transform.localToWorldMatrix });
                if (parts.Count == 0) continue; // unsichtbare Sperre, die hat mit dem Aussehen nichts zu tun

                var skin = shape.gameObject.AddComponent<Skin>();
                skin.parts = parts.ToArray();
                if (Loose(shape, skin, random) < Tolerated) Object.DestroyImmediate(skin);
            }
        }

        /// <summary>Anteil der Oberfläche, an dem nichts zu sehen ist.</summary>
        static float Loose(Collider shape, Skin skin, System.Random random)
        {
            float Next() => (float)random.NextDouble() * 2f - 1f;
            int hits = 0, empty = 0;
            float far = shape.bounds.size.magnitude + 1f;
            for (int i = 0; i < Samples; i++)
            {
                var way = new Vector3(Next(), Next(), Next()).normalized;
                var goal = shape.bounds.center + Vector3.Scale(shape.bounds.extents, new Vector3(Next(), Next(), Next()));
                if (!shape.Raycast(new Ray(goal - way * far, way), out var hit, 2f * far)) continue;
                hits++;
                if (!skin.Cast(hit.point + hit.normal * 0.06f, -hit.normal, 0.06f + Slack, out _, out _)) empty++;
            }
            return hits == 0 ? 0f : empty / (float)hits;
        }
    }
}
