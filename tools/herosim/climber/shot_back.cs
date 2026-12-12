// В Play: кадры героя с альпинистом на спине — design/ep10_models/<tag>_{front,side,back}.png; tag — из shot_tag.txt
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
string tag = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/shot_tag.txt").Trim();
var h = Fortress.Hero.Arm2.Arm2Hero.Live;
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 40; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var c = h.body.transform.position + UnityEngine.Vector3.up * 0.25f; var r = h.body.transform.right; var f = h.body.transform.forward;
var views = new (string, UnityEngine.Vector3)[] { ("front", f * 1.7f + r * 0.3f + UnityEngine.Vector3.up * 0.45f), ("side", r * 1.7f + UnityEngine.Vector3.up * 0.35f), ("back", -f * 1.7f + UnityEngine.Vector3.up * 0.6f) };
foreach (var (n, off) in views) {
  go.transform.position = c + off; go.transform.LookAt(c);
  cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex);
}
UnityEngine.Object.Destroy(go); rt.Release();
return "ok";
