// живой замер (игра идёт сама): аргументы — в lab_live_args.txt: «площадка|x|z|курс|груз(0/1)|срывов до замера|альпиниста не переносить(0/1)|перевернуть нормали(0/1)|правило нормали(1/0)»; площадка «-» — пол
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var a = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../tools/herosim/platform_lab/lab_live_args.txt")).Trim().Split('|');
var ci = System.Globalization.CultureInfo.InvariantCulture;
Fortress.EditorTools.PlatformLabSim.LiveBreaks = a.Length > 5 ? int.Parse(a[5]) : 0;
Fortress.EditorTools.PlatformLabSim.LiveHookInPlace = a.Length > 6 && a[6] == "1";
Fortress.EditorTools.PlatformLabSim.LiveFlip = a.Length > 7 && a[7] == "1";
Fortress.Hero.Arm2.Arm2BodyContact.Orient = !(a.Length > 8 && a[8] == "0");
return Fortress.EditorTools.PlatformLabSim.LiveStart(a[0] == "-" ? null : a[0], new UnityEngine.Vector3(float.Parse(a[1], ci), 0.02f, float.Parse(a[2], ci)), float.Parse(a[3], ci), a[4] == "1");
