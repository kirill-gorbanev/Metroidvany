using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
public static class B3Stuck
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play"; var shop = Object.FindAnyObjectByType<PfBodyShop>().transform; var c = PfClimber.Live; var h = Arm2Hero.Live; var sb = new StringBuilder();
        Vector3 lo = Vector3.one * 1e9f, hi = -lo; foreach (var col in c.GetComponentsInChildren<Collider>()) { var b = col.bounds; foreach (var p in new[] { b.min, b.max, new Vector3(b.min.x, b.min.y, b.max.z), new Vector3(b.max.x, b.min.y, b.min.z) }) { var l = shop.InverseTransformPoint(p); lo = Vector3.Min(lo, l); hi = Vector3.Max(hi, l); } }
        sb.AppendLine("альпинист в осях дома: x " + lo.x.ToString("F2") + "…" + hi.x.ToString("F2") + " z " + lo.z.ToString("F2") + "…" + hi.z.ToString("F2") + " y " + lo.y.ToString("F2") + "…" + hi.y.ToString("F2"));
        Vector3 hl = shop.InverseTransformPoint(h.body.Rb.position); sb.AppendLine("робот в осях дома " + hl.ToString("F2") + " курс тела относительно дома " + Mathf.DeltaAngle(shop.eulerAngles.y, h.body.Rb.rotation.eulerAngles.y).ToString("F0"));
        // что твёрдое впереди робота по ходу к двери (в пределах 1 м), кроме героя, альпиниста и ленты
        var hits = Physics.OverlapBox(shop.TransformPoint(new Vector3(hl.x, 0.5f, hl.z - 0.5f)), new Vector3(0.9f, 0.5f, 0.6f), shop.rotation, ~0, QueryTriggerInteraction.Ignore)
            .Where(x => !x.transform.IsChildOf(h.transform) && !x.transform.IsChildOf(c.transform) && !x.GetComponentInParent<PfBelt>() && !(x is TerrainCollider));
        foreach (var x in hits) { var l = shop.InverseTransformPoint(x.bounds.center); sb.AppendLine("  рядом: " + x.name + " (" + x.GetType().Name + ") центр в осях дома " + l.ToString("F2") + " размер " + x.bounds.size.ToString("F2")); }
        foreach (var z in shop.GetComponentsInChildren<BoxCollider>(true).Where(q => q.isTrigger)) { var l = z.transform.InverseTransformPoint(h.body.Rb.position) - z.center; sb.AppendLine("зона " + z.name + ": робот от центра зоны (в её осях) " + l.ToString("F2") + " при полуразмере " + (z.size * 0.5f).ToString("F2")); }
        return sb.ToString();
    }
}
