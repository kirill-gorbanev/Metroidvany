// В Play, альпинист на спине: удар телу героя вверх (импульс из break_args.txt, Н·с) и запись по кадрам: центр масс альпиниста,
// его скорость, родитель корня, тело героя, срывы. Итог — повторный вызов с «result».
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var cl = Fortress.Platformer.PfClimber.Live; var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!cl || !hero) return "нет";
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/break_args.txt").Trim(); var key = "break_trace";
if (a == "result") return UnityEditor.SessionState.GetString(key, "нет");
float imp = float.Parse(a, System.Globalization.CultureInfo.InvariantCulture); var sb = new System.Text.StringBuilder(); int fr = 0; float t0 = UnityEngine.Time.time;
var rbs = cl.Bodies; int b0 = cl.Breaks;
UnityEngine.Vector3 Com() { var c = UnityEngine.Vector3.zero; float m = 0f; foreach (var r in rbs) { c += r.worldCenterOfMass * r.mass; m += r.mass; } return c / m; }
UnityEngine.Vector3 Vel() { var c = UnityEngine.Vector3.zero; float m = 0f; foreach (var r in rbs) { c += r.linearVelocity * r.mass; m += r.mass; } return c / m; }
hero.body.Rb.AddForce(UnityEngine.Vector3.up * imp, UnityEngine.ForceMode.Impulse);
UnityEditor.SessionState.SetString(key, "BUSY");
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
  if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= tick; return; }
  try {
    float t = UnityEngine.Time.time - t0; fr++;
    if (fr % 3 == 1 || cl.Breaks != b0) sb.Append($"{t:F3} альп {Com():F2} v {Vel():F2} | таз v {cl.root.linearVelocity:F1} кинем {cl.root.isKinematic} | родитель {(cl.transform.parent ? cl.transform.parent.name : "-")} | герой {hero.body.Rb.position:F2} v {hero.body.Rb.linearVelocity:F2} | срывов {cl.Breaks - b0} hooked {cl.Hooked}\n");
    b0 = cl.Breaks;
    if (t < 0.8f) return;
  } catch (System.Exception e) { sb.Append("ошибка " + e.Message); }
  UnityEditor.EditorApplication.update -= tick; UnityEditor.SessionState.SetString(key, sb.ToString());
};
UnityEditor.EditorApplication.update += tick;
return "пишу";
