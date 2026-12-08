#if PCT_META_MR
using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Інформаційне вікно (World-Space Canvas) поруч з цифровим об'єктом: стан passthrough, дані Scene API,
    /// знайдена поверхня та статус просторового якоря. Саме це вікно закріплюється якорем.
    /// Збирається з коду через UiKit (лаб. 3), тому окремі префаби не потрібні.
    /// </summary>
    public class MrInfoPanel : MonoBehaviour
    {
        Text passthroughText, sceneText, surfaceText, anchorText;

        /// <summary>Корінь вікна — саме його позицію фіксує якір.</summary>
        public Transform Root { get; private set; }

        public void Build()
        {
            var go = new GameObject("MR Info Panel", typeof(RectTransform));
            Root = go.transform;
            go.transform.SetParent(transform, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(900f, 780f);
            rt.localScale = Vector3.one * 0.0007f;      // 900 px ≈ 0,63 м

            var bg = UiKit.Panel(go.transform, "Background", UiKit.PanelColor);
            UiKit.Stretch(bg.rectTransform);

            var stack = UiKit.VStack(go.transform, "Content", 16f, 32);
            UiKit.Stretch((RectTransform)stack.transform);

            UiKit.Label(stack.transform, "Тренажер збирання ПК — MR", 44, UiKit.TextColor,
                        TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(stack.transform, "Лабораторна 6.2: Passthrough · Scene API · Spatial Anchors", 26, UiKit.Muted);

            passthroughText = UiKit.Label(stack.transform, "Passthrough: …", 30);
            sceneText = UiKit.Label(stack.transform, "Сцена (Scene API): очікування даних кімнати…", 30, UiKit.Warn);
            surfaceText = UiKit.Label(stack.transform, "Поверхня: —", 30);
            anchorText = UiKit.Label(stack.transform, "Якір: ще не створювався", 30);
            UiKit.Label(stack.transform, MrInput.Hint, 24, UiKit.Muted);
        }

        public void SetPassthrough(string text) => Set(passthroughText, text, UiKit.TextColor);
        public void SetScene(string text, bool ok) => Set(sceneText, text, ok ? UiKit.Good : UiKit.Warn);
        public void SetSurface(string text, bool ok) => Set(surfaceText, text, ok ? UiKit.Good : UiKit.Warn);
        public void SetAnchor(string text, bool ok) => Set(anchorText, "Якір: " + text, ok ? UiKit.Good : UiKit.Warn);

        static void Set(Text label, string text, Color color)
        {
            if (label == null) return;
            label.text = text;
            label.color = color;
        }
    }
}
#endif
