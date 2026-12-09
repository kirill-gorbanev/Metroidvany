if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
// номер случая — в файле рядом (lab_rowE_index.txt), чтобы не править скрипт
int i = int.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../tools/herosim/platform_lab/lab_rowE_index.txt")).Trim());
return Fortress.EditorTools.PlatformLabSim.RowE(i);
