if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
string a = Fortress.EditorTools.PlatformLabSim.Trace("Стенд 3: вверх-вниз", new UnityEngine.Vector3(-0.2f, 0.02f, -0.1f), 90f, 0.3f, 0.3f, 1.0f, null);
string b = Fortress.EditorTools.PlatformLabSim.Trace("Стенд 3: вверх-вниз", new UnityEngine.Vector3(-0.2f, 0.02f, -0.1f), 90f, 0.3f, 0.3f, 1.0f, "Стенд 1: челнок");
return "БЕЗ ПРЕДЫДУЩЕГО\n" + a + "\nПОСЛЕ ХВАТА ЗА ЧЕЛНОК\n" + b;
