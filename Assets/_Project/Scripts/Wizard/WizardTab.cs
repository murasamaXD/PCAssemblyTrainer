using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Вкладка «Майстер» просторового планшета: малює поточний крок AssemblyWizard
    /// (вітання, безпека, тест, збирання, результат). Для сторонніх розширень на кроці
    /// «Результат» викликається подія ResultPageBuilt (її використовує лабораторна 5).
    /// </summary>
    public class WizardTab : MonoBehaviour
    {
        [SerializeField] SpatialTablet tablet;
        [SerializeField] AssemblyWizard wizard;

        RectTransform content;
        string notice;
        Color noticeColor = UiKit.Muted;

        /// <summary>Викликається після побудови сторінки результату; параметр — контейнер для додаткових елементів.</summary>
        public event Action<RectTransform, WizardResult> ResultPageBuilt;

        public void Configure(SpatialTablet spatialTablet, AssemblyWizard assemblyWizard)
        {
            tablet = spatialTablet;
            wizard = assemblyWizard;
        }

        void Start()
        {
            if (tablet == null) tablet = FindFirstObjectByType<SpatialTablet>();
            if (wizard == null) wizard = FindFirstObjectByType<AssemblyWizard>();
            if (tablet == null || wizard == null)
            {
                Debug.LogError("[WizardTab] Потрібні SpatialTablet і AssemblyWizard.");
                return;
            }

            wizard.StateChanged += OnStateChanged;
            wizard.Updated += Rebuild;
            tablet.RegisterTab("wizard", "Майстер", 0, page =>
            {
                content = UiKit.NewRect("WizardContent", page);
                UiKit.Stretch(content);
                Rebuild();
            });
        }

        void OnDestroy()
        {
            if (wizard == null) return;
            wizard.StateChanged -= OnStateChanged;
            wizard.Updated -= Rebuild;
        }

        void OnStateChanged(WizardState state)
        {
            notice = null;
            Rebuild();
        }

        void SetNotice(string message, Color color)
        {
            notice = message;
            noticeColor = color;
            Rebuild();
        }

        // ---------- Малювання кроків ----------

        void Rebuild()
        {
            if (content == null || wizard == null) return;
            UiKit.ClearChildren(content);

            var stack = UiKit.VStack(content, "Stack", 10, 6);
            UiKit.Stretch((RectTransform)stack.transform);

            switch (wizard.State)
            {
                case WizardState.Welcome: BuildWelcome(stack.transform); break;
                case WizardState.Safety: BuildSafety(stack.transform); break;
                case WizardState.Quiz: BuildQuiz(stack.transform); break;
                case WizardState.Assembly: BuildAssembly(stack.transform); break;
                case WizardState.Result: BuildResult(stack.transform); break;
            }

            if (!string.IsNullOrEmpty(notice))
                UiKit.Label(stack.transform, notice, 24, noticeColor);
        }

        void Header(Transform parent, string title, string stepInfo)
        {
            UiKit.Label(parent, title, 34, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!string.IsNullOrEmpty(stepInfo)) UiKit.Label(parent, stepInfo, 24, UiKit.Muted);
        }

        void BuildWelcome(Transform parent)
        {
            Header(parent, "Майстер збирання ПК", "Крок 0 з 4 — вступ");
            UiKit.Label(parent,
                "Ви пройдете чотири етапи: чекліст безпеки, короткий тест, збирання вузла " +
                "(процесор, 2 модулі пам'яті, SSD, відеокарта) та підсумок із часом і помилками.", 26, UiKit.Muted);

            if (!wizard.StationEmpty)
                UiKit.Label(parent, "Зніміть усі деталі зі слотів плати, щоб почати нову збірку.", 26, UiKit.Warn);

            var btn = UiKit.MakeButton(parent, "Почати", () =>
            {
                if (!wizard.Begin()) SetNotice("Спершу звільніть слоти плати.", UiKit.Bad);
            }, UiKit.Good, 32, 80f);
            btn.interactable = wizard.StationEmpty;
        }

        void BuildSafety(Transform parent)
        {
            Header(parent, "Техніка безпеки", "Крок 1 з 4 — відмітьте всі пункти");

            for (int i = 0; i < AssemblyWizard.SafetyItems.Length; i++)
            {
                int index = i;
                UiKit.MakeToggle(parent, AssemblyWizard.SafetyItems[i], wizard.SafetyChecks[i],
                    v => wizard.SetSafety(index, v), 26, 62f);
            }

            if (!TrainerSettings.Current.antiStaticStrap)
                UiKit.Label(parent, "У налаштуваннях антистатичний браслет вимкнено.", 22, UiKit.Warn);

            UiKit.MakeButton(parent, "Далі", () =>
            {
                if (!wizard.CompleteSafety()) SetNotice("Відмітьте всі пункти чекліста.", UiKit.Bad);
            }, UiKit.Accent, 30, 72f);
        }

        void BuildQuiz(Transform parent)
        {
            Header(parent, "Контрольні запитання", "Крок 2 з 4 — оберіть відповідь");

            for (int q = 0; q < wizard.Questions.Count; q++)
            {
                int qi = q;
                var question = wizard.Questions[q];
                int answered = wizard.QuizAnswers[q];

                UiKit.Label(parent, $"{q + 1}. {question.text}", 24, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);

                var row = UiKit.HStack(parent, "Options", 8, 0);
                UiKit.Size(row.gameObject, -1f, 58f);
                for (int o = 0; o < question.options.Length; o++)
                {
                    int oi = o;
                    Color color = new Color(0.24f, 0.30f, 0.42f);
                    if (answered >= 0)
                    {
                        if (o == question.correct) color = UiKit.Good;
                        else if (o == answered) color = UiKit.Bad;
                    }
                    var b = UiKit.MakeButton(row.transform, question.options[o], () => wizard.Answer(qi, oi), color, 20, 58f);
                    b.interactable = answered < 0;
                }
            }

            var next = UiKit.MakeButton(parent, "До збирання", () =>
            {
                if (!wizard.StartAssembly()) SetNotice("Дайте відповідь на всі запитання.", UiKit.Bad);
            }, UiKit.Accent, 30, 66f);
            next.interactable = wizard.QuizDone;
        }

        void BuildAssembly(Transform parent)
        {
            var station = wizard.Station;
            int total = station != null ? station.TotalSlots : 0;
            Header(parent, "Збирання вузла", $"Крок 3 з 4 — встановлено {wizard.InstalledSlots.Count}/{total} · помилок: {wizard.Errors}");

            if (station != null)
            {
                foreach (var socket in station.Sockets)
                {
                    if (socket == null) continue;
                    bool done = wizard.InstalledSlots.Contains(socket.SlotName);
                    string mark = done ? "[+]" : "[ ]";
                    UiKit.Label(parent, $"{mark}  {socket.AcceptedType.ToUa()}  ({socket.SlotName})", 26,
                        done ? UiKit.Good : UiKit.TextColor);
                }
            }

            if (TrainerSettings.Current.showHints)
                UiKit.Label(parent, "Підказка: візьміть деталь з верстака і піднесіть до слота, що підсвічується. " +
                                    "Неправильна деталь не зафіксується і додасть помилку.", 22, UiKit.Muted);
        }

        void BuildResult(Transform parent)
        {
            var r = wizard.Result;
            Header(parent, "Збірку завершено", "Крок 4 з 4 — підсумок");
            if (r == null) return;

            var span = TimeSpan.FromSeconds(r.durationSeconds);
            UiKit.Label(parent, $"Оператор: {r.operatorId}", 28);
            UiKit.Label(parent, $"Час: {(int)span.TotalMinutes:00}:{span.Seconds:00}", 28);
            UiKit.Label(parent, $"Помилок: {r.errors}", 28, r.errors == 0 ? UiKit.Good : UiKit.Warn);
            UiKit.Label(parent, $"Тест: {r.quizCorrect}/{r.quizTotal}", 28);

            var extras = UiKit.VStack(parent, "ResultExtras", 8, 0);
            ResultPageBuilt?.Invoke((RectTransform)extras.transform, r);

            UiKit.MakeButton(parent, "Почати знову", () => wizard.Restart(), UiKit.Accent, 28, 64f);
        }
    }
}
