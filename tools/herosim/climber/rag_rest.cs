// ШАГ 2, в Play: рэгдолл лежит на уступе. Аргумент в rag_args.txt: «start» — запомнить позу; «check» — сдвиг каждой части от запомненной,
// скорости, глубина ниже земли; «push X» — толчок таза импульсом X Н·с вбок-вверх
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "нет альпиниста";
var arg = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/rag_args.txt").Trim().Split(' ');
var rbs = cl.GetComponentsInChildren<UnityEngine.Rigidbody>();
var store = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "rag_rest.txt");
var terrain = UnityEngine.Terrain.activeTerrain; var sb = new System.Text.StringBuilder();
if (arg[0] == "start")
{
    var w = new System.Text.StringBuilder(); foreach (var r in rbs) w.Append($"{r.position.x:R} {r.position.y:R} {r.position.z:R}\n");
    System.IO.File.WriteAllText(store, w.ToString());
    return $"запомнил {rbs.Length} тел, пар без столкновений внутри {cl.SelfIgnored}, время {UnityEngine.Time.time:F1}";
}
if (arg[0] == "push") { var p = rbs[0]; foreach (var r in rbs) if (r == cl.root) p = r; p.AddForce((cl.transform.right + UnityEngine.Vector3.up) * float.Parse(arg[1], System.Globalization.CultureInfo.InvariantCulture), UnityEngine.ForceMode.Impulse); return "толчок " + arg[1]; }
var lines = System.IO.File.ReadAllLines(store); float worst = 0f, vmax = 0f, wmax = 0f, deep = -1f; string wn = "", dn = "";
for (int i = 0; i < rbs.Length; i++)
{
    var q = lines[i].Split(' '); var p0 = new UnityEngine.Vector3(float.Parse(q[0]), float.Parse(q[1]), float.Parse(q[2]));
    float d = (rbs[i].position - p0).magnitude; if (d > worst) { worst = d; wn = rbs[i].name; }
    vmax = UnityEngine.Mathf.Max(vmax, rbs[i].linearVelocity.magnitude); wmax = UnityEngine.Mathf.Max(wmax, rbs[i].angularVelocity.magnitude * UnityEngine.Mathf.Rad2Deg);
    foreach (var c in rbs[i].GetComponentsInChildren<UnityEngine.Collider>())
    {
        if (c.attachedRigidbody != rbs[i]) continue; var b = c.bounds; float g = terrain.SampleHeight(b.center) + terrain.transform.position.y;
        float under = g - b.min.y; if (under > deep) { deep = under; dn = c.name; }
    }
    if (arg.Length > 1) sb.Append($"  {rbs[i].name}: сдвиг {d * 100f:F1} см {(rbs[i].position - p0) * 100f:F1}, v {rbs[i].linearVelocity.magnitude:F3}, спит {rbs[i].IsSleeping()}\n");
}
return $"t {UnityEngine.Time.time:F1}: наибольший сдвиг {worst * 100f:F1} см ({wn}); скорость до {vmax:F3} м/с, вращение до {wmax:F0}°/с; низ части ниже земли (по рамке, у земли под центром) до {deep * 100f:F1} см ({dn})\n" + sb;
