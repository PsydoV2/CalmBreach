using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Zeigt [Feel]-Werte auch im Inspector als beschrifteten Regler.</summary>
    [CustomPropertyDrawer(typeof(FeelAttribute))]
    public sealed class FeelDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var feel = (FeelAttribute)attribute;
            EditorGUI.Slider(position, property, feel.Min, feel.Max, new GUIContent(feel.Label, feel.Tip));
        }
    }
}
