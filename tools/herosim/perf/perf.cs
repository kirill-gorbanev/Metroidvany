// Замер производительности «Горы 01» (в Play). Аргументы — tools/herosim/perf/perf_args.txt: «тег режим [файл записи]».
//   points — три точки (старт / крутой склон с камнями / вид с высоты), своя камера 1920×1080 с настройками HDRP камеры героя,
//            90 кадров прогрева, 120 кадров замера (медиана);
//   route  — живой повтор записи ввода автора (Arm2Recording) с альпинистом на спине, камера героя как в игре, весь повтор.
// Метрики: CPU/GPU камеры HDRP, время кадра (FrameTimingManager), физика (FixedUpdate.PhysicsFixedUpdate, мс за кадр),
// скрипты (Update/FixedUpdate/LateUpdate поведений), активные тела, касания, батчи/draw calls/SetPass, треугольники,
// тени, память текстур/мешей/RT, GC за кадр. Внутри редактора — с его накладными: сравнивать только между прогонами.
// Итог — строка в tools/herosim/perf/perf.txt.
using UnityEngine;
using UnityEditor;
using Unity.Profiling;
using System.Collections.Generic;

if (!EditorApplication.isPlaying) return "not playing";
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!hero || !hero.body || !hero.body.Rb) return "hero not started";
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Mountain01") return "не Mountain01";
System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
var args = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/perf/perf_args.txt").Trim().Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
string tag = args[0], mode = args.Length > 1 ? args[1] : "points";
int RW = 1920, RH = 1080; string variants = "";
if (mode == "points") { if (args.Length > 3) { RW = int.Parse(args[2]); RH = int.Parse(args[3]); } if (args.Length > 4) variants = args[4]; }
else if (args.Length > 3) variants = args[3];
Application.runInBackground = true;

