if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var td = UnityEngine.Terrain.activeTerrain.terrainData;
System.Func<double> H = () => { var h = td.GetHeights(0, 0, td.heightmapResolution, td.heightmapResolution); double s = 0; for (int i = 0; i < h.GetLength(0); i++) for (int j = 0; j < h.GetLength(1); j++) s += h[i, j] * ((i * 31 + j * 17) % 97 + 1); return s; };
double a = H(); string r = Fortress.EditorTools.MountainBuilder.RepaintSnow(); double b = H();
return r + " | heights checksum before " + a.ToString("F6") + " after " + b.ToString("F6") + " same=" + (a == b) + " res=" + td.heightmapResolution;
