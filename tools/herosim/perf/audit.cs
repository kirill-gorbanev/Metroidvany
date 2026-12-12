// Статический аудит «Горы 01» (Edit Mode, только чтение): рендереры, треугольники, тени, LOD, static, инстансинг,
// текстуры сцены (размер, формат, память, mip streaming), террейн, ключевые настройки HDRP-ассета и камеры.
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
using System.Collections.Generic;
using System.Linq;

System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
sb.AppendLine($"сцена {scene.name}");
var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
long tris = 0, trisShadow = 0; int shadow = 0, stat = 0, inLod = 0, noLodBig = 0;
var byRoot = new Dictionary<string, (int n, long t, int sh)>();
var meshTris = new Dictionary<Mesh, (long t, int n)>();
var lodRends = new HashSet<Renderer>();
foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude)) foreach (var l in g.GetLODs()) foreach (var r in l.renderers) if (r) lodRends.Add(r);
var mats = new HashSet<Material>();
foreach (var r in rends) {
    long t = 0;
    if (r is MeshRenderer mr) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) t += mf.sharedMesh.GetIndexCount(s) / 3; var k = mf.sharedMesh; meshTris[k] = (t, meshTris.TryGetValue(k, out var v) ? v.n + 1 : 1); } }
    else if (r is SkinnedMeshRenderer sm && sm.sharedMesh) { for (int s = 0; s < sm.sharedMesh.subMeshCount; s++) t += sm.sharedMesh.GetIndexCount(s) / 3; }
    tris += t;
    bool sh = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off; if (sh) { shadow++; trisShadow += t; }
    if (r.gameObject.isStatic) stat++;
    if (lodRends.Contains(r)) inLod++; else if (t > 2000) noLodBig++;
    foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
    var root = r.transform; while (root.parent && root.parent.parent) root = root.parent; // группа 2-го уровня
    string key = root.name;
    var e = byRoot.TryGetValue(key, out var x) ? x : (0, 0L, 0); byRoot[key] = (e.Item1 + 1, e.Item2 + t, e.Item3 + (sh ? 1 : 0));
}
sb.AppendLine($"рендереров {rends.Length}, треугольников (LOD0+все LOD вместе) {tris / 1000}k, отбрасывают тень {shadow} ({trisShadow / 1000}k тр.), static {stat}, в LODGroup {inLod}, без LOD и >2k тр. {noLodBig}");
sb.AppendLine("группы (рендереры / k тр. / с тенью):");
foreach (var kv in byRoot.OrderByDescending(k => k.Value.t).Take(15)) sb.AppendLine($"  {kv.Key}: {kv.Value.n} / {kv.Value.t / 1000}k / {kv.Value.sh}");
sb.AppendLine("меши (k тр. × экземпляров):");
foreach (var kv in meshTris.OrderByDescending(k => k.Value.t * k.Value.n).Take(12)) sb.AppendLine($"  {kv.Key.name}: {kv.Value.t / 1000.0:F1}k × {kv.Value.n} = {kv.Value.t * kv.Value.n / 1000}k");
int inst = mats.Count(m => m.enableInstancing);
sb.AppendLine($"материалов {mats.Count}, с GPU-инстансингом {inst}; шейдеры: " + string.Join(", ", mats.GroupBy(m => m.shader ? m.shader.name : "-").OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key}×{g.Count()}")));
// текстуры сцены
var texs = new HashSet<Texture>();
foreach (var m in mats) foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t) texs.Add(t); }
var terr = Terrain.activeTerrain;
if (terr) { var td = terr.terrainData; foreach (var l in td.terrainLayers) if (l) { if (l.diffuseTexture) texs.Add(l.diffuseTexture); if (l.normalMapTexture) texs.Add(l.normalMapTexture); if (l.maskMapTexture) texs.Add(l.maskMapTexture); } foreach (var a in td.alphamapTextures) texs.Add(a); }
long texMem = 0; int stream = 0;
var rows = new List<(long mem, string s)>();
foreach (var t in texs) {
    long mem = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); texMem += mem;
    string path = AssetDatabase.GetAssetPath(t); var ti = AssetImporter.GetAtPath(path) as TextureImporter;
    bool st = ti && ti.streamingMipmaps; if (st) stream++;
    string fmt = t is Texture2D t2 ? t2.format.ToString() : t.GetType().Name;
    rows.Add((mem, $"{mem / 1048576.0:F1} МБ {t.width}×{t.height} {fmt}{(ti ? $" max{ti.maxTextureSize} {ti.textureCompression}{(ti.crunchedCompression ? " crunch" : "")}" : "")}{(st ? " stream" : "")}  {(string.IsNullOrEmpty(path) ? t.name : path)}"));
}
sb.AppendLine($"текстур сцены {texs.Count}, память {texMem / 1048576.0:F0} МБ, с mip streaming {stream}");
foreach (var r in rows.OrderByDescending(r => r.mem).Take(25)) sb.AppendLine("  " + r.s);
if (terr) {
    var td = terr.terrainData;
    sb.AppendLine($"террейн: размер {td.size}, heightmap {td.heightmapResolution}, alphamap {td.alphamapResolution}×{td.alphamapLayers}, basemap {td.baseMapResolution}, слоёв {td.terrainLayers.Length}; pixelError {terr.heightmapPixelError}, basemapDistance {terr.basemapDistance}, drawInstanced {terr.drawInstanced}, тени {terr.shadowCastingMode}, детали {td.detailPrototypes.Length} дальность {terr.detailObjectDistance}, деревьев {td.treeInstanceCount}, материал {(terr.materialTemplate ? terr.materialTemplate.shader.name : "-")}");
}
// частицы
foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude)) sb.AppendLine($"частицы {ps.name}: max {ps.main.maxParticles}");
// HDRP ассет
var hd = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
if (hd) {
    var s = hd.currentPlatformRenderPipelineSettings;
    sb.AppendLine($"HDRP ассет «{hd.name}» (уровень качества {QualitySettings.GetQualityLevel()} «{QualitySettings.names[QualitySettings.GetQualityLevel()]}», в списке {QualitySettings.names.Length}: {string.Join("/", QualitySettings.names)})");
    sb.AppendLine($"  litShaderMode {s.supportedLitShaderMode}, MSAA {s.msaaSampleCount}, colorBuffer {s.colorBufferFormat}, SSAO {s.supportSSAO}, SSR {s.supportSSR}, SSGI {s.supportSSGI}, volumetrics {s.supportVolumetrics}, volumetricClouds {s.supportVolumetricClouds}, screenSpaceShadows {s.hdShadowInitParams.supportScreenSpaceShadows}, transparentBackface {s.supportTransparentBackface}, decals {s.supportDecals}, distortion {s.supportDistortion}, lowResTransparent {s.lowresTransparentSettings.enabled}, motionVectors {s.supportMotionVectors}, rayTracing {s.supportRayTracing}, water {s.supportWater}");
    sb.AppendLine($"  dynamicResolution {s.dynamicResolutionSettings.enabled} ({s.dynamicResolutionSettings.minPercentage}-{s.dynamicResolutionSettings.maxPercentage}%, upscale {s.dynamicResolutionSettings.upsampleFilter}), shadowAtlas dir {s.hdShadowInitParams.directionalShadowsDepthBits} punctual {s.hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution}, planar {s.lightLoopSettings.planarReflectionAtlasSize}, lightCookie {s.lightLoopSettings.cookieAtlasSize}, sky res {s.lightLoopSettings.skyReflectionSize}");
}
var cam = Camera.main;
if (cam) {
    var hdc = cam.GetComponent<HDAdditionalCameraData>();
    sb.AppendLine($"камера {cam.name}: far {cam.farClipPlane}, AA {(hdc ? hdc.antialiasing.ToString() : "-")}, customFrameSettings {(hdc ? hdc.customRenderingSettings : false)}, allowDynRes {cam.allowDynamicResolution}");
}
return sb.ToString();
