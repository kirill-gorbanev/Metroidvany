// В Play: кадр со старта в сторону края мира (как у автора на 0:52 видео 13.12), мгла на границах выкл/вкл — design/mountain_atmo/L10_edge_{off,high}.jpg
using UnityEngine; using UnityEditor;
if (!EditorApplication.isPlaying) return "not playing";
var atmo = Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>(); var t = Terrain.activeTerrain; var main = Camera.main;
float H(float x, float z) => t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
var go = new GameObject("_edgecam"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = main.fieldOfView; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000f;
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); var mhd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (mhd) mhd.CopyTo(hd);
go.transform.position = new Vector3(4f, H(4f, 8f) + 2.6f, 8f); go.transform.LookAt(new Vector3(-30f, H(4f, 8f) + 1f, -40f));
var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; main.enabled = false;
string res = ""; var keep = atmo.borderMist;
try {
  foreach (var (n, lv) in new[] { ("off", Fortress.Rendering.MountainAtmosphere.Level.Off), ("high", Fortress.Rendering.MountainAtmosphere.Level.High) }) {
    atmo.borderMist = lv; atmo.Apply();
    int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 60);
    cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes($"D:/Metroidvany/design/mountain_atmo/L10_edge_{n}.jpg", tex.EncodeToJPG(88)); Object.Destroy(tex); res += n + " ";
  }
} finally { atmo.borderMist = keep; atmo.Apply(); main.enabled = true; cam.targetTexture = null; Object.Destroy(go); rt.Release(); }
return res;
