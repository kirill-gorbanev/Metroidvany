using System.Linq;
using System.Text;
using UnityEngine;
using Fortress.Platformer;

public static class B2Scan
{
    public static string Run()
    {
        var sb = new StringBuilder(); Physics.SyncTransforms();
        Vector3 hp = new Vector3(-1.17f, 0.42f, 8.0f);
        var tr = Terrain.activeTerrain;
        // лучи от героя на высоте тела каждые 10°: первое твёрдое не-террейн препятствие до 12 м (луч идёт по земле: шагами по 0.25 м с высотой террейна + 0.15)
        for (int a = -180; a < 180; a += 10)
        {
            Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward; string hit = "свободно 12 м"; 
            for (float d = 0.3f; d < 12f; d += 0.2f)
            {
                Vector3 p = hp + dir * d; p.y = tr.SampleHeight(p) + tr.transform.position.y + 0.15f;
                var cs = Physics.OverlapBox(p, new Vector3(0.15f, 0.10f, 0.15f)).Where(c => !(c is TerrainCollider) && !c.isTrigger && !c.transform.root.name.StartsWith("HeroArm2")).ToArray();
                if (cs.Length > 0) { hit = d.ToString("F1") + " м: " + cs[0].name + " <" + cs[0].transform.root.name + ">"; break; }
            }
            sb.AppendLine("угол " + a + ": " + hit);
        }
        var shop = Object.FindAnyObjectByType<PfBodyShop>();
        foreach (var r in shop.GetComponentsInChildren<Renderer>()) if (r.name.Contains("вход") || r.name.Contains("двер")) sb.AppendLine("рендерер " + r.name + " " + r.bounds.center.ToString("F1") + " size " + r.bounds.size.ToString("F1"));
        foreach (var c in shop.GetComponentsInChildren<Collider>()) sb.AppendLine("кол " + c.name + (c.isTrigger ? " (триггер)" : "") + " " + c.bounds.center.ToString("F1") + " size " + c.bounds.size.ToString("F1"));
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Select(l => l.name + " " + l.type + " " + l.transform.position.ToString("F0") + (l.gameObject.activeInHierarchy ? "" : " off"));
        sb.AppendLine("lights: " + string.Join("; ", lights));
        return sb.ToString();
    }
}
