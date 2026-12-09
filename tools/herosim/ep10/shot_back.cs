if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live;
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 40; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var c = h.body.transform.position + UnityEngine.Vector3.up * 0.2f; var r = h.body.transform.right; var f = h.body.transform.forward;
var views = new (string, UnityEngine.Vector3)[] { ("side", r * 1.6f + UnityEngine.Vector3.up * 0.3f), ("back", -f * 1.6f + UnityEngine.Vector3.up * 0.6f), ("top", UnityEngine.Vector3.up * 1.8f - f*0.2f) };
foreach (var (n, off) in views) {
  go.transform.position = c + off; go.transform.LookAt(c);
  cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/climber_carried_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex);
}
UnityEngine.Object.Destroy(go); rt.Release();
return "ok";
