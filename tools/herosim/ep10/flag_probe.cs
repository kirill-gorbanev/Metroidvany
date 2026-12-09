var sb = new System.Text.StringBuilder();
foreach (var f in new[]{"Pickaxe_Bronze","Banner_2_Cloth","Banner_2"}) { var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kits/QProps/Models/"+f+".fbx"); var g = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf); g.transform.position=UnityEngine.Vector3.zero; g.transform.rotation=UnityEngine.Quaternion.identity;
 sb.AppendLine(f+" rootScale="+pf.transform.localScale+" rot="+pf.transform.localEulerAngles);
 foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>()) { sb.Append("  "+r.name+" c="+r.bounds.center.ToString("F3")+" s="+r.bounds.size.ToString("F3")+" mats="); foreach (var m in r.sharedMaterials) sb.Append((m?m.name:"null")+","); sb.AppendLine(); }
 UnityEngine.Object.DestroyImmediate(g); }
foreach (var n in new[]{"Отметка","Отметка была","Отметка горит"}) { var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Location/Mountain/Materials/"+n+".mat"); sb.AppendLine(n+" "+m.shader.name+" "+Fortress.Rendering.FortRender.GetColor(m)); }
var pfl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Location/Mountain/Prefabs/Flag_Save.prefab"); sb.AppendLine("flag prefab exists="+(pfl!=null));
return sb.ToString();
