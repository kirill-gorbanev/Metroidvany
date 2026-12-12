// ШАГ 1–2: открыть «Гору 01», заменить альпиниста моделью «Traveler» (MountainBuilder.PlaceClimber), сохранить сцену
if (UnityEditor.EditorApplication.isPlaying) return "PLAYING — ничего не делаю";
var act = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (act.isDirty) return "открытая сцена " + act.path + " не сохранена — не трогаю";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Mountain01.unity");
var sb = new System.Text.StringBuilder();
var old = UnityEngine.GameObject.Find("Альпинист");
if (old) { var bc = old.GetComponent<UnityEngine.BoxCollider>(); var rb = old.GetComponent<UnityEngine.Rigidbody>(); sb.Append($"было: {old.transform.position:F2} коробка {(bc ? bc.size.ToString("F3") : "-")} центр {(bc ? bc.center.ToString("F3") : "-")} масса {(rb ? rb.mass : 0)} детей {old.transform.childCount}\n"); }
sb.Append(Fortress.EditorTools.MountainBuilder.PlaceClimber() + "\n");
var cl = UnityEngine.GameObject.Find("Альпинист"); var pc = cl.GetComponent<Fortress.Platformer.PfClimber>();
sb.Append($"стало: {cl.transform.position:F2} backSlot {pc.backSlot:F3} longAlongX {pc.longAlongX}\n");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
return sb.ToString();
