// В Play: следить за рэгдоллом раз в кадр редактора (EditorApplication.update) N секунд — наибольшие скорость, вращение, растяжение суставов,
// глубина ниже земли. Аргумент: rag_watch_args.txt «секунды [толчок Н·с]». Итог — rag_watch.cs повторно с «result».
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "нет альпиниста";
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/rag_watch_args.txt").Trim().Split(' ');
var key = "rag_watch_result";
if (a[0] == "result") return UnityEditor.SessionState.GetString(key, "нет");
var ci = System.Globalization.CultureInfo.InvariantCulture; float dur = float.Parse(a[0], ci), imp = a.Length > 1 ? float.Parse(a[1], ci) : 0f;
var rbs = cl.GetComponentsInChildren<UnityEngine.Rigidbody>(); var js = cl.GetComponentsInChildren<UnityEngine.CharacterJoint>(); var terrain = UnityEngine.Terrain.activeTerrain;
float t0 = UnityEngine.Time.time, vmax = 0f, wmax = 0f, stretch = 0f, deep = 0f; string vn = "", sn = "", dn = ""; int frames = 0;
UnityEngine.Vector3 com0 = UnityEngine.Vector3.zero; foreach (var r in rbs) com0 += r.worldCenterOfMass * r.mass / 12f;
if (imp > 0f) cl.root.AddForce((cl.transform.right + UnityEngine.Vector3.up).normalized * imp, UnityEngine.ForceMode.Impulse);
UnityEditor.SessionState.SetString(key, "BUSY");
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
  if (!UnityEditor.EditorApplication.isPlaying || !cl) { UnityEditor.EditorApplication.update -= tick; return; }
  frames++;
  foreach (var r in rbs) { float v = r.linearVelocity.magnitude; if (v > vmax) { vmax = v; vn = r.name; } wmax = UnityEngine.Mathf.Max(wmax, r.angularVelocity.magnitude * UnityEngine.Mathf.Rad2Deg);
    foreach (var c in r.GetComponentsInChildren<UnityEngine.Collider>()) { if (c.attachedRigidbody != r) continue; var b = c.bounds; float g = terrain.SampleHeight(b.center) + terrain.transform.position.y - b.min.y; if (g > deep) { deep = g; dn = c.name; } } }
  foreach (var j in js) { var w1 = j.transform.TransformPoint(j.anchor); var w2 = j.connectedBody.transform.TransformPoint(j.connectedAnchor); float d = (w1 - w2).magnitude; if (d > stretch) { stretch = d; sn = j.name; } }
  if (UnityEngine.Time.time - t0 < dur) return;
  UnityEditor.EditorApplication.update -= tick;
  UnityEngine.Vector3 com = UnityEngine.Vector3.zero; bool sleep = true; foreach (var r in rbs) { com += r.worldCenterOfMass * r.mass / 12f; sleep &= r.IsSleeping(); }
  UnityEditor.SessionState.SetString(key, $"толчок {imp} Н·с, {dur} с, кадров {frames}: скорость до {vmax:F2} м/с ({vn}), вращение до {wmax:F0}°/с, растяжение суставов до {stretch * 1000f:F1} мм ({sn}), ниже земли до {deep * 100f:F1} см ({dn}); центр масс ушёл на {(com - com0).magnitude * 100f:F1} см; в конце спят все: {sleep}, скорость сейчас до {MaxV():F3}");
  float MaxV() { float m = 0f; foreach (var r in rbs) m = UnityEngine.Mathf.Max(m, r.linearVelocity.magnitude); return m; }
};
UnityEditor.EditorApplication.update += tick;
return "слежу";
