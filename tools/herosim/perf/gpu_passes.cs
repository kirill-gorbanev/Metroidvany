// В Play «Горы 01»: GPU и CPU по проходам HDRP (все маркеры категории Render с SampleGPU), своя камера W×H на точке.
// Аргументы gpu_args.txt: «тег W H точка» (точка: 1start / 2rocks / 3height). 60 кадров прогрева, 90 кадров замера, медианы.
// Вложенные маркеры считаются и в родителе — сумма столбца не равна кадру. Пишет в tools/herosim/perf/gpu_passes.txt.
using UnityEngine;
using UnityEditor;
using Unity.Profiling.LowLevel.Unsafe;
using System.Collections.Generic;
using System.Linq;

if (!EditorApplication.isPlaying) return "not playing";
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!hero || !hero.body || !hero.body.Rb) return "hero not started";
System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/perf/gpu_args.txt").Trim().Split(' ');
string tag = a[0]; int W = int.Parse(a[1]), Hh = int.Parse(a[2]); string point = a.Length > 3 ? a[3] : "2rocks";
Application.runInBackground = true;
var terrain = Terrain.activeTerrain;
float H(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
var startFlag = GameObject.Find("Флажок: Старт"); Vector3 s0 = startFlag ? startFlag.transform.position : Vector3.zero;
var poses = new Dictionary<string, (Vector3 pos, Vector3 look)> {
    ["1start"] = (new Vector3(s0.x + 0.8f, H(s0.x + 0.8f, s0.z - 2.6f) + 1.7f, s0.z - 2.6f), new Vector3(s0.x, H(s0.x, s0.z + 6f) + 1.2f, s0.z + 6f)),
    ["2rocks"] = (new Vector3(1.9f, H(1.9f, 12.5f) + 1.5f, 12.5f), new Vector3(0f, H(0f, 19f) + 0.2f, 19f)),
    ["3height"] = (new Vector3(3f, H(3f, 52f) + 3f, 52f), new Vector3(-6f, H(-6f, 4f) - 4f, 4f)),
};
var handles = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(handles);
var gpuNames = new List<string>();
foreach (var h in handles) { var d = ProfilerRecorderHandle.GetDescription(h); if (d.Category.Name == "Render" && (d.Flags & Unity.Profiling.LowLevel.MarkerFlags.SampleGPU) != 0 && !d.Name.StartsWith("Inl_")) gpuNames.Add(d.Name); }
var recs = gpuNames.Select(n => UnityEngine.Profiling.Recorder.Get(n)).ToArray(); foreach (var r in recs) r.enabled = true;
var hdRec = UnityEngine.Profiling.Recorder.Get("HDRenderPipelineRenderCamera"); hdRec.enabled = true;
var gpu = new List<double>[recs.Length]; for (int i = 0; i < gpu.Length; i++) gpu[i] = new List<double>();
var total = new List<double>();
var main = Camera.main; if (!main) return "нет Camera.main";
var go = new GameObject("_perf_cam"); go.tag = "MainCamera";
var cam = go.AddComponent<Camera>(); cam.fieldOfView = main.fieldOfView; cam.nearClipPlane = main.nearClipPlane; cam.farClipPlane = main.farClipPlane;
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var mainHd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (mainHd) mainHd.CopyTo(hd);
cam.allowDynamicResolution = main.allowDynamicResolution;
var rt = new RenderTexture(W, Hh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
cam.targetTexture = rt; main.enabled = false;
EditorApplication.CallbackFunction tick = () => {
    for (int i = 0; i < recs.Length; i++) if (recs[i].gpuSampleBlockCount > 0) gpu[i].Add(recs[i].gpuElapsedNanoseconds / 1e6);
    if (hdRec.gpuSampleBlockCount > 0) total.Add(hdRec.gpuElapsedNanoseconds / 1e6);
};
double Med(List<double> l) { if (l.Count == 0) return 0; var c = new List<double>(l); c.Sort(); return c[c.Count / 2]; }
var sb = new System.Text.StringBuilder();
try {
    var p = poses[point]; go.transform.position = p.pos; go.transform.LookAt(p.look);
    int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 60);
    EditorApplication.update += tick;
    int f1 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f1 + 90);
    EditorApplication.update -= tick;
    sb.Append($"{System.DateTime.Now:yyyy-MM-dd HH:mm} {tag} {W}x{Hh} {point}: GPU камеры {Med(total):F2} мс; проходы (мс GPU, медиана):");
    var rows = Enumerable.Range(0, recs.Length).Select(i => (n: gpuNames[i], m: Med(gpu[i]))).Where(r => r.m >= 0.02).OrderByDescending(r => r.m).Take(40);
    foreach (var r in rows) sb.Append($"\n   {r.m:F3}  {r.n}");
} finally {
    EditorApplication.update -= tick;
    main.enabled = true; cam.targetTexture = null; Object.Destroy(go); rt.Release();
    foreach (var r in recs) r.enabled = false;
}
System.IO.File.AppendAllText("D:/Metroidvany/tools/herosim/perf/gpu_passes.txt", sb + "\n");
return sb.ToString();
