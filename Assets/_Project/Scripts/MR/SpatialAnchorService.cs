#if PCT_META_MR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Просторові якорі (Meta Spatial Anchors) з локальним збереженням (Local Persistence):
    ///  • створити якір у позі інформаційного вікна й зберегти його (OVRSpatialAnchor.SaveAnchorAsync);
    ///  • UUID збереженого якоря запам'ятати в PlayerPrefs;
    ///  • після перезапуску сцени завантажити якір за UUID, локалізувати його й прив'язати до об'єкта;
    ///  • видалити якір зі сховища (EraseAnchorAsync).
    /// Якщо Meta-якір створити/завантажити не вдалося (наприклад, у налаштуваннях немає Anchor Support),
    /// поза вікна додатково зберігається в PlayerPrefs як РЕЗЕРВНИЙ варіант — у статусі це чітко написано.
    /// </summary>
    public class SpatialAnchorService : MonoBehaviour
    {
        const string KeyUuid = "pct.lab6.anchor.uuid";
        const string KeyPose = "pct.lab6.anchor.pose";

        [Tooltip("Скільки секунд чекати, поки OVRSpatialAnchor стане Created.")]
        public float createTimeout = 4f;
        [Tooltip("Якщо Meta-якір недоступний — зберігати/відновлювати лише позу вікна (резервний режим).")]
        public bool allowPoseFallback = true;

        [Serializable]
        class PoseRecord
        {
            public float px, py, pz, qx, qy, qz, qw;
            public string savedAt;
            public string mode;      // "meta-anchor" або "pose-only"
        }

        OVRSpatialAnchor current;
        readonly List<OVRSpatialAnchor.UnboundAnchor> unbound = new List<OVRSpatialAnchor.UnboundAnchor>();
        bool busy;

        /// <summary>Текст і прапорець «успіх» для індикатора в панелі.</summary>
        public event Action<string, bool> StatusChanged;
        /// <summary>Поза, у якій відновлено вікно (позиція, поворот, чи це справжній Meta-якір).</summary>
        public event Action<Vector3, Quaternion, bool> PoseRestored;

        /// <summary>Transform активного Meta-якоря (null, якщо якоря немає).</summary>
        public Transform AnchorTransform => current != null ? current.transform : null;

        public static string Fmt(Vector3 v)
        {
            var ci = CultureInfo.InvariantCulture;
            return $"({v.x.ToString("0.00", ci)}; {v.y.ToString("0.00", ci)}; {v.z.ToString("0.00", ci)})";
        }

        static string Short(Guid g) => g.ToString().Substring(0, 8);

        void Report(string text, bool ok)
        {
            Debug.Log("[VR Lab 6] Якір: " + text);
            StatusChanged?.Invoke(text, ok);
        }

        // ---------- створити + зберегти ----------

        public async void CreateAndSave(Vector3 position, Quaternion rotation)
        {
            if (busy) return;
            busy = true;
            try
            {
                Release();
                var go = new GameObject("InfoPanel_SpatialAnchor");
                go.transform.SetPositionAndRotation(position, rotation);
                var anchor = go.AddComponent<OVRSpatialAnchor>();

                float waited = 0f;
                while (!anchor.Created && waited < createTimeout)
                {
                    waited += Time.unscaledDeltaTime;
                    await Task.Yield();
                }

                if (!anchor.Created)
                {
                    Destroy(go);
                    SavePoseOnly(position, rotation, "pose-only");
                    Report("Meta-якір не створено (Created=false). Перевірте Anchor Support в OVRManager. " +
                           (allowPoseFallback ? "Збережено лише позу вікна (резервний режим)." : ""), false);
                    return;
                }

                current = anchor;
                var result = await anchor.SaveAnchorAsync();
                if (result.Success)
                {
                    PlayerPrefs.SetString(KeyUuid, anchor.Uuid.ToString());
                    SavePoseOnly(position, rotation, "meta-anchor");
                    Report($"збережено Meta-якір {Short(anchor.Uuid)}… у {Fmt(position)}", true);
                }
                else
                {
                    SavePoseOnly(position, rotation, "pose-only");
                    Report($"SaveAnchorAsync не вдалося ({result.Status}). " +
                           (allowPoseFallback ? "Збережено лише позу (резервний режим)." : ""), false);
                }
            }
            catch (Exception e)
            {
                Report("помилка при створенні якоря: " + e.Message, false);
                Debug.LogException(e);
            }
            finally { busy = false; }
        }

        // ---------- завантажити + локалізувати + прив'язати ----------

        public async void LoadSaved()
        {
            if (busy) return;
            busy = true;
            try
            {
                Release();   // імітація перезапуску: поточний об'єкт-якір знищується, у сховищі він залишається

                if (Guid.TryParse(PlayerPrefs.GetString(KeyUuid, ""), out Guid uuid))
                {
                    var result = await OVRSpatialAnchor.LoadUnboundAnchorsAsync(new[] { uuid }, unbound);
                    if (result.Success)
                    {
                        foreach (var unboundAnchor in result.Value)
                        {
                            bool localized = await unboundAnchor.LocalizeAsync();
                            if (!localized) continue;

                            var go = new GameObject("InfoPanel_SpatialAnchor (restored)");
                            var anchor = go.AddComponent<OVRSpatialAnchor>();
                            unboundAnchor.BindTo(anchor);
                            current = anchor;

                            Report($"відновлено Meta-якір {Short(unboundAnchor.Uuid)}… у {Fmt(go.transform.position)}", true);
                            PoseRestored?.Invoke(go.transform.position, go.transform.rotation, true);
                            return;
                        }
                    }
                }

                if (allowPoseFallback && TryLoadPose(out Vector3 pos, out Quaternion rot, out string when))
                {
                    Report($"Meta-якір не завантажено — відновлено збережену позу {Fmt(pos)} від {when} (резервний режим)", false);
                    PoseRestored?.Invoke(pos, rot, false);
                    return;
                }

                Report("збережених якорів немає — натисніть A (або 1), щоб закріпити вікно", false);
            }
            catch (Exception e)
            {
                Report("помилка при відновленні якоря: " + e.Message, false);
                Debug.LogException(e);
            }
            finally { busy = false; }
        }

        // ---------- видалити ----------

        public async void EraseSaved()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (current != null)
                {
                    var erase = await current.EraseAnchorAsync();
                    if (!erase.Success) Debug.LogWarning($"[VR Lab 6] EraseAnchorAsync: {erase.Status}");
                }
                else if (Guid.TryParse(PlayerPrefs.GetString(KeyUuid, ""), out Guid uuid))
                {
                    var erase = await OVRSpatialAnchor.EraseAnchorsAsync(null, new[] { uuid });
                    if (!erase.Success) Debug.LogWarning($"[VR Lab 6] EraseAnchorsAsync: {erase.Status}");
                }

                Release();
                PlayerPrefs.DeleteKey(KeyUuid);
                PlayerPrefs.DeleteKey(KeyPose);
                PlayerPrefs.Save();
                Report("якір видалено зі сховища", true);
            }
            catch (Exception e)
            {
                Report("помилка при видаленні якоря: " + e.Message, false);
                Debug.LogException(e);
            }
            finally { busy = false; }
        }

        /// <summary>Знищує об'єкт-якір у сцені, не чіпаючи збережену копію.</summary>
        public void Release()
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
        }

        // ---------- резервна копія пози ----------

        void SavePoseOnly(Vector3 p, Quaternion q, string mode)
        {
            var rec = new PoseRecord
            {
                px = p.x, py = p.y, pz = p.z,
                qx = q.x, qy = q.y, qz = q.z, qw = q.w,
                savedAt = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                mode = mode,
            };
            PlayerPrefs.SetString(KeyPose, JsonUtility.ToJson(rec));
            PlayerPrefs.Save();
        }

        static bool TryLoadPose(out Vector3 p, out Quaternion q, out string when)
        {
            p = default; q = Quaternion.identity; when = "";
            string json = PlayerPrefs.GetString(KeyPose, "");
            if (string.IsNullOrEmpty(json)) return false;
            var rec = JsonUtility.FromJson<PoseRecord>(json);
            if (rec == null) return false;
            p = new Vector3(rec.px, rec.py, rec.pz);
            q = new Quaternion(rec.qx, rec.qy, rec.qz, rec.qw);
            when = rec.savedAt;
            return true;
        }
    }
}
#endif
