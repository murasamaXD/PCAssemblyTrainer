using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace PCTrainer
{
    /// <summary>
    /// Мережевий модуль на UnityWebRequest: GET/POST із JSON, таймаут, обробка помилок і
    /// статус по «каналах» (telemetry, weather, report) для індикатора в просторовому UI.
    /// </summary>
    public class ApiClient : MonoBehaviour
    {
        [Tooltip("Базова адреса сервера (локальний мок-сервер із tools/mock_server)")]
        [SerializeField] string baseUrl = "http://127.0.0.1:8080";
        [SerializeField] float timeoutSeconds = 8f;

        public string BaseUrl
        {
            get => baseUrl;
            set => baseUrl = value;
        }

        /// <summary>Канал, новий стан, повідомлення.</summary>
        public event Action<string, NetState, string> StatusChanged;

        readonly Dictionary<string, NetState> states = new Dictionary<string, NetState>();
        readonly Dictionary<string, string> messages = new Dictionary<string, string>();

        public NetState GetState(string channel) => states.TryGetValue(channel, out var s) ? s : NetState.Idle;
        public string GetMessage(string channel) => messages.TryGetValue(channel, out var m) ? m : string.Empty;

        // ---------- Публічне API ----------

        public void GetJson<T>(string channel, string url, Action<T> onSuccess, Action<string> onError = null)
        {
            StartCoroutine(GetRoutine(channel, url, onSuccess, onError));
        }

        public void PostJson<TRequest, TResponse>(string channel, string url, TRequest payload,
                                                  Action<TResponse> onSuccess, Action<string> onError = null)
        {
            StartCoroutine(PostRoutine(channel, url, payload, onSuccess, onError));
        }

        // ---------- Реалізація ----------

        IEnumerator GetRoutine<T>(string channel, string url, Action<T> onSuccess, Action<string> onError)
        {
            string fullUrl = Resolve(url);
            SetStatus(channel, NetState.Loading, "Завантаження…");

            using (var request = UnityWebRequest.Get(fullUrl))
            {
                request.timeout = Mathf.CeilToInt(timeoutSeconds);
                request.SetRequestHeader("Accept", "application/json");
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Fail(channel, Describe(request), onError);
                    yield break;
                }

                HandleResponse(channel, request.downloadHandler.text, onSuccess, onError);
            }
        }

        IEnumerator PostRoutine<TRequest, TResponse>(string channel, string url, TRequest payload,
                                                     Action<TResponse> onSuccess, Action<string> onError)
        {
            string fullUrl = Resolve(url);
            string json = JsonUtility.ToJson(payload);
            SetStatus(channel, NetState.Loading, "Надсилання…");
            Debug.Log($"[Net] POST {fullUrl}\n{json}", this);

            using (var request = new UnityWebRequest(fullUrl, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");
                request.timeout = Mathf.CeilToInt(timeoutSeconds);
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Fail(channel, Describe(request), onError);
                    yield break;
                }

                HandleResponse(channel, request.downloadHandler.text, onSuccess, onError);
            }
        }

        void HandleResponse<T>(string channel, string text, Action<T> onSuccess, Action<string> onError)
        {
            T parsed;
            try
            {
                parsed = JsonUtility.FromJson<T>(text);
            }
            catch (Exception e)
            {
                Fail(channel, $"Некоректний JSON: {e.Message}", onError);
                return;
            }

            if (parsed == null)
            {
                Fail(channel, "Порожня відповідь сервера", onError);
                return;
            }

            SetStatus(channel, NetState.Success, "Успішно");
            onSuccess?.Invoke(parsed);
        }

        void Fail(string channel, string message, Action<string> onError)
        {
            Debug.LogWarning($"[Net] {channel}: {message}", this);
            SetStatus(channel, NetState.Error, message);
            onError?.Invoke(message);
        }

        string Resolve(string url)
        {
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return url;
            return baseUrl.TrimEnd('/') + "/" + url.TrimStart('/');
        }

        static string Describe(UnityWebRequest request)
        {
            switch (request.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                    return $"Немає з'єднання ({request.error})";
                case UnityWebRequest.Result.ProtocolError:
                    return $"HTTP {request.responseCode}: {request.error}";
                case UnityWebRequest.Result.DataProcessingError:
                    return $"Помилка обробки даних ({request.error})";
                default:
                    return request.error ?? "Невідома помилка";
            }
        }

        void SetStatus(string channel, NetState state, string message)
        {
            states[channel] = state;
            messages[channel] = message;
            StatusChanged?.Invoke(channel, state, message);
        }
    }
}
