using System;
using System.Collections.Generic;

namespace PCTrainer
{
    /// <summary>Запис про один крок візарду (час та помилки на кроці).</summary>
    [Serializable]
    public class StepRecord
    {
        public string step;
        public float seconds;
        public int errors;
    }

    /// <summary>
    /// Підсумок проходження візарду. Поля публічні та прості, щоб серіалізуватися через JsonUtility
    /// (у лабораторній 5 цей об'єкт перетворюється на JSON-звіт і відправляється на сервер).
    /// </summary>
    [Serializable]
    public class WizardResult
    {
        public string sessionId;
        public string operatorId;
        public string startedAtUtc;
        public float durationSeconds;
        public int errors;
        public int quizCorrect;
        public int quizTotal;
        public bool completed;
        public List<StepRecord> steps = new List<StepRecord>();
    }
}
