using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Меню: VR Lab ▸ Лаб 1 ▸ Побудувати сцену цеху.
    /// Створює префаби деталей, будує сцену Lab1_Workshop (підлога, стіни, світло, верстак,
    /// плата зі слотами, деталі, перешкоди), камеру з керуванням, зони-тригери та HUD.
    /// </summary>
    public static class Lab1SceneBuilder
    {
        public const string ScenePath = WorkshopBuilder.ScenesDir + "/Lab1_Workshop.unity";

        [MenuItem("VR Lab/Лаб 1/Побудувати сцену цеху")]
        public static void Build()
        {
            WorkshopBuilder.EnsureFolder(WorkshopBuilder.ScenesDir);
            WorkshopBuilder.CreateAllPrefabs();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorkshopBuilder.BuildEnvironment();

            // Материнська плата + зони-тригери над слотами
            var motherboard = WorkshopBuilder.Spawn(WorkshopBuilder.LoadPrefab("Motherboard"),
                WorkshopBuilder.MotherboardPosition, Quaternion.identity);
            AddZones(motherboard.transform);

            // Деталі на верстаку
            var parts = WorkshopBuilder.PlacePartsOnBench();

            // Тестові об'єкти для перевірки фізики
            BuildPhysicsTestObjects();

            // Камера + керування
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(0f, 1.55f, -1.2f);
            cameraGo.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
            var cam = cameraGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.11f, 0.13f);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<PlayerFlyCamera>();
            cameraGo.AddComponent<PartPickup>();

            // Службові системи
            var systems = new GameObject("GameSystems");
            var spawner = systems.AddComponent<PartSpawner>();
            spawner.Configure(new[]
            {
                WorkshopBuilder.LoadPrefab("Part_CPU"),
                WorkshopBuilder.LoadPrefab("Part_RAM"),
                WorkshopBuilder.LoadPrefab("Part_GPU"),
                WorkshopBuilder.LoadPrefab("Part_SSD"),
            }, cameraGo.transform);
            systems.AddComponent<Lab1Hud>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkshopBuilder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[VR Lab] Сцену лабораторної 1 збережено: {ScenePath}. Натисніть Play.");
        }

        static void AddZones(Transform motherboard)
        {
            foreach (var def in WorkshopBuilder.Slots)
            {
                var anchor = motherboard.Find(def.name);
                if (anchor == null) continue;

                var marker = anchor.Find("Marker");
                var zone = anchor.gameObject.AddComponent<AssemblyZone>();
                zone.Configure(def.type, marker != null ? marker.GetComponent<Renderer>() : null);

                var box = anchor.GetComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(def.markerSize.x + 0.03f, 0.06f, def.markerSize.z + 0.03f);
                box.center = new Vector3(0f, 0.03f + WorkshopBuilder.MarkerHeight, 0f);
            }
        }

        static void BuildPhysicsTestObjects()
        {
            var root = new GameObject("PhysicsTest");
            var wood = WorkshopBuilder.Mat("Mat_Wood", new Color(0.62f, 0.45f, 0.26f), 0f, 0.25f);
            var orange = WorkshopBuilder.Mat("Mat_Orange", new Color(0.95f, 0.5f, 0.1f), 0f, 0.5f);
            var concrete = WorkshopBuilder.Mat("Mat_Concrete", new Color(0.33f, 0.34f, 0.37f), 0f, 0.25f);

            // піраміда ящиків: падіння, зіткнення, штовхання
            Vector3[] crates =
            {
                new Vector3(2.4f, 0.25f, -0.6f), new Vector3(2.4f, 0.25f, 0.0f),
                new Vector3(2.4f, 0.75f, -0.3f), new Vector3(3.0f, 0.25f, -0.3f)
            };
            for (int i = 0; i < crates.Length; i++)
            {
                var crate = WorkshopBuilder.Prim(PrimitiveType.Cube, $"Crate_{i + 1}", root.transform, crates[i],
                                                 Vector3.one * 0.5f, wood, true);
                var rb = crate.AddComponent<Rigidbody>();
                rb.mass = 2f;
                crate.AddComponent<PropCollisionFeedback>();
            }

            // рампа та куля, що скочується
            var ramp = WorkshopBuilder.Prim(PrimitiveType.Cube, "Ramp", root.transform, new Vector3(-2.6f, 0.28f, -0.6f),
                                            new Vector3(2.2f, 0.1f, 1.2f), concrete, true);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, -14f);

            var ball = WorkshopBuilder.Prim(PrimitiveType.Sphere, "TestBall", root.transform, new Vector3(-3.3f, 1.2f, -0.6f),
                                            Vector3.one * 0.3f, orange, true);
            ball.AddComponent<Rigidbody>().mass = 0.5f;
            ball.AddComponent<PropCollisionFeedback>();

            // нерухома перешкода-бар'єр
            WorkshopBuilder.Prim(PrimitiveType.Cube, "Barrier", root.transform, new Vector3(-0.2f, 0.2f, -0.2f),
                                 new Vector3(1.6f, 0.4f, 0.12f), orange, true);
        }
    }
}
