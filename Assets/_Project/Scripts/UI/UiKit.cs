using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Мінімальна «бібліотека» для побудови UGUI-інтерфейсу з коду
    /// (кнопки, перемикачі, слайдер, поле введення, стеки). Усе збирається в рантаймі,
    /// тому для інтерфейсу не потрібні окремі префаби, а Cyrillic працює через вбудований шрифт.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.13f, 0.97f);
        public static readonly Color CardColor = new Color(0.12f, 0.15f, 0.21f, 1f);
        public static readonly Color Accent = new Color(0.20f, 0.52f, 0.95f, 1f);
        public static readonly Color Good = new Color(0.15f, 0.65f, 0.33f, 1f);
        public static readonly Color Bad = new Color(0.82f, 0.24f, 0.24f, 1f);
        public static readonly Color Warn = new Color(0.95f, 0.70f, 0.15f, 1f);
        public static readonly Color Muted = new Color(0.66f, 0.71f, 0.79f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.96f, 0.98f, 1f);

        static Font cachedFont;
        public static Font DefaultFont
        {
            get
            {
                if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return cachedFont;
            }
        }

        // ---------- Базові блоки ----------

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static LayoutElement Size(GameObject go, float preferredWidth = -1f, float preferredHeight = -1f,
                                         float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
            if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f) le.flexibleHeight = flexibleHeight;
            return le;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static VerticalLayoutGroup VStack(Transform parent, string name, float spacing = 10f, int padding = 0)
        {
            var rt = NewRect(name, parent);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HStack(Transform parent, string name, float spacing = 10f, int padding = 0)
        {
            var rt = NewRect(name, parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            return h;
        }

        public static Text Label(Transform parent, string text, int size = 28, Color? color = null,
                                 TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = NewRect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color ?? TextColor;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        // ---------- Інтерактивні елементи ----------

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, Color? background = null,
                                        int fontSize = 30, float height = 72f)
        {
            var rt = NewRect("Button_" + label, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = background ?? Accent;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.normalColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.58f, 0.58f, 0.58f, 1f);
            colors.selectedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var text = Label(rt, label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 8, 4, 8, 4);

            Size(rt.gameObject, -1f, height);
            return btn;
        }

        public static Toggle MakeToggle(Transform parent, string label, bool value, UnityAction<bool> onChanged,
                                        int fontSize = 28, float height = 64f)
        {
            var rt = NewRect("Toggle_" + label, parent);
            var hitArea = rt.gameObject.AddComponent<Image>();      // майже прозорий фон: збільшує область натискання
            hitArea.color = new Color(1f, 1f, 1f, 0.02f);
            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };

            var bg = Panel(rt, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            bg.rectTransform.pivot = new Vector2(0f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(48f, 48f);
            bg.rectTransform.anchoredPosition = new Vector2(8f, 0f);

            var check = Panel(bg.transform, "Checkmark", Good);
            Stretch(check.rectTransform, 8, 8, 8, 8);

            var text = Label(rt, label, fontSize);
            Stretch(text.rectTransform, 74, 0, 8, 0);

            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = value;
            if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);

            Size(rt.gameObject, -1f, height);
            return toggle;
        }

        public static Slider MakeSlider(Transform parent, float min, float max, float value, UnityAction<float> onChanged,
                                        float height = 56f)
        {
            var rt = NewRect("Slider", parent);
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };

            var bg = Panel(rt, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.7f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = NewRect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(10f, 0f);
            fillArea.offsetMax = new Vector2(-10f, 0f);

            var fill = Panel(fillArea, "Fill", Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            var handleArea = NewRect("Handle Slide Area", rt);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(20f, 0f);
            handleArea.offsetMax = new Vector2(-20f, 0f);

            var handle = Panel(handleArea, "Handle", Color.white);
            handle.rectTransform.sizeDelta = new Vector2(40f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            Size(rt.gameObject, -1f, height);
            return slider;
        }

        public static InputField MakeInput(Transform parent, string placeholder, string value, int fontSize = 30,
                                           float height = 68f)
        {
            var rt = NewRect("InputField", parent);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.19f, 0.26f, 1f);
            var input = rt.gameObject.AddComponent<InputField>();
            input.navigation = new Navigation { mode = Navigation.Mode.None };

            var text = Label(rt, string.Empty, fontSize);
            text.supportRichText = false;
            text.raycastTarget = false;
            Stretch(text.rectTransform, 14, 6, 14, 6);

            var ph = Label(rt, placeholder, fontSize, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Italic);
            Stretch(ph.rectTransform, 14, 6, 14, 6);

            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = bg;
            input.text = value;

            Size(rt.gameObject, -1f, height);
            return input;
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);      // Destroy відбувається наприкінці кадру — ховаємо одразу
                Object.Destroy(child);
            }
        }
    }
}
