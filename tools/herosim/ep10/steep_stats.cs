var td = UnityEngine.Terrain.activeTerrain.terrainData; int N = 256; var cnt = new int[10]; var sum = new double[10]; var p50 = new System.Collections.Generic.List<float>[10]; for (int k=0;k<10;k++) p50[k]=new System.Collections.Generic.List<float>();
for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { float u=i/(N-1f), v=j/(N-1f); float hh = UnityEngine.Mathf.Clamp01((td.GetInterpolatedHeight(u,v)-2f)/110f); int b = UnityEngine.Mathf.Min(9,(int)(hh*10)); float st = td.GetSteepness(u,v); cnt[b]++; sum[b]+=st; p50[b].Add(st);}
var sb = new System.Text.StringBuilder();
for (int k=0;k<10;k++){ p50[k].Sort(); sb.AppendLine("hh "+k/10f+": n="+cnt[k]+" mean="+(cnt[k]>0?(sum[k]/cnt[k]).ToString("F1"):"-")+" p25/50/75="+(cnt[k]>0?p50[k][cnt[k]/4].ToString("F0")+"/"+p50[k][cnt[k]/2].ToString("F0")+"/"+p50[k][cnt[k]*3/4].ToString("F0"):"-")); }
return sb.ToString();
