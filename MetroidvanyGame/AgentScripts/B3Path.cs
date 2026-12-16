using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Fortress.Platformer;
// Вне Play, пишет сцену и рельеф (копии сделаны снаружи). Конвейер одной линией: из двери прямо → дуга → прямо к камням.
public static class B3Path
{
    const float Width = 1.0f, R = 1.6f, Step = 0.2f, Bed = 0.04f, Skirt = 0.9f, SideM = 0.12f, SlatDepth = 0.28f, Pitch = 0.2f;
    static readonly Vector3 RockEnd = new Vector3(-0.3800416f, 0f, 11.0581551f);     // край поля камней по ходу (из замера старта)

    public static string Apply()
    {
        if (Application.isPlaying) return "в Play — не пишу"; var sc = EditorSceneManager.GetActiveScene(); if (sc.path != "Assets/Scenes/Mountain01.unity") return "другая сцена";
        var tr = Terrain.activeTerrain; var td = tr.terrainData; Vector3 org = tr.transform.position; float G(Vector3 p) => tr.SampleHeight(p) + org.y;
        var shop = Object.FindAnyObjectByType<PfBodyShop>().transform; var sb = new StringBuilder();
        // старое
        foreach (var old in Object.FindObjectsByType<PfBelt>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
        foreach (var n in new[] { "Гора: пороги ленты", "Гора: конвейер" }) { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }

        // ---- линия в плане
        Vector3 p0 = shop.TransformPoint(new Vector3(0.9f, 0.06f, 0.6f)), pt = shop.TransformPoint(new Vector3(0.9f, 0.06f, 2.2f)), pr = shop.TransformPoint(new Vector3(0.9f, 0f, 3.3f));
        Vector2 u = new Vector2(pr.x - p0.x, pr.z - p0.z).normalized, A = new Vector2(pr.x, pr.z), B = new Vector2(RockEnd.x, RockEnd.z);
        float sense = Mathf.Sign(u.x * (B.y - A.y) - u.y * (B.x - A.x)); Vector2 nrm = new Vector2(-u.y, u.x) * sense, C = A + nrm * R;
        Vector2 w = B - C; float L = w.magnitude, phi = Mathf.Acos(Mathf.Clamp(R / L, -1f, 1f)), wa = Mathf.Atan2(w.y, w.x), a0 = Mathf.Atan2(A.y - C.y, A.x - C.x);
        float best = 1e9f, a1 = a0; Vector2 T = A;
        foreach (float sgn in new[] { 1f, -1f })
        {
            float ta = wa + sgn * phi; Vector2 cand = C + new Vector2(Mathf.Cos(ta), Mathf.Sin(ta)) * R; Vector2 tdir = new Vector2(-Mathf.Sin(ta), Mathf.Cos(ta)) * sense;
            if (Vector2.Dot(tdir, B - cand) <= 0f) continue; float sweep = Mathf.Repeat((ta - a0) * sense, Mathf.PI * 2f); if (sweep < best) { best = sweep; a1 = ta; T = cand; }
        }
        if (best > Mathf.PI) return "дуга не строится: поворот " + (best * Mathf.Rad2Deg).ToString("F0") + "°";
        var plan = new List<Vector2>(); void Line(Vector2 a, Vector2 b) { float len = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.RoundToInt(len / Step)); for (int i = (plan.Count == 0 ? 0 : 1); i <= n; i++) plan.Add(Vector2.Lerp(a, b, (float)i / n)); }
        Line(new Vector2(p0.x, p0.z), A);
        int na = Mathf.Max(2, Mathf.CeilToInt(best * R / Step)); for (int i = 1; i <= na; i++) { float a = a0 + sense * best * i / na; plan.Add(C + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R); }
        Line(T, B);
        // ---- высоты: в доме — пол, от порога — сглаженный рельеф (окно 1,6 м), концы закреплены
        int nP = plan.Count; var cum = new float[nP]; for (int i = 1; i < nP; i++) cum[i] = cum[i - 1] + Vector2.Distance(plan[i - 1], plan[i]);
        float sThr = Vector3.Distance(p0, pt), sRamp = Vector3.Distance(p0, pr); var raw = new float[nP]; for (int i = 0; i < nP; i++) raw[i] = G(new Vector3(plan[i].x, 0, plan[i].y)) + 0.05f;
        var ys = new float[nP];
        for (int i = 0; i < nP; i++)
        {
            float sum = 0f, wsum = 0f; for (int k = 0; k < nP; k++) { float d = Mathf.Abs(cum[k] - cum[i]); if (d > 0.8f || cum[k] < sRamp) continue; float ww = 1f - d / 0.8f; sum += raw[k] * ww; wsum += ww; }
            float ground = wsum > 0f ? sum / wsum : raw[i];
            ys[i] = cum[i] <= sThr ? p0.y : cum[i] < sRamp ? Mathf.Lerp(p0.y, ground, Mathf.SmoothStep(0f, 1f, (cum[i] - sThr) / (sRamp - sThr))) : ground;
        }
        ys[nP - 1] = raw[nP - 1];
        var path = new Vector3[nP]; for (int i = 0; i < nP; i++) path[i] = new Vector3(plan[i].x, ys[i], plan[i].y);
        float total = cum[nP - 1]; sb.AppendLine("линия: " + total.ToString("F1") + " м, поворот дуги " + (best * Mathf.Rad2Deg).ToString("F0") + "°, радиус " + R.ToString("F1") + " м, подъём от " + ys.Min().ToString("F2") + " до " + ys[nP - 1].ToString("F2") + " м");

        // ---- земля: ложе по линии (вне дома), плавный край
        sb.AppendLine(Sculpt(tr, path, cum, sThr + 0.25f));

        // ---- участки физики: куски линии, у каждого своё направление
        var root = new GameObject("Гора: конвейер"); Undo.RegisterCreatedObjectUndo(root, "conveyor"); int segs = 0; float maxDev = 0f;
        for (int i = 0; i < nP - 1;)
        {
            int j = i + 1; Vector3 d0 = (path[j] - path[i]).normalized;
            while (j < nP - 1 && cum[j + 1] - cum[i] <= 1.4f && Vector3.Angle(d0, path[j + 1] - path[j]) < 7f) j++;
            var b = PfBelt.Create(path[i], path[j], Width, null, "участок " + (++segs).ToString("00"), false, false, 0f); b.transform.SetParent(root.transform, true);
            for (int k = i; k <= j; k++) maxDev = Mathf.Max(maxDev, Mathf.Abs(Vector3.Dot(path[k] - b.transform.position, b.transform.up)));
            i = j;
        }
        sb.AppendLine("участков физики: " + segs + ", наибольшее отклонение линии от их плоскостей " + (maxDev * 100f).ToString("F1") + " см");

        // ---- цепь звеньев
        var tile = shop.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("пол")); var mesh = tile.GetComponent<MeshFilter>().sharedMesh; var mb = mesh.bounds;
        var chainGo = new GameObject("звенья"); chainGo.transform.SetParent(root.transform, false); var chain = chainGo.AddComponent<PfBeltChain>(); chain.path = path; chain.pitch = Pitch;
        int count = Mathf.CeilToInt((total + Mathf.PI * chain.roll) / Pitch) + 2; chain.slats = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            var s = new GameObject("звено " + (i + 1)).transform; s.SetParent(chainGo.transform, false); s.localScale = new Vector3(Width / mb.size.x, 1f, SlatDepth / mb.size.z);
            s.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = s.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterials = tile.sharedMaterials; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; chain.slats[i] = s;
        }
        chain.Rebuild(); sb.AppendLine("звеньев: " + count);

        // ---- пороги на двух концах
        void Sill(Vector3 at, Vector3 fwd, string name)
        {
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, side).normalized; float w2 = Width + 0.16f, len = 0.36f;
            var go = new GameObject(name); go.transform.SetParent(root.transform, false); go.transform.SetPositionAndRotation(at + fwd * (len * 0.5f - 0.03f) + up * 0.02f, Quaternion.LookRotation(fwd, up));
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, -0.04f, 0f); box.size = new Vector3(w2, 0.08f, len);
            var vis = new GameObject("плита"); vis.transform.SetParent(go.transform, false); vis.transform.localScale = new Vector3(w2 / mb.size.x, 1f, len / mb.size.z); vis.AddComponent<MeshFilter>().sharedMesh = mesh; vis.AddComponent<MeshRenderer>().sharedMaterials = tile.sharedMaterials;
        }
        Sill(path[nP - 1], (path[nP - 1] - path[nP - 2]).normalized, "порог у камней"); Sill(path[0], (path[0] - path[1]).normalized, "порог в приёмной");

        // ---- забор: секции, которые стоят на линии, — вбок от неё
        var fence = GameObject.Find("Гора: забор старта"); sb.Append("забор: ");
        if (fence) foreach (Transform s in fence.transform)
        {
            var rs = s.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            Near(path, cum, bb.center, out float sAt, out Vector3 q, out Vector3 f); if (sAt < sThr + 0.2f) continue;
            Vector3 lat = bb.center - q; lat.y = 0f; float dist = lat.magnitude; float half = Mathf.Min(bb.extents.x, bb.extents.z) * 0.9f + 0.1f, need = Width * 0.5f + 0.22f + half;
            if (dist >= need) continue; Vector3 dir = dist > 0.05f ? lat / dist : Vector3.Cross(Vector3.up, f).normalized;
            Undo.RecordObject(s, "conveyor"); s.position += dir * (need - dist); Vector3 np = s.position; sb.Append(s.name + " на " + (need - dist).ToString("F2") + " м; ");
        }
        sb.AppendLine();

        // ---- старт и флажок «Старт»: робот на ленте, флажок сбоку
        var st = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include).First(c => c.title == "Старт"); var hero = GameObject.Find("HeroArm2").transform;
        Near(path, cum, st.spawn, out float s0, out Vector3 sp, out Vector3 sf); Vector3 sideDir = Vector3.Cross(Vector3.up, sf).normalized; float yaw = Quaternion.LookRotation(new Vector3(sf.x, 0, sf.z)).eulerAngles.y;
        Undo.RecordObject(st, "conveyor"); st.spawn = sp + Vector3.up * 0.01f; st.yaw = yaw; EditorUtility.SetDirty(st);
        Vector3 fp = sp - sideDir * 1.45f; fp.y = G(fp); Undo.RecordObject(st.transform, "conveyor"); st.transform.position = fp;
        Undo.RecordObject(hero, "conveyor"); hero.SetPositionAndRotation(sp + Vector3.up * 0.03f, Quaternion.Euler(0f, yaw, 0f));
        sb.AppendLine("старт на ленте " + sp.ToString("F2") + " (в " + s0.ToString("F1") + " м от конца в приёмной, до конца у камней " + (total - s0).ToString("F1") + " м), флажок сбоку " + fp.ToString("F2"));

        PfBelt.All.Clear(); EditorSceneManager.MarkSceneDirty(sc); bool saved = EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        sb.AppendLine("сцена сохранена: " + saved); return sb.ToString();
    }

    static void Near(Vector3[] path, float[] cum, Vector3 p, out float s, out Vector3 q, out Vector3 fwd)
    {
        float best = 1e9f; s = 0f; q = path[0]; fwd = (path[1] - path[0]).normalized;
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 a = new Vector2(path[i - 1].x, path[i - 1].z), b = new Vector2(path[i].x, path[i].z), c = new Vector2(p.x, p.z); Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
            float d = Vector2.Distance(c, a + ab * t); if (d < best) { best = d; s = Mathf.Lerp(cum[i - 1], cum[i], t); q = Vector3.Lerp(path[i - 1], path[i], t); fwd = (path[i] - path[i - 1]).normalized; }
        }
    }

    static string Sculpt(Terrain tr, Vector3[] path, float[] cum, float sFrom)
    {
        var td = tr.terrainData; Vector3 org = tr.transform.position; int res = td.heightmapResolution; float sx = td.size.x / (res - 1), sz = td.size.z / (res - 1); float hw = Width * 0.5f + SideM, reach = hw + Skirt;
        float x0 = path.Min(p => p.x) - reach, x1 = path.Max(p => p.x) + reach, z0 = path.Min(p => p.z) - reach, z1 = path.Max(p => p.z) + reach;
        int i0 = Mathf.Clamp(Mathf.FloorToInt((x0 - org.x) / sx), 0, res - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((x1 - org.x) / sx), 0, res - 1), j0 = Mathf.Clamp(Mathf.FloorToInt((z0 - org.z) / sz), 0, res - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((z1 - org.z) / sz), 0, res - 1);
        var hs = td.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); float up = 0f, down = 0f; int changed = 0; float total = cum[cum.Length - 1];
        for (int j = 0; j <= j1 - j0; j++) for (int i = 0; i <= i1 - i0; i++)
        {
            Vector3 w = new Vector3(org.x + (i0 + i) * sx, 0f, org.z + (j0 + j) * sz); Near(path, cum, w, out float s, out Vector3 q, out Vector3 f);
            float d = new Vector2(w.x - q.x, w.z - q.z).magnitude; if (d > reach) continue;
            float wt = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - hw) / Skirt));                       // 1 под лентой, 0 на расстоянии Skirt от её края
            wt *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - sFrom) / 0.5f));                                // в доме и на пороге земля не трогается
            if (wt <= 0.001f) continue;
            float h = hs[j, i] * td.size.y + org.y, nh = Mathf.Lerp(h, q.y - Bed, wt); if (Mathf.Abs(nh - h) < 0.003f) continue;
            if (nh > h) up = Mathf.Max(up, nh - h); else down = Mathf.Max(down, h - nh); hs[j, i] = (nh - org.y) / td.size.y; changed++;
        }
        Undo.RegisterCompleteObjectUndo(td, "conveyor ground"); td.SetHeights(i0, j0, hs); EditorUtility.SetDirty(td);
        // проверка на ступени: наибольший перепад соседних отсчётов в изменённой области
        var h2 = td.GetHeights(i0, j0, i1 - i0 + 1, j1 - j0 + 1); float step = 0f; for (int j = 0; j < j1 - j0; j++) for (int i = 0; i < i1 - i0; i++) step = Mathf.Max(step, Mathf.Abs(h2[j, i + 1] - h2[j, i]) * td.size.y, Mathf.Abs(h2[j + 1, i] - h2[j, i]) * td.size.y);
        return "земля: изменено " + (changed * sx * sz).ToString("F1") + " м², подсыпано до " + up.ToString("F2") + " м, срезано до " + down.ToString("F2") + " м; наибольший перепад соседних отсчётов (6 см) " + step.ToString("F2") + " м";
    }
}
