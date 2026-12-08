using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Меню: VR Lab ▸ Лаб 5 ▸ Побудувати сцену з мережею.
    /// Збирає фінальну сцену Lab5_Network: цех, VR/руки (за наявності прикладів), планшет із візардом,
    /// вкладку «Телеметрія» (GET) та відправку JSON-звіту візарду (POST) із індикатором статусу.
    /// </summary>
    public static class Lab5SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab5_Network.unity";

        [MenuItem("VR Lab/Лаб 5/Побудувати сцену з мережею")]
        public static void Build()
        {
            var handsRig = XriSupport.FindPrefab("XR Origin Hands (XR Rig)");
            var controllerRig = XriSupport.FindPrefab("XR Origin (XR Rig)");
            var rigPrefab = handsRig != null ? handsRig : controllerRig;
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("VR Lab",
                    "Не знайдено XR-rig зі Starter Assets. Виконайте кроки імпорту з лабораторних 2 і 4.", "OK");
                return;
            }

            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();
            Lab2SceneBuilder.CreateVrPartVariants();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var vr = Lab2SceneBuilder.BuildCore(rigPrefab);
            var ui = Lab3SceneBuilder.InstallSpatialUi(vr);
            if (handsRig != null) Lab4SceneBuilder.InstallHands(vr, ui);
            InstallNetwork(ui);
            ConfigurePlayerSettingsForHttp();

            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VR Lab] Сцену лабораторної 5 збережено: {ScenePath}. Запустіть tools/mock_server/mock_server.py і натисніть Play.");
        }

        public static void InstallNetwork(SpatialUiContext ui)
        {
            var go = new GameObject("Network");

            var api = go.AddComponent<ApiClient>();

            var telemetry = go.AddComponent<TelemetryService>();
            telemetry.Configure(api);

            var reports = go.AddComponent<ReportService>();
            reports.Configure(api, ui.wizard, ui.wizardTab);

            var tab = go.AddComponent<TelemetryTab>();
            tab.Configure(ui.tablet, telemetry);
        }

        /// <summary>
        /// Мок-сервер працює по http:// (без TLS), тому дозволяємо незахищені HTTP-запити,
        /// а для збірки на Meta Quest примусово додаємо дозвіл INTERNET.
        /// </summary>
        static void ConfigurePlayerSettingsForHttp()
        {
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.Android.forceInternetPermission = true;
        }
    }
}
