using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ActivateObjectOnEnable))]
public class ActivateObjectOnEnableEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var activator = (ActivateObjectOnEnable)target;
        string assetPath = AssetDatabase.GetAssetPath(activator);

        // Кнопка показывается только когда в инспекторе выбран сам prefab-ассет,
        // а не экземпляр префаба в сцене.
        if (string.IsNullOrEmpty(assetPath) ||
            !assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Кнопка включит выбранный Variant Index прямо в prefab-ассете, " +
            "не выключая остальные объекты. Добавлять префаб в сцену не нужно.",
            MessageType.Info);

        if (GUILayout.Button("Применить вариант к prefab-ассету"))
        {
            serializedObject.ApplyModifiedProperties();

            int index = serializedObject.FindProperty("variantIndex").intValue;
            PrefabVariantAssetTool.ApplyVariantToPrefabAsset(activator, index);
        }
    }
}
