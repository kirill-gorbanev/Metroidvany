if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (!sc.path.EndsWith("Mountain01.unity")) return "wrong scene " + sc.path;
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
var cl = UnityEngine.GameObject.Find("Альпинист"); var bc = cl.GetComponent<UnityEngine.BoxCollider>();
return "saved; box c=" + bc.center.ToString("F3") + " s=" + bc.size.ToString("F3");
