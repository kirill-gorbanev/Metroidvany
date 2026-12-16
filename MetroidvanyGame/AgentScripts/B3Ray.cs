using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
public static class B3Ray
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play"; var s = Object.FindAnyObjectByType<PfBodyShop>().transform; var sb = new StringBuilder();
        foreach (float x in new[] { -2.4f, 0.8f, 2.0f, 2.4f, 2.8f })
        {
            Vector3 from = s.TransformPoint(new Vector3(x, 0.3f, 4.0f)), dir = s.TransformDirection(Vector3.back);
            var hits = Physics.RaycastAll(from, dir, 7f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
            sb.AppendLine("x=" + x.ToString("F1") + ": " + string.Join("; ", hits.Select(h => h.collider.name + " z=" + (4.0f - h.distance).ToString("F2"))));
        }
        return sb.ToString() + B3Fac.Run();
    }
}
public static class B3Fac
{
    public static string Run()
    {
        var shell = Object.FindAnyObjectByType<PfBodyShop>(); if (!shell) return "нет приёмной"; Transform s = shell.transform; var sb = new StringBuilder("isPlaying=" + Application.isPlaying + "\n");
        foreach (var t in s.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("фасад") || t.name.StartsWith("угл")))
        {
            var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (var r in rs) { var lb = r.localBounds; for (int i = 0; i < 8; i++) { Vector3 p = s.InverseTransformPoint(r.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } }
            var cs = t.GetComponentsInChildren<Collider>(true);
            sb.AppendLine(t.name + " акт=" + t.gameObject.activeInHierarchy + " x " + lo.x.ToString("F2") + "…" + hi.x.ToString("F2") + " y " + lo.y.ToString("F2") + "…" + hi.y.ToString("F2") + " z " + lo.z.ToString("F2") + "…" + hi.z.ToString("F2") + " колл: " + string.Join(",", cs.Select(c => c.GetType().Name + (c.enabled ? "" : "(выкл)") + (c is MeshCollider mc ? (mc.convex ? " выпукл" : " невыпукл") : ""))) + " lp " + t.localPosition.ToString("F2") + " yaw " + t.localEulerAngles.y.ToString("F0"));
        }
        return sb.ToString();
    }
}
