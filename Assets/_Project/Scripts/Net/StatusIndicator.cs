using UnityEngine;
using UnityEngine.UI;

namespace PCTrainer
{
    /// <summary>
    /// Індикатор мережевого статусу для просторового UI: кольорова лампа + текст.
    /// Idle — сірий, Loading — жовтий (пульсує), Success — зелений, Error — червоний + текст помилки.
    /// Підписується на події ApiClient для заданого каналу.
    /// </summary>
    public class StatusIndicator : MonoBehaviour
    {
        ApiClient client;
        string channel;
        Image dot;
        Text label;
        NetState state;

        public static StatusIndicator Create(Transform parent, ApiClient apiClient, string channelName, int fontSize = 24)
        {
            var row = UiKit.HStack(parent, "Status_" + channelName, 10, 0);
            UiKit.Size(row.gameObject, -1f, 40f);

            var dotImage = UiKit.Panel(row.transform, "Dot", UiKit.Muted);
            UiKit.Size(dotImage.gameObject, 36f, 36f, 0f, 0f);

            var text = UiKit.Label(row.transform, string.Empty, fontSize, UiKit.Muted);
            UiKit.Size(text.gameObject, -1f, -1f, 1f);

            var indicator = row.gameObject.AddComponent<StatusIndicator>();
            indicator.client = apiClient;
            indicator.channel = channelName;
            indicator.dot = dotImage;
            indicator.label = text;
            indicator.Subscribe();   // OnEnable уже виконався під час AddComponent, коли поля ще були порожні
            indicator.Apply(apiClient.GetState(channelName), apiClient.GetMessage(channelName));
            return indicator;
        }

        bool subscribed;

        void Subscribe()
        {
            if (client == null || subscribed) return;
            client.StatusChanged += OnStatusChanged;
            subscribed = true;
        }

        void OnEnable()
        {
            Subscribe();
            if (client != null && dot != null) Apply(client.GetState(channel), client.GetMessage(channel));
        }

        void OnDisable()
        {
            if (client != null && subscribed) client.StatusChanged -= OnStatusChanged;
            subscribed = false;
        }

        void OnStatusChanged(string changedChannel, NetState newState, string message)
        {
            if (changedChannel == channel) Apply(newState, message);
        }

        void Apply(NetState newState, string message)
        {
            state = newState;
            switch (newState)
            {
                case NetState.Loading: dot.color = UiKit.Warn; label.color = UiKit.Warn; label.text = string.IsNullOrEmpty(message) ? "Завантаження…" : message; break;
                case NetState.Success: dot.color = UiKit.Good; label.color = UiKit.Good; label.text = "Сервер: " + (string.IsNullOrEmpty(message) ? "OK" : message); break;
                case NetState.Error:   dot.color = UiKit.Bad;  label.color = UiKit.Bad;  label.text = "Помилка: " + message; break;
                default:               dot.color = UiKit.Muted; label.color = UiKit.Muted; label.text = "Очікування"; break;
            }
        }

        void Update()
        {
            if (state != NetState.Loading || dot == null) return;
            float pulse = 0.5f + 0.5f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
            var c = UiKit.Warn;
            c.a = pulse;
            dot.color = c;
        }
    }
}
