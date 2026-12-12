// В Play: кто тратит время и выделяет память — профайлер Unity, 60 кадров, главный поток.
// Для каждого маркера под PlayerLoop: собственное время (self) и выделения GC за кадр (среднее). Топ по времени и по GC.
// Пишет tools/herosim/perf/attrib.txt (дописывает). Аргумент — тег (attrib_args.txt).
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.Profiling;
using System.Collections.Generic;

if (!EditorApplication.isPlaying) return "not playing";
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!hero || !hero.body || !hero.body.Rb) return "hero not started";
System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
string tag = System.IO.File.Exists("D:/Metroidvany/tools/herosim/perf/attrib_args.txt") ? System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/perf/attrib_args.txt").Trim() : "attrib";
Application.runInBackground = true;
bool wasEnabled = ProfilerDriver.enabled;
ProfilerDriver.ClearAllFrames();
ProfilerDriver.profileEditor = false;
ProfilerDriver.enabled = true;
int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 70);
ProfilerDriver.enabled = wasEnabled;
int last = ProfilerDriver.lastFrameIndex, first = Mathf.Max(ProfilerDriver.firstFrameIndex, last - 59);
var self = new Dictionary<string, double>(); var gc = new Dictionary<string, double>(); var total = new Dictionary<string, double>();
int frames = 0;
for (int f = first; f <= last; f++) {
    using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (!v.valid) continue; frames++;
        var kids = new List<int>();
        void Walk(int id, bool inLoop, string path) {
            string n = v.GetItemName(id);
            bool loop = inLoop || n == "PlayerLoop";
            if (loop && id != v.GetRootItemID()) {
                string key = n;
                self[key] = (self.TryGetValue(key, out var a) ? a : 0) + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
                total[key] = (total.TryGetValue(key, out var t) ? t : 0) + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime);
                // GC — собственный: у маркера «GC.Alloc» — в родителя
                if (n == "GC.Alloc") { gc[path] = (gc.TryGetValue(path, out var g) ? g : 0) + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnGcMemory); }
            }
            var ch = new List<int>(); v.GetItemChildren(id, ch);
            foreach (var c in ch) Walk(c, loop, loop ? n : path);
        }
        Walk(v.GetRootItemID(), false, "");
    }
}
var sb = new System.Text.StringBuilder($"{System.DateTime.Now:yyyy-MM-dd HH:mm} {tag}: кадров {frames}\n  self-время, мс/кадр:");
var ls = new List<KeyValuePair<string, double>>(self); ls.Sort((a, b) => b.Value.CompareTo(a.Value));
for (int i = 0; i < Mathf.Min(30, ls.Count); i++) sb.Append($"\n    {ls[i].Value / frames:F3} (всего {total[ls[i].Key] / frames:F3})  {ls[i].Key}");
var lg = new List<KeyValuePair<string, double>>(gc); lg.Sort((a, b) => b.Value.CompareTo(a.Value));
sb.Append("\n  GC, байт/кадр (по маркеру-родителю):");
for (int i = 0; i < Mathf.Min(20, lg.Count); i++) sb.Append($"\n    {lg[i].Value / frames:F0}  {lg[i].Key}");
System.IO.File.AppendAllText("D:/Metroidvany/tools/herosim/perf/attrib.txt", sb + "\n");
return sb.ToString();
