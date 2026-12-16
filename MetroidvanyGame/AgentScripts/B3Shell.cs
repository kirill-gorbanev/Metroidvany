using System.Linq; using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
// Только в Play: ставит героя снаружи у входа / внутри дома и читает, раздевается ли обшивка. Сцена не меняется.
public static class B3Shell
{
    static string Put(bool inside)
    {
        if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; if (!h || !h.body) return "героя ещё нет";
        var shell = Object.FindAnyObjectByType<PfShopShell>(); if (!shell) return "нет PfShopShell";
        var ent = shell.GetComponentsInChildren<Transform>(true).First(t => t.name == "фасад: вход");
        var floorR = shell.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("пол")).ToArray(); var fb = floorR[0].bounds; foreach (var r in floorR) fb.Encapsulate(r.bounds);
        Vector3 e = ent.GetComponentsInChildren<Renderer>().Select(r => r.bounds.center).DefaultIfEmpty(ent.position).First(); Vector3 outDir = e - fb.center; outDir.y = 0f; outDir.Normalize();
        Vector3 p = inside ? fb.center + Vector3.up * 0.3f : e + outDir * 0.9f; var tr = Terrain.activeTerrain; if (!inside) p.y = tr.SampleHeight(p) + tr.transform.position.y + 0.2f;
        PfRobotBreak.Ignore(2f); h.PlaceAtStart(p, Quaternion.LookRotation(-outDir)); Physics.SyncTransforms(); if (h.cam) { h.cam.ResetView(); h.cam.SetView(h.cam.yaw, 85f, 8f); }
        return (inside ? "внутри" : "снаружи у входа") + " " + p.ToString("F1") + " дом: поворот " + shell.transform.eulerAngles.ToString("F0");
    }
    public static string Out() => Put(false);
    public static string In() => Put(true);
    public static string Read() { if (!Application.isPlaying) return "не в Play"; var s = Object.FindAnyObjectByType<PfShopShell>(); return "в доме=" + PfShopShell.Inside + " скрыто деталей=" + s.HiddenCount + " метка " + PfOpening.MarkPos; }
}
