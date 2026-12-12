// В Play (лаборатория): снять альпиниста с крюка и уложить в позу покоя на его место — перед повторным зацепом (hook_start.cs)
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "no climber";
cl.PlaceRest(new UnityEngine.Vector3(0.75f, 0f, 0.1f), UnityEngine.Quaternion.identity);
h.PlaceAtStart(new UnityEngine.Vector3(-1.5f, Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + 0.01f, 0f), UnityEngine.Quaternion.identity);
return "уложен";