// ---- счётчики ----
var names = new (ProfilerCategory cat, string name, string key, double scale)[] {
    (ProfilerCategory.Physics, "FixedUpdate.PhysicsFixedUpdate", "phys", 1e-6),
    (ProfilerCategory.Scripts, "FixedBehaviourUpdate", "fixScr", 1e-6),
    (ProfilerCategory.Scripts, "BehaviourUpdate", "updScr", 1e-6),
    (ProfilerCategory.Scripts, "LateBehaviourUpdate", "lateScr", 1e-6),
    (ProfilerCategory.Physics, "Active Dynamic Bodies", "dynB", 1),
    (ProfilerCategory.Physics, "Active Kinematic Bodies", "kinB", 1),
    (ProfilerCategory.Physics, "Narrowphase Touches", "touch", 1),
    (ProfilerCategory.Physics, "Active Constraints", "constr", 1),
    (ProfilerCategory.Physics, "Overlaps", "pairs", 1),
    (ProfilerCategory.Render, "SRP Batcher Draw Calls Count", "dcSrp", 1),
    (ProfilerCategory.Render, "Standard Draw Calls Count", "dcStd", 1),
    (ProfilerCategory.Render, "Standard Instanced Draw Calls Count", "dcInst", 1),
    (ProfilerCategory.Render, "SetPass Calls Count", "setpass", 1),
    (ProfilerCategory.Render, "Triangles Count", "tris", 1e-3),
    (ProfilerCategory.Render, "Shadow Casters Count", "shCast", 1),
    (ProfilerCategory.Memory, "Texture Memory", "texMB", 1.0 / (1024 * 1024)),
    (ProfilerCategory.Memory, "Mesh Memory", "meshMB", 1.0 / (1024 * 1024)),
    (ProfilerCategory.Render, "Render Textures Bytes", "rtMB", 1.0 / (1024 * 1024)),
    (ProfilerCategory.Memory, "GC Allocated In Frame", "gcB", 1),
    (ProfilerCategory.Memory, "GC Allocation In Frame Count", "gcN", 1),
};
var recs = new ProfilerRecorder[names.Length];
for (int i = 0; i < names.Length; i++) recs[i] = ProfilerRecorder.StartNew(names[i].cat, names[i].name, 1);
var samples = new List<double>[names.Length + 8]; for (int i = 0; i < samples.Length; i++) samples[i] = new List<double>();
// +0 HD cpu, +1 HD gpu, +2 frame cpu main, +3 frame cpu render, +4 frame gpu
var hdRec = UnityEngine.Profiling.Recorder.Get("HDRenderPipelineRenderCamera"); hdRec.enabled = true;
var timings = new FrameTiming[1];
int N = names.Length;
EditorApplication.CallbackFunction tick = () => {
    for (int i = 0; i < N; i++) if (recs[i].Valid) samples[i].Add(recs[i].LastValue * names[i].scale);
    if (hdRec.isValid) { samples[N].Add(hdRec.elapsedNanoseconds / 1e6); if (hdRec.gpuSampleBlockCount > 0) samples[N + 1].Add(hdRec.gpuElapsedNanoseconds / 1e6); }
    samples[N + 5].Add(UnityStats.instances); samples[N + 6].Add(UnityStats.drawCalls); samples[N + 7].Add(UnityStats.usedTextureMemorySize / 1048576.0);
    FrameTimingManager.CaptureFrameTimings();
    if (FrameTimingManager.GetLatestTimings(1, timings) > 0) { samples[N + 2].Add(timings[0].cpuMainThreadFrameTime); samples[N + 3].Add(timings[0].cpuRenderThreadFrameTime); samples[N + 4].Add(timings[0].gpuFrameTime); }
};
void Clear() { foreach (var s in samples) s.Clear(); }
double Q(List<double> l, double q) { if (l.Count == 0) return -1; var c = new List<double>(l); c.Sort(); return c[Mathf.Clamp((int)(q * c.Count), 0, c.Count - 1)]; }
string Report(string label) {
    var s = new System.Text.StringBuilder($" | {label}: ");
    s.Append($"HD cpu {Q(samples[N], .5):F2} gpu {Q(samples[N + 1], .5):F2} frame cpu {Q(samples[N + 2], .5):F2} rnd {Q(samples[N + 3], .5):F2} gpu {Q(samples[N + 4], .5):F2} (p95 cpu {Q(samples[N + 2], .95):F2} gpu {Q(samples[N + 4], .95):F2})");
    for (int i = 0; i < N; i++) {
        string f = i < 4 ? "F3" : (names[i].key.EndsWith("MB") || names[i].key == "tris" ? "F0" : "F0");
        s.Append($" {names[i].key} {Q(samples[i], .5).ToString(f)}");
        if (i < 4 || names[i].key.StartsWith("gc")) s.Append($"/{Q(samples[i], .95).ToString(f)}"); // медиана/p95
    }
    s.Append($" drawCalls {Q(samples[N + 6], .5):F0} instances {Q(samples[N + 5], .5):F0} usedTexMB {Q(samples[N + 7], .5):F0} (n {samples[N + 2].Count})");
    return s.ToString();
}
// активные тела сами (на случай, если счётчики физики в редакторе пусты)
string Bodies() {
    int dyn = 0, awake = 0, kin = 0; foreach (var rb in Object.FindObjectsByType<Rigidbody>()) { if (rb.isKinematic) kin++; else { dyn++; if (!rb.IsSleeping()) awake++; } }
    return $" [тел: динамических {dyn}, не спят {awake}, кинематических {kin}]";
}

