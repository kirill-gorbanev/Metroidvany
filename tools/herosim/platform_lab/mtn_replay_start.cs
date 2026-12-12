// ЖИВОЙ ПОВТОР записи автора 10.12 на челноке «Горы 01» (в Play; сцену не меняет). Груз: lab_live_args.txt = 0 / 1
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
bool load = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../tools/herosim/platform_lab/lab_live_args.txt")).Trim() == "1";
return Fortress.EditorTools.PlatformLabSim.LiveReplay("rec_20261210_001633_Mountain01_Arm2.txt", "1 вагонетка-челнок", new UnityEngine.Vector3(0f, 0.02f, -0.09f), -67.3f, 8.767f, load);
