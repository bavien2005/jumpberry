using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PixelAdventure.Editor
{
    [CustomEditor(typeof(PlayerController)), CanEditMultipleObjects]
    public sealed class PlayerControllerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty settings = serializedObject.FindProperty("movementSettings");
            bool shared = !settings.hasMultipleDifferentValues && settings.objectReferenceValue != null;
            if (shared)
                DrawPropertiesExcluding(serializedObject, "moveSpeed", "jumpSpeed", "acceleration", "allowDoubleJump", "allowWallJump", "autoRun");
            else
                DrawPropertiesExcluding(serializedObject);
            serializedObject.ApplyModifiedProperties();
            if (shared)
                EditorGUILayout.HelpBox("Edit movement, gravity, jump timing and jump abilities in the Movement Settings asset. Changes apply to every Player using that asset.", MessageType.Info);
        }
    }
}
