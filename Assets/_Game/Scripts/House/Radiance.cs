using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>
    /// Licht, das sich im Raum verteilt: Jeder größere Raum spiegelt sich in seinen glatten Flächen, draußen spiegelt sich der Himmel. Die nächsten
    /// Lampen werfen weiche Schatten, und in der Luft schwebt Staub. Räume und Spiegelflächen findet GraphicsBuilder beim Bauen der Karte.
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public sealed class Radiance : MonoBehaviour
    {
        static readonly int[] ShadowLamps = { 0, 1, 3, 6 };
        const float FadeTime = 0.35f, Farthest = 14f;

        [Tooltip("Innenmaße der Räume, der größte zuerst")] public Bounds[] rooms = new Bounds[0];
        public Material dust;
        public Mesh grains;

        readonly List<ReflectionProbe> probes = new List<ReflectionProbe>();
        readonly List<(Light light, float strength)> lamps = new List<(Light, float)>();
        MeshRenderer motes;
        Sky sky;
        int next = int.MaxValue;
        float pause, sorted;
        Vector3 last;

        /// <summary>So viele Lampen werfen gerade Schatten.</summary>
        public int Casting => lamps.Count(l => l.light != null && l.light.shadows != LightShadows.None);
        /// <summary>Alle Räume sind für die Spiegelungen aufgenommen.</summary>
        public bool Ready => probes.Count > 0 && next >= probes.Count;

        void Start()
        {
            sky = GetComponent<Sky>();
            foreach (var light in GetComponentsInChildren<Light>(true))
                if (light.type != LightType.Directional && light.name != "Feuerschein") lamps.Add((light, 0f));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;

            if (dust != null)
            {
                motes = new GameObject("Schwebstaub").AddComponent<MeshRenderer>();
                motes.transform.SetParent(transform, false);
                motes.gameObject.AddComponent<MeshFilter>().sharedMesh = grains;
                motes.sharedMaterial = dust;
                motes.shadowCastingMode = ShadowCastingMode.Off;
                motes.lightProbeUsage = LightProbeUsage.Off;
                motes.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            // Draußen genügt der Himmel, alles andere wäre nur aus einem Punkt richtig.
            var whole = rooms.Length > 0 ? rooms[0].center : transform.position;
            Probe("Himmelsspiegelung", new Bounds(whole, Vector3.one * 500f), whole + Vector3.up * 12f, 0).cullingMask = 0;
            foreach (var room in rooms) Probe("Raumspiegelung", room, room.center, 2);
            Capture();
        }

        ReflectionProbe Probe(string name, Bounds box, Vector3 eye, int importance)
        {
            var probe = new GameObject(name).AddComponent<ReflectionProbe>();
            probe.transform.SetParent(transform, false);
            probe.transform.position = eye;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.hdr = true;
            probe.boxProjection = importance > 0;
            probe.center = box.center - eye;
            probe.size = box.size + Vector3.one * 0.3f;
            probe.blendDistance = importance > 0 ? 0.4f : 0f;
            probe.importance = importance;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~(1 << Layers.Player | 1 << Layers.Target | 1 << Layers.Debris);
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 60f;
            probe.shadowDistance = 25f;
            probes.Add(probe);
            return probe;
        }

        /// <summary>Nach jedem Wechsel von Licht oder Wetter. Ein Raum nach dem anderen, damit das Bild nicht stockt.</summary>
        public void Capture()
        {
            next = 0;
            pause = 0f;
        }

        void LateUpdate()
        {
            var eye = Game.I != null && Game.I.look != null ? DoorCamera.Eye : Camera.main;
            if (eye == null) return;
            if (next < probes.Count && (pause -= Time.unscaledDeltaTime) <= 0f)
            {
                probes[next++].RenderProbe();
                pause = 0.02f;
            }
            if (motes != null) Drift(eye);
            Shade(eye.transform.position);
        }

        /// <summary>Schaltet die Lampenschatten kurz ab, solange das Spiegelbild entsteht: Dort fallen sie nicht auf.</summary>
        public void Hush(bool quiet)
        {
            foreach (var (light, strength) in lamps)
                if (light != null && strength > 0f) light.shadows = quiet ? LightShadows.None : LightShadows.Soft;
        }

        void Drift(Camera eye)
        {
            bool wet = sky != null && sky.Weather == Weather.Regen && sky.Indoors < 0.5f;
            motes.enabled = !wet && !eye.orthographic && Screenwork.Detail > Quality.Niedrig;
            motes.transform.position = eye.transform.position;
        }

        /// <summary>Schatten wandern mit: Die nächsten Lampen blenden ihren ein, die übrigen aus.</summary>
        void Shade(Vector3 eye)
        {
            bool jump = (eye - last).sqrMagnitude > 9f; // neuer Ort, da fällt ein Wechsel nicht auf
            last = eye;
            if (jump || Time.unscaledTime >= sorted)
            {
                sorted = Time.unscaledTime + 0.2f;
                lamps.RemoveAll(l => l.light == null);
                // Eine Lampe im anderen Stockwerk ist weiter weg, als sie scheint.
                float Away(Light light)
                {
                    var way = light.transform.position - eye;
                    way.y *= 2.2f;
                    return way.magnitude;
                }
                lamps.Sort((a, b) => Away(a.light).CompareTo(Away(b.light)));
            }
            int most = ShadowLamps[(int)Screenwork.Detail], given = 0;
            float step = jump ? 1f : Time.unscaledDeltaTime / FadeTime;
            for (int i = 0; i < lamps.Count; i++)
            {
                var (light, strength) = lamps[i];
                bool lit = light.isActiveAndEnabled && light.intensity > 0f;
                bool wanted = lit && given < most && (light.transform.position - eye).sqrMagnitude < (Farthest + light.range) * (Farthest + light.range);
                if (wanted) given++;
                float now = lit ? Mathf.MoveTowards(strength, wanted ? 1f : 0f, step) : 0f;
                if (now == strength && (now == 0f || now == 1f)) continue;
                lamps[i] = (light, now);
                light.shadows = now > 0f ? LightShadows.Soft : LightShadows.None;
                light.shadowStrength = now * 0.9f;
                light.shadowNearPlane = 0.25f; // der eigene Schirm soll nicht im Weg sein
            }
        }
    }
}
