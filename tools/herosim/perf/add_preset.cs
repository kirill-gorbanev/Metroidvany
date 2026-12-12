// Edit Mode: досоздать «Атмосфера (слои)» + пресет устройства и сохранить сцену
if (UnityEditor.EditorApplication.isPlaying) return "в Play нельзя";
var r = Fortress.EditorTools.MountainAtmosphereSetup.Place();
var go = UnityEngine.GameObject.Find(Fortress.EditorTools.MountainAtmosphereSetup.ObjName);
bool ok = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(go.scene);
return r + " | пресет: " + (go.GetComponent<Fortress.Rendering.MountainDevicePreset>() != null) + " | сохранено " + ok;
