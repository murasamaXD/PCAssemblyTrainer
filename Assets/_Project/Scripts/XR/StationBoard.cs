using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Невелике 3D-табло над платою з прогресом збірки («Встановлено: 2/5»).
    /// Лабораторна 3 додає повноцінний просторовий інтерфейс, а це табло — мінімальний
    /// зворотний зв'язок для лабораторної 2. Повертається обличчям до гравця.
    /// </summary>
    [RequireComponent(typeof(TextMesh))]
    public class StationBoard : MonoBehaviour
    {
        [SerializeField] AssemblyStation station;

        TextMesh text;

        public void Configure(AssemblyStation assemblyStation) => station = assemblyStation;

        void Awake()
        {
            text = GetComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.0045f;   // висота символу ≈ characterSize·fontSize·0.1 ≈ 3 см
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.white;
            var meshRenderer = GetComponent<MeshRenderer>();
            if (font != null && meshRenderer != null) meshRenderer.sharedMaterial = font.material;
        }

        void OnEnable()
        {
            if (station == null) return;
            station.PartInstalled += OnChanged;
            station.PartRemoved += OnChanged;
            station.PartRejected += OnRejected;
            station.Completed += OnCompleted;
            Refresh();
        }

        void OnDisable()
        {
            if (station == null) return;
            station.PartInstalled -= OnChanged;
            station.PartRemoved -= OnChanged;
            station.PartRejected -= OnRejected;
            station.Completed -= OnCompleted;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = transform.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away);
        }

        void OnChanged(PartType type, string slot) => Refresh();
        void OnRejected(PartType expected, PartType got, string slot) => text.text = $"Не та деталь!\nСлот: {expected.ToUa()}";
        void OnCompleted() => text.text = "ПК зібрано!\n5/5 слотів";

        void Refresh()
        {
            if (station == null || text == null) return;
            text.text = $"Встановлено: {station.InstalledCount}/{station.TotalSlots}";
        }
    }
}
