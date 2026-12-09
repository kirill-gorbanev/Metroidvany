if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body) return "no hero";
string dir = "D:/Metroidvany/design/ep10_models"; System.IO.Directory.CreateDirectory(dir);
string tag = "hero";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 35; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.35f,0.4f,0.45f);
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
UnityEngine.Vector3 c = h.body.transform.position + h.body.transform.right * 0.12f + UnityEngine.Vector3.up * 0.05f;
var f = h.body.transform.forward; var r = h.body.transform.right;
var views = new (string, UnityEngine.Vector3)[] { ("front", f * 1.3f + UnityEngine.Vector3.up * 0.35f), ("side", r * 1.3f + UnityEngine.Vector3.up * 0.25f), ("top", UnityEngine.Vector3.up * 1.4f - f * 0.15f) };
foreach (var (n, off) in views) {
  go.transform.position = c + off; go.transform.LookAt(c, n == "top" ? f : UnityEngine.Vector3.up);
  cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex);
}
UnityEngine.Object.Destroy(go); rt.Release();
return "shots ok at " + c;
