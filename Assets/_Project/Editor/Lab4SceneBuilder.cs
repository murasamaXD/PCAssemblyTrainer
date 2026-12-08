using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Меню: VR Lab ▸ Лаб 4 ▸ 1/2. Імпортує приклади Hands Interaction Demo (XRI) та HandVisualizer (XR Hands),
    /// будує сцену Lab4_Hands: rig «XR Origin Hands (XR Rig)» (pinch-grab, poke, ray для рук і контролерів),
    /// просторовий UI з лабораторної 3, пульт живлення з об'ємними кнопками та «монітор» POST.
    /// </summary>
    public static class Lab4SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab4_Hands.unity";

        public class HandsContext
        {
            public HandTrackingProbe probe;
            public SystemPower power;
        }

        [MenuItem("VR Lab/Лаб 4/1. Імпортувати приклади для рук")]
        public static void ImportSamples()
        {
            bool ok = XriSupport.ImportSample(XriSupport.XriPackage, "Starter Assets");
            ok &= XriSupport.ImportSample(XriSupport.XriPackage, "Hands Interaction Demo");
            ok &= XriSupport.ImportSample(XriSupport.HandsPackage, "HandVisualizer");

            EditorUtility.DisplayDialog("VR Lab",
                ok ? "Приклади імпортовано. Тепер: VR Lab ▸ Лаб 4 ▸ 2. Побудувати сцену з руками."
                   : "Частину прикладів імпортувати автоматично не вдалося. Імпортуйте вручну в Package Manager:\n" +
                     "• XR Interaction Toolkit ▸ Samples ▸ Starter Assets та Hands Interaction Demo\n" +
                     "• XR Hands ▸ Samples ▸ HandVisualizer",
                "OK");
        }

        [MenuItem("VR Lab/Лаб 4/2. Побудувати сцену з руками")]
        public static void Build()
        {
            var handsRig = XriSupport.FindPrefab("XR Origin Hands (XR Rig)");
            if (handsRig == null)
            {
                EditorUtility.DisplayDialog("VR Lab",
                    "Не знайдено префаб «XR Origin Hands (XR Rig)».\nВиконайте: VR Lab ▸ Лаб 4 ▸ 1. Імпортувати приклади для рук.", "OK");
                return;
            }

            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();
            Lab2SceneBuilder.CreateVrPartVariants();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var vr = Lab2SceneBuilder.BuildCore(handsRig);
            var ui = Lab3SceneBuilder.InstallSpatialUi(vr);
            InstallHands(vr, ui);

            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VR Lab] Сцену лабораторної 4 збережено: {ScenePath}. У Meta XR Simulator увімкніть Hands для обох рук.");
        }

        /// <summary>Додає до сцени діагностику рук, вкладку «Руки», пульт живлення та монітор.</summary>
        public static HandsContext InstallHands(VrSceneContext vr, SpatialUiContext ui)
        {
            var ctx = new HandsContext();

            var logic = new GameObject("HandsLogic");
            ctx.probe = logic.AddComponent<HandTrackingProbe>();
            logic.AddComponent<HandsTab>().Configure(ui.tablet, ctx.probe);

            ctx.power = BuildPowerConsole(vr.station);
            return ctx;
        }

        // ---------- Пульт живлення та монітор ----------

        static SystemPower BuildPowerConsole(AssemblyStation station)
        {
            var metal = WorkshopBuilder.Mat("Mat_ConsoleMetal", new Color(0.22f, 0.24f, 0.27f), 0.7f, 0.5f);
            var red = WorkshopBuilder.Mat("Mat_ButtonRed", new Color(0.55f, 0.1f, 0.1f), 0f, 0.5f);
            var blue = WorkshopBuilder.Mat("Mat_ButtonBlue", new Color(0.15f, 0.35f, 0.8f), 0f, 0.5f);
            var screenMat = WorkshopBuilder.Mat("Mat_Screen", new Color(0.02f, 0.02f, 0.03f), 0f, 0.9f, Color.black);

            float top = WorkshopBuilder.BenchTopY;

            // --- Пульт (вертикальна панель, кнопки дивляться на гравця, вісь натискання +Z) ---
            var console = new GameObject("PowerConsole");
            console.transform.position = new Vector3(1.02f, top, 1.25f);

            WorkshopBuilder.Prim(PrimitiveType.Cube, "Base", console.transform, new Vector3(0, 0.01f, 0), new Vector3(0.26f, 0.02f, 0.18f), metal, true);
            WorkshopBuilder.Prim(PrimitiveType.Cube, "Panel", console.transform, new Vector3(0, 0.15f, 0), new Vector3(0.24f, 0.26f, 0.03f), metal, true);

            var power = CreatePokeButton(console.transform, "PowerSwitch", new Vector3(-0.05f, 0.19f, -0.03f),
                new Vector3(0.07f, 0.05f, 0.03f), red, toggle: true,
                off: new Color(0.55f, 0.1f, 0.1f), on: new Color(0.1f, 0.8f, 0.25f));
            var test = CreatePokeButton(console.transform, "TestButton", new Vector3(0.05f, 0.19f, -0.03f),
                new Vector3(0.07f, 0.05f, 0.03f), blue, toggle: false,
                off: new Color(0.15f, 0.35f, 0.8f), on: new Color(0.4f, 0.7f, 1f));

            AddLabel(console.transform, "PowerLabel", new Vector3(-0.05f, 0.25f, -0.02f), "ЖИВЛЕННЯ", 0.004f);
            AddLabel(console.transform, "TestLabel", new Vector3(0.05f, 0.25f, -0.02f), "ТЕСТ", 0.004f);

            // --- Монітор ---
            var monitor = new GameObject("Monitor");
            monitor.transform.position = new Vector3(0.50f, top, 1.58f);
            WorkshopBuilder.Prim(PrimitiveType.Cube, "Stand", monitor.transform, new Vector3(0, 0.09f, 0.0f), new Vector3(0.04f, 0.18f, 0.03f), metal, true);
            WorkshopBuilder.Prim(PrimitiveType.Cube, "Frame", monitor.transform, new Vector3(0, 0.315f, 0), new Vector3(0.44f, 0.27f, 0.02f), metal, true);
            var screen = WorkshopBuilder.Prim(PrimitiveType.Cube, "Screen", monitor.transform, new Vector3(0, 0.315f, -0.0125f), new Vector3(0.40f, 0.23f, 0.005f), screenMat);

            var textGo = new GameObject("ScreenText", typeof(TextMesh));
            textGo.transform.SetParent(monitor.transform, false);
            textGo.transform.localPosition = new Vector3(0, 0.315f, -0.018f);

            var systemPower = monitor.AddComponent<SystemPower>();
            systemPower.Configure(station, power, test, screen.GetComponent<Renderer>(), textGo.GetComponent<TextMesh>());
            return systemPower;
        }

        static PokeButton3D CreatePokeButton(Transform parent, string name, Vector3 localPos, Vector3 size, Material material,
                                             bool toggle, Color off, Color on)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var cap = WorkshopBuilder.Prim(PrimitiveType.Cube, "Cap", go.transform, Vector3.zero, size, material);

            var collider = go.AddComponent<BoxCollider>();
            collider.size = size;

            go.AddComponent<XRSimpleInteractable>();
            AddPokeFilter(go, collider);

            var button = go.AddComponent<PokeButton3D>();
            button.Configure(cap.transform, cap.GetComponent<Renderer>(), toggle, off, on);
            return button;
        }

        static void AddLabel(Transform parent, string name, Vector3 localPos, string text, float characterSize)
        {
            var go = new GameObject(name, typeof(TextMesh));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<BillboardLabel>().Configure(text, characterSize);
        }

        /// <summary>
        /// Додає XRPokeFilter за назвою типу (компонент входить до XRI 3.x; пошук за іменем
        /// робить білдер стійким до зміни простору імен між версіями пакета).
        /// </summary>
        static void AddPokeFilter(GameObject go, Collider collider)
        {
            Type filterType = FindType("XRPokeFilter");
            if (filterType == null)
            {
                Debug.LogWarning("[VR Lab] Тип XRPokeFilter не знайдено — додайте компонент XR Poke Filter до кнопок вручну.");
                return;
            }

            var filter = go.AddComponent(filterType);

            var property = filterType.GetProperty("pokeCollider");
            if (property != null && property.CanWrite)
            {
                property.SetValue(filter, collider);
                return;
            }

            var so = new SerializedObject(filter);
            var serialized = so.FindProperty("m_PokeCollider");
            if (serialized != null)
            {
                serialized.objectReferenceValue = collider;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Type FindType(string simpleName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types; }
                catch (Exception) { continue; }

                foreach (var t in types)
                    if (t != null && t.Name == simpleName) return t;
            }
            return null;
        }
    }
}
