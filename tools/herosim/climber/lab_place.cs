// ШАГ 3: открыть лабораторию площадок, заменить альпиниста (рейнджер-коробка → «Traveler» с рэгдоллом, PlatformLabBuilder.Climber), сохранить
if (UnityEditor.EditorApplication.isPlaying) return "PLAYING — ничего не делаю";
var act = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (act.isDirty) return "открытая сцена " + act.path + " не сохранена — не трогаю";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/PlatformLab.unity");
var old = UnityEngine.GameObject.Find("Альпинист"); string was = "-";
if (old) { var bc = old.GetComponent<UnityEngine.BoxCollider>(); was = $"{old.transform.position:F2} коробка {(bc ? bc.size.ToString("F2") : "-")}"; UnityEngine.Object.DestroyImmediate(old); }
var r = Fortress.EditorTools.PlatformLabBuilder.Climber(new UnityEngine.Vector3(0.75f, 0f, 0.1f), 0f);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
return "было: " + was + "\nстало: " + r;
