using UnityEngine;

namespace PCTrainer
{
    /// <summary>Тип комплектуючої, яку можна встановити в материнську плату.</summary>
    public enum PartType
    {
        None = 0,
        Cpu = 1,
        Ram = 2,
        Gpu = 3,
        Ssd = 4
    }

    public static class PartTypeExtensions
    {
        /// <summary>Українська назва типу для UI та логів.</summary>
        public static string ToUa(this PartType type)
        {
            switch (type)
            {
                case PartType.Cpu: return "Процесор (CPU)";
                case PartType.Ram: return "Оперативна пам'ять (RAM)";
                case PartType.Gpu: return "Відеокарта (GPU)";
                case PartType.Ssd: return "Накопичувач M.2 (SSD)";
                default: return "Невідомо";
            }
        }
    }

    /// <summary>
    /// Дані про комплектуючу. Висить на корені префабу деталі
    /// (поруч з Rigidbody і одним BoxCollider).
    /// </summary>
    [DisallowMultipleComponent]
    public class PCPart : MonoBehaviour
    {
        [Tooltip("До якого слота підходить деталь")]
        public PartType type = PartType.None;

        [Tooltip("Назва для відображення в інтерфейсі")]
        public string displayName;

        [TextArea(2, 4)]
        [Tooltip("Короткі характеристики (використовуються у картці деталі)")]
        public string specs;

        [Tooltip("Орієнтовна ціна, EUR")]
        public float priceEur;

        /// <summary>true, якщо деталь зараз зафіксована у слоті.</summary>
        public bool IsInstalled { get; set; }

        public string Title => string.IsNullOrEmpty(displayName) ? name : displayName;
    }
}
