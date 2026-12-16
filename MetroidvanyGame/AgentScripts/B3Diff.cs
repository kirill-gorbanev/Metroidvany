using System.Text; using UnityEngine; using UnityEditor;
public static class B3Diff
{
    public static string Run()
    {
        if (Application.isPlaying) return "в Play"; AssetDatabase.Refresh(); var old = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_b3tmp/TerrainBefore.asset"); if (!old) return "копия не загрузилась";
        var tr = Terrain.activeTerrain; var td = tr.terrainData; Vector3 org = tr.transform.position; int res = td.heightmapResolution; float sx = td.size.x / (res - 1);
        var a = old.GetHeights(0, 0, res, res); var b = td.GetHeights(0, 0, res, res); var sb = new StringBuilder();
        float maxUp = 0, maxDown = 0; int n = 0; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
        for (int j = 0; j < res; j++) for (int i = 0; i < res; i++) { float d = (b[j, i] - a[j, i]) * td.size.y; if (Mathf.Abs(d) < 0.005f) continue; n++; if (d > maxUp) maxUp = d; if (-d > maxDown) maxDown = -d; float x = org.x + i * sx, z = org.z + j * sx; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
        sb.AppendLine("изменено отсчётов " + n + " (" + (n * sx * sx).ToString("F1") + " м²), подъём до " + maxUp.ToString("F2") + " м, срез до " + maxDown.ToString("F2") + " м, область x " + x0.ToString("F1") + "…" + x1.ToString("F1") + " z " + z0.ToString("F1") + "…" + z1.ToString("F1"));
        sb.AppendLine("разность «стало − было», м (строка z сверху вниз 15…9, столбцы x −4…3):");
        for (float z = 15f; z >= 9f; z -= 1f) { sb.Append("z=" + z.ToString("00") + ": "); for (float x = -4f; x <= 3f; x += 1f) { int i = Mathf.RoundToInt((x - org.x) / sx), j = Mathf.RoundToInt((z - org.z) / sx); sb.Append(((b[j, i] - a[j, i]) * td.size.y).ToString("+0.00;-0.00; 0.00") + " "); } sb.AppendLine(); }
        float sa = 0, sbb = 0; for (int j = Mathf.RoundToInt((9f - org.z) / sx); j < Mathf.RoundToInt((16f - org.z) / sx); j++) for (int i = Mathf.RoundToInt((-6f - org.x) / sx); i < Mathf.RoundToInt((5f - org.x) / sx); i++) { sa = Mathf.Max(sa, Mathf.Abs(a[j, i + 1] - a[j, i]) * td.size.y, Mathf.Abs(a[j + 1, i] - a[j, i]) * td.size.y); sbb = Mathf.Max(sbb, Mathf.Abs(b[j, i + 1] - b[j, i]) * td.size.y, Mathf.Abs(b[j + 1, i] - b[j, i]) * td.size.y); }
        sb.AppendLine("наибольший перепад между соседними отсчётами (6 см) в районе x −6…5, z 9…16: было " + sa.ToString("F2") + " м, стало " + sbb.ToString("F2") + " м");
        return sb.ToString();
    }
    // вернуть высоты из копии «до правки» (только высоты, остальное в файле рельефа не трогается)
    public static string Restore()
    {
        if (Application.isPlaying) return "в Play"; var old = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_b3tmp/TerrainBefore.asset"); if (!old) return "копия не загрузилась";
        var td = Terrain.activeTerrain.terrainData; int res = td.heightmapResolution; Undo.RegisterCompleteObjectUndo(td, "restore heights"); td.SetHeights(0, 0, old.GetHeights(0, 0, res, res)); EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
        return "высоты рельефа возвращены из копии до правки";
    }
}
