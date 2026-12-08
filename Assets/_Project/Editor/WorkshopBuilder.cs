using System.IO;
using UnityEditor;
using UnityEngine;

namespace PCTrainer.EditorTools
{
    /// <summary>
    /// Спільний Editor-код проєкту: матеріали, примітиви, цех (підлога/стіни/світло/верстак)
    /// і префаби материнської плати та деталей. Його використовують білдери всіх лабораторних,
    /// тому сцени 1–5 мають однакову геометрію цеху.
    /// </summary>
    public static class WorkshopBuilder
    {
        public const string Root = "Assets/_Project";
        public const string ScenesDir = Root + "/Scenes";
        public const string PrefabsDir = Root + "/Prefabs";
        public const string MaterialsDir = Root + "/Materials";

        // ---------- Опис слотів материнської плати (локальні координати відносно плати) ----------

        public struct SlotDef
        {
            public string name;
            public PartType type;
            public Vector3 localPos;
            public Vector3 markerSize;

            public SlotDef(string name, PartType type, Vector3 localPos, Vector3 markerSize)
            {
                this.name = name; this.type = type; this.localPos = localPos; this.markerSize = markerSize;
            }
        }

        public const float BoardHeight = 0.02f;
        public const float MarkerHeight = 0.004f;

        public static readonly SlotDef[] Slots =
        {
            new SlotDef("Slot_Cpu",  PartType.Cpu, new Vector3(-0.12f, BoardHeight, 0.07f),  new Vector3(0.11f, MarkerHeight, 0.11f)),
            new SlotDef("Slot_Ram1", PartType.Ram, new Vector3( 0.16f, BoardHeight, 0.13f),  new Vector3(0.26f, MarkerHeight, 0.045f)),
            new SlotDef("Slot_Ram2", PartType.Ram, new Vector3( 0.16f, BoardHeight, 0.05f),  new Vector3(0.26f, MarkerHeight, 0.045f)),
            new SlotDef("Slot_Gpu",  PartType.Gpu, new Vector3( 0.00f, BoardHeight, -0.17f), new Vector3(0.30f, MarkerHeight, 0.035f)),
            new SlotDef("Slot_Ssd",  PartType.Ssd, new Vector3(-0.20f, BoardHeight, -0.04f), new Vector3(0.16f, MarkerHeight, 0.045f)),
        };

        // ---------- Службові функції ----------

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.35f, Color? emission = null)
        {
            EnsureFolder(MaterialsDir);
            string path = $"{MaterialsDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                      Vector3 localScale, Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        public static GameObject SavePrefab(GameObject sceneObject, string name)
        {
            EnsureFolder(PrefabsDir);
            string path = $"{PrefabsDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(sceneObject, path);
            Object.DestroyImmediate(sceneObject);
            return prefab;
        }

        public static GameObject LoadPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{name}.prefab");

        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            return go;
        }

        public static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
                if (s.path == scenePath) return;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---------- Цех: підлога, стіни, світло, верстак ----------

        public static readonly Vector3 BenchCenter = new Vector3(0f, 0f, 1.2f);
        public const float BenchTopY = 0.93f;
        public static readonly Vector3 MotherboardPosition = new Vector3(0.50f, BenchTopY, 1.20f);

