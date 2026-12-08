using System;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Завантажує динамічні дані: телеметрію стенда з сервера (мок-сервер tools/mock_server)
    /// та реальну погоду з публічного сервісу Open-Meteo. Зберігає останні значення й сповіщає UI.
    /// </summary>
    public class TelemetryService : MonoBehaviour
    {
        public const string TelemetryChannel = "telemetry";
        public const string WeatherChannel = "weather";

        [SerializeField] ApiClient api;
        [SerializeField] string telemetryPath = "/api/telemetry";
        // Open-Meteo: безкоштовний сервіс без ключа (для некомерційного використання).
        [SerializeField] string weatherUrl =
            "https://api.open-meteo.com/v1/forecast?latitude=50.45&longitude=30.52&current=temperature_2m,relative_humidity_2m,wind_speed_10m";
        [SerializeField] float autoRefreshSeconds = 5f;
        [SerializeField] bool autoRefresh = true;

        public TelemetryResponse Latest { get; private set; }
        public WeatherResponse Weather { get; private set; }
        public bool AutoRefresh { get => autoRefresh; set => autoRefresh = value; }
        public ApiClient Api => api;

        public event Action Updated;

        float nextRefreshTime;

        public void Configure(ApiClient apiClient) => api = apiClient;

        void Start()
        {
            if (api == null) api = FindFirstObjectByType<ApiClient>();
            RefreshWeather();
            RefreshTelemetry();
            nextRefreshTime = Time.unscaledTime + autoRefreshSeconds;
        }

        void Update()
        {
            if (!autoRefresh || api == null || Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + autoRefreshSeconds;
            RefreshTelemetry();
        }

        public void RefreshAll()
        {
            RefreshWeather();
            RefreshTelemetry();
        }

        public void RefreshTelemetry()
        {
            if (api == null || api.GetState(TelemetryChannel) == NetState.Loading) return;
            api.GetJson<TelemetryResponse>(TelemetryChannel, telemetryPath, response =>
            {
                Latest = response;
                Updated?.Invoke();
            });
        }

        public void RefreshWeather()
        {
            if (api == null || api.GetState(WeatherChannel) == NetState.Loading) return;
            api.GetJson<WeatherResponse>(WeatherChannel, weatherUrl, response =>
            {
                Weather = response;
                Updated?.Invoke();
            });
        }
    }
}
