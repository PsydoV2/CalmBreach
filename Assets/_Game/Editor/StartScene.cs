using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CalmBreach.EditorTools
{
    /// <summary>Play im Editor beginnt immer im Schießstand, egal welche Szene offen ist. Im fertigen Spiel ist er die erste Szene.</summary>
    [InitializeOnLoad]
    static class StartScene
    {
        static StartScene() => EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.ExitingEditMode) return;
            // Die Testumgebung startet aus einer eigenen Szene, die darf nicht ersetzt werden.
            bool testing = SceneManager.GetActiveScene().name.StartsWith("InitTestScene");
            EditorSceneManager.playModeStartScene = testing ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(RangeBuilder.ScenePath);
        };
    }
}
