// аргументы: «секунды [толчок Н·с] [hero]»
// В Play: следить за рэгдоллом раз в кадр редактора (EditorApplication.update) N секунд — наибольшие скорость, вращение, растяжение суставов,
// глубина ниже земли (террейна нет — ниже y = 0, пол лаборатории). Аргумент: rag_watch_args.txt «секунды [толчок Н·с]». Итог — rag_watch.cs повторно с «result».
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "нет альпиниста";
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/rag_watch_args.txt").Trim().Split(' ');
var key = "rag_watch_result";
if (a[0] == "result") return UnityEditor.SessionState.GetString(key, "нет");
var ci = System.Globalization.CultureInfo.InvariantCulture; float dur = float.Parse(a[0], ci), imp = a.Length > 1 ? float.Parse(a[1], ci) : 0f;
var rbs = cl.GetComponentsInChildren<UnityEngine.Rigidbody>(); var js = cl.GetComponentsInChildren<UnityEngine.CharacterJoint>(); var terrain = UnityEngine.Terrain.activeTerrain;
float t0 = UnityEngine.Time.time, vmax = 0f, wmax = 0f, stretch = 0f, deep = 0f; string vn = "", sn = "", dn = ""; int frames = 0;
UnityEngine.Vector3 com0 = UnityEngine.Vector3.zero; foreach (var r in rbs) com0 += r.worldCenterOfMass * r.mass / 12f;
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; float hv = 0f; int hooked0 = cl.Breaks;
bool onHero = a.Length > 2 && a[2] == "hero";      // «удар»: толчок не альпинисту, а телу героя вверх; «all» — всем частям альпиниста вверх по массе (рывок бота лаборатории)
if (imp > 0f) { if (onHero) hero.body.Rb.AddForce(UnityEngine.Vector3.up * imp, UnityEngine.ForceMode.Impulse);
  else if (a.Length > 2 && a[2] == "all") { float mt = 0f; foreach (var r in rbs) mt += r.mass; foreach (var r in rbs) r.AddForce(UnityEngine.Vector3.up * imp * r.mass / mt, UnityEngine.ForceMode.Impulse); }
  else cl.root.AddForce((cl.transform.right + UnityEngine.Vector3.up).normalized * imp, UnityEngine.ForceMode.Impulse); }
UnityEditor.SessionState.SetString(key, "BUSY");
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
  if (!UnityEditor.EditorApplication.isPlaying || !cl) { UnityEditor.EditorApplication.update -= tick; return; }
  try {
  frames++; if (hero) hv = UnityEngine.Mathf.Max(hv, hero.body.Rb.linearVelocity.magnitude);
  foreach (var r in rbs) { float v = r.linearVelocity.magnitude; if (v > vmax) { vmax = v; vn = r.name; } wmax = UnityEngine.Mathf.Max(wmax, r.angularVelocity.magnitude * UnityEngine.Mathf.Rad2Deg);
    foreach (var c in r.GetComponentsInChildren<UnityEngine.Collider>()) { if (c.attachedRigidbody != r) continue; var b = c.bounds; float g = (terrain ? terrain.SampleHeight(b.center) + terrain.transform.position.y : 0f) - b.min.y; if (g > deep) { deep = g; dn = c.name; } } }
  foreach (var j in js) { var w1 = j.transform.TransformPoint(j.anchor); var w2 = j.connectedBody.transform.TransformPoint(j.connectedAnchor); float d = (w1 - w2).magnitude; if (d > stretch) { stretch = d; sn = j.name; } }
  if (UnityEngine.Time.time - t0 < dur) return;
  } catch (System.Exception e) { UnityEditor.EditorApplication.update -= tick; UnityEditor.SessionState.SetString(key, "ошибка: " + e.Message); return; }
  UnityEditor.EditorApplication.update -= tick;
  UnityEngine.Vector3 com = UnityEngine.Vector3.zero; bool sleep = true; foreach (var r in rbs) { com += r.worldCenterOfMass * r.mass / 12f; sleep &= r.IsSleeping(); }
  UnityEditor.SessionState.SetString(key, $"толчок {imp} Н·с {(onHero ? "телу героя вверх" : a.Length > 2 && a[2] == "all" ? "всему альпинисту вверх" : "тазу альпиниста")}, {dur} с, кадров {frames}: скорость до {vmax:F2} м/с ({vn}), вращение до {wmax:F0}°/с, растяжение суставов до {stretch * 1000f:F1} мм ({sn}), ниже земли до {deep * 100f:F1} см ({dn}); центр масс ушёл на {(com - com0).magnitude * 100f:F1} см; в конце спят все: {sleep}, скорость сейчас до {MaxV():F3}; срывов за замер {cl.Breaks - hooked0}{(cl.Breaks > hooked0 ? $" ({cl.LastBreakForce:F0} Н)" : "")}; скорость тела героя до {hv:F2} м/с");
  float MaxV() { float m = 0f; foreach (var r in rbs) m = UnityEngine.Mathf.Max(m, r.linearVelocity.magnitude); return m; }
};
UnityEditor.EditorApplication.update += tick;
return "слежу";
