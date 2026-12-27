using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>Setzt die Bildeinstellungen um: Fenster, Bildtakt, Qualität, Bewegungsunschärfe und Helligkeit.</summary>
    public static class Screenwork
    {
        /// <summary>Hoch entspricht dem gebauten Zustand. Zwei Kaskaden sind das Minimum, für eine einzelne fehlen im fertigen Spiel die Shader.</summary>
        readonly struct Level
        {
            public readonly float Scale, ShadowDistance;
            public readonly int Msaa, Cascades, ShadowMap;

            public Level(float scale, int msaa, float shadowDistance, int cascades, int shadowMap)
            {
                Scale = scale;
                Msaa = msaa;
                ShadowDistance = shadowDistance;
                Cascades = cascades;
                ShadowMap = shadowMap;
            }
        }

        static readonly Level[] Levels =
        {
            new Level(0.7f, 1, 22f, 2, 1024),
            new Level(0.85f, 2, 32f, 3, 2048),
            new Level(1f, 4, 45f, 4, 4096),
            new Level(1f, 8, 65f, 4, 4096)
        };

        /// <summary>Schritte des Lichtnebels je Stufe.</summary>
        static readonly int[] HazeSteps = { 0, 14, 26, 40 };

        /// <summary>Spiegel, Lampenschatten und Staub richten sich danach.</summary>
        public static Quality Detail { get; private set; } = Quality.Hoch;

        static bool windowSet;
        static Level? built;
        static Volume tone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            windowSet = false;
            built = null;
            tone = null;
            Detail = Quality.Hoch;
        }

        static UniversalRenderPipelineAsset Pipeline => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        public static string Describe(Quality quality) => quality switch
        {
            Quality.Niedrig => "Weicheres Bild, kurze Schatten, keine Spiegelungen. Für schwächere Grafikkarten.",
            Quality.Mittel => "Fast volle Schärfe, Licht in der Luft, einfache Spiegelungen.",
            Quality.Höchste => "Feinste Kanten, weite Schatten und Schatten von mehr Lampen.",
            _ => "Volle Schärfe, echte Spiegelungen und weiche Schatten der nächsten Lampen."
        };

        public static void Apply(SettingsData data)
        {
            // Mit Abgleich kommt jedes Bild genau im Takt des Monitors, sonst ruckelt jede Drehung. Nur ein Bild Vorlauf hält die Maus direkt.
            // Ohne Fenster gibt es keinen Monitor, auf den gewartet werden kann: Direct3D 12 stürzt dann ab.
            QualitySettings.vSyncCount = data.vSync && !Application.isBatchMode ? 1 : 0;
            if (!Application.isBatchMode) QualitySettings.maxQueuedFrames = 1;
            Application.targetFrameRate = data.frameRate; // gilt nur ohne Abgleich
            InputDeadzone(data.padDeadzone);
            Detail = data.quality;
            ApplyQuality(data.quality);
            ApplyImage(data);
            if (!windowSet) ApplyWindow(data);
        }

        static void InputDeadzone(float amount) => UnityEngine.InputSystem.InputSystem.settings.defaultDeadzoneMin = amount;

        /// <summary>Beim Start und nach einer Änderung. Dazwischen bleibt, was der Spieler mit Alt+Eingabe umgestellt hat.</summary>
        public static void ApplyWindow(SettingsData data)
        {
            windowSet = true;
            if (Application.isEditor || Application.isBatchMode) return;
            var size = SizeOf(data);
            var mode = data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != mode) Screen.SetResolution(size.x, size.y, mode);
        }

        /// <summary>Ohne eigene Wahl füllt das Vollbild den Monitor, ein Fenster lässt ringsum Platz.</summary>
        static Vector2Int SizeOf(SettingsData data)
        {
            if (data.width > 0) return new Vector2Int(data.width, data.height);
            var monitor = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            return data.fullscreen ? monitor : monitor * 3 / 4;
        }

        /// <summary>Angebotene Auflösungen, kleinste zuerst. Der erste Eintrag (0, 0) folgt dem Monitor.</summary>
        public static List<Vector2Int> Sizes()
        {
            var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(r => r.y >= 720).Distinct().OrderBy(r => r.x).ThenBy(r => r.y).ToList();
            sizes.Insert(0, Vector2Int.zero);
            return sizes;
        }

        static void ApplyQuality(Quality quality)
        {
            var pipeline = Pipeline;
            if (pipeline == null || quality == Quality.Hoch && built == null) return;
            if (built == null)
            {
                built = new Level(pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.shadowCascadeCount, pipeline.mainLightShadowmapResolution);
                // Im Editor ist das die Projektdatei selbst, nach dem Spielen gilt wieder der gebaute Zustand.
                Application.quitting += Restore;
            }
            Set(pipeline, quality == Quality.Hoch ? built.Value : Levels[(int)quality]);
        }

        static void Restore()
        {
            Application.quitting -= Restore;
            if (built != null && Pipeline != null) Set(Pipeline, built.Value);
            built = null;
        }

        static void Set(UniversalRenderPipelineAsset pipeline, Level level)
        {
            pipeline.renderScale = level.Scale;
            pipeline.msaaSampleCount = level.Msaa;
            pipeline.shadowDistance = level.ShadowDistance;
            pipeline.shadowCascadeCount = level.Cascades;
            pipeline.mainLightShadowmapResolution = level.ShadowMap;
        }

        /// <summary>Was der Spieler wählt, liegt über der Stimmung jeder Karte.</summary>
        static void ApplyImage(SettingsData data)
        {
            if (tone == null)
            {
                if (Game.I == null) return;
                tone = new GameObject("Helligkeit").AddComponent<Volume>();
                tone.transform.SetParent(Game.I.transform, false);
                tone.isGlobal = true;
                tone.priority = 20f;
                tone.profile.Add<LiftGammaGain>().gamma.overrideState = true;
                tone.profile.Add<LightHaze>().steps.overrideState = true;
                tone.profile.Add<MotionBlur>().intensity.overrideState = true;
                tone.profile.Add<ScreenSpaceReflectionVolumeSettings>().mode.value = ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled;
            }
            // Hebt oder senkt die Mitteltöne. Schwarz bleibt schwarz und Weiß bleibt weiß.
            if (tone.profile.TryGet(out LiftGammaGain grade)) grade.gamma.value = new Vector4(1f, 1f, 1f, data.brightness * 0.35f);
            if (tone.profile.TryGet(out LightHaze haze)) haze.steps.value = HazeSteps[(int)data.quality];
            if (tone.profile.TryGet(out MotionBlur blur)) blur.intensity.value = data.motionBlur;
            if (tone.profile.TryGet(out ScreenSpaceReflectionVolumeSettings mirror)) mirror.mode.overrideState = data.quality == Quality.Niedrig;
        }
    }
}
