if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
string tag = "before";
var nubs = UnityEngine.Object.FindObjectsByType<Fortress.Hero.Proto.ProtoNub>(); if (nubs.Length == 0) return "no rocks";
var list = new System.Collections.Generic.List<UnityEngine.Transform>(); foreach (var n in nubs) list.Add(n.transform);
list.Sort((a, b) => a.position.z.CompareTo(b.position.z));
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 45; cam.nearClipPlane = 0.05f; cam.farClipPlane = 500; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var sb = new System.Text.StringBuilder(); sb.AppendLine("rocks=" + list.Count + " z " + list[0].position.z + ".." + list[list.Count-1].position.z);
int[] idx = { list.Count / 5, list.Count / 2, list.Count * 4 / 5 };
for (int k = 0; k < 3; k++) {
  var t = list[idx[k]]; var c = t.position;
  go.transform.position = c + new UnityEngine.Vector3(0.3f, 1.3f, -2.4f); go.transform.LookAt(c + UnityEngine.Vector3.up * 0.3f);
  cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/rocks_" + tag + "_" + k + ".png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex); sb.AppendLine("view " + k + " at " + c);
}
UnityEngine.Object.DestroyImmediate(go); rt.Release(); return sb.ToString();
