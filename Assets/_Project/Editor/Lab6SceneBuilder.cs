using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
#if PCT_META_MR
using Meta.XR.MRUtilityKit;
#endif

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Меню: VR Lab ▸ Лаб 6 ▸ 1. Перевірити Meta SDK, 2. Побудувати MR-сцену.
    /// Збирає сцену Lab6_MR: OVRCameraRig + passthrough (прозорий альфа-канал камери, OVRPassthroughLayer),
    /// MRUK (Scene API), контролер сцени, що ставить цифрову материнську плату на стіл
    /// і закріплює інформаційне вікно просторовим якорем.
    /// </summary>
    public static class Lab6SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab6_MR.unity";

        [MenuItem("VR Lab/Лаб 6/1. Перевірити Meta SDK")]
        public static void CheckSdk()
        {
            bool core = MetaSdkDetector.IsInstalled(MetaSdkDetector.CorePackage);
            bool mruk = MetaSdkDetector.IsInstalled(MetaSdkDetector.MrukPackage);
            MetaSdkDetector.Sync(true);

            string msg =
                "Meta XR Core SDK (" + MetaSdkDetector.CorePackage + "): " + (core ? "встановлено" : "НЕМАЄ") + "\n" +
                "Meta XR MR Utility Kit (" + MetaSdkDetector.MrukPackage + "): " + (mruk ? "встановлено" : "НЕМАЄ") + "\n\n" +
                (core && mruk
                    ? "Усе на місці. Символ PCT_META_MR увімкнено — дочекайтеся перекомпіляції й виконайте крок 2."
                    : "Встановіть пакети: Unity Asset Store ▸ «Add to My Assets» ▸ Window ▸ Package Management ▸ " +
                      "Package Manager ▸ My Assets ▸ Install (спершу Core SDK, потім MR Utility Kit). Докладно — у README лаб. 6.");
            EditorUtility.DisplayDialog("VR Lab — Meta SDK", msg, "OK");
        }

        [MenuItem("VR Lab/Лаб 6/2. Побудувати MR-сцену")]
        public static void Build()
        {
#if PCT_META_MR
            BuildScene();
#else
            MetaSdkDetector.Sync(true);
            EditorUtility.DisplayDialog("VR Lab",
                MetaSdkDetector.SdkInstalled
                    ? "Пакети Meta знайдено, символ PCT_META_MR щойно увімкнено. Дочекайтеся перекомпіляції " +
                      "(індикатор внизу праворуч) і запустіть цей пункт меню ще раз."
                    : "Не знайдено Meta XR Core SDK та/або Meta XR MR Utility Kit.\n" +
                      "Спершу встановіть їх (див. README лабораторної 6), потім виконайте «1. Перевірити Meta SDK».",
                "OK");
#endif
        }

