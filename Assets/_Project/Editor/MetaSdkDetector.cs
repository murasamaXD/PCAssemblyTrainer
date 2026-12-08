using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Код лабораторної 6.2 використовує типи Meta XR SDK (OVRCameraRig, MRUK, OVRSpatialAnchor…).
    /// Щоб проєкт (і лабораторні 1–5) компілювався й БЕЗ цих пакетів, увесь код лаб. 6 обгорнуто в
    /// #if PCT_META_MR. Цей клас сам вмикає символ PCT_META_MR, коли в проєкті є і Meta XR Core SDK,
    /// і Meta XR MR Utility Kit, та вимикає його, якщо пакети прибрано.
    /// </summary>
    [InitializeOnLoad]
    public static class MetaSdkDetector
    {
        public const string Define = "PCT_META_MR";
        public const string CorePackage = "com.meta.xr.sdk.core";
        public const string MrukPackage = "com.meta.xr.mrutilitykit";

        static MetaSdkDetector()
        {
            EditorApplication.delayCall += () => Sync(false);
        }

        public static bool IsInstalled(string packageName) =>
            UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(p => p.name == packageName);

        public static bool SdkInstalled => IsInstalled(CorePackage) && IsInstalled(MrukPackage);

        /// <summary>Узгоджує символ PCT_META_MR з наявністю пакетів. Повертає true, якщо щось змінилось.</summary>
        public static bool Sync(bool log)
        {
            bool want = SdkInstalled;
            bool changed = false;

            foreach (var target in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android })
            {
                try
                {
                    var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                        .Split(';').Where(s => s.Length > 0).ToList();
                    bool has = defines.Contains(Define);
                    if (want == has) continue;

                    if (want) defines.Add(Define); else defines.Remove(Define);
                    PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
                    changed = true;
                }
                catch (System.Exception e)
                {
                    UnityEngine.Debug.LogWarning($"[VR Lab] Не вдалося оновити символ {Define} для {target}: {e.Message}");
                }
            }

            if (changed && log)
                UnityEngine.Debug.Log($"[VR Lab] Символ компіляції {Define} {(want ? "увімкнено" : "вимкнено")} — " +
                                      "Unity перекомпілює скрипти.");
            return changed;
        }
    }
}
