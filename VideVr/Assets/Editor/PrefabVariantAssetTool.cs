using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Редакторный инструмент: включает выбранный вариант прямо в prefab-ассете,
/// не добавляя префаб в сцену и не выключая уже включённые объекты.
///
/// Выделите префаб в окне Project, нажмите ПКМ и выберите
/// Assets → Activate Object → Включить вариант 1–4.
/// </summary>
public static class PrefabVariantAssetTool
{
    private const string MenuRoot = "Assets/Activate Object/";
    private const string PrefabExtension = ".prefab";

    [MenuItem(MenuRoot + "Включить вариант 1", false, 100)]
    private static void EnableVariant1() => ApplyVariantToSelectedPrefab(0);

    [MenuItem(MenuRoot + "Включить вариант 2", false, 101)]
    private static void EnableVariant2() => ApplyVariantToSelectedPrefab(1);

    [MenuItem(MenuRoot + "Включить вариант 3", false, 102)]
    private static void EnableVariant3() => ApplyVariantToSelectedPrefab(2);

    [MenuItem(MenuRoot + "Включить вариант 4", false, 103)]
    private static void EnableVariant4() => ApplyVariantToSelectedPrefab(3);

    [MenuItem(MenuRoot + "Включить вариант 1", true)]
    [MenuItem(MenuRoot + "Включить вариант 2", true)]
    [MenuItem(MenuRoot + "Включить вариант 3", true)]
    [MenuItem(MenuRoot + "Включить вариант 4", true)]
    private static bool ValidateEnableVariant()
    {
        return TryGetSelectedPrefabPath(out _);
    }

    /// <summary>
    /// Включает вариант в prefab-ассете, которому принадлежит компонент.
    /// Используется кнопкой в инспекторе.
    /// </summary>
    public static bool ApplyVariantToPrefabAsset(ActivateObjectOnEnable source, int index)
    {
        string assetPath = AssetDatabase.GetAssetPath(source);

        if (string.IsNullOrEmpty(assetPath) ||
            !assetPath.EndsWith(PrefabExtension, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError(
                "ActivateObjectOnEnable: компонент не принадлежит prefab-ассету. " +
                "Выделите сам префаб в окне Project.",
                source);
            return false;
        }

        string transformPath = GetTransformPath(source.transform);
        GameObject contentsRoot = PrefabUtility.LoadPrefabContents(assetPath);

        try
        {
            Transform targetTransform = string.IsNullOrEmpty(transformPath)
                ? contentsRoot.transform
                : contentsRoot.transform.Find(transformPath);

            if (targetTransform == null)
            {
                Debug.LogError(
                    "PrefabVariantAssetTool: не удалось найти компонент в загруженном префабе \"" +
                    assetPath + "\".", source);
                return false;
            }

            var activator = targetTransform.GetComponent<ActivateObjectOnEnable>();

            if (activator == null)
            {
                Debug.LogError(
                    "PrefabVariantAssetTool: в префабе \"" + assetPath +
                    "\" не найден компонент ActivateObjectOnEnable.", source);
                return false;
            }

            if (!ApplyVariant(activator, index))
                return false;

            PrefabUtility.SaveAsPrefabAsset(contentsRoot, assetPath);

            Debug.Log(
                "ActivateObjectOnEnable: в префабе \"" + assetPath +
                "\" включён вариант " + (index + 1) + ". Остальные объекты не изменялись.");

            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contentsRoot);
        }
    }

    private static void ApplyVariantToSelectedPrefab(int index)
    {
        if (!TryGetSelectedPrefabPath(out string assetPath))
            return;

        GameObject contentsRoot = PrefabUtility.LoadPrefabContents(assetPath);

        try
        {
            ActivateObjectOnEnable[] activators =
                contentsRoot.GetComponentsInChildren<ActivateObjectOnEnable>(true);

            if (activators.Length == 0)
            {
                Debug.LogError(
                    "PrefabVariantAssetTool: в префабе \"" + assetPath +
                    "\" нет компонента ActivateObjectOnEnable.", contentsRoot);
                return;
            }

            if (activators.Length > 1)
            {
                Debug.LogError(
                    "PrefabVariantAssetTool: в префабе \"" + assetPath +
                    "\" несколько компонентов ActivateObjectOnEnable. " +
                    "Оставьте один, чтобы инструмент знал, какой настраивать.", contentsRoot);
                return;
            }

            if (!ApplyVariant(activators[0], index))
                return;

            PrefabUtility.SaveAsPrefabAsset(contentsRoot, assetPath);

            Debug.Log(
                "PrefabVariantAssetTool: в префабе \"" + assetPath +
                "\" включён вариант " + (index + 1) +
                ". Остальные объекты не изменялись.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contentsRoot);
        }
    }

    private static bool ApplyVariant(ActivateObjectOnEnable activator, int index)
    {
        var serializedActivator = new SerializedObject(activator);

        SerializedProperty variantsProperty = serializedActivator.FindProperty("variants");
        SerializedProperty variantIndexProperty = serializedActivator.FindProperty("variantIndex");

        if (variantsProperty == null || variantIndexProperty == null)
        {
            Debug.LogError(
                "PrefabVariantAssetTool: не удалось прочитать настройки ActivateObjectOnEnable.",
                activator);
            return false;
        }

        if (index < 0 || index >= variantsProperty.arraySize)
        {
            Debug.LogError(
                "PrefabVariantAssetTool: индекс варианта " + index +
                " выходит за пределы массива Variants.", activator);
            return false;
        }

        GameObject variant =
            variantsProperty.GetArrayElementAtIndex(index).objectReferenceValue as GameObject;

        if (variant == null)
        {
            Debug.LogError(
                "PrefabVariantAssetTool: в слоте Variants[" + index +
                "] не назначен объект.", activator);
            return false;
        }

        variantIndexProperty.intValue = index;

        if (!variant.activeSelf)
            variant.SetActive(true);

        serializedActivator.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static string GetTransformPath(Transform transform)
    {
        if (transform.parent == null)
            return string.Empty;

        var parts = new List<string>();
        Transform current = transform;

        while (current.parent != null)
        {
            parts.Add(current.name);
            current = current.parent;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    private static bool TryGetSelectedPrefabPath(out string assetPath)
    {
        assetPath = null;

        if (Selection.objects == null || Selection.objects.Length != 1)
            return false;

        assetPath = AssetDatabase.GetAssetPath(Selection.activeObject);

        return !string.IsNullOrEmpty(assetPath) &&
               assetPath.EndsWith(PrefabExtension, StringComparison.OrdinalIgnoreCase);
    }
}
