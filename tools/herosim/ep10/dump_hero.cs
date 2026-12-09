if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var sb = new System.Text.StringBuilder();
sb.AppendLine("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty);
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Characters/Hero/HeroArm2.prefab");
try {
  foreach (var c in root.GetComponentsInChildren<UnityEngine.Collider>(true)) {
    var t = c.transform; string p = t.name; 
    sb.Append(p + " | " + c.GetType().Name + " | lp=" + t.localPosition.ToString("F4") + " lr=" + t.localEulerAngles.ToString("F2") + " ls=" + t.localScale.ToString("F3"));
    if (c is UnityEngine.CapsuleCollider cc) sb.Append(" c=" + cc.center.ToString("F4") + " r=" + cc.radius + " h=" + cc.height + " d=" + cc.direction);
    if (c is UnityEngine.SphereCollider sc) sb.Append(" c=" + sc.center.ToString("F4") + " r=" + sc.radius);
    sb.AppendLine();
  }
  foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) sb.AppendLine("R " + r.name + " parent=" + r.transform.parent.name + " lp=" + r.transform.localPosition.ToString("F3"));
  var rbs = root.GetComponentsInChildren<UnityEngine.Rigidbody>(true); foreach (var rb in rbs) sb.AppendLine("RB " + rb.name + " m=" + rb.mass + " com=" + rb.centerOfMass.ToString("F4")+" it="+rb.inertiaTensor.ToString("F5"));
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
// who uses prefab
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Scene")) { var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g); if (!p.StartsWith("Assets/Scenes")) continue; var txt = System.IO.File.ReadAllText(p); string guid = UnityEditor.AssetDatabase.AssetPathToGUID("Assets/Characters/Hero/HeroArm2.prefab"); sb.AppendLine("scene " + p + " usesHero=" + txt.Contains(guid)); }
return sb.ToString();
