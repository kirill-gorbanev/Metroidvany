using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Fortress.Platformer;

// Только чтение: профиль маршрута «старт → отметки → альпинист». Работает и в Play, и вне его; сцену не открывает и не меняет.
public static class B3Route
{
    public static string Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("isPlaying=" + Application.isPlaying + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        var tr = Terrain.activeTerrain; if (!tr) return sb + "нет террейна";
        var hero = Object.FindObjectsByType<Fortress.Hero.Arm2.Arm2Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        var cl = Object.FindObjectsByType<PfClimber>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (!hero || !cl) return sb + "нет героя или альпиниста";
        Vector3 hp = Application.isPlaying && hero.body ? hero.body.Rb.position : hero.transform.position;
        Vector3 man = cl.transform.position;
        sb.AppendLine("hero " + hp.ToString("F1") + " climber " + man.ToString("F1") + " d3=" + Vector3.Distance(hp, man).ToString("F1") + " dxz=" + Flat(hp, man).ToString("F1") + " dy=" + (man.y - hp.y).ToString("F1"));
        var cps = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(c => c.spawn.y).ThenBy(c => Flat(hp, c.spawn)).ToList();
        foreach (var c in cps) sb.AppendLine("checkpoint '" + c.title + "' " + c.name + " spawn " + c.spawn.ToString("F1") + " dxz от героя " + Flat(hp, c.spawn).ToString("F1") + " dxz до альпиниста " + Flat(c.spawn, man).ToString("F1"));
        foreach (var l in Object.FindObjectsByType<PfLift>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine("lift " + l.name + " " + l.transform.position.ToString("F1") + " dxz от героя " + Flat(hp, l.transform.position).ToString("F1"));
        foreach (var s in Object.FindObjectsByType<PfBodyShop>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine("shop " + s.transform.position.ToString("F1") + " dxz от героя " + Flat(hp, s.transform.position).ToString("F1"));
        var rr = GameObject.Find("Гора: камни-зацепы");
        var rocks = rr ? rr.GetComponentsInChildren<Collider>().Select(c => c.bounds.center).ToList() : new List<Vector3>();
        sb.AppendLine("rocks " + rocks.Count + " terrain pos " + tr.transform.position.ToString("F1") + " size " + tr.terrainData.size.ToString("F0"));
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) sb.AppendLine("root " + go.name + " " + go.transform.position.ToString("F1") + " children=" + go.transform.childCount + (go.activeSelf ? "" : " (off)"));
        // профиль: герой → отметки по порядку → альпинист, шаг 1 м по горизонтали
        var pts = new List<Vector3> { hp }; pts.AddRange(cps.Select(c => c.spawn).Where(p => Flat(hp, p) > 2f)); pts.Add(man);
        float run = 0f;
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1]; float len = Flat(a, b);
            sb.AppendLine("--- участок " + i + ": " + a.ToString("F1") + " → " + b.ToString("F1") + " dxz=" + len.ToString("F1") + " dy=" + (b.y - a.y).ToString("F1"));
            for (float s = 0f; s < len; s += 1f)
            {
                Vector3 p = Vector3.Lerp(a, b, s / len); float y = tr.SampleHeight(p) + tr.transform.position.y; p.y = y;
                var td = tr.terrainData; Vector3 n = td.GetInterpolatedNormal((p.x - tr.transform.position.x) / td.size.x, (p.z - tr.transform.position.z) / td.size.z);
                int near = rocks.Count(r => (r - p).sqrMagnitude < 1.5f * 1.5f);
                bool solidAbove = Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 29.5f, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is TerrainCollider);
                sb.AppendLine("  " + (run + s).ToString("F0") + " м: y=" + y.ToString("F1") + " уклон=" + Vector3.Angle(n, Vector3.up).ToString("F0") + "° камней рядом=" + near + (solidAbove ? " сверху: " + hit.collider.name + " y=" + hit.point.y.ToString("F1") : ""));
            }
            run += len;
        }
        return sb.ToString();
    }
    static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
}
