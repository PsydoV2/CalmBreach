using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Findet Kollisionen, die deutlich von dem abweichen, was man sieht, und gibt ihnen die sichtbare Form mit (Skin).</summary>
    public static class SkinBuilder
    {
        const int Samples = 220;
        const float Slack = 0.025f, Tolerated = 0.012f, Inside = 0.25f;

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
                if (own != null && own.sharedMesh != null && shape is MeshCollider exact && !exact.convex && exact.sharedMesh == own.sharedMesh) continue;
                // Quader sind genau, nur stark gerundete wie Polster nicht. Dafür genügt ihr eigenes Mesh.
                bool alone = own != null && own.sharedMesh != null && shape is BoxCollider && own.sharedMesh.name.StartsWith("Box_");

                var around = shape.bounds;
                around.Expand(2f * Slack);
                var parts = new List<Skin.Part>();
                for (int i = 0; i < views.Length; i++)
                    if (alone ? views[i].gameObject == shape.gameObject : boxes[i].Intersects(around) && Belongs(boxes[i], shape.bounds)) parts.Add(new Skin.Part { mesh = views[i].GetComponent<MeshFilter>().sharedMesh, pose = shape.transform.worldToLocalMatrix * views[i].transform.localToWorldMatrix });
                if (parts.Count == 0) continue; // unsichtbare Sperre, die hat mit dem Aussehen nichts zu tun

                var skin = shape.gameObject.AddComponent<Skin>();
                skin.parts = parts.ToArray();
                if (Loose(shape, skin, random) < Tolerated) Object.DestroyImmediate(skin);
            }
        }

        /// <summary>Was auf einem Boden steht oder an einer Wand hängt, berührt sie nur und gehört nicht dazu.</summary>
        static bool Belongs(Bounds view, Bounds shape)
        {
            const float thin = 0.01f; // auch Flächen ohne Dicke zählen
            view.Expand(thin);
            shape.Expand(thin);
            var shared = Vector3.Min(view.max, shape.max) - Vector3.Max(view.min, shape.min);
            if (shared.x <= 0f || shared.y <= 0f || shared.z <= 0f) return false;
            float common = shared.x * shared.y * shared.z;
            return common > Inside * view.size.x * view.size.y * view.size.z || common > Inside * shape.size.x * shape.size.y * shape.size.z;
        }

        static readonly Collider[] close = new Collider[8];

        /// <summary>Steht hier etwas anderes davor, trifft auch niemand die Stelle.</summary>
        static bool Covered(Collider shape, Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point, 0.02f, close, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (close[i] != shape) return true;
            return false;
        }

        /// <summary>Anteil der erreichbaren Oberfläche, an dem nichts zu sehen ist.</summary>
        static float Loose(Collider shape, Skin skin, System.Random random)
        {
            float Next() => (float)random.NextDouble() * 2f - 1f;
            int hits = 0, empty = 0;
            float far = shape.bounds.size.magnitude + 1f;
            // Bei Böden zählt nur die Oberseite, darunter sieht sie niemand.
            bool floor = shape.bounds.size.y < 0.4f && Mathf.Min(shape.bounds.size.x, shape.bounds.size.z) > 1.5f;
            for (int i = 0; i < Samples; i++)
            {
                var way = new Vector3(Next(), Next(), Next()).normalized;
                var goal = shape.bounds.center + Vector3.Scale(shape.bounds.extents, new Vector3(Next(), Next(), Next()));
                if (!shape.Raycast(new Ray(goal - way * far, way), out var hit, 2f * far) || floor && hit.normal.y < 0.5f || Covered(shape, hit.point + hit.normal * 0.04f)) continue;
                hits++;
                if (!skin.Cast(hit.point + hit.normal * 0.06f, -hit.normal, 0.06f + Slack, out _, out _)) empty++;
            }
            return hits == 0 ? 0f : empty / (float)hits;
        }
    }
}
