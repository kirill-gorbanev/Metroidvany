if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
string tag = "before";
var terrain = UnityEngine.Terrain.activeTerrain; var td = terrain.terrainData; var hero = UnityEngine.GameObject.Find("HeroArm2"); if (!hero) return "no hero";
float best = -1; UnityEngine.Vector3 peak = UnityEngine.Vector3.zero; int N = 64;
for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { float h = td.GetInterpolatedHeight(i/(N-1f), j/(N-1f)); if (h > best) { best = h; peak = terrain.transform.position + new UnityEngine.Vector3(i/(N-1f)*td.size.x, h, j/(N-1f)*td.size.z); } }
var hp = hero.transform.position; var flat = new UnityEngine.Vector3(peak.x - hp.x, 0, peak.z - hp.z); var dirTo = flat.normalized; var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, dirTo);
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
var mid = (hp + peak) * 0.5f;
var views = new (string, UnityEngine.Vector3, UnityEngine.Vector3)[] {
  ("far_side", mid + side * (flat.magnitude * 1.6f + 20f), mid),
  ("far_front", hp - dirTo * (flat.magnitude * 0.9f + 25f) + UnityEngine.Vector3.up * 25f, mid),
  ("start", hp - dirTo * 3.5f + UnityEngine.Vector3.up * 2.2f, hp + dirTo * 6f + UnityEngine.Vector3.up * 3f) };
foreach (var (n, p, look) in views) {
  go.transform.position = p; go.transform.LookAt(look);
  cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(dir + "/snow_" + tag + "_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
}
UnityEngine.Object.DestroyImmediate(go); rt.Release(); return "peak " + peak + " hero " + hp + " size " + td.size;
