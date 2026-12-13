// В Play «Горы 01»: кадры и время кадра атмосферы с трёх точек (старт, крутой склон с камнями, вид с высоты на землю).
// Своя камера 1920×1080 (настройки HDRP — с камеры героя) вместо камеры героя; на каждой точке 90 кадров прогрева,
// потом 120 кадров FrameTimingManager (CPU главного потока, CPU рендера, GPU). Внутри редактора — числа с его накладными,
// сравнивать только между собой. Кадры — design/mountain_atmo/<tag>_<точка>.jpg; tag — из measure_args.txt.
// Итог дописывается строкой в tools/herosim/atmo/measures.txt.
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

if (!EditorApplication.isPlaying) return "not playing";
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!hero || !hero.body || !hero.body.Rb) return "hero not started";
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Mountain01") return "не Mountain01";
// measure_args.txt: «тег [свет туман пост снег ветер]» — уровни 0..3 (Выкл/Низко/Средне/Высоко); без уровней — как в сцене
var args = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/atmo/measure_args.txt").Trim().Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
string tag = args[0];
var atmo = Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>();
string levels = "";
if (atmo && args.Length > 1) {
    var f = typeof(Fortress.Rendering.MountainAtmosphere);
    string[] fields = { "lightSky", "fogAir", "post", "snow", "wind", "heightLight", "heroLight", "cloudsBelow", "frost", "borderMist" };
    for (int i = 1; i < args.Length && i <= fields.Length; i++) { var fi = f.GetField(fields[i - 1]); if (fi != null) fi.SetValue(atmo, (Fortress.Rendering.MountainAtmosphere.Level)int.Parse(args[i])); }
    atmo.Apply();
}
if (atmo) foreach (var fn in new[] { "lightSky", "fogAir", "post", "snow", "wind", "heightLight", "heroLight", "cloudsBelow", "frost", "borderMist" }) { var fi = typeof(Fortress.Rendering.MountainAtmosphere).GetField(fn); levels += fi != null ? ((int)(Fortress.Rendering.MountainAtmosphere.Level)fi.GetValue(atmo)).ToString() : "-"; }
string dir = "D:/Metroidvany/design/mountain_atmo"; System.IO.Directory.CreateDirectory(dir);
Application.runInBackground = true;

