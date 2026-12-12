// кадры альпиниста на уступе (в редакторе или в Play): design/ep10_models/<tag>_{a,b,c}.png; tag — из shot_tag.txt
string tag = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/climber/shot_tag.txt").Trim();
var cl = UnityEngine.GameObject.Find("Альпинист"); if (!cl) return "no climber";
var pc = cl.GetComponent<Fortress.Platformer.PfClimber>();
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 35; cam.nearClipPlane = 0.02f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
UnityEngine.Bounds bb = default; bool any = false; foreach (var r in cl.GetComponentsInChildren<UnityEngine.Renderer>()) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
var c = bb.center; var rg = cl.transform.right; var f = cl.transform.forward;
var views = new (string, UnityEngine.Vector3)[] { ("a", UnityEngine.Vector3.up * 1.4f + f * 0.6f), ("b", rg * 1.5f + UnityEngine.Vector3.up * 0.6f), ("c", -f * 1.6f + rg * 0.4f + UnityEngine.Vector3.up * 0.7f) };
foreach (var (n, off) in views) {
  go.transform.position = c + off; go.transform.LookAt(c);
  cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
}
UnityEngine.Object.DestroyImmediate(go); rt.Release();
return "ok " + c + " размер " + bb.size;
