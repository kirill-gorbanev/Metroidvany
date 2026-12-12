var cl = UnityEngine.GameObject.Find("Альпинист"); if (!cl) return "no climber";
var body = cl.transform.Find("тело"); var sb = new System.Text.StringBuilder();
sb.Append($"тело local {body.localPosition:F3} rot {body.localEulerAngles:F1}\n");
void Walk(UnityEngine.Transform t, int d) { if (d > 6) return; var p = body.InverseTransformPoint(t.position); var y = body.InverseTransformDirection(t.up); sb.Append(new string(' ', d) + $"{t.name} model {p:F3} up {y:F2} lrot {t.localEulerAngles:F0}\n"); foreach (UnityEngine.Transform c in t) if (!c.name.StartsWith("thumb") && !c.name.StartsWith("palm") && !c.name.StartsWith("f_")) Walk(c, d + 1); }
foreach (UnityEngine.Transform c in body) Walk(c, 0);
foreach (var sr in body.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) sb.Append($"smr {sr.name} bones {sr.bones.Length} verts {sr.sharedMesh.vertexCount} root {sr.rootBone?.name}\n");
return sb.ToString();
