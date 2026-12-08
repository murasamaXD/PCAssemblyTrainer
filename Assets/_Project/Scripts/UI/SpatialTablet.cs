using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace PCTrainer
{
    /// <summary>
    /// Просторовий планшет: World-Space Canvas з вкладками.
    /// Відкривається за запитом (кнопка Menu лівого контролера або клавіша M у симуляторі),
    /// з'являється перед обличчям користувача. Вкладки реєструють самі себе через RegisterTab().
    /// Взаємодія — дистанційним променем (Ray) і дотиком пальця/контролера (Poke) через XR UI Input Module.
    /// </summary>
    public class SpatialTablet : MonoBehaviour
    {
        const float CanvasWidth = 900f;
        const float CanvasHeight = 640f;
        const float MetersPerUnit = 0.001f;

        [SerializeField] Transform head;
        [SerializeField] bool startVisible = false;
        [SerializeField] float distanceFromHead = 0.7f;
        [SerializeField] float heightOffset = -0.12f;

        sealed class TabInfo
        {
            public string id;
            public string title;
            public int order;
            public Action<RectTransform> build;
            public RectTransform page;
            public Button button;
            public Image buttonImage;
        }

        readonly List<TabInfo> tabs = new List<TabInfo>();
        Canvas canvas;
        RectTransform tabBar;
        RectTransform pages;
        InputAction menuAction;
        string activeTabId;

        public bool IsVisible => canvas != null && canvas.gameObject.activeSelf;

        public void Configure(Transform headTransform) => head = headTransform;

        void Awake()
        {
            BuildShell();
        }

        void Start()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (canvas != null && head != null)
                canvas.worldCamera = head.GetComponent<Camera>();

            SetVisible(startVisible);
        }

        void OnEnable()
        {
            menuAction = new InputAction("TabletMenu", InputActionType.Button);
            menuAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            menuAction.AddBinding("<XRController>{LeftHand}/menuButton");
            menuAction.AddBinding("<Keyboard>/m");
            menuAction.performed += OnMenuPerformed;
            menuAction.Enable();
        }

        void OnDisable()
        {
            if (menuAction == null) return;
            menuAction.performed -= OnMenuPerformed;
            menuAction.Disable();
            menuAction.Dispose();
            menuAction = null;
        }

        void OnMenuPerformed(InputAction.CallbackContext ctx) => Toggle();

        // ---------- Побудова оболонки ----------

        void BuildShell()
        {
            var canvasGo = new GameObject("TabletCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();

            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
            rt.localScale = Vector3.one * MetersPerUnit;

            var background = UiKit.Panel(rt, "Background", UiKit.PanelColor);
            UiKit.Stretch(background.rectTransform);

            // Верхня смуга: назва + кнопка закриття
            var header = UiKit.HStack(rt, "Header", 8, 10);
            var headerRt = (RectTransform)header.transform;
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(0f, 76f);
            var title = UiKit.Label(header.transform, "Тренажер збирання ПК", 34, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Size(title.gameObject, -1f, -1f, 1f);
            var close = UiKit.MakeButton(header.transform, "X", Hide, UiKit.Bad, 32, 56f);
            UiKit.Size(close.gameObject, 76f, 56f, 0f);

            // Смуга вкладок
            var tabBarLayout = UiKit.HStack(rt, "TabBar", 8, 8);
            tabBar = (RectTransform)tabBarLayout.transform;
            tabBar.anchorMin = new Vector2(0f, 1f);
            tabBar.anchorMax = new Vector2(1f, 1f);
            tabBar.pivot = new Vector2(0.5f, 1f);
            tabBar.anchoredPosition = new Vector2(0f, -76f);
            tabBar.sizeDelta = new Vector2(0f, 72f);

            // Область сторінок
            pages = UiKit.NewRect("Pages", rt);
            UiKit.Stretch(pages, 16, 16, 16, 160);
        }

        // ---------- API вкладок ----------

        /// <summary>Реєструє вкладку. build отримує порожній контейнер сторінки, який слід наповнити.</summary>
        public void RegisterTab(string id, string title, int order, Action<RectTransform> build)
        {
            var info = new TabInfo { id = id, title = title, order = order, build = build };

            info.page = UiKit.NewRect("Page_" + id, pages);
            UiKit.Stretch(info.page);
            info.page.gameObject.SetActive(false);
            build?.Invoke(info.page);

            tabs.Add(info);
            tabs.Sort((a, b) => a.order.CompareTo(b.order));
            RebuildTabBar();

            if (activeTabId == null) ShowTab(id);
        }

        public void ShowTab(string id)
        {
            activeTabId = id;
            foreach (var t in tabs)
            {
                bool active = t.id == id;
                if (t.page != null) t.page.gameObject.SetActive(active);
                if (t.buttonImage != null) t.buttonImage.color = active ? UiKit.Accent : new Color(0.20f, 0.24f, 0.32f, 1f);
            }
        }

        void RebuildTabBar()
        {
            UiKit.ClearChildren(tabBar);
            foreach (var t in tabs)
            {
                string id = t.id;
                t.button = UiKit.MakeButton(tabBar, t.title, () => ShowTab(id), UiKit.Accent, 28, 56f);
                t.buttonImage = t.button.GetComponent<Image>();
            }
            if (activeTabId != null) ShowTab(activeTabId);
        }

        // ---------- Показ / ховання ----------

        public void Toggle() => SetVisible(!IsVisible);
        public void Show() => SetVisible(true);
        public void Hide() => SetVisible(false);

        public void SetVisible(bool visible)
        {
            if (canvas == null) return;
            canvas.gameObject.SetActive(visible);
            if (visible) PlaceInFrontOfHead();
        }

        void PlaceInFrontOfHead()
        {
            if (head == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3 position = head.position + flatForward * distanceFromHead + Vector3.up * heightOffset;
            transform.position = position;
            // Полотно «дивиться» своєю віссю +Z від глядача, тому повертаємо у напрямку від голови.
            transform.rotation = Quaternion.LookRotation(position - head.position, Vector3.up);
        }
    }
}
