if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
Fortress.Platformer.PfCheckpoint cp = null; foreach (var c in UnityEngine.Object.FindObjectsByType<Fortress.Platformer.PfCheckpoint>()) { cp = c; if (c.name.Contains("Флажок")) break; }
if (!cp) return "no flag";
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 30; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var c0 = cp.transform.position + UnityEngine.Vector3.up * 0.3f;
var tag = new[]{"idle","visited","active"};
for (int i = 0; i < 3; i++) {
  if (i == 0) cp.ResetView(); else cp.Show(i == 2);
  go.transform.position = c0 + new UnityEngine.Vector3(1.0f, 0.15f, -1.2f); go.transform.LookAt(c0);
  cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/flag_" + tag[i] + ".png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
}
cp.ResetView(); UnityEngine.Object.DestroyImmediate(go); rt.Release();
return "ok " + cp.name + " " + cp.transform.position + " slot=" + cp.postSlot;
