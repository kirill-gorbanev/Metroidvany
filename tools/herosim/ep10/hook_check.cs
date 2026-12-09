if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live;
return "hooked=" + cl.Hooked + " seated=" + cl.Seated + " peakForce=" + cl.PeakForce.ToString("F0") + " dist=" + (cl.transform.position - h.body.transform.position).magnitude.ToString("F2") + " climberPos=" + cl.transform.position.ToString("F2") + " heroPos=" + h.body.transform.position.ToString("F2");
