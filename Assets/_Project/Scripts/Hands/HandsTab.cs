using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Вкладка «Руки» планшета: показує, чи відстежуються руки, значення щипка (Pinch)
    /// та вказівного жесту для кожної руки — для діагностики й демонстрації Hand Tracking.
    /// </summary>
    public class HandsTab : MonoBehaviour
    {
        [SerializeField] SpatialTablet tablet;
        [SerializeField] HandTrackingProbe probe;

        Text body;
        float nextRefresh;

        public void Configure(SpatialTablet spatialTablet, HandTrackingProbe handProbe)
        {
            tablet = spatialTablet;
            probe = handProbe;
        }

        void Start()
        {
            if (tablet == null) tablet = FindFirstObjectByType<SpatialTablet>();
            if (probe == null) probe = FindFirstObjectByType<HandTrackingProbe>();
            if (tablet == null) return;

            tablet.RegisterTab("hands", "Руки", 20, page =>
            {
                var stack = UiKit.VStack(page, "HandsStack", 10, 8);
                UiKit.Stretch((RectTransform)stack.transform);
                UiKit.Label(stack.transform, "Відстеження рук (Hand Tracking)", 32, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                body = UiKit.Label(stack.transform, string.Empty, 26, UiKit.TextColor, TextAnchor.UpperLeft);
                UiKit.Label(stack.transform,
                    "Щипок (pinch) — взяти деталь. Витягнутий вказівний палець — натиснути кнопку або тумблер на пульті.",
                    22, UiKit.Muted, TextAnchor.UpperLeft);
            });
        }

        void Update()
        {
            if (body == null || probe == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.15f;

            var sb = new StringBuilder();
            sb.AppendLine($"Підсистема XR Hands: {(probe.HasSubsystem ? "активна" : "не знайдена")}");
            sb.AppendLine(Describe("Ліва рука ", probe.Left));
            sb.AppendLine(Describe("Права рука", probe.Right));
            if (!probe.AnyHandTracked)
                sb.AppendLine("\nРуки не відстежуються — активний режим контролерів або руки поза зоною.");
            body.text = sb.ToString();
        }

        static string Describe(string label, HandSnapshot h)
        {
            if (!h.tracked) return $"{label}: не відстежується";
            string gesture = h.pinching ? "ЩИПОК" : h.pointing ? "вказівний жест" : "вільна";
            return $"{label}: відстежується · pinch {h.pinchDistance * 100f:F1} см · {gesture}";
        }
    }
}