        public static GameObject BuildEnvironment()
        {
            var concrete = Mat("Mat_Concrete", new Color(0.33f, 0.34f, 0.37f), 0f, 0.25f);
            var wall = Mat("Mat_Wall", new Color(0.78f, 0.80f, 0.83f), 0f, 0.1f);
            var benchMat = Mat("Mat_Bench", new Color(0.55f, 0.38f, 0.22f), 0f, 0.3f);
            var metal = Mat("Mat_BenchMetal", new Color(0.25f, 0.27f, 0.3f), 0.8f, 0.5f);
            var lamp = Mat("Mat_Lamp", Color.white, 0f, 0.5f, new Color(2f, 2f, 1.8f));

            var root = new GameObject("Environment");

            var floor = Prim(PrimitiveType.Cube, "Floor", root.transform, new Vector3(0, -0.05f, 0), new Vector3(8f, 0.1f, 6f), concrete, true);
            floor.isStatic = true;

            Prim(PrimitiveType.Cube, "Wall_Back",  root.transform, new Vector3(0, 1.5f, 3.05f),  new Vector3(8.2f, 3f, 0.1f), wall, true).isStatic = true;
            Prim(PrimitiveType.Cube, "Wall_Front", root.transform, new Vector3(0, 1.5f, -3.05f), new Vector3(8.2f, 3f, 0.1f), wall, true).isStatic = true;
            Prim(PrimitiveType.Cube, "Wall_Left",  root.transform, new Vector3(-4.05f, 1.5f, 0), new Vector3(0.1f, 3f, 6f), wall, true).isStatic = true;
            Prim(PrimitiveType.Cube, "Wall_Right", root.transform, new Vector3(4.05f, 1.5f, 0),  new Vector3(0.1f, 3f, 6f), wall, true).isStatic = true;

            // Верстак
            var bench = new GameObject("Workbench");
            bench.transform.SetParent(root.transform, false);
            bench.transform.position = BenchCenter;
            Prim(PrimitiveType.Cube, "Top", bench.transform, new Vector3(0, BenchTopY - 0.03f, 0), new Vector3(2.4f, 0.06f, 0.9f), benchMat, true);
            float lx = 1.12f, lz = 0.38f, lh = BenchTopY - 0.06f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Prim(PrimitiveType.Cube, "Leg", bench.transform, new Vector3(sx * lx, lh / 2f, sz * lz), new Vector3(0.07f, lh, 0.07f), metal, true);
            bench.isStatic = true;
            foreach (Transform t in bench.transform) t.gameObject.isStatic = true;

            // Світло
            var sun = new GameObject("Directional Light");
            sun.transform.SetParent(root.transform, false);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 0.8f;
            sunLight.shadows = LightShadows.Soft;

            foreach (var x in new[] { -1.5f, 1.5f })
            {
                var panel = Prim(PrimitiveType.Cube, "CeilingLamp", root.transform, new Vector3(x, 2.95f, 1.0f), new Vector3(1.0f, 0.05f, 0.4f), lamp);
                var pl = new GameObject("PointLight");
                pl.transform.SetParent(panel.transform, false);
                pl.transform.localPosition = new Vector3(0, -3f, 0);
                var light = pl.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 7f;
                light.intensity = 3f;
                light.color = new Color(1f, 0.96f, 0.88f);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);

            return root;
        }

        // ---------- Префаби ----------

        /// <summary>Розміри (ширина, висота, глибина) колайдера кожної деталі.</summary>
        public static Vector3 PartSize(PartType type)
        {
            switch (type)
            {
                case PartType.Cpu: return new Vector3(0.09f, 0.014f, 0.09f);
                case PartType.Ram: return new Vector3(0.24f, 0.012f, 0.040f);
                case PartType.Gpu: return new Vector3(0.30f, 0.036f, 0.11f);
                case PartType.Ssd: return new Vector3(0.16f, 0.008f, 0.040f);
                default: return Vector3.one * 0.05f;
            }
        }

        public static string PartPrefabName(PartType type)
        {
            switch (type)
            {
                case PartType.Cpu: return "Part_CPU";
                case PartType.Ram: return "Part_RAM";
                case PartType.Gpu: return "Part_GPU";
                case PartType.Ssd: return "Part_SSD";
                default: return "Part_Unknown";
            }
        }