#if PCT_META_MR
        static void BuildScene()
        {
            var rigPrefab = XriSupport.FindPrefab("OVRCameraRig");
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("VR Lab",
                    "Префаб OVRCameraRig не знайдено. Перевірте, що встановлено Meta XR Core SDK (пакет com.meta.xr.sdk.core).",
                    "OK");
                return;
            }
            var mrukPrefab = XriSupport.FindPrefab("MRUK");

            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Світло — для віртуальних об'єктів (реальне оточення освітлене само).
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Камера-рига Meta: відстеження голови/контролерів + passthrough.
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            rig.name = "OVRCameraRig";
            ConfigureRig(rig);

            // MRUK — читає кімнату (Scene API). У симуляторі Data Source = Device віддає синтетичну кімнату.
            GameObject mruk;
            if (mrukPrefab != null)
            {
                mruk = (GameObject)PrefabUtility.InstantiatePrefab(mrukPrefab);
                PrefabUtility.UnpackPrefabInstance(mruk, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            else
            {
                Debug.LogWarning("[VR Lab] Префаб MRUK не знайдено — створюю порожній об'єкт з компонентом MRUK. " +
                                 "Перевірте в Inspector: Data Source = Device, Load Scene On Startup = ✔.");
                mruk = new GameObject("MRUK", typeof(MRUK));
            }
            mruk.name = "MRUK";

            // Логіка лабораторної.
            var root = new GameObject("MR Trainer");
            root.AddComponent<PassthroughSetup>();
            var controller = root.AddComponent<MrSceneController>();
            controller.digitalObjectPrefab = WorkshopBuilder.LoadPrefab("Motherboard");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VR Lab] Сцену лабораторної 6 збережено: {ScenePath}. " +
                      "Запустіть Meta XR Simulator, оберіть кімнату зі столом (Choose environment) і натисніть Play.");
        }

        static void ConfigureRig(GameObject rig)
        {
            // 1) Камера: тло Solid Color з alpha = 0 → крізь порожні пікселі видно passthrough.
            var eye = rig.transform.Find("TrackingSpace/CenterEyeAnchor");
            var cam = eye != null ? eye.GetComponent<Camera>() : rig.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.gameObject.tag = "MainCamera";
                EditorUtility.SetDirty(cam);
            }
            else
            {
                Debug.LogWarning("[VR Lab] Камеру в OVRCameraRig не знайдено — виставте Background Type = Solid Color, " +
                                 "колір з alpha = 0 вручну.");
            }

            // 2) OVRManager: увімкнути passthrough.
            var manager = rig.GetComponentInChildren<OVRManager>(true);
            if (manager == null) manager = rig.AddComponent<OVRManager>();
            if (!MrReflection.TrySet(manager, "isInsightPassthroughEnabled", true))
                Debug.LogWarning("[VR Lab] Не вдалося увімкнути passthrough в OVRManager з коду — поставте галочку " +
                                 "OVRManager ▸ Insight Passthrough & Guardian Boundary ▸ Enable Passthrough вручну.");
            // Дані кімнати відраховуються від підлоги → відстеження в режимі Floor Level.
            if (!MrReflection.TrySet(manager, "_trackingOriginType", "FloorLevel"))
                MrReflection.TrySet(manager, "trackingOriginType", "FloorLevel");
            EditorUtility.SetDirty(manager);

            // 3) Шар passthrough (Underlay — під віртуальними об'єктами).
            var layer = rig.GetComponentInChildren<OVRPassthroughLayer>(true);
            if (layer == null) layer = rig.AddComponent<OVRPassthroughLayer>();
            MrReflection.TrySet(layer, "overlayType", "Underlay");
            EditorUtility.SetDirty(layer);

            // 4) Функції проєкту (Quest Features): Scene / Anchor / Passthrough support = Required.
            ConfigureProjectFeatures();
        }

        /// <summary>
        /// Виставляє Scene Support, Anchor Support і Passthrough Support = Required в OVRProjectConfig.
        /// Робиться через reflection, бо назви полів трохи відрізняються між версіями SDK;
        /// якщо не вийшло — підказка в консолі, що поставити вручну.
        /// </summary>
        static void ConfigureProjectFeatures()
        {
            try
            {
                Type cfgType = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("OVRProjectConfig", false))
                    .FirstOrDefault(t => t != null);
                object cfg = cfgType?.GetProperty("CachedProjectConfig", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                if (cfg == null)
                {
                    Debug.LogWarning(ManualFeaturesHint);
                    return;
                }

                int set = 0;
                foreach (var field in new[] { "sceneSupport", "anchorSupport", "insightPassthroughSupport", "passthroughSupport" })
                    if (MrReflection.TrySet(cfg, field, "Required")) set++;

                cfgType.GetMethod("CommitProjectConfig", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new[] { cfg });
                Debug.Log($"[VR Lab] OVRProjectConfig: Required виставлено для {set} з 3 функцій (Scene, Anchor, Passthrough).");
                if (set < 3) Debug.LogWarning(ManualFeaturesHint);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[VR Lab] OVRProjectConfig: " + e.Message + "\n" + ManualFeaturesHint);
            }
        }

        const string ManualFeaturesHint =
            "[VR Lab] Перевірте вручну: OVRCameraRig ▸ OVRManager ▸ Quest Features ▸ General: Scene Support = Required, " +
            "Anchor Support = Required; Passthrough Support = Required; Meta ▸ Tools ▸ Project Setup Tool ▸ Fix All.";
#endif
    }
}
