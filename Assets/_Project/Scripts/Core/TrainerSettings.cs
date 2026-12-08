using System;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Налаштування тренажера, що зберігаються між запусками (PlayerPrefs, JSON).</summary>
    [Serializable]
    public class TrainerSettings
    {
        const string PrefsKey = "pctrainer.settings";

        public bool showHints = true;
        public bool antiStaticStrap = true;
        public float effectsVolume = 0.8f;
        public string operatorId = "000";

        static TrainerSettings current;

        /// <summary>Поточні налаштування (завантажуються при першому зверненні).</summary>
        public static TrainerSettings Current
        {
            get
            {
                if (current == null) current = Load();
                return current;
            }
        }

        public static event Action Changed;

        public static TrainerSettings Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { return JsonUtility.FromJson<TrainerSettings>(json) ?? new TrainerSettings(); }
                catch (Exception e) { Debug.LogWarning($"[Settings] Не вдалося прочитати налаштування: {e.Message}"); }
            }
            return new TrainerSettings();
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
            current = this;
            Apply();
            Changed?.Invoke();
        }

        public static void ResetToDefaults()
        {
            var defaults = new TrainerSettings();
            defaults.Save();
        }

        public void Apply()
        {
            AudioListener.volume = Mathf.Clamp01(effectsVolume);
        }

        public TrainerSettings Clone() => (TrainerSettings)MemberwiseClone();
    }
}
