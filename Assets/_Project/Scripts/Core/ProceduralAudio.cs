using System.Collections.Generic;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Генерує прості звуки (клік, помилка, успіх) прямо в коді,
    /// щоб проєкт не залежав від зовнішніх аудіофайлів.
    /// </summary>
    public static class ProceduralAudio
    {
        const int SampleRate = 44100;
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        public static AudioClip Click => Tone("click", new[] { (950f, 0.05f) }, 0.6f);
        public static AudioClip Error => Tone("error", new[] { (180f, 0.22f) }, 0.7f);
        public static AudioClip Success => Tone("success", new[] { (620f, 0.09f), (930f, 0.16f) }, 0.6f);

        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(volume));
        }

        static AudioClip Tone(string key, (float freq, float dur)[] notes, float volume)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            int total = 0;
            foreach (var n in notes) total += Mathf.CeilToInt(SampleRate * n.dur);

            var data = new float[total];
            int offset = 0;
            foreach (var n in notes)
            {
                int count = Mathf.CeilToInt(SampleRate * n.dur);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)SampleRate;
                    float envelope = Mathf.Clamp01(1f - i / (float)count); // лінійне затухання
                    envelope *= Mathf.Clamp01(i / 200f);                    // м'яка атака, без клацання
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * n.freq * t) * envelope * volume;
                }
                offset += count;
            }

            var clip = AudioClip.Create("proc_" + key, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.HideAndDontSave; // не вивантажується при зміні сцени
            Cache[key] = clip;
            return clip;
        }
    }
}
