if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
Fortress.EditorTools.PlatformLabSim.LiveBreaks = 0; Fortress.EditorTools.PlatformLabSim.LiveHookInPlace = false; Fortress.EditorTools.PlatformLabSim.LiveFlip = false; Fortress.Hero.Arm2.Arm2BodyContact.Orient = true;
return Fortress.EditorTools.PlatformLabSim.LiveStart(Fortress.EditorTools.PlatformLabBuilder.S1Car, new UnityEngine.Vector3(-0.2f, 0.02f, -0.1f), 90f, false);
