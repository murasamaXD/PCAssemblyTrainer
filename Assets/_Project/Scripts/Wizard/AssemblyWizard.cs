using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCTrainer
{
    public enum WizardState
    {
        Welcome,
        Safety,
        Quiz,
        Assembly,
        Result
    }

    [Serializable]
    public class QuizQuestion
    {
        public string text;
        public string[] options;
        public int correct;

        public QuizQuestion(string text, string[] options, int correct)
        {
            this.text = text;
            this.options = options;
            this.correct = correct;
        }
    }

    /// <summary>
    /// Покроковий «візард» як скінченний автомат: Welcome → Safety → Quiz → Assembly → Result.
    /// Містить лише логіку (без UI): перевірку чекліста безпеки, оцінювання відповідей,
    /// підрахунок помилок і часу та формування WizardResult. Відображає стан клас WizardTab.
    /// </summary>
    public class AssemblyWizard : MonoBehaviour
    {
        public static readonly string[] SafetyItems =
        {
            "Живлення вимкнено, кабель витягнуто з розетки",
            "Знято статичну напругу (антистатичний браслет)",
            "Деталі оглянуто: пошкоджень немає"
        };

        [SerializeField] AssemblyStation station;

        public WizardState State { get; private set; } = WizardState.Welcome;
        public event Action<WizardState> StateChanged;
        /// <summary>Змінились дані в межах поточного кроку (відповідь, нова деталь тощо).</summary>
        public event Action Updated;
        public event Action<WizardResult> Finished;

        public readonly bool[] SafetyChecks = new bool[SafetyItems.Length];
        public readonly List<QuizQuestion> Questions = new List<QuizQuestion>
        {
            new QuizQuestion("Куди встановлюється процесор?",
                new[] { "Слот PCIe", "Сокет CPU", "Слот M.2" }, 1),
            new QuizQuestion("Що встановлюється у два довгі слоти поруч із процесором?",
                new[] { "Модулі оперативної пам'яті", "Накопичувач SSD", "Відеокарта" }, 0),
            new QuizQuestion("Що слід зробити перед встановленням компонентів?",
                new[] { "Увімкнути блок живлення", "Вимкнути живлення і зняти статичну напругу", "Нічого, можна одразу" }, 1)
        };

        public int[] QuizAnswers { get; private set; }
        public WizardResult Result { get; private set; }
        public AssemblyStation Station => station;
        public IReadOnlyCollection<string> InstalledSlots => installedSlots;

        readonly HashSet<string> installedSlots = new HashSet<string>();
        readonly List<StepRecord> steps = new List<StepRecord>();
        int quizWrong;
        int rejected;
        float sessionStart;
        float stepStart;
        int errorsAtStepStart;
        string startedAtUtc;

        public bool SafetyOk
        {
            get
            {
                foreach (bool c in SafetyChecks) if (!c) return false;
                return true;
            }
        }

        public bool QuizDone
        {
            get
            {
                if (QuizAnswers == null) return false;
                foreach (int a in QuizAnswers) if (a < 0) return false;
                return true;
            }
        }

        public int QuizCorrect
        {
            get
            {
                if (QuizAnswers == null) return 0;
                int n = 0;
                for (int i = 0; i < Questions.Count; i++)
                    if (QuizAnswers[i] == Questions[i].correct) n++;
                return n;
            }
        }

        public int Errors => quizWrong + rejected;
        public bool StationEmpty => station == null || station.InstalledCount == 0;

        public void Configure(AssemblyStation assemblyStation) => station = assemblyStation;

        void OnEnable()
        {
            ResetSession();
            if (station == null) return;
            station.PartInstalled += OnPartInstalled;
            station.PartRemoved += OnPartRemoved;
            station.PartRejected += OnPartRejected;
            station.Completed += OnStationCompleted;
        }

        void OnDisable()
        {
            if (station == null) return;
            station.PartInstalled -= OnPartInstalled;
            station.PartRemoved -= OnPartRemoved;
            station.PartRejected -= OnPartRejected;
            station.Completed -= OnStationCompleted;
        }

        // ---------- Керування кроками ----------

        public bool Begin()
        {
            if (State != WizardState.Welcome || !StationEmpty) return false;
            sessionStart = Time.realtimeSinceStartup;
            startedAtUtc = DateTime.UtcNow.ToString("o");
            EnterState(WizardState.Safety);
            return true;
        }

        public void SetSafety(int index, bool value)
        {
            if (index < 0 || index >= SafetyChecks.Length) return;
            SafetyChecks[index] = value;
            Updated?.Invoke();
        }

        /// <summary>Перехід з безпеки до тесту; повертає false, якщо не всі пункти відмічено.</summary>
        public bool CompleteSafety()
        {
            if (State != WizardState.Safety || !SafetyOk) return false;
            EnterState(WizardState.Quiz);
            return true;
        }

        /// <summary>Відповідь на питання тесту; повертає true, якщо вона правильна.</summary>
        public bool Answer(int questionIndex, int optionIndex)
        {
            if (State != WizardState.Quiz || questionIndex < 0 || questionIndex >= Questions.Count) return false;
            if (QuizAnswers[questionIndex] >= 0) return QuizAnswers[questionIndex] == Questions[questionIndex].correct;

            QuizAnswers[questionIndex] = optionIndex;
            bool correct = optionIndex == Questions[questionIndex].correct;
            if (!correct) quizWrong++;
            Updated?.Invoke();
            return correct;
        }

        public bool StartAssembly()
        {
            if (State != WizardState.Quiz || !QuizDone) return false;
            EnterState(WizardState.Assembly);
            // якщо користувач встиг заповнити всі слоти ще до цього кроку — завершуємо одразу
            if (station != null && station.IsComplete) Finish();
            return true;
        }

        public void Restart()
        {
            ResetSession();
            StateChanged?.Invoke(State);
        }

        // ---------- Події станції ----------

        void OnPartInstalled(PartType type, string slot)
        {
            installedSlots.Add(slot);
            if (State != WizardState.Result) Updated?.Invoke();
        }

        void OnPartRemoved(PartType type, string slot)
        {
            installedSlots.Remove(slot);
            if (State != WizardState.Result) Updated?.Invoke();
        }

        void OnPartRejected(PartType expected, PartType got, string slot)
        {
            if (State != WizardState.Assembly) return;
            rejected++;
            Updated?.Invoke();
        }

        void OnStationCompleted()
        {
            if (State == WizardState.Assembly) Finish();
        }

        // ---------- Внутрішня логіка ----------

        void CloseCurrentStep()
        {
            if (State == WizardState.Welcome || State == WizardState.Result) return;
            steps.Add(new StepRecord
            {
                step = State.ToString(),
                seconds = Time.realtimeSinceStartup - stepStart,
                errors = Errors - errorsAtStepStart
            });
        }

        void EnterState(WizardState next)
        {
            CloseCurrentStep();
            State = next;
            stepStart = Time.realtimeSinceStartup;
            errorsAtStepStart = Errors;
            StateChanged?.Invoke(State);
        }

        void Finish()
        {
            // Спочатку формуємо результат, щоб UI при переході на крок «Результат» уже мав дані.
            CloseCurrentStep();
            Result = new WizardResult
            {
                sessionId = Guid.NewGuid().ToString("N"),
                operatorId = TrainerSettings.Current.operatorId,
                startedAtUtc = startedAtUtc,
                durationSeconds = Time.realtimeSinceStartup - sessionStart,
                errors = Errors,
                quizCorrect = QuizCorrect,
                quizTotal = Questions.Count,
                completed = true,
                steps = new List<StepRecord>(steps)
            };

            State = WizardState.Result;
            stepStart = Time.realtimeSinceStartup;
            errorsAtStepStart = Errors;
            StateChanged?.Invoke(State);

            Debug.Log($"[Wizard] Завершено: {Result.durationSeconds:F1} с, помилок {Result.errors}, тест {Result.quizCorrect}/{Result.quizTotal}");
            Finished?.Invoke(Result);
        }

        void ResetSession()
        {
            State = WizardState.Welcome;
            Result = null;
            quizWrong = 0;
            rejected = 0;
            errorsAtStepStart = 0;
            steps.Clear();
            installedSlots.Clear();
            for (int i = 0; i < SafetyChecks.Length; i++) SafetyChecks[i] = false;
            QuizAnswers = new int[Questions.Count];
            for (int i = 0; i < QuizAnswers.Length; i++) QuizAnswers[i] = -1;
        }
    }
}
