if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var names = new[]{"Props/Banner_1","Props/Banner_1_Cloth","Props/Banner_2","Props/Banner_2_Cloth","Village/Roof_Log","Props/Torch_Metal"};
var root = new UnityEngine.GameObject("_parts"); var sb = new System.Text.StringBuilder(); float x = 0;
foreach (var n in names) { var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kits/Prefabs/"+n+".prefab"); if (!pf) { sb.AppendLine("missing "+n); continue; }
  var g = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf); g.transform.SetParent(root.transform); g.transform.position = new UnityEngine.Vector3(x, 500, 0);
  var rs = g.GetComponentsInChildren<UnityEngine.Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine(n+" size="+b.size.ToString("F2")+" center="+(b.center-g.transform.position).ToString("F2")); x += System.Math.Max(2.5f, b.size.x + 1f); }
var go = new UnityEngine.GameObject("_cam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 40; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.5f,0.55f,0.6f); go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(1600, 500, 24); cam.targetTexture = rt; go.transform.position = new UnityEngine.Vector3(x*0.5f, 500.8f, -9f); go.transform.LookAt(new UnityEngine.Vector3(x*0.5f, 500.8f, 0));
cam.fieldOfView = 55; cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1600, 500); tex.ReadPixels(new UnityEngine.Rect(0,0,1600,500),0,0); UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes("C:/Users/Kirill/AppData/Local/Temp/claude/s/231179697390/scratchpad/parts.png", tex.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(root); rt.Release(); return sb.ToString();