var terrain = Terrain.activeTerrain;
float H(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
// вершина — самая высокая точка рельефа (сетка 2 м)
var top = Vector3.zero; { var tp = terrain.transform.position; var sz = terrain.terrainData.size;
    for (float x = tp.x; x < tp.x + sz.x; x += 2f) for (float z = tp.z; z < tp.z + sz.z; z += 2f) { float y = H(x, z); if (y > top.y) top = new Vector3(x, y, z); } }
var startFlag = GameObject.Find("Флажок: Старт"); Vector3 s = startFlag ? startFlag.transform.position : Vector3.zero;
var poses = new (string name, Vector3 pos, Vector3 look)[] {
    ("1start", new Vector3(s.x + 0.8f, H(s.x + 0.8f, s.z - 2.6f) + 1.7f, s.z - 2.6f), new Vector3(s.x, H(s.x, s.z + 6f) + 1.2f, s.z + 6f)),
    ("2rocks", new Vector3(1.9f, H(1.9f, 12.5f) + 1.5f, 12.5f), new Vector3(0f, H(0f, 19f) + 0.2f, 19f)),
    ("3height", new Vector3(3f, H(3f, 52f) + 3f, 52f), new Vector3(-6f, H(-6f, 4f) - 4f, 4f)),
    ("4summit", top + new Vector3(0f, 3f, -4f), new Vector3(s.x, s.y + 1f, s.z)),
};

var main = Camera.main; if (!main) return "нет Camera.main";
var go = new GameObject("_atmo_shotcam"); go.tag = "MainCamera";
var cam = go.AddComponent<Camera>(); cam.fieldOfView = main.fieldOfView; cam.nearClipPlane = main.nearClipPlane; cam.farClipPlane = Mathf.Max(main.farClipPlane, 2000f);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var mainHd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (mainHd) mainHd.CopyTo(hd);
var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
cam.targetTexture = rt;
main.enabled = false;
System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder(); sb.Append($"{System.DateTime.Now:yyyy-MM-dd HH:mm} {tag} [{levels}]");
var lum = new System.Text.StringBuilder(); lum.Append($"{tag} яркость");
var timings = new FrameTiming[1];
var acc = new List<(double cpu, double rnd, double gpu)>();
// камера HDRP целиком (все её проходы): CPU и GPU по профайлер-сэмплеру — точнее времени кадра редактора
var rec = UnityEngine.Profiling.Recorder.Get("HDRenderPipelineRenderCamera"); rec.enabled = true;
var hdr = new List<(double cpu, double gpu)>();
EditorApplication.CallbackFunction tick = () => {
    FrameTimingManager.CaptureFrameTimings();
    if (FrameTimingManager.GetLatestTimings(1, timings) > 0) acc.Add((timings[0].cpuMainThreadFrameTime, timings[0].cpuRenderThreadFrameTime, timings[0].gpuFrameTime));
    if (rec.isValid && rec.gpuSampleBlockCount > 0) hdr.Add((rec.elapsedNanoseconds / 1e6, rec.gpuElapsedNanoseconds / 1e6));
};
try {
    foreach (var p in poses) {
        go.transform.position = p.pos; go.transform.LookAt(p.look);
        Fortress.Rendering.MountainAtmosphere.FrostHeightOverride = p.pos.y;   // иней — как у героя на этой высоте
        int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 90);
        acc.Clear(); hdr.Clear(); EditorApplication.update += tick;
        int f1 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f1 + 120);
        EditorApplication.update -= tick;
        // медиана — устойчивее к рывкам редактора
        double Med(System.Func<(double cpu, double rnd, double gpu), double> sel) { var l = acc.ConvertAll(x => sel(x)); l.Sort(); return l.Count > 0 ? l[l.Count / 2] : -1; }
        double HMed(bool gpu) { var l = hdr.ConvertAll(x => gpu ? x.gpu : x.cpu); l.Sort(); return l.Count > 0 ? l[l.Count / 2] : -1; }
        sb.Append($" | {p.name}: HD cpu {HMed(false):F2} gpu {HMed(true):F2} (n {hdr.Count}) frame cpu {Med(x => x.cpu):F2} rnd {Med(x => x.rnd):F2} gpu {Med(x => x.gpu):F2} (n {acc.Count})");
        cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
        System.IO.File.WriteAllBytes($"{dir}/{tag}_{p.name}.jpg", tex.EncodeToJPG(88));
        // яркость кадра (после тонмаппинга, 0..1): сетка 96×54 лучей — земля (луч попал в коллайдер) и небо отдельно
        var gl = new List<float>(); var sl = new List<float>();
        for (int gy = 0; gy < 54; gy++) for (int gx = 0; gx < 96; gx++) {
            float px = (gx + 0.5f) * 20f, py = (gy + 0.5f) * 20f; var c = tex.GetPixel((int)px, (int)py);
            float y = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            (Physics.Raycast(cam.ScreenPointToRay(new Vector3(px, py, 0f)), 3000f) ? gl : sl).Add(y);
        }
        string St(List<float> l) { if (l.Count == 0) return "—"; l.Sort(); float m = 0f; int dark = 0; foreach (var v in l) { m += v; if (v < 0.2f) dark++; }
            return $"ср {m / l.Count:F2} p10 {l[l.Count / 10]:F2} p50 {l[l.Count / 2]:F2} p90 {l[l.Count * 9 / 10]:F2} тёмного {100f * dark / l.Count:F0}%"; }
        lum.Append($" | {p.name}: земля {St(gl)}; небо {St(sl)}");
        Object.Destroy(tex);
    }
} finally { Fortress.Rendering.MountainAtmosphere.FrostHeightOverride = null;
    EditorApplication.update -= tick;
    main.enabled = true; cam.targetTexture = null; Object.Destroy(go); rt.Release();
}
System.IO.File.AppendAllText("D:/Metroidvany/tools/herosim/atmo/measures.txt", sb + "\n");
System.IO.File.AppendAllText("D:/Metroidvany/tools/herosim/atmo/measures.txt", lum + "\n");
return sb + "\n" + lum;
