using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
// Только чтение, только в Play: щели в фасаде приёмной. Лучи снаружи внутрь через всю ширину фасада на двух высотах, шаг 2 см.
public static class B3Hole
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play"; var shell = Object.FindAnyObjectByType<PfBodyShop>(); if (!shell) return "нет приёмной";
        Transform s = shell.transform; var sb = new StringBuilder();
        foreach (var n in new[] { "фасад: вход", "фасад: закрытый вход" })
            foreach (var t in s.GetComponentsInChildren<Transform>(true).Where(t => t.name == n))
            {
                var rs = t.GetComponentsInChildren<Renderer>(true); var cs = t.GetComponentsInChildren<Collider>(true); float x0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
                foreach (var r in rs) { var lb = r.localBounds; for (int i = 0; i < 8; i++) { Vector3 p = s.InverseTransformPoint(r.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))); x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); } }
                sb.AppendLine(n + ": активен=" + t.gameObject.activeInHierarchy + " в осях дома x " + x0.ToString("F2") + "…" + x1.ToString("F2") + " (ширина " + (x1 - x0).ToString("F2") + "), верх " + y1.ToString("F2") + ", рендереров " + rs.Length + ", коллайдеров " + cs.Length + " (" + string.Join(",", cs.Select(c => c.GetType().Name)) + ")");
            }
        foreach (float h in new[] { 0.15f, 0.6f, 1.2f })
        {
            sb.Append("высота " + h.ToString("F2") + " м, щели (x в осях дома): "); float start = float.NaN; int holes = 0;
            for (float x = -3.6f; x <= 3.6f; x += 0.02f)
            {
                Vector3 from = s.TransformPoint(new Vector3(x, h, 3.2f)), dir = s.TransformDirection(Vector3.back);
                bool hit = Physics.Raycast(from, dir, out var hi, 2.6f, ~0, QueryTriggerInteraction.Ignore) && hi.distance < 2.2f;      // фасад на z≈1.6: луч с 3.2 должен упереться раньше 2.2 м
                if (!hit && float.IsNaN(start)) start = x;
                if (hit && !float.IsNaN(start)) { sb.Append(start.ToString("F2") + "…" + x.ToString("F2") + " (" + (x - start).ToString("F2") + " м)  "); start = float.NaN; holes++; }
            }
            if (!float.IsNaN(start)) { sb.Append(start.ToString("F2") + "…край"); holes++; }
            sb.AppendLine(holes == 0 ? "нет" : "");
        }
        return sb.ToString();
    }
}
