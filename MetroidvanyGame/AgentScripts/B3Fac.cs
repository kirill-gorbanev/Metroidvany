using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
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
