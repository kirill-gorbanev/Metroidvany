using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fortress.Platformer;

public static class B2Probe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var sc = EditorSceneManager.GetActiveScene();
        if (sc.path != "Assets/Scenes/Mountain01.unity") { EditorSceneManager.OpenScene("Assets/Scenes/Mountain01.unity"); sc = EditorSceneManager.GetActiveScene(); }
        sb.AppendLine("scene " + sc.path + " dirty=" + sc.isDirty);
        var hero = Object.FindObjectsByType<Fortress.Hero.Arm2.Arm2Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        Vector3 hp = hero ? hero.transform.position : Vector3.zero;
        sb.AppendLine("hero " + (hero ? hero.name + " " + hp.ToString("F2") + " fwd " + hero.transform.forward.ToString("F2") : "none"));
        foreach (var cp in Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("checkpoint " + cp.name + " " + cp.transform.position.ToString("F2") + " spawn " + cp.spawn.ToString("F2") + " d=" + Vector3.Distance(hp, cp.transform.position).ToString("F1"));
        foreach (var g in Object.FindObjectsByType<PfClimberGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("gate " + g.name + " " + g.transform.position.ToString("F2") + " active=" + g.gameObject.activeInHierarchy + " cols=" + g.GetComponentsInChildren<Collider>().Length);
        foreach (var s in Object.FindObjectsByType<PfBodyShop>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var rs = s.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(s.transform.position, Vector3.zero); foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine("shop " + s.name + " pos " + s.transform.position.ToString("F2") + " bounds c=" + b.center.ToString("F1") + " size=" + b.size.ToString("F1") + " renderers=" + rs.Length + " colliders=" + s.GetComponentsInChildren<Collider>().Count(c => !c.isTrigger) + " triggers=" + s.GetComponentsInChildren<Collider>().Count(c => c.isTrigger) + " d=" + Vector3.Distance(hp, b.center).ToString("F1"));
            foreach (Transform t in s.transform) sb.AppendLine("   child " + t.name + " " + t.position.ToString("F1") + " cols=" + t.GetComponentsInChildren<Collider>().Count(c => !c.isTrigger) + " rend=" + t.GetComponentsInChildren<Renderer>().Length);
        }
        var cl = Object.FindObjectsByType<PfClimber>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        sb.AppendLine("climber " + (cl ? cl.transform.position.ToString("F2") + " d=" + Vector3.Distance(hp, cl.transform.position).ToString("F1") : "none"));
        foreach (var l in Object.FindObjectsByType<PfLift>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine("lift " + l.name + " " + l.transform.position.ToString("F2"));
        // корневые объекты и их число детей
        foreach (var go in sc.GetRootGameObjects()) sb.AppendLine("root " + go.name + " " + go.transform.position.ToString("F1") + " children=" + go.transform.childCount + (go.activeSelf ? "" : " (off)"));
        // ближайшие твёрдые коллайдеры вокруг героя в радиусе 6 м (кроме террейна)
        var near = Physics.OverlapSphere(hp, 6f).Where(c => !(c is TerrainCollider) && !c.isTrigger).Select(c => new { c, d = Vector3.Distance(hp, c.bounds.center) }).OrderBy(x => x.d).Take(40);
        foreach (var x in near) { Vector3 v = x.c.bounds.center - hp; float ang = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; sb.AppendLine("near " + x.c.name + " <" + (x.c.transform.parent ? x.c.transform.parent.name : "") + "> d=" + x.d.ToString("F1") + " ang=" + ang.ToString("F0") + " size=" + x.c.bounds.size.ToString("F1")); }
        // камни-зацепы: ближайшие
        var rocks = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("GrabRock")).Select(t => new { t, d = Vector3.Distance(hp, t.position) }).OrderBy(x => x.d).ToList();
        sb.AppendLine("grabrocks total=" + rocks.Count + (rocks.Count > 0 ? " nearest d=" + rocks[0].d.ToString("F1") + " at " + rocks[0].t.position.ToString("F1") + " ; 5th d=" + rocks[Mathf.Min(4, rocks.Count - 1)].d.ToString("F1") : ""));
        var tr = Terrain.activeTerrain;
        if (tr) { sb.Append("terrain along +Z from hero (dist:height:slope): "); for (int i = 0; i <= 30; i += 2) { Vector3 p = hp + Vector3.forward * i; float y = tr.SampleHeight(p) + tr.transform.position.y; Vector3 n = tr.terrainData.GetInterpolatedNormal((p.x - tr.transform.position.x) / tr.terrainData.size.x, (p.z - tr.transform.position.z) / tr.terrainData.size.z); sb.Append(i + ":" + (y - hp.y).ToString("F1") + ":" + Vector3.Angle(n, Vector3.up).ToString("F0") + " "); } sb.AppendLine(); }
        return sb.ToString();
    }
}
