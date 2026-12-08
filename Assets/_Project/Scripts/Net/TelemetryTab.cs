using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Вкладка «Телеметрія» просторового планшета (дашборд): дані датчиків зі сервера,
    /// погода з Open-Meteo, індикатор мережевого статусу та кнопка ручного оновлення.
    /// </summary>
    public class TelemetryTab : MonoBehaviour
    {
        [SerializeField] SpatialTablet tablet;
        [SerializeField] TelemetryService service;

        Text weatherLabel;
        RectTransform sampleList;

        public void Configure(SpatialTablet spatialTablet, TelemetryService telemetryService)
        {
            tablet = spatialTablet;
            service = telemetryService;
        }

        void Start()
        {
            if (tablet == null) tablet = FindFirstObjectByType<SpatialTablet>();
            if (service == null) service = FindFirstObjectByType<TelemetryService>();
            if (tablet == null || service == null)
            {
                Debug.LogError("[TelemetryTab] Потрібні SpatialTablet і TelemetryService.");
                return;
            }

            service.Updated += Redraw;
            service.Api.StatusChanged += OnStatusChanged;
            tablet.RegisterTab("telemetry", "Телеметрія", 5, Build);
        }

        void OnDestroy()
        {
            if (service == null) return;
            service.Updated -= Redraw;
            if (service.Api != null) service.Api.StatusChanged -= OnStatusChanged;
        }

        void Build(RectTransform page)
        {
            var stack = UiKit.VStack(page, "TelemetryStack", 8, 6);
            UiKit.Stretch((RectTransform)stack.transform);

            UiKit.Label(stack.transform, "Телеметрія стенда", 32, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            var row = UiKit.HStack(stack.transform, "Controls", 10, 0);
            UiKit.Size(row.gameObject, -1f, 56f);
            var indicator = StatusIndicator.Create(row.transform, service.Api, TelemetryService.TelemetryChannel, 22);
            UiKit.Size(indicator.gameObject, -1f, -1f, 1f);
            var refresh = UiKit.MakeButton(row.transform, "Оновити", service.RefreshAll, UiKit.Accent, 24, 52f);
            UiKit.Size(refresh.gameObject, 190f, 52f, 0f);

            UiKit.MakeToggle(stack.transform, "Автооновлення (кожні 5 с)", service.AutoRefresh, v => service.AutoRefresh = v, 22, 48f);

            weatherLabel = UiKit.Label(stack.transform, "Погода: —", 24, UiKit.Muted);

            var listStack = UiKit.VStack(stack.transform, "Samples", 4, 0);
            sampleList = (RectTransform)listStack.transform;

            UiKit.Label(stack.transform, $"Сервер: {service.Api.BaseUrl}", 20, UiKit.Muted);
            Redraw();
        }

        void OnStatusChanged(string channel, NetState state, string message)
        {
            if (channel == TelemetryService.WeatherChannel && state == NetState.Error && weatherLabel != null)
                weatherLabel.text = "Погода: недоступна (" + message + ")";
        }

        void Redraw()
        {
            if (sampleList == null || service == null) return;

            if (weatherLabel != null && service.Weather != null && service.Weather.current != null)
            {
                var w = service.Weather.current;
                weatherLabel.text = $"Погода (Open-Meteo, Київ): {w.temperature_2m:F1} °C · вітер {w.wind_speed_10m:F0} км/год · вологість {w.relative_humidity_2m:F0}%";
            }

            UiKit.ClearChildren(sampleList);
            var data = service.Latest;
            if (data == null || data.samples == null) return;

            foreach (var s in data.samples)
            {
                Color color = s.status == "ALERT" ? UiKit.Bad : s.status == "WARN" ? UiKit.Warn : UiKit.Good;
                var sb = new StringBuilder();
                sb.Append($"{s.label}:  CPU {s.cpuTempC:F1} °C  ·  вент. {s.fanRpm:F0} об/хв  ·  {s.psuVoltage:F2} В  ·  {s.status}");
                UiKit.Label(sampleList, sb.ToString(), 22, color);
            }
        }
    }
}
