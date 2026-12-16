using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using Fortress.Platformer;
// Только чтение: что стоит вокруг флажка «Начало тропы» и какой там рельеф.
public static class B3Site
{
    public static string Run()
    {
        var sb = new StringBuilder(); var tr = Terrain.activeTerrain; var td = tr.terrainData; Vector3 o = tr.transform.position;
        sb.AppendLine("isPlaying=" + Application.isPlaying + " heightRes=" + td.heightmapResolution + " size=" + td.size + " шаг=" + (td.size.x / (td.heightmapResolution - 1)).ToString("F2"));
        foreach (var l in Object.FindObjectsByType<PfLift>(FindObjectsInactive.Include)) sb.AppendLine("lift a=" + l.a.ToString("F1") + " b=" + l.b.ToString("F1") + " path=" + (l.path == null ? 0 : l.path.Length) + " radio=" + l.radioRange);
        var shop = Object.FindAnyObjectByType<PfBodyShop>();
        if (shop) { var rs = shop.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine("shop pos " + shop.transform.position.ToString("F1") + " yaw " + shop.transform.eulerAngles.y.ToString("F0") + " bounds " + b.size.ToString("F1") + " static renderers=" + rs.Count(r => r.gameObject.isStatic) + "/" + rs.Length + " batchingStatic=" + rs.Count(r => (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) != 0) + " lights=" + shop.GetComponentsInChildren<Light>(true).Length + " rb=" + shop.GetComponentsInChildren<Rigidbody>(true).Length + " comps: " + string.Join(",", shop.GetComponents<Component>().Select(c => c.GetType().Name))); foreach (Transform t in shop.transform) sb.AppendLine("   child " + t.name + " lp " + t.localPosition.ToString("F1") + " n=" + t.childCount + " comps " + string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))); }
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0 || go.name.StartsWith("Гора (террейн)")) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine("root '" + go.name + "' min " + b.min.ToString("F1") + " max " + b.max.ToString("F1"));
            if (go.name.Contains("тропа") || go.name.Contains("динамики") || go.name.Contains("подъёмник") || go.name.Contains("забор")) foreach (Transform t in go.transform) { var r2 = t.GetComponentsInChildren<Renderer>(); if (r2.Length == 0) { sb.AppendLine("    " + t.name + " " + t.position.ToString("F1")); continue; } var b2 = r2[0].bounds; foreach (var r in r2) b2.Encapsulate(r.bounds); sb.AppendLine("    " + t.name + " c " + b2.center.ToString("F1") + " size " + b2.size.ToString("F1")); }
        }
        sb.AppendLine("высоты (строка = z, столбцы x от -14 до 12 шаг 2):");
        for (float z = 40f; z >= 6f; z -= 2f) { sb.Append("z=" + z.ToString("00") + ": "); for (float x = -14f; x <= 12f; x += 2f) sb.Append((tr.SampleHeight(new Vector3(x, 0, z)) + o.y).ToString("00.0") + " "); sb.AppendLine(); }
        return sb.ToString();
    }
}
