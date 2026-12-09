if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
Fortress.EditorTools.PlatformLabSim.TraceC = true;
try { return Fortress.EditorTools.PlatformLabSim.RowC(); } finally { Fortress.EditorTools.PlatformLabSim.TraceC = false; }