var undo = new List<System.Action>();
{
    var vs = variants.Split(',', System.StringSplitOptions.RemoveEmptyEntries);
    var camHd = Camera.main ? Camera.main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>() : null;
    var terr = Terrain.activeTerrain;
    foreach (var v in vs) {
        if (v == "grime") { foreach (var cpv in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.CustomPassVolume>()) { var c = cpv; bool was = c.enabled; c.enabled = false; undo.Add(() => c.enabled = was); } }
        else if (v.StartsWith("fs:") && camHd) {   // fs:SSAO+SSR+... — выключить поля FrameSettings у камеры героя
            bool wasCustom = camHd.customRenderingSettings; var wasMask = camHd.renderingPathCustomFrameSettingsOverrideMask; var wasFs = camHd.renderingPathCustomFrameSettings;
            camHd.customRenderingSettings = true;
            foreach (var f in v.Substring(3).Split('+')) { var field = (UnityEngine.Rendering.HighDefinition.FrameSettingsField)System.Enum.Parse(typeof(UnityEngine.Rendering.HighDefinition.FrameSettingsField), f);
                camHd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = true; camHd.renderingPathCustomFrameSettings.SetEnabled(field, false); }
            undo.Add(() => { camHd.customRenderingSettings = wasCustom; camHd.renderingPathCustomFrameSettingsOverrideMask = wasMask; camHd.renderingPathCustomFrameSettings = wasFs; });
        }
        else if (v.StartsWith("pe") && terr) { float was = terr.heightmapPixelError; terr.heightmapPixelError = float.Parse(v.Substring(2)); undo.Add(() => terr.heightmapPixelError = was); }
        else if (v.StartsWith("bm") && terr) { float was = terr.basemapDistance; terr.basemapDistance = float.Parse(v.Substring(2)); undo.Add(() => terr.basemapDistance = was); }
        else if (v == "tshOn" && terr) { var was = terr.shadowCastingMode; terr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; undo.Add(() => terr.shadowCastingMode = was); }
        else if (v == "tshOff" && terr) { var was = terr.shadowCastingMode; terr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; undo.Add(() => terr.shadowCastingMode = was); }
        else if (v.StartsWith("atmo") && v.Length == 9) { var at = Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>(); if (at) {
            var was = new[] { at.lightSky, at.fogAir, at.post, at.snow, at.wind };
            at.lightSky = (Fortress.Rendering.MountainAtmosphere.Level)(v[4] - '0'); at.fogAir = (Fortress.Rendering.MountainAtmosphere.Level)(v[5] - '0'); at.post = (Fortress.Rendering.MountainAtmosphere.Level)(v[6] - '0'); at.snow = (Fortress.Rendering.MountainAtmosphere.Level)(v[7] - '0'); at.wind = (Fortress.Rendering.MountainAtmosphere.Level)(v[8] - '0'); at.Apply();
            undo.Add(() => { at.lightSky = was[0]; at.fogAir = was[1]; at.post = was[2]; at.snow = was[3]; at.wind = was[4]; at.Apply(); }); } }
        else if (v.StartsWith("mip")) { int was = QualitySettings.globalTextureMipmapLimit; QualitySettings.globalTextureMipmapLimit = int.Parse(v.Substring(3)); undo.Add(() => QualitySettings.globalTextureMipmapLimit = was); }
        else if (v.StartsWith("lod")) { float was = QualitySettings.lodBias; QualitySettings.lodBias = float.Parse(v.Substring(3)); undo.Add(() => QualitySettings.lodBias = was); }
        else if (v == "rockShadowLod") { foreach (var g in Object.FindObjectsByType<LODGroup>()) { var lods = g.GetLODs(); for (int li = 1; li < lods.Length; li++) foreach (var r in lods[li].renderers) if (r) { var rr = r; var was = rr.shadowCastingMode; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; undo.Add(() => rr.shadowCastingMode = was); } } }
        else return "неизвестный вариант " + v;
    }
}
var sb = new System.Text.StringBuilder($"{System.DateTime.Now:yyyy-MM-dd HH:mm} {tag} {mode} {RW}x{RH} [{variants}] q={QualitySettings.GetQualityLevel()}");
var atmo = Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>();
if (atmo) sb.Append($" atmo[{(int)atmo.lightSky}{(int)atmo.fogAir}{(int)atmo.post}{(int)atmo.snow}{(int)atmo.wind}{(int)atmo.heightLight}{(int)atmo.heroLight}{(int)atmo.cloudsBelow}{(int)atmo.frost}]");
{ int src = 0, play = 0; foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)) { src++; if (a.isPlaying) play++; } var ac = AudioSettings.GetConfiguration(); sb.Append($" audio src {src} playing {play} voices {ac.numRealVoices}/{ac.numVirtualVoices}"); }
try {
    if (mode == "points") {
        var terrain = Terrain.activeTerrain;
        float H(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        var startFlag = GameObject.Find("Флажок: Старт"); Vector3 s0 = startFlag ? startFlag.transform.position : Vector3.zero;
        var poses = new (string name, Vector3 pos, Vector3 look)[] {
            ("1start", new Vector3(s0.x + 0.8f, H(s0.x + 0.8f, s0.z - 2.6f) + 1.7f, s0.z - 2.6f), new Vector3(s0.x, H(s0.x, s0.z + 6f) + 1.2f, s0.z + 6f)),
            ("2rocks", new Vector3(1.9f, H(1.9f, 12.5f) + 1.5f, 12.5f), new Vector3(0f, H(0f, 19f) + 0.2f, 19f)),
            ("3height", new Vector3(3f, H(3f, 52f) + 3f, 52f), new Vector3(-6f, H(-6f, 4f) - 4f, 4f)),
        };
        var main = Camera.main; if (!main) return "нет Camera.main";
        var go = new GameObject("_perf_cam"); go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>(); cam.fieldOfView = main.fieldOfView; cam.nearClipPlane = main.nearClipPlane; cam.farClipPlane = main.farClipPlane;
        var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        var mainHd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (mainHd) mainHd.CopyTo(hd);
        var rt = new RenderTexture(RW, RH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
        cam.targetTexture = rt; main.enabled = false;
        string dir = "D:/Metroidvany/design/mountain_perf"; System.IO.Directory.CreateDirectory(dir);
        try {
            foreach (var p in poses) {
                go.transform.position = p.pos; go.transform.LookAt(p.look);
                int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 90);
                Clear(); EditorApplication.update += tick;
                int f1 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f1 + 120);
                EditorApplication.update -= tick;
                sb.Append(Report(p.name));
                RenderTexture.active = rt; var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0); tex.Apply(); RenderTexture.active = null;
                System.IO.File.WriteAllBytes($"{dir}/{tag}_{p.name}.jpg", tex.EncodeToJPG(85)); Object.Destroy(tex);
            }
            sb.Append(Bodies());
        } finally { main.enabled = true; cam.targetTexture = null; Object.Destroy(go); rt.Release(); }
    } else if (mode == "route") {
        // живой повтор записи автора с альпинистом на спине: ввод тот же, физика настоящая
        string file = args.Length > 2 ? args[2] : "rec_20261209_214935_Mountain01_Arm2.txt";
        var rec = Fortress.Hero.Arm2.Arm2Recording.Load(System.IO.Path.Combine(Fortress.Hero.Arm2.Arm2Recording.Dir, file));
        var cl = Fortress.Platformer.PfClimber.Live;
        if (cl && cl.Hooked) cl.Unhook(null);
        hero.PlaceAtStart(rec.bodyPos, rec.bodyRot);
        if (rec.hasCam && hero.cam) hero.cam.SetView(rec.camYaw, rec.camPitch, rec.camDist);
        int fw = Time.frameCount; await Wait.Until(() => Time.frameCount >= fw + 30);
        bool hooked = false;
        if (cl) {   // посадить альпиниста на спину как по F: поставить его рядом и зацепить
            var hb = hero.body.Rb; Vector3 side = hb.rotation * Vector3.right;
            cl.PlaceRest(hb.position + side * 0.6f + Vector3.up * 0.2f, hb.rotation);
            int fh = Time.frameCount; await Wait.Until(() => Time.frameCount >= fh + 20);
            hooked = cl.Hook();
            int fs = Time.frameCount; await Wait.Until(() => Time.frameCount >= fs + 120);
        }
        sb.Append($" запись {file} ({rec.Duration:F1} с), альпинист: hook {hooked} seated {(cl ? cl.Seated : false)}");
        Clear(); EditorApplication.update += tick;
        hero.input.StartPlayback(rec.frames);
        float t0 = Time.time;
        while (hero.input.PlayingBack && Time.time - t0 < rec.Duration + 5f) { int fr = Time.frameCount; await Wait.Until(() => Time.frameCount >= fr + 20); }
        EditorApplication.update -= tick;
        sb.Append(Report("route"));
        sb.Append($" | после: тело {hero.body.Rb.position:F2}, альпинист seated {(cl ? cl.Seated : false)} срывов {(cl ? cl.Breaks : 0)}");
        sb.Append(Bodies());
    }
} finally {
    EditorApplication.update -= tick;
    foreach (var r in recs) r.Dispose();
    for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
}
System.IO.File.AppendAllText("D:/Metroidvany/tools/herosim/perf/perf.txt", sb + "\n");
return sb.ToString();
