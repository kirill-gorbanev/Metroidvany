var cl = UnityEngine.GameObject.Find("Альпинист"); if (!cl) return "no climber";
string dir = "D:/Metroidvany/design/ep10_models"; string tag = "climber_edit";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 35; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var c = cl.transform.position + UnityEngine.Vector3.up * 0.15f; var rg = cl.transform.right; var f = cl.transform.forward;
var views = new (string, UnityEngine.Vector3)[] { ("a", UnityEngine.Vector3.up * 1.2f + f * 0.5f), ("b", rg * 1.3f + UnityEngine.Vector3.up * 0.6f), ("c", -rg * 1.3f + UnityEngine.Vector3.up * 0.6f), ("d", f * 1.4f + UnityEngine.Vector3.up * 0.5f) };
foreach (var (n, off) in views) {
  go.transform.position = c + off; go.transform.LookAt(c);
  cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
}
UnityEngine.Object.DestroyImmediate(go); rt.Release();
return "ok " + c;
