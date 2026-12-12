// Коммит только своей раскраски террейна: в MountainTerrain.asset временно ставятся высоты из HEAD (копия в Assets/_tmpTerrainHead/head.asset),
// файл копируется для коммита, затем текущие (чужие, незакоммиченные) высоты возвращаются.
using UnityEditor; using UnityEngine;
if (EditorApplication.isPlaying) return "Play идёт — не трогаю";
AssetDatabase.ImportAsset("Assets/_tmpTerrainHead/head.asset", ImportAssetOptions.ForceUpdate);
var head = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_tmpTerrainHead/head.asset");
var td = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Location/Mountain/MountainTerrain.asset");
int r = td.heightmapResolution; if (!head || head.heightmapResolution != r) return "нет головы или другое разрешение";
var cur = td.GetHeights(0, 0, r, r); var h0 = head.GetHeights(0, 0, r, r);
int diff = 0; for (int j = 0; j < r; j++) for (int i = 0; i < r; i++) if (cur[j, i] != h0[j, i]) diff++;
td.SetHeights(0, 0, h0); EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
System.IO.File.Copy("Assets/Location/Mountain/MountainTerrain.asset", System.IO.Path.Combine(System.IO.Path.GetTempPath(), "claude", "s", "978085609013", "scratchpad", "terrain_commit.asset"), true);
td.SetHeights(0, 0, cur); EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
AssetDatabase.DeleteAsset("Assets/_tmpTerrainHead");
return "чужих отличий высот: " + diff + "; копия для коммита сохранена, текущие высоты возвращены";
