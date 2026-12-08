#if PCT_META_MR
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Знайдена горизонтальна поверхня, на яку ставиться цифровий об'єкт.</summary>
    public struct SurfaceInfo
    {
        public MRUKAnchor anchor;
        public string kind;          // що саме знайшли: стіл / інші меблі / підлога
        public bool isTable;
        public Vector3 topPoint;     // центр верхньої грані у світових координатах
        public Vector2 size;         // розміри верхньої грані по світових X та Z, м

        public string Describe()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return $"{kind}, {size.x.ToString("0.00", ci)}×{size.y.ToString("0.00", ci)} м, " +
                   $"верх на висоті {topPoint.y.ToString("0.00", ci)} м";
        }
    }

    /// <summary>
    /// Шукає поверхню для прив'язки об'єкта: спершу найбільший стіл (мітка TABLE), якщо його немає —
    /// найбільший горизонтальний предмет меблів, і лише потім підлога.
    /// Верх поверхні рахується геометрично (кути VolumeBounds у світових координатах), тому
    /// не залежить від того, як саме SDK орієнтує локальні осі якоря.
    /// </summary>
    public static class TableSurfaceFinder
    {
        const MRUKAnchor.SceneLabels Furniture =
            MRUKAnchor.SceneLabels.STORAGE | MRUKAnchor.SceneLabels.COUCH |
            MRUKAnchor.SceneLabels.BED | MRUKAnchor.SceneLabels.OTHER;

        public static bool TryFind(MRUKRoom room, out SurfaceInfo result)
        {
            result = default;
            if (room == null) return false;

            float floorY = FloorY(room);

            if (Best(room, MRUKAnchor.SceneLabels.TABLE, false, floorY, out result))
            {
                result.kind = "стіл (TABLE)";
                result.isTable = true;
                return true;
            }
            if (Best(room, Furniture, true, floorY, out result))
            {
                result.kind = "меблі без мітки TABLE (запасний варіант)";
                return true;
            }
            if (Best(room, MRUKAnchor.SceneLabels.FLOOR, false, floorY, out result))
            {
                result.kind = "підлога (столу в кімнаті не знайдено)";
                return true;
            }
            return false;
        }

        /// <summary>Висота підлоги: найнижча з площин з міткою FLOOR (в HiFi-сцені підлог може бути кілька).</summary>
        public static float FloorY(MRUKRoom room)
        {
            float y = float.MaxValue;
            foreach (var a in room.Anchors)
                if (a != null && (a.Label & MRUKAnchor.SceneLabels.FLOOR) != 0 && a.transform.position.y < y)
                    y = a.transform.position.y;
            return y == float.MaxValue ? 0f : y;
        }

        static bool Best(MRUKRoom room, MRUKAnchor.SceneLabels mask, bool tableHeightOnly, float floorY,
                         out SurfaceInfo best)
        {
            best = default;
            float bestArea = -1f;
            foreach (var a in room.Anchors)
            {
                if (a == null || (a.Label & mask) == 0) continue;
                if (!TryTop(a, out var top, out var size)) continue;

                float height = top.y - floorY;
                if (tableHeightOnly && (height < 0.3f || height > 1.3f)) continue;

                float area = Mathf.Max(size.x * size.y, 0.0001f);
                if (area <= bestArea) continue;
                bestArea = area;
                best = new SurfaceInfo { anchor = a, topPoint = top, size = size };
            }
            return bestArea >= 0f;
        }

        /// <summary>Центр верхньої грані та її розміри (світові X, Z).</summary>
        static bool TryTop(MRUKAnchor a, out Vector3 top, out Vector2 size)
        {
            top = default;
            size = default;
            var t = a.transform;

            var points = new List<Vector3>();
            if (a.VolumeBounds.HasValue)
            {
                var b = a.VolumeBounds.Value;
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                        for (int z = 0; z < 2; z++)
                            points.Add(t.TransformPoint(new Vector3(
                                x == 0 ? b.min.x : b.max.x,
                                y == 0 ? b.min.y : b.max.y,
                                z == 0 ? b.min.z : b.max.z)));
            }
            else
            {
                IList<Vector2> boundary = a.PlaneBoundary2D;
                // Плоска горизонтальна площина (підлога): нормаль якоря дивиться вгору/вниз.
                if (boundary == null || boundary.Count < 3 || Mathf.Abs(t.forward.y) < 0.7f) return false;
                foreach (var p in boundary) points.Add(t.TransformPoint(new Vector3(p.x, p.y, 0f)));
            }
            if (points.Count == 0) return false;

            float maxY = float.MinValue;
            foreach (var p in points) if (p.y > maxY) maxY = p.y;

            // Верхня грань = точки, що лежать у межах 3 см від найвищої.
            Vector3 sum = Vector3.zero;
            int n = 0;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var p in points)
            {
                if (p.y < maxY - 0.03f) continue;
                sum += p;
                n++;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
            if (n == 0) return false;

            top = sum / n;
            top.y = maxY;
            size = new Vector2(maxX - minX, maxZ - minZ);
            return true;
        }
    }
}
#endif
