using Unity.Profiling.LowLevel.Unsafe;
var l = new System.Collections.Generic.List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(l);
var sb = new System.Text.StringBuilder();
foreach (var h in l) { var d = ProfilerRecorderHandle.GetDescription(h); var c = d.Category.Name;
  if (d.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) sb.Append($"{c}|{d.Name}|{d.UnitType}\n"); }
return sb.ToString();
