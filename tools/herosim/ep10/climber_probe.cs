if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Mountain01.unity");
var sb = new System.Text.StringBuilder();
var cl = UnityEngine.GameObject.Find("Альпинист"); if (!cl) return "no climber";
var bc = cl.GetComponent<UnityEngine.BoxCollider>(); sb.AppendLine("climber pos=" + cl.transform.position + " rot=" + cl.transform.eulerAngles + " box c=" + bc.center.ToString("F3") + " s=" + bc.size.ToString("F3"));
var body = cl.transform.Find("тело"); sb.AppendLine("body scale=" + body.localScale + " pos=" + body.position + " rot=" + body.eulerAngles);
var anim = body.GetComponentInChildren<UnityEngine.Animator>(); 
foreach (var b in new[]{UnityEngine.HumanBodyBones.Hips,UnityEngine.HumanBodyBones.Chest,UnityEngine.HumanBodyBones.Spine,UnityEngine.HumanBodyBones.Head,UnityEngine.HumanBodyBones.LeftUpperArm,UnityEngine.HumanBodyBones.RightUpperArm}) { var t = anim.GetBoneTransform(b); sb.AppendLine(b + " " + (t? t.name + " " + t.position.ToString("F3") : "null")); }
foreach (var f in new[]{"Bag","Rope_1"}) { var g = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kits/QProps/Models/"+f+".fbx"); var b = new UnityEngine.Bounds(); bool first=true; foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>()) { var m = r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.bounds; if(first){b=m;first=false;} else b.Encapsulate(m);} sb.AppendLine(f+" meshbounds c="+b.center.ToString("F3")+" s="+b.size.ToString("F3")+" rootScale="+g.transform.localScale); }
sb.AppendLine("dirty=" + sc.isDirty);
return sb.ToString();
