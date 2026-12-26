using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Die sichtbare Form eines Gegenstands, dessen Kollision gröber ist als sein Aussehen, etwa eine Hecke in einem Quader. Kugeln und Blut landen
    /// damit auf dem, was man sieht, und nicht in der Luft daneben. Der Aufbau trägt sie ein (SkinBuilder), gerechnet wird nur bei einem Treffer.
    /// </summary>
    public sealed class Skin : MonoBehaviour
    {
        [System.Serializable]
        public struct Part
        {
            public Mesh mesh;
            public Matrix4x4 pose;
        }

        sealed class Shape
        {
            public Vector3[] Points;
            public int[] Corners;
            public Bounds Box;
        }

        const float Before = 0.03f;

        static readonly Dictionary<Mesh, Shape> shapes = new Dictionary<Mesh, Shape>();
        static readonly List<MeshFilter> views = new List<MeshFilter>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => shapes.Clear();

        [Tooltip("Teile, die in dieser Kollision zu sehen sind")] public Part[] parts = new Part[0];

        /// <summary>Verschiebt den Treffer auf die sichtbare Fläche. false: Hier geht es ungehindert vorbei.</summary>
        public static bool Find(ref RaycastHit hit, Vector3 way)
        {
            if (!hit.collider.TryGetComponent<Skin>(out var skin)) return true;
            float reach = Vector3.Distance(hit.point, Past(hit.collider, hit.point, way));
            if (!skin.Cast(hit.point - way * Before, way, reach + 2f * Before, out var point, out var normal)) return false;
            hit.distance += Vector3.Dot(point - hit.point, way);
            hit.point = point;
            hit.normal = normal;
            return true;
        }

        /// <summary>Wo ein Strahl die grobe Kollision wieder verlässt.</summary>
        public static Vector3 Past(Collider shape, Vector3 from, Vector3 way)
        {
            float far = shape.bounds.size.magnitude + 0.1f;
            return shape.Raycast(new Ray(from + way * far, -way), out var back, far) ? back.point : from;
        }

        /// <summary>Liegt an dieser Stelle eine sichtbare Fläche mit dieser Ausrichtung?</summary>
        public bool Under(Vector3 point, Vector3 normal) => Cast(point + normal * 0.05f, -normal, 0.07f, out _, out var found) && Vector3.Dot(found, normal) > 0.9f;

        public bool Cast(Vector3 from, Vector3 way, float reach, out Vector3 point, out Vector3 normal)
        {
            point = normal = default;
            float best = reach;
            foreach (var part in parts) Nearest(part.mesh, transform.localToWorldMatrix * part.pose, from, way, ref best, ref normal);
            point = from + way * best;
            return best < reach;
        }

        /// <summary>Dasselbe für ein bewegliches Körperteil: alles, was sichtbar an ihm hängt, aber nicht zum nächsten Teil gehört.</summary>
        public static bool CastBody(Hitbox bone, Vector3 from, Vector3 way, float reach, out Vector3 point, out Vector3 normal)
        {
            point = normal = default;
            float best = reach;
            bone.GetComponentsInChildren(views);
            foreach (var view in views)
                if (view.TryGetComponent<MeshRenderer>(out var look) && look.enabled && view.GetComponentInParent<Hitbox>() == bone) Nearest(view.sharedMesh, view.transform.localToWorldMatrix, from, way, ref best, ref normal);
            point = from + way * best;
            return best < reach;
        }

        static void Nearest(Mesh mesh, Matrix4x4 pose, Vector3 from, Vector3 way, ref float best, ref Vector3 normal)
        {
            if (mesh == null || !mesh.isReadable) return;
            if (!shapes.TryGetValue(mesh, out var shape)) shapes[mesh] = shape = new Shape { Points = mesh.vertices, Corners = mesh.triangles, Box = mesh.bounds };
            var back = pose.inverse;
            Vector3 at = back.MultiplyPoint3x4(from), along = back.MultiplyVector(way); // nicht normiert, so bleibt die Länge in Metern
            var box = shape.Box;
            box.Expand(0.002f);
            if (!box.Contains(at) && !(box.IntersectRay(new Ray(at, along), out float near) && near <= best * along.magnitude)) return;
            for (int i = 0; i < shape.Corners.Length; i += 3)
            {
                Vector3 a = shape.Points[shape.Corners[i]], ab = shape.Points[shape.Corners[i + 1]] - a, ac = shape.Points[shape.Corners[i + 2]] - a;
                var p = Vector3.Cross(along, ac);
                float area = Vector3.Dot(ab, p);
                if (area > -1e-12f && area < 1e-12f) continue;
                var t = at - a;
                float u = Vector3.Dot(t, p) / area;
                if (u < -1e-4f || u > 1.0001f) continue;
                var q = Vector3.Cross(t, ab);
                float v = Vector3.Dot(along, q) / area;
                if (v < -1e-4f || u + v > 1.0001f) continue;
                float distance = Vector3.Dot(ac, q) / area;
                if (distance < 0f || distance >= best) continue;
                best = distance;
                normal = back.transpose.MultiplyVector(Vector3.Cross(ab, ac)).normalized;
                if (Vector3.Dot(normal, way) > 0f) normal = -normal;
            }
        }
    }
}
