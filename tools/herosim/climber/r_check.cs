// В Play, альпинист на спине: возврат к отметке как по R (PfRun.ReturnToCheckpoint) — где оказались все тела альпиниста относительно героя;
// arg r_args.txt: «go» — вернуть и замерить сразу; «after» — замер через время (сидит ли, не отстал ли)
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live; if (!h || !cl) return "нет";
var a = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/r_args.txt").Trim();
var hb = h.body.Rb; var bs = cl.Bodies;
System.Func<float> Far = () => { float m = 0f; foreach (var b in bs) m = UnityEngine.Mathf.Max(m, (b.position - hb.position).magnitude); return m; };
if (a == "after") return $"после: seated {cl.Seated}, срывов {cl.Breaks}, самая дальняя часть альпиниста от тела героя {Far():F2} м, герой {hb.position:F2}";
var p0 = hb.position; float far0 = Far();
Fortress.Platformer.PfRun.ReturnToCheckpoint();
return $"R: герой {p0:F2} → {hb.position:F2} ({(hb.position - p0).magnitude:F1} м); самая дальняя часть альпиниста от тела героя до {far0:F2} м, после {Far():F2} м; seated {cl.Seated}";
