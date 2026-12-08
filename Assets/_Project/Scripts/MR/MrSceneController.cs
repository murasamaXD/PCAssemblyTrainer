#if PCT_META_MR
using System.Collections;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Керує всією MR-сценою лабораторної 6.2:
    ///  1) чекає, поки MRUK завантажить кімнату (у симуляторі — синтетична кімната);
    ///  2) показує семантичні площини (Scene API);
    ///  3) знаходить стіл і ставить на нього цифрову материнську плату (прив'язка до реальної поверхні);
    ///  4) розміщує інформаційне вікно поруч і відновлює його з просторового якоря (Local Persistence).
    /// </summary>
    public class MrSceneController : MonoBehaviour
    {
        public GameObject digitalObjectPrefab;
        [Tooltip("Скільки секунд чекати дані кімнати, перш ніж показати підказку.")]
        public float sceneWaitSeconds = 12f;

        PassthroughSetup passthrough;
        SemanticPlaneVisualizer planes;
        SpatialAnchorService anchors;
        MrInfoPanel panel;
        Transform panelRoot;
        GameObject digitalObject;
        bool sceneLoaded;

        void Start()
        {
            passthrough = Ensure<PassthroughSetup>();
            planes = Ensure<SemanticPlaneVisualizer>();
            anchors = Ensure<SpatialAnchorService>();
            panel = Ensure<MrInfoPanel>();

            panel.Build();
            panelRoot = panel.Root;
            panel.SetPassthrough(passthrough.Describe());
            PlacePanelInFrontOfUser();

            anchors.StatusChanged += (text, ok) => panel.SetAnchor(text, ok);
            anchors.PoseRestored += OnPoseRestored;

            StartCoroutine(WaitForScene());
        }

        T Ensure<T>() where T : Component
        {
            var c = GetComponent<T>();
            return c != null ? c : gameObject.AddComponent<T>();
        }

        // ---------- очікування даних кімнати ----------

        IEnumerator WaitForScene()
        {
            float waited = 0f;
            while (MRUK.Instance == null && waited < sceneWaitSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (MRUK.Instance == null)
            {
                panel.SetScene("Сцена: об'єкта MRUK немає. Перебудуйте сцену (VR Lab ▸ Лаб 6 ▸ 2).", false);
                yield break;
            }

            MRUK.Instance.SceneLoadedEvent.AddListener(OnSceneLoaded);
            if (MRUK.Instance.GetCurrentRoom() != null) OnSceneLoaded();

            while (!sceneLoaded && waited < sceneWaitSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!sceneLoaded)
            {
                panel.SetScene("Сцена: дані кімнати не отримано. У Meta XR Simulator оберіть кімнату " +
                               "(Choose environment) і перезапустіть Play.", false);
                Debug.LogWarning("[VR Lab 6] MRUK не завантажив кімнату. Перевірте: симулятор запущено й активний як " +
                                 "OpenXR runtime, обрано синтетичну кімнату, Data Source в MRUK = Device.");
            }
        }

        void OnDestroy()
        {
            if (MRUK.Instance != null) MRUK.Instance.SceneLoadedEvent.RemoveListener(OnSceneLoaded);
        }

        // ---------- кімната завантажена ----------

        void OnSceneLoaded()
        {
            var room = MRUK.Instance != null ? MRUK.Instance.GetCurrentRoom() : null;
            if (room == null)
            {
                panel.SetScene("Сцена: кімнату не знайдено", false);
                return;
            }

            sceneLoaded = true;
            passthrough.EnsureFloorOrigin();
            LogCoordinateDiagnostics(room);
            string summary = planes.Build(room);
            panel.SetScene("Сцена (Scene API): " + summary, true);
            Debug.Log("[VR Lab 6] Scene API — семантичні площини: " + summary);

            PlaceDigitalObject(room);
            anchors.LoadSaved();       // відновлення якоря після «перезапуску» (Local Persistence)
        }

        /// <summary>Діагностика збігу координат: висота камери має бути ≈ зросту (1,5–1,8 м), підлоги — ≈ 0.</summary>
        void LogCoordinateDiagnostics(MRUKRoom room)
        {
            var cam = Camera.main;
            Debug.Log($"[VR Lab 6] Координати: камера y={(cam != null ? cam.transform.position.y : float.NaN):F2} м, " +
                      $"підлога кімнати y={TableSurfaceFinder.FloorY(room):F2} м, " +
                      $"режим відстеження={passthrough.DescribeOrigin()}");
        }

        void PlaceDigitalObject(MRUKRoom room)
        {
            if (digitalObject != null) Destroy(digitalObject);

            if (!TableSurfaceFinder.TryFind(room, out SurfaceInfo surface))
            {
                panel.SetSurface("Поверхня: не знайдено жодної горизонтальної поверхні", false);
                return;
            }
            Debug.Log("[VR Lab 6] Поверхня для об'єкта: " + surface.Describe());
            panel.SetSurface("Поверхня: " + surface.Describe(), surface.isTable);

            if (digitalObjectPrefab == null) return;

            // Плата має розмір 0,60×0,50 м — зменшуємо, якщо стіл малий.
            float fit = Mathf.Min(surface.size.x, surface.size.y);
            float scale = fit > 0.05f ? Mathf.Clamp(fit * 0.8f / 0.6f, 0.3f, 1f) : 1f;

            Vector3 toUser = Vector3.back;
            var cam = Camera.main;
            if (cam != null)
            {
                toUser = cam.transform.position - surface.topPoint;
                toUser.y = 0f;
                if (toUser.sqrMagnitude < 0.0001f) toUser = Vector3.back;
            }

            digitalObject = Instantiate(digitalObjectPrefab,
                                        surface.topPoint + Vector3.up * 0.002f,
                                        Quaternion.LookRotation(toUser.normalized));
            digitalObject.name = "Motherboard (на поверхні: " + surface.kind + ")";
            digitalObject.transform.localScale = Vector3.one * scale;

            // Вікно за замовчуванням — праворуч від плати, трохи вище столу.
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
            Vector3 panelPos = surface.topPoint + right * (0.30f * scale + 0.35f) + Vector3.up * 0.30f;
            panelRoot.position = panelPos;
            FacePanelToUser();
        }

        // ---------- панель: положення ----------

        void PlacePanelInFrontOfUser()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            panelRoot.position = cam.transform.position + fwd.normalized * 0.9f + Vector3.down * 0.1f;
            FacePanelToUser();
        }

        void FacePanelToUser()
        {
            var cam = Camera.main;
            if (cam == null || panelRoot == null) return;
            Vector3 away = panelRoot.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) panelRoot.rotation = Quaternion.LookRotation(away);
        }

        void OnPoseRestored(Vector3 position, Quaternion rotation, bool viaMetaAnchor)
        {
            panelRoot.SetPositionAndRotation(position, rotation);
            Debug.Log($"[VR Lab 6] Вікно відновлено у {SpatialAnchorService.Fmt(position)} " +
                      (viaMetaAnchor ? "(Meta Spatial Anchor)" : "(резервна поза)"));
        }

        // ---------- керування ----------

        void Update()
        {
            if (panelRoot == null) return;

            if (MrInput.SaveAnchor()) anchors.CreateAndSave(panelRoot.position, panelRoot.rotation);
            if (MrInput.EraseAnchor()) anchors.EraseSaved();
            if (MrInput.ReloadAnchor()) anchors.LoadSaved();

            if (MrInput.MovePanel())
            {
                anchors.Release();
                PlacePanelInFrontOfUser();
                panel.SetAnchor("вікно перенесено — натисніть A (або 1), щоб закріпити його в новому місці", false);
            }
            if (MrInput.TogglePassthrough())
            {
                passthrough.Toggle();
                panel.SetPassthrough(passthrough.Describe());
            }
            if (MrInput.TogglePlanes()) planes.Toggle();
        }

        void LateUpdate()
        {
            if (panelRoot == null) return;
            var tr = anchors != null ? anchors.AnchorTransform : null;
            if (tr != null) panelRoot.position = tr.position;      // вікно «приклеєне» до якоря
            FacePanelToUser();
        }
    }
}
#endif
