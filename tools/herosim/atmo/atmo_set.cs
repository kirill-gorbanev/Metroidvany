// Вне Play: выставить уровни слоёв «Атмосферы (слои)» из atmo_set_args.txt («свет туман пост снег ветер», 0..3) и сохранить сцену
if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (s.name != "Mountain01") return "не Mountain01"; if (s.isDirty && !System.IO.File.Exists("D:/Metroidvany/tools/herosim/atmo/allow_dirty")) return "сцена не сохранена — не трогаю";
var a = UnityEngine.Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>(); if (!a) return "нет атмосферы";
var args = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/atmo/atmo_set_args.txt").Trim().Split(' ');
string[] fields = { "lightSky", "fogAir", "post", "snow", "wind", "heightLight", "heroLight", "cloudsBelow", "frost", "borderMist" };
for (int i = 0; i < args.Length && i < fields.Length; i++) { var fi = a.GetType().GetField(fields[i]); if (fi != null) fi.SetValue(a, (Fortress.Rendering.MountainAtmosphere.Level)int.Parse(args[i])); }
Fortress.EditorTools.MountainAtmosphereSetup.Place();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s);
return "ok " + string.Join(" ", args);
