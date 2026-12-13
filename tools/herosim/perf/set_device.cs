// В Play: пресет устройства — аргумент device_args.txt: Normal / Weak. Ждёт 10 кадров, чтобы пресет применился.
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var p = UnityEngine.Object.FindAnyObjectByType<Fortress.Rendering.MountainDevicePreset>(); if (!p) return "нет пресета";
p.device = (Fortress.Rendering.MountainDevicePreset.Device)System.Enum.Parse(typeof(Fortress.Rendering.MountainDevicePreset.Device), System.IO.File.ReadAllText("D:/Metroidvany/tools/herosim/perf/device_args.txt").Trim());
int f = UnityEngine.Time.frameCount; await Wait.Until(() => UnityEngine.Time.frameCount >= f + 10);
var a = UnityEngine.Object.FindAnyObjectByType<Fortress.Rendering.MountainAtmosphere>(); var t = UnityEngine.Terrain.activeTerrain;
var hd = UnityEngine.Camera.main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
return $"пресет {p.device}: атмосфера {(int)a.lightSky}{(int)a.fogAir}{(int)a.post}{(int)a.snow}{(int)a.wind}{(int)a.heightLight}{(int)a.heroLight}{(int)a.cloudsBelow}{(int)a.frost}{(int)a.borderMist}, pixelError {t.heightmapPixelError}, камера custom {hd.customRenderingSettings}";
