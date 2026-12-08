#if PCT_META_MR
using System.Collections.Generic;
using System.Linq;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Scene API: читає семантичні площини кімнати (підлога, стіни, стіл…) з MRUK і малює їх контури
    /// кольоровими лініями з підписом — так видно, що саме «побачив» симулятор/шолом.
    /// </summary>
    public class SemanticPlaneVisualizer : MonoBehaviour
    {
        GameObject root;
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        // Порядок вершин для одного «розгорнутого» контуру паралелепіпеда (індекс = x*4 + y*2 + z).
        static readonly int[] BoxPath = { 0, 4, 6, 2, 0, 1, 5, 7, 3, 1, 5, 4, 5, 7, 6, 7, 3, 2 };

        public bool Visible => root != null && root.activeSelf;

        public void Toggle()
        {
            if (root != null) root.SetActive(!root.activeSelf);
        }

        public void Clear()
        {
            if (root != null) Destroy(root);
            root = null;
        }

        /// <summary>Будує візуалізацію й повертає короткий звіт: «Підлога×1, Стіна×4, Стіл×1…».</summary>
        public string Build(MRUKRoom room)
        {
            Clear();
            root = new GameObject("SemanticPlanes");
            var counts = new SortedDictionary<string, int>();

            foreach (var anchor in room.Anchors)
            {
                if (anchor == null) continue;
                var label = anchor.Label;
                if ((label & MRUKAnchor.SceneLabels.GLOBAL_MESH) != 0) continue;

                string name = LabelName(label);
                counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1;

                var color = ColorFor(label);
                var lines = Outlines(anchor);
                if (lines.Count == 0) continue;

                var center = Vector3.zero;
                int points = 0;
                foreach (var (pts, loop) in lines)
                {
                    AddLine(name, pts, loop, color);
                    foreach (var p in pts) { center += p; points++; }
                }
                if (points > 0) AddTag(name, center / points, color);
            }

            return counts.Count == 0
                ? "площин не знайдено"
                : string.Join(", ", counts.Select(kv => kv.Key + "×" + kv.Value));
        }

        // ---------- контури ----------

        static List<(Vector3[] pts, bool loop)> Outlines(MRUKAnchor a)
        {
            var result = new List<(Vector3[], bool)>();
            var t = a.transform;

            if (a.VolumeBounds.HasValue)
            {
                // Об'єм (стіл, диван…): 8 кутів у локальних координатах якоря → світові.
                var b = a.VolumeBounds.Value;
                var corners = new Vector3[8];
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                        for (int z = 0; z < 2; z++)
                            corners[x * 4 + y * 2 + z] = t.TransformPoint(new Vector3(
                                x == 0 ? b.min.x : b.max.x,
                                y == 0 ? b.min.y : b.max.y,
                                z == 0 ? b.min.z : b.max.z));
                result.Add((BoxPath.Select(i => corners[i]).ToArray(), false));
                return result;
            }

            IList<Vector2> boundary = a.PlaneBoundary2D;
            if (boundary != null && boundary.Count >= 3)
            {
                // Площина (підлога, стеля, стіна): контур у локальних XY якоря.
                var pts = new Vector3[boundary.Count];
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = t.TransformPoint(new Vector3(boundary[i].x, boundary[i].y, 0f));
                result.Add((pts, true));
                return result;
            }

            if (a.PlaneRect.HasValue)
            {
                var r = a.PlaneRect.Value;
                var pts = new[]
                {
                    t.TransformPoint(new Vector3(r.xMin, r.yMin, 0f)),
                    t.TransformPoint(new Vector3(r.xMax, r.yMin, 0f)),
                    t.TransformPoint(new Vector3(r.xMax, r.yMax, 0f)),
                    t.TransformPoint(new Vector3(r.xMin, r.yMax, 0f)),
                };
                result.Add((pts, true));
            }
            return result;
        }

        // ---------- малювання ----------

        void AddLine(string name, Vector3[] pts, bool loop, Color color)
        {
            var go = new GameObject("Outline_" + name);
            go.transform.SetParent(root.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = pts.Length;
            lr.SetPositions(pts);
            lr.widthMultiplier = 0.012f;
            lr.numCornerVertices = 2;
            lr.startColor = color;
            lr.endColor = color;
            lr.sharedMaterial = MaterialFor(color);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
        }

        void AddTag(string text, Vector3 position, Color color)
        {
            var go = new GameObject("Tag_" + text);
            go.transform.SetParent(root.transform, false);
            go.transform.position = position;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.012f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (font != null && mr != null) mr.sharedMaterial = font.material;

            go.AddComponent<MrFaceCamera>();
        }

        Material MaterialFor(Color color)
        {
            if (materials.TryGetValue(color, out var m)) return m;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            m = new Material(shader) { color = color };
            materials[color] = m;
            return m;
        }

        // ---------- назви та кольори міток ----------

        static string LabelName(MRUKAnchor.SceneLabels l)
        {
            if ((l & MRUKAnchor.SceneLabels.FLOOR) != 0) return "Підлога";
            if ((l & MRUKAnchor.SceneLabels.CEILING) != 0) return "Стеля";
            if ((l & MRUKAnchor.SceneLabels.WALL_FACE) != 0) return "Стіна";
            if ((l & MRUKAnchor.SceneLabels.TABLE) != 0) return "Стіл";
            if ((l & MRUKAnchor.SceneLabels.COUCH) != 0) return "Диван";
            if ((l & MRUKAnchor.SceneLabels.DOOR_FRAME) != 0) return "Двері";
            if ((l & MRUKAnchor.SceneLabels.WINDOW_FRAME) != 0) return "Вікно";
            if ((l & MRUKAnchor.SceneLabels.STORAGE) != 0) return "Шафа";
            if ((l & MRUKAnchor.SceneLabels.BED) != 0) return "Ліжко";
            if ((l & MRUKAnchor.SceneLabels.SCREEN) != 0) return "Екран";
            if ((l & MRUKAnchor.SceneLabels.LAMP) != 0) return "Лампа";
            if ((l & MRUKAnchor.SceneLabels.PLANT) != 0) return "Рослина";
            if ((l & MRUKAnchor.SceneLabels.WALL_ART) != 0) return "Картина";
            return "Інше";
        }

        static Color ColorFor(MRUKAnchor.SceneLabels l)
        {
            if ((l & MRUKAnchor.SceneLabels.FLOOR) != 0) return new Color(0.25f, 0.60f, 1.00f);
            if ((l & MRUKAnchor.SceneLabels.CEILING) != 0) return new Color(0.70f, 0.70f, 0.80f);
            if ((l & MRUKAnchor.SceneLabels.WALL_FACE) != 0) return new Color(0.25f, 0.85f, 0.45f);
            if ((l & MRUKAnchor.SceneLabels.TABLE) != 0) return new Color(1.00f, 0.60f, 0.10f);
            return new Color(0.90f, 0.85f, 0.30f);
        }
    }

    /// <summary>Повертає об'єкт обличчям до камери (тільки по горизонталі) — для підписів площин.</summary>
    public class MrFaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = transform.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
#endif
