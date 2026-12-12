// В Play «Горы 01»: кадр склона с зацепами «как в игре» — камера с тем же смещением и поворотом относительно героя, что у игровой
// сейчас, перенесённая к точке склона среди камней (0.5, H, 16). Плюс причина темноты: наклон склона к солнцу, тень от горы, яркость кадра.
// Тег — slope_tag.txt; кадр design/mountain_atmo/<tag>_game.jpg.
using UnityEngine; using UnityEditor; using System.Collections.Generic;
if (!EditorApplication.isPlaying) return "not playing";
var hero = Fortress.Hero.Arm2.Arm2Hero.Live; if (!hero || !hero.body || !hero.body.Rb) return "hero not started";
// slope_tag.txt: «тег [поле=уровень ...]», напр. «L7_high heroLight=3» — уровни слоёв на время кадра
var targs = System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/atmo/slope_tag.txt").Trim().Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
string tag = targs[0];
var atmo = Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>();
float atX = 0.5f, atZ = 16f;   // «at=x,z» — другая точка (по умолчанию склон с зацепами)
for (int i = 1; i < targs.Length; i++) { var kv = targs[i].Split('='); if (kv[0] == "at") { var xz = kv[1].Split(','); atX = float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture); atZ = float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture); continue; } typeof(Fortress.Rendering.MountainAtmosphere).GetField(kv[0]).SetValue(atmo, (Fortress.Rendering.MountainAtmosphere.Level)int.Parse(kv[1])); }
if (targs.Length > 1) atmo.Apply();
float H0(float x, float z) => Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, z)) + Terrain.activeTerrain.transform.position.y;
var main = Camera.main; var terrain = Terrain.activeTerrain;
float H(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
Vector3 hp = hero.body.Rb.worldCenterOfMass, off = main.transform.position - hp; var rot = main.transform.rotation;
var P = new Vector3(atX, H(atX, atZ) + 0.3f, atZ);
// поворот смещения: игровая камера смотрит на героя с юга (к горе) — переносим как есть
var go = new GameObject("_slopecam"); go.tag = "MainCamera";
var cam = go.AddComponent<Camera>(); cam.fieldOfView = main.fieldOfView; cam.nearClipPlane = main.nearClipPlane; cam.farClipPlane = main.farClipPlane;
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); var mhd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); if (mhd) mhd.CopyTo(hd);
go.transform.position = P + off; go.transform.rotation = rot;
Fortress.Rendering.MountainAtmosphere.LampAnchorOverride = P + Vector3.up * 0.2f; Fortress.Rendering.MountainAtmosphere.FrostHeightOverride = P.y;   // фонарь — как у робота, стоящего у этих камней
var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; main.enabled = false;
string res;
try {
    int f0 = Time.frameCount; await Wait.Until(() => Time.frameCount >= f0 + 60);
    cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes($"D:/Metroidvany/design/mountain_atmo/{tag}_game.jpg", tex.EncodeToJPG(88));
    var l = new List<float>(); for (int y = 0; y < 1080; y += 20) for (int x = 0; x < 1920; x += 20) { var c = tex.GetPixel(x, y); l.Add(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b); }
    l.Sort(); float m = 0; foreach (var v in l) m += v; Object.Destroy(tex);
    Light sun = null; foreach (var li in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (li.type == LightType.Directional) sun = li;
    var td = terrain.terrainData; var tp = terrain.transform.position;
    Vector3 n = td.GetInterpolatedNormal((P.x - tp.x) / td.size.x, (P.z - tp.z) / td.size.z), toSun = -sun.transform.forward;
    bool shadow = Physics.Raycast(P + n * 0.2f, toSun, 2000f);
    res = $"{tag}: кадр ср {m / l.Count:F2} p10 {l[l.Count / 10]:F2} p50 {l[l.Count / 2]:F2} p90 {l[l.Count * 9 / 10]:F2} | склон: нормаль {n:F2}, к солнцу cos {Vector3.Dot(n, toSun):F2} (угол солнца над склоном {90f - Vector3.Angle(n, toSun):F0}°), в тени горы {shadow} | солнце {sun.transform.eulerAngles:F0}, {sun.intensity:F0} лк, {sun.colorTemperature:F0} K | смещение камеры {off:F1}";
} finally { Fortress.Rendering.MountainAtmosphere.LampAnchorOverride = null; Fortress.Rendering.MountainAtmosphere.FrostHeightOverride = null; main.enabled = true; cam.targetTexture = null; Object.Destroy(go); rt.Release(); }
return res;
