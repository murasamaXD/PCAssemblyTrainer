using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Вкладка «Налаштування»: форма з перемикачами, слайдером, полем введення (ID оператора)
    /// з екранним цифровим блоком та кнопками «Зберегти» / «Скинути».
    /// </summary>
    public class SettingsTab : MonoBehaviour
    {
        const int MaxOperatorIdLength = 6;

        [SerializeField] SpatialTablet tablet;

        TrainerSettings draft;
        Toggle hintsToggle;
        Toggle strapToggle;
        Slider volumeSlider;
        InputField operatorInput;
        Text statusLabel;

        public void Configure(SpatialTablet spatialTablet) => tablet = spatialTablet;

        void Start()
        {
            if (tablet == null) tablet = FindFirstObjectByType<SpatialTablet>();
            if (tablet == null) { Debug.LogError("[SettingsTab] Не знайдено SpatialTablet."); return; }

            TrainerSettings.Current.Apply();
            tablet.RegisterTab("settings", "Налаштування", 10, Build);
        }

        void Build(RectTransform page)
        {
            draft = TrainerSettings.Current.Clone();

            var root = UiKit.HStack(page, "SettingsRoot", 24, 4);
            UiKit.Stretch((RectTransform)root.transform);

            // ---- ліва колонка: поля форми ----
            var left = UiKit.VStack(root.transform, "Form", 10, 0);
            UiKit.Size(left.gameObject, 470f, -1f, 0f);

            UiKit.Label(left.transform, "Параметри стенда", 32, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            hintsToggle = UiKit.MakeToggle(left.transform, "Підказки над деталями", draft.showHints, v => { draft.showHints = v; MarkDirty(); });
            strapToggle = UiKit.MakeToggle(left.transform, "Антистатичний браслет", draft.antiStaticStrap, v => { draft.antiStaticStrap = v; MarkDirty(); });

            UiKit.Label(left.transform, "Гучність ефектів", 26, UiKit.Muted);
            volumeSlider = UiKit.MakeSlider(left.transform, 0f, 1f, draft.effectsVolume, v => { draft.effectsVolume = v; MarkDirty(); });

            UiKit.Label(left.transform, "ID оператора (цифри)", 26, UiKit.Muted);
            operatorInput = UiKit.MakeInput(left.transform, "наприклад 042", draft.operatorId);
            operatorInput.onValueChanged.AddListener(OnOperatorEdited);

            var buttons = UiKit.HStack(left.transform, "Buttons", 12, 0);
            UiKit.Size(buttons.gameObject, -1f, 72f);
            UiKit.MakeButton(buttons.transform, "Зберегти", OnSave, UiKit.Good, 28, 72f);
            UiKit.MakeButton(buttons.transform, "Скинути", OnReset, UiKit.Bad, 28, 72f);

            statusLabel = UiKit.Label(left.transform, string.Empty, 24, UiKit.Muted);

            // ---- права колонка: цифровий блок ----
            var right = UiKit.VStack(root.transform, "NumPad", 8, 0);
            UiKit.Size(right.gameObject, 340f, -1f, 0f);
            UiKit.Label(right.transform, "Цифровий блок", 26, UiKit.Muted, TextAnchor.MiddleCenter);

            var gridRt = UiKit.NewRect("Grid", right.transform);
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(104f, 66f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            UiKit.Size(gridRt.gameObject, -1f, 4 * 66f + 3 * 10f);

            foreach (var digit in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" })
            {
                string d = digit;
                UiKit.MakeButton(gridRt, d, () => AppendDigit(d), new Color(0.24f, 0.30f, 0.42f), 32, 66f);
            }
            UiKit.MakeButton(gridRt, "<-", Backspace, UiKit.Warn, 30, 66f);
            UiKit.MakeButton(gridRt, "0", () => AppendDigit("0"), new Color(0.24f, 0.30f, 0.42f), 32, 66f);
            UiKit.MakeButton(gridRt, "C", ClearInput, UiKit.Bad, 30, 66f);
        }

        // ---------- Логіка форми ----------

        void AppendDigit(string digit)
        {
            if (operatorInput == null || operatorInput.text.Length >= MaxOperatorIdLength) return;
            operatorInput.text += digit;
        }

        void Backspace()
        {
            if (operatorInput == null || operatorInput.text.Length == 0) return;
            operatorInput.text = operatorInput.text.Substring(0, operatorInput.text.Length - 1);
        }

        void ClearInput()
        {
            if (operatorInput != null) operatorInput.text = string.Empty;
        }

        void OnOperatorEdited(string value)
        {
            // залишаємо лише цифри та обмежуємо довжину
            var digits = new System.Text.StringBuilder();
            foreach (char c in value)
                if (char.IsDigit(c) && digits.Length < MaxOperatorIdLength) digits.Append(c);

            string clean = digits.ToString();
            if (clean != value)
            {
                operatorInput.SetTextWithoutNotify(clean);
                value = clean;
            }
            draft.operatorId = value;
            MarkDirty();
        }

        void MarkDirty() => SetStatus("Є незбережені зміни", UiKit.Warn);

        void OnSave()
        {
            if (string.IsNullOrEmpty(draft.operatorId))
            {
                SetStatus("Введіть ID оператора перед збереженням", UiKit.Bad);
                return;
            }
            draft.Save();
            SetStatus("Збережено", UiKit.Good);
            Debug.Log($"[Settings] Збережено: оператор {draft.operatorId}, підказки {draft.showHints}, гучність {draft.effectsVolume:F2}");
        }

        void OnReset()
        {
            TrainerSettings.ResetToDefaults();
            draft = TrainerSettings.Current.Clone();
            hintsToggle.SetIsOnWithoutNotify(draft.showHints);
            strapToggle.SetIsOnWithoutNotify(draft.antiStaticStrap);
            volumeSlider.SetValueWithoutNotify(draft.effectsVolume);
            operatorInput.SetTextWithoutNotify(draft.operatorId);
            SetStatus("Значення скинуто до типових", UiKit.Muted);
        }

        void SetStatus(string message, Color color)
        {
            if (statusLabel == null) return;
            statusLabel.text = message;
            statusLabel.color = color;
        }
    }
}
