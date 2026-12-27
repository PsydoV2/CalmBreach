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
            GraphicsBuilder.Prepare();
            RangeBuilder.Build();
        }

        [MenuItem("CalmBreach/Windows-Build erstellen")]
        public static void BuildWindows()
        {
            // Unity 6.7 schaltet die Diagnose für verknüpfte Projekte von selbst ein. Dann meldet sich das Spiel bei jedem Start bei Unity.
            UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = RangeBuilder.Scenes,
                locationPathName = "Builds/Windows/CalmBreach.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build: {report.summary.result}, {report.summary.totalErrors} Fehler");
            if (report.summary.result == BuildResult.Succeeded) WriteLicences("Builds/Windows/Lizenzen.txt");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Was mitgeliefert wird, bringt seine Lizenz mit.</summary>
        static void WriteLicences(string path)
        {
            const string line = "\r\n\r\n================================================================\r\n\r\n";
            string text = "CALMBREACH: LIZENZEN / LICENCES" + line
                + "Geräusche und Stimmen / sounds and voices\r\n\r\nAlle Aufnahmen sind CC0 (gemeinfrei) von opengameart.org und commons.wikimedia.org.\r\nAll recordings are CC0 (public domain) from opengameart.org and commons.wikimedia.org." + line
                + "Barlow (Schrift / typeface)\r\n\r\n" + File.ReadAllText("Assets/_Game/Resources/Schrift/OFL.txt") + line
                + "Steamworks.NET\r\n\r\n" + File.ReadAllText("Assets/Plugins/Steamworks.NET/LICENSE.md") + line
                + "steam_api64.dll\r\n\r\n© Valve Corporation. All rights reserved.\r\n";
            File.WriteAllText(path, text.Replace("\r\n", "\n").Replace("\n", "\r\n"), new System.Text.UTF8Encoding(true));
        }

        [MenuItem("CalmBreach/Nur Projekteinstellungen setzen")]
        public static void Configure()
        {
            PlayerSettings.companyName = "CalmBreach";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SplashScreen.show = PlayerSettings.SplashScreen.showUnityLogo = false;
            // Unity soll keine Angaben zum PC der Spieler sammeln.
            var player = Settings("ProjectSettings/ProjectSettings.asset");
            player.FindProperty("submitAnalytics").boolValue = false;
            player.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            AppIcon.Apply();

            var tags = Settings("ProjectSettings/TagManager.asset");
            var layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(Layers.Player).stringValue = "Player";
            layers.GetArrayElementAtIndex(Layers.Target).stringValue = "Target";
            layers.GetArrayElementAtIndex(Layers.Debris).stringValue = "Debris";
            layers.GetArrayElementAtIndex(Layers.Ajar).stringValue = "Ajar";
            tags.ApplyModifiedPropertiesWithoutUndo();

            Physics.IgnoreLayerCollision(Layers.Player, Layers.Target, true);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Debris, true);
            Physics.IgnoreLayerCollision(Layers.Debris, Layers.Debris, true);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Ajar, true);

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
