if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
var all = UnityEngine.Object.FindObjectsByType<Fortress.Platformer.PfCheckpoint>(); var sb = new System.Text.StringBuilder();
foreach (var c in all) sb.AppendLine(c.name + " " + c.transform.position.ToString("F1"));
Fortress.Platformer.PfCheckpoint trail = null, start = null; float bestStart = 1e9f;
foreach (var c in all) { if (c.name.Contains("Начало тропы")) trail = c; float d = (c.transform.position - h.body.transform.position).sqrMagnitude; if (d < bestStart) { bestStart = d; start = c; } }
string dir = "D:/Metroidvany/design/ep10_models";
var go = new UnityEngine.GameObject("_shotcam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 800; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); cam.targetTexture = rt;
void Shot(string n, UnityEngine.Vector3 p, UnityEngine.Vector3 look) { go.transform.position = p; go.transform.LookAt(look); cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + "/flag_play_" + n + ".png", tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex); }
var hp = h.body.transform.position;
sb.AppendLine("start flag: " + (start ? start.name + " dist " + (start.transform.position - hp).magnitude.ToString("F1") : "none"));
var Z = UnityEngine.Vector3.forward;
if (start) { var f = start.transform.position; Shot("start", f + new UnityEngine.Vector3(0.6f, 1.3f, -3.0f), f + UnityEngine.Vector3.up * 0.4f); Shot("start_far", f + new UnityEngine.Vector3(1.5f, 2.5f, -14f), f + UnityEngine.Vector3.up * 1.2f); }
if (trail) { h.PlaceAtStart(trail.spawn, UnityEngine.Quaternion.identity); }
UnityEngine.Object.Destroy(go); rt.Release();
return sb.ToString() + " trail=" + (trail ? trail.transform.position.ToString("F1") + " spawn " + trail.spawn.ToString("F1") : "none");
