using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace PCTrainer.EditorTools
{
    /// <summary>Об'єкти просторового інтерфейсу (використовують білдери лабораторних 4–5).</summary>
    public class SpatialUiContext
    {
        public SpatialTablet tablet;
        public AssemblyWizard wizard;
        public WizardTab wizardTab;
        public SettingsTab settingsTab;
    }

    /// <summary>
    /// Меню: VR Lab ▸ Лаб 3 ▸ Побудувати сцену просторового UI.
    /// Додає до VR-сцени з лабораторної 2: XR UI Event System, планшет (World-Space Canvas) з вкладками
    /// «Майстер» та «Налаштування», картки деталей при наведенні й покроковий візард.
    /// </summary>
    public static class Lab3SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab3_SpatialUI.unity";

        [MenuItem("VR Lab/Лаб 3/Побудувати сцену просторового UI")]
        public static void Build()
        {
            var rigPrefab = XriSupport.FindPrefab("XR Origin (XR Rig)");
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("VR Lab",
                    "Не знайдено префаб «XR Origin (XR Rig)». Виконайте: VR Lab ▸ Лаб 2 ▸ 1. Імпортувати Starter Assets (XRI).", "OK");
                return;
            }

            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();
            Lab2SceneBuilder.CreateVrPartVariants();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var vr = Lab2SceneBuilder.BuildCore(rigPrefab);
            InstallSpatialUi(vr);

            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VR Lab] Сцену лабораторної 3 збережено: {ScenePath}. Планшет: кнопка Menu (ліва рука) або клавіша M.");
        }

        /// <summary>Додає просторовий інтерфейс та візард до готової VR-сцени.</summary>
        public static SpatialUiContext InstallSpatialUi(VrSceneContext vr)
        {
            EnsureEventSystem();
            EnsurePokeInteractors(vr.rig);

            var ui = new SpatialUiContext();

            var tabletGo = new GameObject("SpatialTablet");
            ui.tablet = tabletGo.AddComponent<SpatialTablet>();
            ui.tablet.Configure(vr.headCamera);

            var logic = new GameObject("TrainerUI");
            ui.wizard = logic.AddComponent<AssemblyWizard>();
            ui.wizard.Configure(vr.station);
            ui.wizardTab = logic.AddComponent<WizardTab>();
            ui.wizardTab.Configure(ui.tablet, ui.wizard);
            ui.settingsTab = logic.AddComponent<SettingsTab>();
            ui.settingsTab.Configure(ui.tablet);

            // Картки деталей при наведенні
            foreach (var part in vr.parts)
                if (part != null && part.GetComponent<PartInfoCard>() == null)
                    part.AddComponent<PartInfoCard>();

            // Підказка в сцені
            var hint = new GameObject("TabletHint");
            hint.transform.position = new Vector3(0f, 1.75f, 2.0f);
            hint.AddComponent<TextMesh>();
            hint.AddComponent<BillboardLabel>().Configure("Планшет: кнопка Menu (ліва рука) або клавіша M", 0.012f);

            return ui;
        }

        static void EnsureEventSystem()
        {
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
                es = new GameObject("EventSystem").AddComponent<EventSystem>();

            foreach (var module in es.GetComponents<BaseInputModule>())
                if (!(module is XRUIInputModule))
                    Object.DestroyImmediate(module);

            if (es.GetComponent<XRUIInputModule>() == null)
                es.gameObject.AddComponent<XRUIInputModule>();
        }

        /// <summary>
        /// Для «прямого дотику» до UI потрібен Poke Interactor на кожному контролері.
        /// Зазвичай він уже входить у rig зі Starter Assets; якщо ні — додаємо префаб «Poke Interactor».
        /// </summary>
        static void EnsurePokeInteractors(GameObject rig)
        {
            if (XriSupport.HasComponentNamed(rig, "XRPokeInteractor")) return;

            var pokePrefab = XriSupport.FindPrefab("Poke Interactor");
            if (pokePrefab == null)
            {
                Debug.LogWarning("[VR Lab] Не знайдено префаб «Poke Interactor». Додайте його вручну до Left/Right Controller (Starter Assets ▸ Prefabs ▸ Interactors).");
                return;
            }

            foreach (var controllerName in new[] { "Left Controller", "Right Controller" })
            {
                var controller = FindDeep(rig.transform, controllerName);
                if (controller == null) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(pokePrefab);
                instance.transform.SetParent(controller, false);
            }
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
