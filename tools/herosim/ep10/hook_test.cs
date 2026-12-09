if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "no climber";
var sb = new System.Text.StringBuilder();
h.PlaceAtStart(cl.transform.position + cl.transform.right * 0.8f + UnityEngine.Vector3.up * 0.1f, UnityEngine.Quaternion.Euler(0, cl.transform.eulerAngles.y + 90f, 0));
sb.AppendLine("hero " + h.body.transform.position.ToString("F2") + " climber " + cl.transform.position.ToString("F2"));
bool ok = cl.Hook(); sb.AppendLine("Hook() = " + ok + " hooked=" + cl.Hooked);
return sb.ToString();
