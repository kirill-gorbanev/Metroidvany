// В Play: где альпинист в иерархии и сколько срывов; аргумент carry_args.txt: «tp» — перенести героя (как R: TeleportWith) на 2 м вперёд и
// сравнить положение всех тел альпиниста относительно тела героя до и после
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live; if (!h || !cl) return "нет героя или альпиниста";
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/carry_args.txt").Trim();
string head = $"hooked {cl.Hooked} seated {cl.Seated} срывов {cl.Breaks} (последний {cl.LastBreakForce:F0} Н через {cl.LastBreakAfter:F1} с) | корень альпиниста внутри героя: {cl.transform.IsChildOf(h.transform)}, родитель «{(cl.transform.parent ? cl.transform.parent.name : "-")}»";
if (a != "tp") return head;
var hb = h.body.Rb; var bs = cl.Bodies; var before = new UnityEngine.Vector3[bs.Length];
for (int i = 0; i < bs.Length; i++) before[i] = UnityEngine.Quaternion.Inverse(hb.rotation) * (bs[i].position - hb.position);
UnityEngine.Vector3 to = hb.position + hb.rotation * UnityEngine.Vector3.forward * 2f; var rot = hb.rotation;
cl.TeleportWith(() => h.PlaceAtStart(to, rot));
float worst = 0f; for (int i = 0; i < bs.Length; i++) worst = UnityEngine.Mathf.Max(worst, (UnityEngine.Quaternion.Inverse(hb.rotation) * (bs[i].position - hb.position) - before[i]).magnitude);
return head + $"\nперенос на 2 м: тел {bs.Length}, наибольшее расхождение положения тела альпиниста относительно героя {worst * 1000f:F1} мм";
