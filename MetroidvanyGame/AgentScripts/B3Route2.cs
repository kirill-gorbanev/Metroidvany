using System.Linq; using System.Text; using UnityEngine; using Fortress.Platformer;
public static class B3Route2
{
    public static string Run()
    {
        var sb = new StringBuilder("isPlaying=" + Application.isPlaying + "\n"); var tr = Terrain.activeTerrain; float G(Vector3 p) => tr.SampleHeight(p) + tr.transform.position.y;
        var shop = Object.FindAnyObjectByType<PfBodyShop>().transform; var ent = shop.GetComponentsInChildren<Transform>(true).First(t => t.name == "фасад: вход");
        var er = ent.GetComponentInChildren<Renderer>(); Vector3 doorC = er.bounds.center; Vector3 outDir = shop.TransformDirection(Vector3.forward);
        sb.AppendLine("дверь центр " + doorC.ToString("F2") + " наружу " + outDir.ToString("F2") + " земля у порога " + G(doorC + outDir * 0.5f).ToString("F2") + " пол дома y=" + shop.position.y.ToString("F2"));
        foreach (var g in Object.FindObjectsByType<PfClimberGate>(FindObjectsInactive.Include)) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(g.transform.position, Vector3.zero); foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine("калитка " + g.name + " поз " + g.transform.position.ToString("F2") + " границы центр " + b.center.ToString("F2") + " размер " + b.size.ToString("F2")); }
        var hero = GameObject.Find("HeroArm2").transform; sb.AppendLine("робот " + hero.position.ToString("F2") + " курс " + hero.eulerAngles.y.ToString("F0"));
        foreach (Transform t in GameObject.Find("Гора: забор старта").transform) { var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { sb.AppendLine("  " + t.name + " " + t.position.ToString("F2") + " (без рендера)"); continue; } var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine("  " + t.name + " центр " + b.center.ToString("F2") + " размер " + b.size.ToString("F2")); }
        foreach (var z in shop.GetComponentsInChildren<BoxCollider>(true).Where(c => c.isTrigger)) sb.AppendLine("зона " + z.name + " центр " + z.bounds.center.ToString("F2") + " размер " + z.bounds.size.ToString("F2"));
        return sb.ToString();
    }
}
