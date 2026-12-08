#if PCT_META_MR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace PCTrainer
{
    /// <summary>
    /// Passthrough: камера з прозорим альфа-каналом + шар OVRPassthroughLayer (Underlay) —
    /// реальне оточення (у симуляторі — синтетична кімната) видно «за» віртуальними об'єктами.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PassthroughSetup : MonoBehaviour
    {
        public Camera eyeCamera;
        public OVRPassthroughLayer layer;
        [Tooltip("Колір тла, коли passthrough вимкнено (чисто віртуальний режим).")]
        public Color virtualBackground = new Color(0.05f, 0.07f, 0.12f, 1f);

        public bool PassthroughOn { get; private set; }

        void Awake()
        {
            if (layer == null) layer = FindFirstObjectByType<OVRPassthroughLayer>();
            if (eyeCamera == null) eyeCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();

            if (layer != null)
            {
                // Underlay: passthrough малюється під віртуальними об'єктами. Поле задаємо через reflection,
                // бо його видимість різниться між версіями SDK; у сцені воно вже виставлене білдером.
                layer.enabled = false;
                if (!MrReflection.TrySet(layer, "overlayType", "Underlay"))
                    Debug.Log("[VR Lab 6] Не вдалося виставити OVRPassthroughLayer.overlayType з коду — " +
                              "перевірте в Inspector: Placement = Underlay.");
            }
            else
            {
                Debug.LogWarning("[VR Lab 6] OVRPassthroughLayer не знайдено в сцені. " +
                                 "Додайте компонент до OVRCameraRig (або перебудуйте сцену: VR Lab ▸ Лаб 6 ▸ 2).");
            }
        }

        void Start()
        {
            EnsureFloorOrigin();
            SetPassthrough(true);
        }

        /// <summary>
        /// Дані кімнати (Scene API) відраховуються від ПІДЛОГИ, тому система відстеження має працювати
        /// в режимі Floor Level — інакше камера опиняється в точці (0,0,0), а контури зсуваються
        /// на висоту голови. Виставляємо режим і в Meta (OVRManager), і в Unity XR.
        /// </summary>
        public void EnsureFloorOrigin()
        {
            var manager = FindFirstObjectByType<OVRManager>();
            if (manager != null) MrReflection.TrySet(manager, "trackingOriginType", "FloorLevel");

            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            foreach (var subsystem in subsystems)
                subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }

        /// <summary>Режим відстеження для діагностики в консолі.</summary>
        public string DescribeOrigin()
        {
            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            if (subsystems.Count == 0) return "XR-підсистему не знайдено";
            return subsystems[0].GetTrackingOriginMode().ToString();
        }

        public void SetPassthrough(bool on)
        {
            PassthroughOn = on && layer != null;
            if (layer != null) layer.enabled = on;

            if (eyeCamera != null)
            {
                // Прозорий альфа-канал: тло камери — Solid Color з alpha = 0, тому композитор
                // показує passthrough крізь «порожні» пікселі.
                eyeCamera.clearFlags = CameraClearFlags.SolidColor;
                eyeCamera.backgroundColor = on ? new Color(0f, 0f, 0f, 0f) : virtualBackground;
            }
        }

        public void Toggle() => SetPassthrough(!PassthroughOn);

        public string Describe()
        {
            if (layer == null) return "Passthrough: OVRPassthroughLayer не знайдено";
            return PassthroughOn
                ? "Passthrough: УВІМКНЕНО (Underlay, альфа камери = 0)"
                : "Passthrough: вимкнено (віртуальне тло)";
        }
    }
}
#endif
