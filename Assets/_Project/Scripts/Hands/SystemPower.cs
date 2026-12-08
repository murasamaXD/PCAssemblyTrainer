using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Пульт увімкнення зібраного ПК: тумблер живлення (POST-перевірка) та кнопка тесту.
    /// Після збирання вузла користувач вмикає тумблер витягнутим пальцем: якщо всі слоти
    /// заповнені — «монітор» показує POST OK, інакше — помилку й тумблер повертається в OFF.
    /// </summary>
    public class SystemPower : MonoBehaviour
    {
        [SerializeField] AssemblyStation station;
        [SerializeField] PokeButton3D powerSwitch;
        [SerializeField] PokeButton3D testButton;
        [SerializeField] Renderer screen;
        [SerializeField] TextMesh screenText;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock block;
        bool powered;

        public bool IsPoweredOn => powered;

        public void Configure(AssemblyStation assemblyStation, PokeButton3D power, PokeButton3D test,
                              Renderer screenRenderer, TextMesh text)
        {
            station = assemblyStation;
            powerSwitch = power;
            testButton = test;
            screen = screenRenderer;
            screenText = text;
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            SetupText();
            ShowScreen(Color.black, "ВИМКНЕНО", new Color(0.4f, 0.4f, 0.4f));
        }

        void SetupText()
        {
            if (screenText == null) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            screenText.font = font;
            screenText.fontSize = 64;
            screenText.characterSize = 0.0038f;
            screenText.anchor = TextAnchor.MiddleCenter;
            screenText.alignment = TextAlignment.Center;
            var meshRenderer = screenText.GetComponent<MeshRenderer>();
            if (font != null && meshRenderer != null) meshRenderer.sharedMaterial = font.material;
        }

        void OnEnable()
        {
            if (powerSwitch != null) powerSwitch.Pressed += OnPowerPressed;
            if (testButton != null) testButton.Pressed += OnTestPressed;
        }

        void OnDisable()
        {
            if (powerSwitch != null) powerSwitch.Pressed -= OnPowerPressed;
            if (testButton != null) testButton.Pressed -= OnTestPressed;
        }

        void OnPowerPressed(PokeButton3D button, bool on)
        {
            if (!on)
            {
                powered = false;
                ShowScreen(Color.black, "ВИМКНЕНО", new Color(0.4f, 0.4f, 0.4f));
                return;
            }

            if (station != null && station.IsComplete)
            {
                powered = true;
                ProceduralAudio.PlayAt(ProceduralAudio.Success, transform.position, 0.9f);
                ShowScreen(new Color(0.1f, 0.8f, 0.3f), "POST OK\nCPU · 2×RAM · SSD · GPU", Color.white);
                Debug.Log("[Power] POST OK — ПК зібрано правильно.", this);
            }
            else
            {
                int missing = station != null ? station.TotalSlots - station.InstalledCount : 0;
                powered = false;
                ProceduralAudio.PlayAt(ProceduralAudio.Error, transform.position, 0.9f);
                ShowScreen(new Color(0.85f, 0.15f, 0.15f), $"ПОМИЛКА\nНе встановлено деталей: {missing}", Color.white);
                Debug.LogWarning($"[Power] POST FAIL — не вистачає деталей: {missing}.", this);
                if (powerSwitch != null) powerSwitch.SetState(false);
            }
        }

        void OnTestPressed(PokeButton3D button, bool on)
        {
            if (!powered)
            {
                ShowScreen(new Color(0.85f, 0.6f, 0.1f), "Спершу увімкніть живлення", Color.white);
                return;
            }
            ShowScreen(new Color(0.15f, 0.5f, 0.9f), "Тест пам'яті: 32 ГБ OK\nТест SSD: OK", Color.white);
        }

        void ShowScreen(Color emission, string message, Color textColor)
        {
            if (screen != null)
            {
                block.SetColor(EmissionId, emission * 1.6f);
                block.SetColor(BaseColorId, Color.Lerp(Color.black, emission, 0.35f));
                screen.SetPropertyBlock(block);
            }
            if (screenText != null)
            {
                screenText.text = message;
                screenText.color = textColor;
            }
        }
    }
}
