using System.IO;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Допоміжні функції для роботи з XR Interaction Toolkit у редакторі:
    /// імпорт прикладів (Samples) пакета та пошук префабів з прикладів за назвою.
    /// </summary>
    public static class XriSupport
    {
        public const string XriPackage = "com.unity.xr.interaction.toolkit";
        public const string HandsPackage = "com.unity.xr.hands";

        [MenuItem("VR Lab/Лаб 2/1. Імпортувати Starter Assets (XRI)")]
        public static void ImportStarterAssetsMenu()
        {
            bool ok = ImportSample(XriPackage, "Starter Assets");
            EditorUtility.DisplayDialog("VR Lab",
                ok ? "Starter Assets імпортовано (Assets/Samples/XR Interaction Toolkit/...).\n\nТепер: VR Lab ▸ Лаб 2 ▸ 2. Побудувати VR-сцену."
                   : "Не вдалося імпортувати автоматично.\n\nWindow ▸ Package Manager ▸ XR Interaction Toolkit ▸ Samples ▸ Starter Assets ▸ Import.",
                "OK");
        }

        /// <summary>Імпортує sample пакета за його відображуваною назвою. true — якщо імпорт виконано або вже був.</summary>
        public static bool ImportSample(string packageName, string sampleDisplayName)
        {
            foreach (var sample in Sample.FindByPackage(packageName, null))
            {
                if (!string.Equals(sample.displayName, sampleDisplayName, System.StringComparison.OrdinalIgnoreCase))
                    continue;

                if (sample.isImported) return true;
                return sample.Import(Sample.ImportOptions.OverridePreviousImports);
            }
            Debug.LogWarning($"[VR Lab] Sample «{sampleDisplayName}» пакета {packageName} не знайдено. Імпортуйте вручну в Package Manager.");
            return false;
        }

        /// <summary>Шукає префаб у проєкті за точною назвою файлу (без розширення).</summary>
        public static GameObject FindPrefab(string exactName)
        {
            string firstWord = exactName.Split(' ')[0];
            foreach (var guid in AssetDatabase.FindAssets(firstWord + " t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == exactName)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        /// <summary>Прозорий URP-матеріал (для «привидів» деталей у сокетах).</summary>
        public static Material TransparentMat(string name, Color color)
        {
            var m = WorkshopBuilder.Mat(name, color, 0f, 0.2f);
            m.SetFloat("_Surface", 1f);                                    // Transparent
            m.SetFloat("_Blend", 0f);                                      // Alpha
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>true, якщо серед компонентів об'єкта є тип із заданою назвою (без прив'язки до простору імен).</summary>
        public static bool HasComponentNamed(GameObject root, string typeName)
        {
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c != null && c.GetType().Name == typeName) return true;
            return false;
        }
    }
}
