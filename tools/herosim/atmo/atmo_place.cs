if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (s.name != "Mountain01") return "не Mountain01: " + s.path;
if (s.isDirty) return "сцена не сохранена — не трогаю";
var r = Fortress.EditorTools.MountainAtmosphereSetup.Place();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s);
return r;
