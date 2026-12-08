using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Після проходження візарду формує JSON-звіт (час, помилки, ідентифікатор) і надсилає його
    /// POST-запитом на сервер. На кроці «Результат» додає в UI індикатор мережевого статусу
    /// та кнопку повторного надсилання.
    /// </summary>
    public class ReportService : MonoBehaviour
    {
        public const string Channel = "report";

        [SerializeField] ApiClient api;
        [SerializeField] AssemblyWizard wizard;
        [SerializeField] WizardTab wizardTab;
        [SerializeField] string reportsPath = "/api/reports";

        AssemblyReport lastReport;

        public ReportAck LastAck { get; private set; }
        public AssemblyReport LastReport => lastReport;

        public void Configure(ApiClient apiClient, AssemblyWizard assemblyWizard, WizardTab tab)
        {
            api = apiClient;
            wizard = assemblyWizard;
            wizardTab = tab;
        }

        void OnEnable()
        {
            if (wizard != null) wizard.Finished += OnWizardFinished;
            if (wizardTab != null) wizardTab.ResultPageBuilt += OnResultPageBuilt;
        }

        void OnDisable()
        {
            if (wizard != null) wizard.Finished -= OnWizardFinished;
            if (wizardTab != null) wizardTab.ResultPageBuilt -= OnResultPageBuilt;
        }

        void OnWizardFinished(WizardResult result)
        {
            lastReport = AssemblyReport.From(result);
            LastAck = null;
            Send();
        }

        /// <summary>Надсилає (або повторно надсилає) останній звіт.</summary>
        public void Send()
        {
            if (lastReport == null || api == null) return;

            api.PostJson<AssemblyReport, ReportAck>(Channel, reportsPath, lastReport,
                ack =>
                {
                    LastAck = ack;
                    Debug.Log($"[Report] Сервер прийняв звіт: id={ack.id}, ok={ack.ok}", this);
                },
                error => Debug.LogWarning($"[Report] Не вдалося надіслати звіт: {error}", this));
        }

        void OnResultPageBuilt(RectTransform container, WizardResult result)
        {
            if (api == null) return;

            UiKit.Label(container, $"Звіт: {result.sessionId.Substring(0, 8)}…  →  {api.BaseUrl}", 20, UiKit.Muted);
            StatusIndicator.Create(container, api, Channel);
            UiKit.MakeButton(container, "Надіслати ще раз", Send, UiKit.Warn, 24, 56f);
        }
    }
}
