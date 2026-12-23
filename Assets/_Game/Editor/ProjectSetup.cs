using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CalmBreach.EditorTools
{
    /// <summary>Projekteinstellungen, Neuaufbau aller Platzhalter und Windows-Build.</summary>
    public static class ProjectSetup
    {
        [MenuItem("CalmBreach/Alles neu aufbauen")]
        public static void RebuildAll()
        {
            Configure();
            SoundBuilder.Build();
            RangeBuilder.Build();
        }

        [MenuItem("CalmBreach/Windows-Build erstellen")]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { RangeBuilder.HousePath, RangeBuilder.ScenePath },
                locationPathName = "Builds/Windows/CalmBreach.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build: {report.summary.result}, {report.summary.totalErrors} Fehler");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void Configure()
        {
            PlayerSettings.companyName = "CalmBreach";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            var tags = Settings("ProjectSettings/TagManager.asset");
            var layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(Layers.Player).stringValue = "Player";
            layers.GetArrayElementAtIndex(Layers.Target).stringValue = "Target";
            layers.GetArrayElementAtIndex(Layers.Debris).stringValue = "Debris";
            tags.ApplyModifiedPropertiesWithoutUndo();

            Physics.IgnoreLayerCollision(Layers.Player, Layers.Target, true);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Debris, true);
            Physics.IgnoreLayerCollision(Layers.Debris, Layers.Debris, true);

            // Kleiner Tonpuffer: Der Schuss soll ohne spürbare Verzögerung zu hören sein.
            var audio = Settings("ProjectSettings/AudioManager.asset");
            audio.FindProperty("m_DSPBufferSize").intValue = 256;
            var requested = audio.FindProperty("m_RequestedDSPBufferSize");
            if (requested != null) requested.intValue = 256;
            audio.FindProperty("m_RealVoiceCount").intValue = 48;
            audio.ApplyModifiedPropertiesWithoutUndo();

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 45f;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
        }

        static SerializedObject Settings(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            return new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(path)[0]);
        }
    }
}
