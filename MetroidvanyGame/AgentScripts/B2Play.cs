using System.Linq;
using System.Text;
using UnityEngine;
using Fortress.Platformer;
using Fortress.Hero.Arm2;

public static class B2Play
{
    public static string State()
    {
        if (!Application.isPlaying) return "не в Play";
        var h = Arm2Hero.Live; if (!h || !h.body) return "героя ещё нет";
        var sb = new StringBuilder(); Vector3 hp = h.body.Rb.position; var tr = Terrain.activeTerrain;
        sb.AppendLine("hero " + hp.ToString("F2") + " yaw " + h.body.Rb.rotation.eulerAngles.y.ToString("F0") + " manual=" + Arm2Hero.Manual + " intro=" + PfOpening.Playing + " door=" + PfOpening.DoorOpen + " firstRock=" + PfOpening.FirstRockDistance.ToString("F2"));
        var c = PfClimber.Live; sb.AppendLine("climber hooked=" + c.Hooked + " alive=" + c.Alive + " d=" + Vector3.Distance(hp, c.Center).ToString("F1"));
        // вход: что стоит на пути от старого старта к приёмной
        Vector3 old = new Vector3(-1.17f, 0.42f, 8.0f);
        foreach (int a in new[] { -170, -160, -155, -150, -145, -140 })
        {
            Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward; string hit = "свободно 8 м";
            for (float d = 0.3f; d < 8f; d += 0.15f)
            {
                Vector3 p = old + dir * d; p.y = tr.SampleHeight(p) + tr.transform.position.y + 0.15f;
                var cs = Physics.OverlapBox(p, new Vector3(0.12f, 0.10f, 0.12f)).Where(x => !(x is TerrainCollider) && !x.isTrigger && !x.transform.root.name.StartsWith("HeroArm2")).ToArray();
                if (cs.Length > 0) { hit = d.ToString("F1") + " м: " + cs[0].name; break; }
            }
            sb.AppendLine("  от старого старта, угол " + a + ": " + hit);
        }
        // ближайший зацеп к телу
        var rocks = GameObject.Find("Гора: камни-зацепы").GetComponentsInChildren<Collider>();
        sb.AppendLine("ближайший зацеп: " + rocks.Min(r => Vector3.Distance(r.bounds.center, hp)).ToString("F2") + " м");
        return sb.ToString();
    }
    public static string Hook()
    {
        if (!Application.isPlaying) return "не в Play";
        var h = Arm2Hero.Live; var c = PfClimber.Live; if (!h || !h.body || !c) return "нет героя или альпиниста";
        PfRobotBreak.Ignore(2f);
        h.PlaceAtStart(c.Center + new Vector3(0f, 0.4f, -0.9f), Quaternion.identity); Physics.SyncTransforms();
        return "поставлен у альпиниста, Hook=" + c.Hook();
    }
}
