using System;
using System.Collections.Generic;

namespace PCTrainer
{
    // Усі моделі — прості [Serializable] класи з публічними полями, щоб працював JsonUtility.
    // Імена полів збігаються з ключами JSON сервера (camelCase / snake_case — як у відповіді API).

    /// <summary>Стан мережевого запиту для індикатора в UI.</summary>
    public enum NetState
    {
        Idle,
        Loading,
        Success,
        Error
    }

    // ---------- Телеметрія (GET /api/telemetry) ----------

    [Serializable]
    public class TelemetrySample
    {
        public string deviceId;
        public string label;
        public float cpuTempC;
        public float fanRpm;
        public float psuVoltage;
        public string status;       // OK | WARN | ALERT
    }

    [Serializable]
    public class TelemetryResponse
    {
        public string generatedAtUtc;
        public TelemetrySample[] samples;
    }

    // ---------- Публічний погодний сервіс Open-Meteo (GET) ----------

    [Serializable]
    public class WeatherCurrent
    {
        public string time;
        public float temperature_2m;
        public float relative_humidity_2m;
        public float wind_speed_10m;
    }

    [Serializable]
    public class WeatherResponse
    {
        public double latitude;
        public double longitude;
        public WeatherCurrent current;
    }

    // ---------- Звіт про збирання (POST /api/reports) ----------

    [Serializable]
    public class ReportStep
    {
        public string step;
        public float seconds;
        public int errors;
    }

    [Serializable]
    public class AssemblyReport
    {
        public string reportId;
        public string operatorId;
        public string deviceModel;
        public string appVersion;
        public string platform;
        public string startedAtUtc;
        public string finishedAtUtc;
        public float durationSeconds;
        public int errors;
        public int quizCorrect;
        public int quizTotal;
        public bool completed;
        public List<ReportStep> steps = new List<ReportStep>();

        /// <summary>Перетворює результат візарду на JSON-пакет звіту.</summary>
        public static AssemblyReport From(WizardResult result)
        {
            var report = new AssemblyReport
            {
                reportId = result.sessionId,
                operatorId = result.operatorId,
                deviceModel = UnityEngine.SystemInfo.deviceModel,
                appVersion = UnityEngine.Application.version,
                platform = UnityEngine.Application.platform.ToString(),
                startedAtUtc = result.startedAtUtc,
                finishedAtUtc = DateTime.UtcNow.ToString("o"),
                durationSeconds = result.durationSeconds,
                errors = result.errors,
                quizCorrect = result.quizCorrect,
                quizTotal = result.quizTotal,
                completed = result.completed
            };

            foreach (var s in result.steps)
                report.steps.Add(new ReportStep { step = s.step, seconds = s.seconds, errors = s.errors });

            return report;
        }
    }

    [Serializable]
    public class ReportAck
    {
        public bool ok;
        public string id;
        public string receivedAtUtc;
        public string message;
    }
}
