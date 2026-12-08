using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace PCTrainer.EditorTools
{
    /// <summary>Посилання на ключові об'єкти VR-сцени (використовують білдери лабораторних 3–5).</summary>
    public class VrSceneContext
    {
        public GameObject rig;
        public Transform headCamera;
        public GameObject motherboard;
        public AssemblyStation station;
        public GameObject[] parts;
    }

    /// <summary>
    /// Меню: VR Lab ▸ Лаб 2 ▸ 2. Побудувати VR-сцену.
    /// Будує сцену Lab2_VR: той самий цех, XR-rig зі Starter Assets, телепортація по підлозі,
    /// деталі, що можна брати/кидати (XRGrabInteractable), та сокети-слоти (TypedSocket) на платі.
    /// </summary>
    public static class Lab2SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab2_VR.unity";
        public const string VrSuffix = "_VR";

        [MenuItem("VR Lab/Лаб 2/2. Побудувати VR-сцену")]
        public static void Build()
        {
            var rigPrefab = XriSupport.FindPrefab("XR Origin (XR Rig)");
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("VR Lab",
                    "Не знайдено префаб «XR Origin (XR Rig)».\n\nСпочатку виконайте: VR Lab ▸ Лаб 2 ▸ 1. Імпортувати Starter Assets (XRI).",
                    "OK");
                return;
            }

            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();
            CreateVrPartVariants();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildCore(rigPrefab);

            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VR Lab] Сцену лабораторної 2 збережено: {ScenePath}. Увімкніть Meta XR Simulator і натисніть Play.");
        }

        /// <summary>Будує вміст VR-сцени у поточній (порожній) сцені.</summary>
        public static VrSceneContext BuildCore(GameObject rigPrefab)
        {
            var ctx = new VrSceneContext();
            WorkshopBuilder.BuildEnvironment();

            // XR Interaction Manager
            if (Object.FindFirstObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            // Підлога стає зоною телепортації
            var floor = GameObject.Find("Floor");
            if (floor != null && floor.GetComponent<TeleportationArea>() == null)
            {
                var area = floor.AddComponent<TeleportationArea>();
                int teleportLayer = InteractionLayerMask.GetMask("Teleport");
                if (teleportLayer != 0) area.interactionLayers = teleportLayer;
            }

            // Плата з сокетами
            ctx.motherboard = WorkshopBuilder.Spawn(WorkshopBuilder.LoadPrefab("Motherboard"),
                WorkshopBuilder.MotherboardPosition, Quaternion.identity);
            ctx.station = BuildSockets(ctx.motherboard);

            // Деталі (VR-варіанти з XRGrabInteractable)
            ctx.parts = WorkshopBuilder.PlacePartsOnBench(VrSuffix);

            // XR-rig
            ctx.rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            ctx.rig.transform.SetPositionAndRotation(new Vector3(0f, 0f, -1.0f), Quaternion.identity);
            var cam = ctx.rig.GetComponentInChildren<Camera>();
            ctx.headCamera = cam != null ? cam.transform : ctx.rig.transform;
            EnsureVignette(ctx.rig, cam);

            return ctx;
        }

        /// <summary>Створює для кожної деталі варіант префабу з XRGrabInteractable (брати, тримати, кидати).</summary>
        public static void CreateVrPartVariants()
        {
            foreach (var type in new[] { PartType.Cpu, PartType.Ram, PartType.Gpu, PartType.Ssd })
            {
                string name = WorkshopBuilder.PartPrefabName(type);
                var basePrefab = WorkshopBuilder.LoadPrefab(name);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);

                var grab = instance.GetComponent<XRGrabInteractable>();
                if (grab == null) grab = instance.AddComponent<XRGrabInteractable>();
                grab.useDynamicAttach = true;
                grab.throwOnDetach = true;

                PrefabUtility.SaveAsPrefabAsset(instance, $"{WorkshopBuilder.PrefabsDir}/{name}{VrSuffix}.prefab");
                Object.DestroyImmediate(instance);
            }
            AssetDatabase.SaveAssets();
        }

        static AssemblyStation BuildSockets(GameObject motherboard)
        {
            var ghostOk = XriSupport.TransparentMat("Mat_GhostOk", new Color(0.1f, 0.9f, 0.3f, 0.35f));
            var ghostBad = XriSupport.TransparentMat("Mat_GhostBad", new Color(0.95f, 0.15f, 0.15f, 0.35f));

            var sockets = new List<TypedSocket>();
            foreach (var def in WorkshopBuilder.Slots)
            {
                var anchor = motherboard.transform.Find(def.name);
                if (anchor == null) continue;

                var socketGo = new GameObject("Socket");
                socketGo.transform.SetParent(anchor, false);
                socketGo.transform.localPosition = new Vector3(0f, WorkshopBuilder.MarkerHeight, 0f);

                var trigger = socketGo.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.05f;

                var body = socketGo.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;

                var marker = anchor.Find("Marker");
                var socket = socketGo.AddComponent<TypedSocket>();
                socket.Configure(def.type, marker != null ? marker.GetComponent<Renderer>() : null);
                socket.showInteractableHoverMeshes = true;
                socket.interactableHoverMeshMaterial = ghostOk;
                socket.interactableCantHoverMeshMaterial = ghostBad;
                socket.socketSnappingRadius = 0.06f;
                socket.recycleDelayTime = 0.5f;
                sockets.Add(socket);
            }

            var station = motherboard.AddComponent<AssemblyStation>();
            station.Configure(sockets);

            var boardGo = new GameObject("StationBoard");
            boardGo.transform.SetParent(motherboard.transform, false);
            boardGo.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            boardGo.AddComponent<TextMesh>();
            boardGo.AddComponent<StationBoard>().Configure(station);

            return station;
        }

        /// <summary>
        /// Комфортне віньєтування при плавному русі. Зазвичай воно вже є в префабі rig зі Starter Assets;
        /// якщо ні — додаємо префаб TunnelingVignette до камери (потрібно підключити провайдери руху в інспекторі).
        /// </summary>
        static void EnsureVignette(GameObject rig, Camera cam)
        {
            if (XriSupport.HasComponentNamed(rig, "TunnelingVignetteController"))
                return;

            var vignette = XriSupport.FindPrefab("TunnelingVignette");
            if (vignette == null || cam == null)
            {
                Debug.LogWarning("[VR Lab] Не знайдено TunnelingVignette. Додайте його вручну: Starter Assets ▸ Prefabs ▸ TunnelingVignette.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(vignette);
            instance.transform.SetParent(cam.transform, false);
            Debug.LogWarning("[VR Lab] TunnelingVignette додано до камери. Перевірте поле Locomotion Vignette Providers у TunnelingVignetteController.");
        }
    }
}
