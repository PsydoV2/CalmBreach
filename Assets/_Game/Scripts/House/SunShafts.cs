using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Sichtbare Lichtbahnen hinter Fenstern und Oberlichtern. Sky meldet jeden neuen Sonnenstand, die Bahnen folgen seiner Richtung
    /// und Farbe. Bei Regen und Nebel gibt es keine.
    /// </summary>
    public sealed class SunShafts : MonoBehaviour
    {
        /// <summary>Halbe Breite und halbe Höhe als Vektoren. Kreuzprodukt across x up zeigt ins Haus.</summary>
        [System.Serializable]
        public struct Opening
        {
            public Vector3 center, across, up;
        }

        const float Reach = 19f;

        public Opening[] openings;
        [Tooltip("Der erste Kasten ist das ganze Gebäude, die anderen sind Räume darin. An ihren Grenzen endet das Licht")] public Bounds[] rooms;
        public MeshFilter visual;
        [Range(0f, 0.3f)] public float strength = 0.036f;

        Mesh mesh;

        /// <summary>false: Der Lichtnebel übernimmt, das Netz bleibt unsichtbar.</summary>
        public bool Painted { set => visual.GetComponent<MeshRenderer>().enabled = value; }
        public bool Showing => mesh != null && mesh.vertexCount > 0;

        public void Show(Light sun, Weather weather)
        {
            if (mesh == null) visual.sharedMesh = mesh = new Mesh { name = "Lichtbahnen", hideFlags = HideFlags.DontSave };
            mesh.Clear();
            var way = sun.transform.forward;
            if (weather != Weather.Klar || way.y > -0.1f) return;

            var points = new List<Vector3>();
            var colors = new List<Color>();
            var faces = new List<int>();
            var bright = sun.color * (strength * Mathf.Min(1f, sun.intensity * sun.intensity / 5f));
            foreach (var opening in openings)
            {
                if (Vector3.Dot(way, Vector3.Cross(opening.across, opening.up).normalized) < 0.15f) continue;
                // Drei Hüllen ineinander machen den Rand weicher.
                foreach (float width in new[] { 1f, 0.86f, 0.66f })
                {
                    int first = points.Count;
                    for (int i = 0; i <= 4; i++)
                    {
                        var corner = opening.center + opening.across * ((i % 4 == 0 || i % 4 == 3 ? -1f : 1f) * width) + opening.up * ((i % 4 < 2 ? -1f : 1f) * width);
                        float length = Length(corner, way);
                        for (int end = 0; end < 2; end++)
                        {
                            points.Add(visual.transform.InverseTransformPoint(corner + way * (length * end)));
                            float left = 1f - length * end / Reach;
                            colors.Add(new Color(bright.r, bright.g, bright.b, end == 0 ? 1f : left * left));
                        }
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        int a = first + i * 2;
                        faces.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                    }
                }
            }
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>Bis zur ersten Wand: aus dem Raum heraus, in dem das Fenster liegt, oder in einen anderen hinein.</summary>
        float Length(Vector3 from, Vector3 way)
        {
            float length = Reach;
            var start = from + way * 0.4f;
            foreach (var room in rooms)
            {
                float enter = float.NegativeInfinity, leave = float.PositiveInfinity;
                for (int axis = 0; axis < 3; axis++)
                {
                    float a = (room.min[axis] - from[axis]) / way[axis], b = (room.max[axis] - from[axis]) / way[axis];
                    enter = Mathf.Max(enter, Mathf.Min(a, b));
                    leave = Mathf.Min(leave, Mathf.Max(a, b));
                }
                if (leave <= Mathf.Max(enter, 0f)) continue;
                length = Mathf.Min(length, room.Contains(start) ? leave : enter);
            }
            return Mathf.Max(0f, length);
        }

        /// <summary>Für den Editor: Die Bahnen entstehen erst im Spiel und gehören nicht in die Szene.</summary>
        public void Clear()
        {
            visual.sharedMesh = null;
            if (mesh != null) DestroyImmediate(mesh);
        }

        void OnDestroy() => Clear();
    }
}
