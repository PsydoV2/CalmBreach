using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach.EditorTools
{
    /// <summary>Die kleine Szene mit dem Ladebild. Sie enthält fast nichts, damit sie sofort da ist.</summary>
    public static partial class RangeBuilder
    {
        public const string BootPath = "Assets/_Game/Scenes/Ladebild.unity";

        static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = Empty(null, "Kamera").gameObject.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(12, 16, 20, 255); // wie der Vorhang
            camera.cullingMask = 0;
            var screen = Empty(null, "Ladebild").gameObject;
            screen.AddComponent<UIDocument>().panelSettings = PanelSettingsAsset();
            var boot = screen.AddComponent<Boot>();
            boot.look = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Game/UI/Oberflaeche.uss");
            boot.feel = AssetDatabase.LoadAssetAtPath<GameFeelConfig>($"{Data}/GameFeelConfig.asset");
            boot.pictures = MissionAssets().Select(m => m.picture).Where(p => p != null).ToArray();
            EditorSceneManager.SaveScene(scene, BootPath);
        }
    }
}
