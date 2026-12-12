if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
Fortress.EditorTools.PlatformLabSim.LiveBreaks = 2; Fortress.EditorTools.PlatformLabSim.LiveHookInPlace = false; Fortress.EditorTools.PlatformLabSim.LiveFlip = false; Fortress.Hero.Arm2.Arm2BodyContact.Orient = true;
return Fortress.EditorTools.PlatformLabSim.LiveStart(null, new UnityEngine.Vector3(0f, 0.02f, 0f), 0f, true);
