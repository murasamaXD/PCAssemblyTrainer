using System.Text;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Екранний HUD для ПК-режиму (IMGUI): підказки керування, стан слотів,
    /// останнє зіткнення та FPS.
    /// </summary>
    public class Lab1Hud : MonoBehaviour
    {
        AssemblyZone[] zones;
        PartPickup pickup;
        GUIStyle style;
        float fps;
        float nextZoneRefresh;

        void Start()
        {
            RefreshReferences();
        }

        void RefreshReferences()
        {
            zones = FindObjectsByType<AssemblyZone>(FindObjectsSortMode.InstanceID);
            pickup = FindFirstObjectByType<PartPickup>();
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);
            if (Time.unscaledTime > nextZoneRefresh)
            {
                nextZoneRefresh = Time.unscaledTime + 2f;
                RefreshReferences();
            }
        }

        void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
                style.normal.textColor = Color.white;
            }

            var sb = new StringBuilder();
            sb.AppendLine("<b>Лабораторна 1 — Цех збирання ПК (режим без шолома)</b>");
            sb.AppendLine("WASD — рух · Q/E — вниз/вгору · Shift — швидко · ПКМ (утримувати) — огляд");
            sb.AppendLine("F — взяти/опустити деталь · G — кинути · Space — нова деталь · R — перезапуск");
            sb.AppendLine();

            int occupied = 0;
            if (zones != null)
            {
                foreach (var z in zones)
                {
                    if (z == null) continue;
                    if (z.IsOccupied) occupied++;
                    string mark = z.IsOccupied ? "<color=#33ff66>[+]</color>" : "<color=#88aaff>[ ]</color>";
                    sb.AppendLine($"{mark} {z.SlotName}: {z.Accepts.ToUa()}");
                }
                sb.AppendLine($"Слотів заповнено: {occupied}/{zones.Length}");
            }

            string heldName = pickup != null && pickup.HeldPart != null ? pickup.HeldPart.Title : "—";
            sb.AppendLine($"У руці: {heldName}");
            sb.AppendLine($"Останнє зіткнення: {PartCollisionFeedback.LastMessage}");
            sb.AppendLine($"FPS: {fps:F0}");

            var rect = new Rect(12, 12, 760, 320);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 8, rect.y + 6, rect.width - 16, rect.height - 12), sb.ToString(), style);

            // приціл
            GUI.Label(new Rect(Screen.width / 2f - 6, Screen.height / 2f - 12, 20, 24), "+", style);
        }
    }
}
