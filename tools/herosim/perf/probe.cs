using Unity.Profiling.LowLevel.Unsafe;
var l = new System.Collections.Generic.List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(l);
var sb = new System.Text.StringBuilder(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "\n");
foreach (var h in l) { var d = ProfilerRecorderHandle.GetDescription(h); var c = d.Category.Name;
  if (d.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds || (c=="Physics" && !d.Name.StartsWith("Inl"))) sb.Append($"{c}|{d.Name}|{d.UnitType}|{d.Flags}\n"); }
return sb.ToString();