        /// <summary>Створює (або перезаписує) префаб комплектуючої. Початок координат — центр низу деталі.</summary>
        public static GameObject CreatePartPrefab(PartType type)
        {
            var black = Mat("Mat_Black", new Color(0.04f, 0.04f, 0.045f), 0.2f, 0.5f);
            var silver = Mat("Mat_Silver", new Color(0.82f, 0.83f, 0.86f), 0.9f, 0.7f);
            var gold = Mat("Mat_Gold", new Color(0.95f, 0.75f, 0.2f), 1f, 0.7f);
            var pcbGreen = Mat("Mat_PcbGreen", new Color(0.06f, 0.32f, 0.16f), 0f, 0.5f);
            var pcbTeal = Mat("Mat_PcbTeal", new Color(0.05f, 0.24f, 0.34f), 0f, 0.5f);
            var pcbDark = Mat("Mat_PcbDark", new Color(0.09f, 0.09f, 0.12f), 0f, 0.5f);
            var gpuBody = Mat("Mat_GpuBody", new Color(0.13f, 0.13f, 0.15f), 0.3f, 0.45f);
            var accent = Mat("Mat_Accent", new Color(0.85f, 0.15f, 0.15f), 0f, 0.5f, new Color(0.6f, 0.05f, 0.05f));

            var root = new GameObject(PartPrefabName(type));
            var t = root.transform;
            Vector3 size = PartSize(type);

            switch (type)
            {
                case PartType.Cpu:
                    Prim(PrimitiveType.Cube, "Substrate", t, new Vector3(0, 0.002f, 0), new Vector3(0.09f, 0.004f, 0.09f), pcbGreen);
                    Prim(PrimitiveType.Cube, "HeatSpreader", t, new Vector3(0, 0.008f, 0), new Vector3(0.065f, 0.008f, 0.065f), silver);
                    Prim(PrimitiveType.Cube, "Marker", t, new Vector3(-0.038f, 0.0045f, -0.038f), new Vector3(0.008f, 0.001f, 0.008f), gold);
                    break;

                case PartType.Ram:
                    Prim(PrimitiveType.Cube, "Pcb", t, new Vector3(0, 0.0015f, 0), new Vector3(0.24f, 0.003f, 0.04f), pcbTeal);
                    foreach (var x in new[] { -0.085f, -0.03f, 0.025f, 0.08f })
                        Prim(PrimitiveType.Cube, "Chip", t, new Vector3(x, 0.006f, 0), new Vector3(0.035f, 0.006f, 0.028f), black);
                    Prim(PrimitiveType.Cube, "Contacts", t, new Vector3(0, 0.0008f, -0.018f), new Vector3(0.2f, 0.0016f, 0.006f), gold);
                    break;

                case PartType.Gpu:
                    Prim(PrimitiveType.Cube, "Body", t, new Vector3(0, 0.016f, 0), new Vector3(0.30f, 0.032f, 0.11f), gpuBody);
                    foreach (var x in new[] { -0.075f, 0.075f })
                    {
                        Prim(PrimitiveType.Cylinder, "Fan", t, new Vector3(x, 0.034f, 0), new Vector3(0.085f, 0.002f, 0.085f), black);
                        Prim(PrimitiveType.Cylinder, "FanHub", t, new Vector3(x, 0.0365f, 0), new Vector3(0.02f, 0.0015f, 0.02f), silver);
                    }
                    Prim(PrimitiveType.Cube, "AccentStrip", t, new Vector3(0, 0.0335f, 0.049f), new Vector3(0.30f, 0.003f, 0.008f), accent);
                    Prim(PrimitiveType.Cube, "PcieContacts", t, new Vector3(0, 0.0008f, -0.045f), new Vector3(0.16f, 0.0016f, 0.008f), gold);
                    break;

                case PartType.Ssd:
                    Prim(PrimitiveType.Cube, "Pcb", t, new Vector3(0, 0.001f, 0), new Vector3(0.16f, 0.002f, 0.04f), pcbDark);
                    foreach (var x in new[] { -0.04f, 0.01f })
                        Prim(PrimitiveType.Cube, "NandChip", t, new Vector3(x, 0.0035f, 0), new Vector3(0.035f, 0.003f, 0.03f), black);
                    Prim(PrimitiveType.Cube, "Controller", t, new Vector3(0.055f, 0.0035f, 0), new Vector3(0.02f, 0.003f, 0.02f), silver);
                    break;
            }

            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = new Vector3(0, size.y / 2f, 0);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var part = root.AddComponent<PCPart>();
            part.type = type;
            switch (type)
            {
                case PartType.Cpu:
                    part.displayName = "Процесор 6 ядер / 12 потоків";
                    part.specs = "Сокет AM5-типу · 3.8–5.1 ГГц · TDP 65 Вт";
                    part.priceEur = 220f; break;
                case PartType.Ram:
                    part.displayName = "Модуль пам'яті DDR5 16 ГБ";
                    part.specs = "DDR5-6000 · CL30 · 1.35 В";
                    part.priceEur = 75f; break;
                case PartType.Gpu:
                    part.displayName = "Відеокарта 12 ГБ GDDR6";
                    part.specs = "PCIe 4.0 x16 · 12 ГБ GDDR6 · TDP 200 Вт";
                    part.priceEur = 420f; break;
                case PartType.Ssd:
                    part.displayName = "NVMe SSD M.2 1 ТБ";
                    part.specs = "PCIe 4.0 x4 · читання до 7000 МБ/с";
                    part.priceEur = 85f; break;
            }

            root.AddComponent<PartCollisionFeedback>();
            return SavePrefab(root, PartPrefabName(type));
        }

