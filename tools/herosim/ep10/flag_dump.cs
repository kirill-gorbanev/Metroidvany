Fortress.Platformer.PfCheckpoint cp = null; foreach (var c in UnityEngine.Object.FindObjectsByType<Fortress.Platformer.PfCheckpoint>()) { cp = c; if (c.name.Contains("Флажок")) break; }
var sb = new System.Text.StringBuilder(); sb.AppendLine("flag at " + cp.transform.position + " post=" + (cp.post?cp.post.name:"null"));
foreach (var r in cp.GetComponentsInChildren<UnityEngine.Renderer>(true)) sb.AppendLine(r.transform.parent.name+"/"+r.name+" c="+r.bounds.center.ToString("F3")+" s="+r.bounds.size.ToString("F3")+" en="+r.enabled+" mats="+r.sharedMaterials.Length);
foreach (UnityEngine.Transform t in cp.transform) sb.AppendLine("child "+t.name+" lp="+t.localPosition.ToString("F3")+" ls="+t.localScale);
return sb.ToString();
