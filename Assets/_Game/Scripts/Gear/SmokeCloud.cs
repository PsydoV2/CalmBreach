using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Rauch einer Granate. Er breitet sich Zelle für Zelle aus, bleibt also vor Wänden und geschlossenen Türen stehen und quillt durch offene.
    /// Die Zellen entscheiden, wer wen sieht, gezeichnet werden wenige große Ballen, die jeweils bis zur nächsten Wand reichen.
    /// </summary>
    public sealed class SmokeCloud : MonoBehaviour
    {
        const float Cell = 0.5f;
        const float Apart = 0.95f, Wide = 1.02f;
        const float SettleTime = 1.6f;
        /// <summary>So viele Meter dichter Rauch verdecken alles.</summary>
        const float Opaque = 1.15f;
        const int MaxPuffs = 256;
        const int SolidMask = ~((1 << Layers.Player) | (1 << Layers.Target) | (1 << Layers.Debris) | (1 << 2));

        [Tooltip("Umschließt eine Kugel mit Radius 1")] public Mesh shape;
        [Tooltip("Ballen vor der Kamera")] public Material outside;
        [Tooltip("Ballen, in denen die Kamera steckt")] public Material inside;
        public Color color = new Color(0.86f, 0.85f, 0.82f);
        [Tooltip("Tränengas: reizt jeden ohne Maske")] public bool gas;
        [Tooltip("Wie dicht er ist. 1 = nach gut einem Meter ist nichts mehr zu sehen")] [Range(0.05f, 1f)] public float veil = 1f;
        [Tooltip("Rauminhalt in Zellen von einem halben Meter")] [Min(10)] public int cells = 380;
        [Min(0.5f)] public float growTime = 5f;
        [Tooltip("Ab dann vergeht der Rauch")] [Min(0f)] public float holdTime = 14f;
        [Min(0.1f)] public float fadeTime = 4.5f;
        [Tooltip("So schnell bläht sich ein Ballen auf")] [Min(0.1f)] public float swell = 1.5f;

        sealed class Puff
        {
            public Vector3 Center, Size, Speed;
            public float Born, Seed;
            public Color Light, Wanted;
            public bool Lit;
        }

        static readonly List<SmokeCloud> all = new List<SmokeCloud>();
        static readonly List<(float distance, Puff puff, float alpha)> order = new List<(float, Puff, float)>();
        static readonly List<Light> lamps = new List<Light>();
        static readonly Matrix4x4[] places = new Matrix4x4[MaxPuffs];
        static readonly Vector4[] tints = new Vector4[MaxPuffs];
        static readonly Vector3Int[] Sides = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back };
        static readonly int Tint = Shader.PropertyToID("_Tint"), Density = Shader.PropertyToID("_Density");
        static MaterialPropertyBlock block;
        static float lampsAt;

        readonly Dictionary<Vector3Int, float> filled = new Dictionary<Vector3Int, float>();
        readonly List<(Vector3Int cell, float cost)> border = new List<(Vector3Int, float)>();
        readonly HashSet<Vector3Int> known = new HashSet<Vector3Int>();
        readonly List<Puff> puffs = new List<Puff>();
        Vector3 origin;
        float startedAt;
        Bounds bounds;
        int lightNext;

        public static IReadOnlyList<SmokeCloud> All => all;
        public int Filled => filled.Count;
        public int Puffs => puffs.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            all.Clear();
            lamps.Clear();
            block = null;
            lampsAt = 0f;
        }

        /// <summary>Räumt jeden Rauch samt Dosen weg.</summary>
        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--) Destroy(all[i].gameObject);
            all.Clear();
        }

        /// <summary>Ausströmen beginnt. can bleibt liegen, bis der Rauch verflogen ist.</summary>
        public void Begin(Transform can)
        {
            origin = transform.position;
            if (can != null) can.SetParent(transform, true);
            startedAt = Time.time;
            bounds = new Bounds(origin, Vector3.one);
            known.Add(Vector3Int.zero);
            border.Add((Vector3Int.zero, 0f));
            all.Add(this);
        }

        /// <summary>Staubstoß nach einer Sprengung. Er nimmt niemandem die Sicht und verfliegt schnell.</summary>
        public void Billow(Vector3 way, Color dust, int count)
        {
            origin = transform.position;
            startedAt = Time.time;
            bounds = new Bounds(origin, Vector3.one * 7f);
            color = dust;
            for (int i = 0; i < count; i++)
            {
                var at = Vector3.ProjectOnPlane(Random.insideUnitSphere, way) * 0.45f + Vector3.up * Random.Range(-0.7f, 0.6f);
                puffs.Add(new Puff
                {
                    Center = origin + at, Size = Vector3.one * Random.Range(0.4f, 0.85f), Born = Time.time, Seed = Random.value * 100f,
                    Speed = way * ((i % 3 == 0 ? -1f : 1f) * Random.Range(0.8f, 3.6f)) + Random.insideUnitSphere * 0.7f
                });
            }
            all.Add(this);
        }

        void OnDestroy() => all.Remove(this);

        float Age => Time.time - startedAt;
        float Remaining => 1f - Mathf.SmoothStep(0f, 1f, (Age - holdTime) / fadeTime);

        // --- Dichte ------------------------------------------------------------

        /// <summary>0 = klare Luft, 1 = voller Rauch.</summary>
        public static float At(Vector3 point)
        {
            float sum = 0f;
            foreach (var cloud in all) sum += cloud.Thickness(point);
            return sum;
        }

        /// <summary>So viel Tränengas liegt an dieser Stelle in der Luft, 0 bis 1.</summary>
        public static float GasAt(Vector3 point) => GasAt(point, out _);

        /// <summary>from: Mitte der Wolke, von dort weht es her.</summary>
        public static float GasAt(Vector3 point, out Vector3 from)
        {
            float most = 0f;
            from = point;
            foreach (var cloud in all)
            {
                if (!cloud.gas || !cloud.bounds.Contains(point)) continue;
                float here = cloud.Thickness(point);
                if (here <= most) continue;
                most = here;
                from = cloud.origin;
            }
            return most;
        }

        float Thickness(Vector3 point)
        {
            var way = (point - origin) / Cell;
            var cell = new Vector3Int(Mathf.RoundToInt(way.x), Mathf.RoundToInt(way.y), Mathf.RoundToInt(way.z));
            return filled.TryGetValue(cell, out float since) ? Mathf.Clamp01((Time.time - since) / SettleTime) * Remaining : 0f;
        }

        /// <summary>So viel Rauch liegt dazwischen, dass niemand hindurchsieht.</summary>
        public static bool Blocks(Vector3 from, Vector3 to)
        {
            if (all.Count == 0) return false;
            var way = to - from;
            float length = way.magnitude, sum = 0f;
            foreach (var cloud in all)
            {
                if (!cloud.bounds.Contains(from) && !(cloud.bounds.IntersectRay(new Ray(from, way), out float enter) && enter < length)) continue;
                const float step = 0.25f;
                for (float at = step * 0.5f; at < length; at += step)
                {
                    sum += cloud.Thickness(from + way * (at / length)) * step * cloud.veil;
                    if (sum > Opaque) return true;
                }
            }
            return false;
        }

        // --- Ausbreiten ----------------------------------------------------------

        void Update()
        {
            if (Age > holdTime + fadeTime)
            {
                Destroy(gameObject);
                return;
            }
            foreach (var puff in puffs)
            {
                if (puff.Speed == Vector3.zero) continue;
                puff.Center += puff.Speed * Time.deltaTime;
                puff.Speed *= Mathf.Exp(-2.6f * Time.deltaTime);
            }
            // Erst schnell, dann immer ruhiger
            float part = Mathf.Clamp01(Age / growTime);
            int wanted = Mathf.CeilToInt(cells * (1f - (1f - part) * (1f - part)));
            for (int i = 0; i < 24 && filled.Count < wanted && border.Count > 0; i++) Spread();
        }

        void Spread()
        {
            int best = 0;
            for (int i = 1; i < border.Count; i++)
                if (border[i].cost < border[best].cost) best = i;
            var cell = border[best].cell;
            border[best] = border[border.Count - 1];
            border.RemoveAt(border.Count - 1);

            var center = Center(cell);
            filled[cell] = Time.time;
            bounds.Encapsulate(new Bounds(center, Vector3.one * Cell));
            foreach (var side in Sides)
            {
                var next = cell + side;
                if (known.Contains(next) || Walled(center, Center(next))) continue;
                known.Add(next);
                // Rauch steigt zuerst und legt sich dann in die Breite.
                var way = new Vector3(next.x, next.y * (next.y > 0 ? 0.85f : 1.2f), next.z);
                border.Add((next, way.magnitude + Mathf.PerlinNoise(next.x * 0.7f + 40f, next.z * 0.7f + next.y + 40f) * 0.8f));
            }
            if (puffs.Count >= MaxPuffs) return;
            foreach (var puff in puffs)
                if ((puff.Center - center).sqrMagnitude < Apart * Apart) return;
            puffs.Add(Grow(center));
        }

        Vector3 Center(Vector3Int cell) => origin + (Vector3)cell * Cell;

        static bool Walled(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, out var hit, SolidMask, QueryTriggerInteraction.Ignore) && !(hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point));

        /// <summary>Ein Ballen füllt den Platz bis zur nächsten Wand und ragt nie ins Nebenzimmer.</summary>
        static Puff Grow(Vector3 center)
        {
            var size = Vector3.one * Wide;
            for (int axis = 0; axis < 3; axis++)
            {
                var way = Vector3.zero;
                way[axis] = 1f;
                float ahead = Room(center, way, axis), behind = Room(center, -way, axis);
                size[axis] = Mathf.Max(0.3f, (ahead + behind) * 0.5f);
                center[axis] += (ahead - behind) * 0.5f;
            }
            return new Puff { Center = center, Size = size, Born = Time.time, Seed = Random.value * 100f };
        }

        static float Room(Vector3 from, Vector3 way, int axis)
        {
            // Möbel begrenzen den Rauch nicht, nur Wände, Türen, Boden und Decke.
            foreach (var hit in Physics.RaycastAll(from, way, Wide, SolidMask, QueryTriggerInteraction.Ignore))
            {
                var size = hit.collider.bounds.size;
                if (axis == 1 ? size.x > 1.5f && size.z > 1.5f : size.y > 1.7f) return hit.distance;
            }
            return Wide;
        }

        // --- Zeichnen ----------------------------------------------------------------

        void LateUpdate()
        {
            Shine();
            if (all.Count > 0 && all[0] == this) Draw();
        }

        static void Draw()
        {
            order.Clear();
            var eye = DoorCamera.Eye.transform.position;
            var area = all[0].bounds;
            foreach (var cloud in all)
            {
                area.Encapsulate(cloud.bounds);
                float left = cloud.Remaining * cloud.veil;
                foreach (var puff in cloud.puffs) order.Add(((puff.Center - eye).sqrMagnitude, puff, left * (1f - Mathf.Exp(-(Time.time - puff.Born) * cloud.swell))));
            }
            order.Sort((a, b) => b.distance.CompareTo(a.distance));
            area.Expand(2f);

            block ??= new MaterialPropertyBlock();
            var goggles = Game.I.nightVision;
            // Die Nachtsicht reicht etwas tiefer in den Rauch hinein.
            float thick = 1.25f * (goggles != null && goggles.Showing ? 0.5f : 1f);
            for (int pass = 0; pass < 2; pass++)
            {
                int count = 0;
                foreach (var (_, puff, alpha) in order)
                {
                    float wave = Time.time * 0.35f + puff.Seed;
                    float grown = Mathf.Clamp01(1f - Mathf.Exp(-(Time.time - puff.Born) * 1.5f) + (puff.Speed == Vector3.zero ? 0f : 0.35f));
                    var size = puff.Size * (0.25f + 0.75f * grown);
                    size *= 1f + 0.035f * Mathf.Sin(wave);
                    // Treibt nur dort, wo Platz ist
                    var drift = new Vector3(Mathf.Sin(wave * 0.8f), Mathf.Sin(wave * 0.6f + 2f) * 0.6f, Mathf.Cos(wave * 0.7f)) * 0.05f;
                    var place = Matrix4x4.Translate(puff.Center + drift) * Matrix4x4.Scale(size) * Matrix4x4.Rotate(Quaternion.Euler(puff.Seed * 50f, puff.Seed * 90f + Time.time * 3.5f, 0f));
                    bool within = place.inverse.MultiplyPoint3x4(eye).sqrMagnitude < 1.7f;
                    if (within != (pass == 1) || count >= MaxPuffs) continue;
                    places[count] = place;
                    tints[count++] = new Vector4(puff.Light.r, puff.Light.g, puff.Light.b, alpha);
                }
                if (count == 0) continue;
                block.SetVectorArray(Tint, tints);
                block.SetFloat(Density, thick);
                var look = new RenderParams(pass == 0 ? all[0].outside : all[0].inside) { matProps = block, worldBounds = area, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(look, all[0].shape, 0, places, count);
            }
        }

        /// <summary>Lampen und Tageslicht je Ballen, reihum statt in jedem Bild.</summary>
        void Shine()
        {
            if (puffs.Count == 0) return;
            if (Time.unscaledTime > lampsAt)
            {
                lampsAt = Time.unscaledTime + 1f;
                lamps.Clear();
                foreach (var light in FindObjectsByType<Light>())
                    if (light.type != LightType.Directional || light.intensity > 0f) lamps.Add(light);
            }
            for (int i = 0; i < 6; i++)
            {
                lightNext = (lightNext + 1) % puffs.Count;
                puffs[lightNext].Wanted = LightAt(puffs[lightNext].Center);
            }
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 7f);
            foreach (var puff in puffs)
            {
                if (!puff.Lit) puff.Light = puff.Wanted = LightAt(puff.Center);
                puff.Lit = true;
                puff.Light = Color.Lerp(puff.Light, puff.Wanted, blend);
            }
        }

        Color LightAt(Vector3 point)
        {
            var sum = (RenderSettings.ambientSkyColor.linear + RenderSettings.ambientEquatorColor.linear * 2f + RenderSettings.ambientGroundColor.linear) * (0.25f * RenderSettings.ambientIntensity);
            foreach (var lamp in lamps)
            {
                if (lamp == null || !lamp.isActiveAndEnabled) continue;
                var way = lamp.type == LightType.Directional ? lamp.transform.forward * -30f : lamp.transform.position - point;
                float distance = way.magnitude, power = lamp.intensity;
                if (lamp.type != LightType.Directional)
                {
                    if (distance > lamp.range) continue;
                    float edge = 1f - Mathf.Pow(distance / lamp.range, 4f);
                    power *= edge * edge / Mathf.Max(distance * distance, 1f);
                    if (lamp.type == LightType.Spot) power *= Mathf.InverseLerp(lamp.spotAngle * 0.55f, lamp.innerSpotAngle * 0.5f, Vector3.Angle(-way, lamp.transform.forward));
                }
                if (power < 0.01f) continue;
                if (distance > 0.4f && Physics.Raycast(point, way / distance, distance - 0.3f, SolidMask, QueryTriggerInteraction.Ignore)) continue;
                sum += lamp.color.linear * Mathf.Min(power * 0.3f, 0.75f);
            }
            float bright = Mathf.Max(sum.r, sum.g, sum.b);
            // Heller Rauch darf nicht überstrahlen.
            if (bright > 0f) sum *= 1.05f * (1f - Mathf.Exp(-bright)) / bright;
            return sum * color.linear;
        }
    }
}