        /// <summary>Префаб материнської плати з якорями слотів Slot_* та їх візуальними маркерами.</summary>
        public static GameObject CreateMotherboardPrefab()
        {
            var board = Mat("Mat_Board", new Color(0.05f, 0.28f, 0.14f), 0f, 0.45f);
            var slot = Mat("Mat_Slot", new Color(0.15f, 0.45f, 0.95f), 0f, 0.3f);
            var silver = Mat("Mat_Silver", new Color(0.82f, 0.83f, 0.86f), 0.9f, 0.7f);

            var root = new GameObject("Motherboard");
            var t = root.transform;
            Prim(PrimitiveType.Cube, "Board", t, new Vector3(0, BoardHeight / 2f, 0), new Vector3(0.60f, BoardHeight, 0.50f), board, true);

            // декоративні елементи
            Prim(PrimitiveType.Cube, "VrmHeatsink", t, new Vector3(-0.25f, BoardHeight + 0.012f, 0.19f), new Vector3(0.08f, 0.024f, 0.10f), silver);
            Prim(PrimitiveType.Cube, "ChipsetHeatsink", t, new Vector3(0.18f, BoardHeight + 0.008f, -0.07f), new Vector3(0.07f, 0.016f, 0.07f), silver);

            foreach (var def in Slots)
            {
                var anchor = new GameObject(def.name);
                anchor.transform.SetParent(t, false);
                anchor.transform.localPosition = def.localPos;
                Prim(PrimitiveType.Cube, "Marker", anchor.transform,
                     new Vector3(0, MarkerHeight / 2f, 0), def.markerSize, slot);
            }

            return SavePrefab(root, "Motherboard");
        }

        public static void CreateAllPrefabs()
        {
            EnsureFolder(PrefabsDir);
            CreatePartPrefab(PartType.Cpu);
            CreatePartPrefab(PartType.Ram);
            CreatePartPrefab(PartType.Gpu);
            CreatePartPrefab(PartType.Ssd);
            CreateMotherboardPrefab();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Розкладає деталі на верстаку ліворуч від плати. Повертає створені об'єкти.
        /// prefabSuffix дозволяє брати варіанти префабів (наприклад "_VR" у лабораторних 2–5).
        /// </summary>
        public static GameObject[] PlacePartsOnBench(string prefabSuffix = "", Transform parent = null)
        {
            float y = BenchTopY + 0.002f;
            var placements = new (PartType type, Vector3 pos)[]
            {
                (PartType.Cpu, new Vector3(-0.95f, y, 1.00f)),
                (PartType.Ram, new Vector3(-0.60f, y, 1.38f)),
                (PartType.Ram, new Vector3(-0.60f, y, 1.20f)),
                (PartType.Gpu, new Vector3(-0.35f, y, 0.95f)),
                (PartType.Ssd, new Vector3(-0.90f, y, 1.30f)),
            };

            var result = new GameObject[placements.Length];
            for (int i = 0; i < placements.Length; i++)
            {
                var prefab = LoadPrefab(PartPrefabName(placements[i].type) + prefabSuffix);
                result[i] = Spawn(prefab, placements[i].pos, Quaternion.Euler(0, i == 3 ? 0f : 90f * (i % 2), 0), parent);
            }
            return result;
        }
    }
}
