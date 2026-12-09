if (UnityEditor.EditorApplication.isPlaying) return "PLAYING";
var cl = UnityEngine.GameObject.Find("Альпинист"); if (!cl) return "no climber";
var r = Fortress.EditorTools.MountainBuilder.DressClimber(cl.transform);
return r;
