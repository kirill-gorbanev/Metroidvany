// Лист превью моделей набора (AssetPreview) — сетка с подписями номеров, для выбора автором.
using UnityEditor; using UnityEngine;
var names = System.IO.File.ReadAllLines("D:/Metroidvany/tools/herosim/atmo/preview_list.txt");
int n = names.Length, cols = 6, cell = 256, rows = (n + cols - 1) / cols;
var objs = new Object[n]; for (int i = 0; i < n; i++) objs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(names[i].Trim());
AssetPreview.SetPreviewTextureCacheSize(256);
for (int k = 0; k < 60; k++) { bool all = true; foreach (var o in objs) if (o && !AssetPreview.GetAssetPreview(o)) all = false; if (all) break; await System.Threading.Tasks.Task.Delay(250); }
var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGB24, false);
var bg = new Color[cell * cell]; for (int i = 0; i < bg.Length; i++) bg[i] = new Color(0.82f, 0.85f, 0.9f);
for (int i = 0; i < n; i++) {
    int x = (i % cols) * cell, y = (rows - 1 - i / cols) * cell; sheet.SetPixels(x, y, cell, cell, bg);
    var t = objs[i] ? AssetPreview.GetAssetPreview(objs[i]) : null; if (!t) continue;
    var rt = RenderTexture.GetTemporary(cell - 8, cell - 8); Graphics.Blit(t, rt); RenderTexture.active = rt;
    var tmp = new Texture2D(cell - 8, cell - 8, TextureFormat.RGB24, false); tmp.ReadPixels(new Rect(0, 0, cell - 8, cell - 8), 0, 0); tmp.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
    sheet.SetPixels(x + 4, y + 4, cell - 8, cell - 8, tmp.GetPixels()); Object.DestroyImmediate(tmp);
}
sheet.Apply(); System.IO.File.WriteAllBytes("D:/Metroidvany/design/mountain_lift_candidates.png", sheet.EncodeToPNG());
return string.Join("\n", System.Linq.Enumerable.Select(names, (s, i) => (i + 1) + " " + System.IO.Path.GetFileNameWithoutExtension(s) + (objs[i] ? "" : " (нет)")));
