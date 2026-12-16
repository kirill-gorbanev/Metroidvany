using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Fortress.Platformer;
// Вне Play, пишет сцену и файл рельефа (копии сделаны снаружи): земля под лентой по плоскости ленты, пороги на концах, забор с ленты.
public static class B3BeltFix
{
    const float Bed = 0.035f, Side = 0.12f, Skirt = 0.9f, EndExt = 0.55f;
    static PfBelt[] Belts() => Object.FindObjectsByType<PfBelt>(FindObjectsInactive.Include).OrderBy(b => b.name).ToArray();
    static float W(PfBelt b) => b.GetComponent<BoxCollider>().size.x;

    public static string Apply()
    {
        if (Application.isPlaying) return "в Play — не пишу"; var sc = EditorSceneManager.GetActiveScene(); if (sc.path != "Assets/Scenes/Mountain01.unity") return "другая сцена";
        var belts = Belts(); if (belts.Length != 4) return "участков ленты " + belts.Length + ", нужно 4"; var sb = new StringBuilder();
        sb.AppendLine(Sculpt(belts)); sb.AppendLine(Sills(belts)); sb.AppendLine(Fence(belts));
        EditorSceneManager.MarkSceneDirty(sc); bool saved = EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        sb.AppendLine("сцена сохранена: " + saved); return sb.ToString();
    }

    public static string SillsOnly()
    {
        if (Application.isPlaying) return "в Play — не пишу"; var sc = EditorSceneManager.GetActiveScene(); var belts = Belts(); if (belts.Length != 4) return "участков " + belts.Length;
        string r = Sills(belts); EditorSceneManager.MarkSceneDirty(sc); return r + "; сцена сохранена: " + EditorSceneManager.SaveScene(sc);
    }

