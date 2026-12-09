var cl = UnityEngine.GameObject.Find("Альпинист"); var sb = new System.Text.StringBuilder();
var anim = cl.GetComponentInChildren<UnityEngine.Animator>();
var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips); var head = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head); var la = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftUpperArm); var ra = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm);
var up=(head.position-hips.position).normalized; var side=(ra.position-la.position).normalized; var front=UnityEngine.Vector3.Cross(up,side).normalized;
sb.AppendLine("up="+up.ToString("F2")+" side="+side.ToString("F2")+" front="+front.ToString("F2"));
foreach (var t in cl.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.Contains("Снаряж")) { foreach (var r in t.GetComponentsInChildren<UnityEngine.Renderer>(true)) sb.AppendLine(t.name + " c=" + r.bounds.center.ToString("F3") + " s=" + r.bounds.size.ToString("F3")); }
sb.AppendLine("chest=" + anim.GetBoneTransform(UnityEngine.HumanBodyBones.Chest).position.ToString("F3"));
return sb.ToString();