    // земля под участками 2–4 (участок 1 внутри дома): по плоскости ленты, чуть ниже звеньев; за верхним концом плоскость продолжается, дальше плавно в склон
    static string Sculpt(PfBelt[] belts)
    {
        var tr = Terrain.activeTerrain; var td = tr.terrainData; Vector3 org = tr.transform.position; int res = td.heightmapResolution; float sx = td.size.x / (res - 1), sz = td.size.z / (res - 1);
        var use = belts.Skip(1).ToArray(); var b0 = new Bounds(use[0].transform.position, Vector3.zero); foreach (var b in use) { b0.Encapsulate(b.transform.position + b.Dir * b.Length * 0.5f); b0.Encapsulate(b.transform.position - b.Dir * b.Length * 0.5f); }
        b0.Expand(2f * (Skirt + 1.2f));
        int i0 = Mathf.Clamp(Mathf.FloorToInt((b0.min.x - org.x) / sx), 0, res - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((b0.max.x - org.x) / sx), 0, res - 1), j0 = Mathf.Clamp(Mathf.FloorToInt((b0.min.z - org.z) / sz), 0, res - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((b0.max.z - org.z) / sz), 0, res - 1);
        var hs = td.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); float up = 0f, down = 0f; int changed = 0;
        for (int j = 0; j <= j1 - j0; j++) for (int i = 0; i <= i1 - i0; i++)
        {
            Vector3 w = new Vector3(org.x + (i0 + i) * sx, 0f, org.z + (j0 + j) * sz); float bestW = 0f, target = 0f;
            for (int k = 0; k < use.Length; k++)
            {
                var b = use[k]; Transform t = b.transform; float half = b.Length * 0.5f, hw = W(b) * 0.5f + Side;
                // точка плоскости ленты над (x, z): пересечение вертикали с плоскостью
                Vector3 n = t.up; float y = t.position.y - (n.x * (w.x - t.position.x) + n.z * (w.z - t.position.z)) / n.y; Vector3 l = t.InverseTransformPoint(new Vector3(w.x, y, w.z));
                float zMin = -half - (k == 0 ? 0.2f : 0f), zMax = half + (k == use.Length - 1 ? EndExt : 0f);
                float dx = Mathf.Max(0f, Mathf.Abs(l.x) - hw), dz = Mathf.Max(0f, Mathf.Max(zMin - l.z, l.z - zMax)), d = Mathf.Sqrt(dx * dx + dz * dz);
                float wt = 1f - Mathf.SmoothStep(0f, Skirt, d); if (wt <= bestW) continue;
                // высота берётся по плоскости в ближайшей точке прямоугольника (за краями — уровень края, а не продолжение наклона вбок)
                Vector3 c = t.TransformPoint(new Vector3(Mathf.Clamp(l.x, -hw, hw), 0f, Mathf.Clamp(l.z, zMin, zMax))); bestW = wt; target = c.y - Bed;
            }
            if (bestW <= 0f) continue;
            float h = hs[j, i] * td.size.y + org.y, nh = Mathf.Lerp(h, target, bestW); if (Mathf.Abs(nh - h) < 0.003f) continue;
            if (nh > h) up = Mathf.Max(up, nh - h); else down = Mathf.Max(down, h - nh); hs[j, i] = (nh - org.y) / td.size.y; changed++;
        }
        Undo.RegisterCompleteObjectUndo(td, "belt ground"); td.SetHeights(i0, j0, hs); EditorUtility.SetDirty(td);
        return "земля под лентой: изменено " + (changed * sx * sz).ToString("F1") + " м², подсыпано до " + up.ToString("F2") + " м, срезано до " + down.ToString("F2") + " м";
    }

    // пороги: неподвижная плита за концом ленты, под неё уходят звенья
    static string Sills(PfBelt[] belts)
    {
        var old = GameObject.Find("Гора: пороги ленты"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Гора: пороги ленты"); Undo.RegisterCreatedObjectUndo(root, "belt sills");
        var shop = Object.FindAnyObjectByType<PfBodyShop>(); var tile = shop.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("пол")); var mesh = tile.GetComponent<MeshFilter>().sharedMesh; var mb = mesh.bounds;
        void One(PfBelt b, bool atEnd, string name)
        {
            float w = W(b) + 0.16f, len = 0.34f; var go = new GameObject(name); go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(b.transform.TransformPoint(new Vector3(0f, 0.012f, (atEnd ? 1f : -1f) * (b.Length * 0.5f + len * 0.5f - 0.02f))), b.transform.rotation);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, -0.03f, 0f); box.size = new Vector3(w, 0.06f, len);
            var vis = new GameObject("плита"); vis.transform.SetParent(go.transform, false); Vector3 sc = new Vector3(w / Mathf.Max(mb.size.x, 0.01f), mb.size.y > 0.01f ? 0.04f / mb.size.y : 1f, len / Mathf.Max(mb.size.z, 0.01f)); vis.transform.localScale = sc;
            vis.transform.localPosition = new Vector3(-mb.center.x * sc.x, -mb.max.y * sc.y, -mb.center.z * sc.z); vis.AddComponent<MeshFilter>().sharedMesh = mesh; vis.AddComponent<MeshRenderer>().sharedMaterials = tile.sharedMaterials;
        }
        One(belts[3], true, "порог у камней"); One(belts[0], false, "порог в приёмной");
        return "пороги: 2 (у камней и в приёмной)";
    }

    // секции забора, которые стоят на ленте, сдвигаются вбок от её оси
    static string Fence(PfBelt[] belts)
    {
        var fence = GameObject.Find("Гора: забор старта"); if (!fence) return "забора нет"; var sb = new StringBuilder("забор: ");
        foreach (Transform s in fence.transform)
        {
            var rs = s.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            foreach (var b in belts.Skip(1))
            {
                Transform t = b.transform; float half = b.Length * 0.5f + 0.4f, hw = W(b) * 0.5f + 0.2f; float minAbs = 1e9f, sum = 0f; bool along = false; int cnt = 0;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = bb.center + Vector3.Scale(bb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); Vector3 l = t.InverseTransformPoint(c);
                    if (Mathf.Abs(l.z) <= half) along = true; sum += l.x; cnt++; minAbs = Mathf.Min(minAbs, Mathf.Abs(l.x));
                }
                float cl = sum / cnt; Vector3 lc = t.InverseTransformPoint(bb.center); if (!along || Mathf.Abs(lc.z) > half + bb.extents.magnitude) continue;
                // ближний к оси край секции: центр минус полуразмер поперёк ленты
                float halfLat = 0f; for (int i = 0; i < 8; i++) { Vector3 c = bb.center + Vector3.Scale(bb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); halfLat = Mathf.Max(halfLat, Mathf.Abs(t.InverseTransformPoint(c).x - lc.x)); }
                float near = Mathf.Abs(lc.x) - halfLat * 0.75f; if (near >= hw) continue;      // границы секции — мировой прямоугольник с запасом, берём 3/4
                float shift = hw - near; Vector3 dir = t.right * Mathf.Sign(lc.x == 0f ? 1f : lc.x); dir.y = 0f; dir.Normalize();
                Undo.RecordObject(s, "belt fence"); s.position += dir * shift; var tr = Terrain.activeTerrain;
                sb.Append(s.name + " на " + shift.ToString("F2") + " м от «" + b.name + "»; ");
                bb.center += dir * shift;
            }
        }
        return sb.ToString();
    }
}
