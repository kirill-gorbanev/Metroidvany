// ПРОБА НА «ГОРЕ 01» В PLAY (сцену не меняет и не сохраняет): герой с альпинистом на спине на челноке зоны — что касается тела при хвате.
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "нет альпиниста";
var car = UnityEngine.GameObject.Find("Гора: зона быстрой динамики").transform.Find("1 вагонетка-челнок");
string err = Fortress.EditorTools.Platformer01Sim.Begin(); if (err != null) return err;
var sb = new System.Text.StringBuilder();
try
{
    void Idle(float sec) { for (float t = 0f; t < sec; t += 0.02f) { Fortress.EditorTools.Platformer01Sim.Hold(h.arm.HandPos, 0.02f, false, UnityEngine.Vector2.zero); for (int k = 0; k < 4; k++) cl.FixedStep(0.005f); } }
    string Touch()
    {
        var bc = h.arm.bodyContact; var s = new System.Text.StringBuilder($"{bc.count}:");
        for (int i = 0; i < bc.count; i++) s.Append($" [{(bc.bodies[i] ? bc.bodies[i].name : "мир")} n=({bc.normals[i].x:F2},{bc.normals[i].y:F2},{bc.normals[i].z:F2}) y={bc.points[i].y - h.body.Rb.position.y:+0.00;-0.00}]");
        return s.ToString();
    }
    foreach (bool load in new[] { false, true })
    {
        var crb = cl.GetComponent<UnityEngine.Rigidbody>(); var rb = car.GetComponent<UnityEngine.Rigidbody>();
        UnityEngine.Vector3 top = rb.position + UnityEngine.Vector3.up * 0.02f;
        h.PlaceAtStart(top + UnityEngine.Vector3.up * 0.11f, UnityEngine.Quaternion.Euler(0f, -57.8f, 0f));
        Idle(0.4f);
        if (load)
        {
            crb.position = h.body.Rb.position + UnityEngine.Vector3.up * 0.45f; crb.rotation = h.body.Rb.rotation; cl.transform.SetPositionAndRotation(crb.position, crb.rotation); crb.linearVelocity = UnityEngine.Vector3.zero; UnityEngine.Physics.SyncTransforms();
            cl.Hook(); for (float t = 0f; t < 5f && cl.Hooked && !cl.Seated; t += 0.1f) Idle(0.1f);
            sb.Append($"альпинист на спине: {cl.Seated}\n"); Idle(0.3f);
        }
        sb.Append($"{(load ? "С ГРУЗОМ" : "без груза")}: тело над плитой {h.body.Rb.position.y - (car.GetComponent<UnityEngine.Rigidbody>().position.y + 0.02f):F3} м, наклон {UnityEngine.Vector3.Angle(h.body.Rb.rotation * UnityEngine.Vector3.up, UnityEngine.Vector3.up):F1}°; касания без хвата {Touch()}\n");
        UnityEngine.Vector3 fw = h.body.Rb.rotation * UnityEngine.Vector3.forward;
        System.Func<UnityEngine.Vector3> cur = () => { var p = h.intent.ShoulderWorld() + fw * 0.4f; p.y = car.GetComponent<UnityEngine.Rigidbody>().position.y + 0.02f; return h.state.gripped ? h.state.gripPoint : p; };
        for (float t = 0f; t < 0.6f; t += 0.02f)
        {
            Fortress.EditorTools.Platformer01Sim.Hold(cur(), 0.02f, true, UnityEngine.Vector2.zero); for (int k = 0; k < 4; k++) cl.FixedStep(0.005f);
            if (UnityEngine.Mathf.RoundToInt(t / 0.02f) % 6 == 0) sb.Append($"  {t:F2} хват {h.state.gripped} вис {h.state.hanging} опора {h.arm.Supported} касания {Touch()}\n");
        }
        Fortress.EditorTools.Platformer01Sim.Hold(h.arm.HandPos, 0.3f, false, UnityEngine.Vector2.zero);
    }
    if (cl.Hooked) cl.Unhook(null);
}
catch (System.Exception e) { sb.Append("ошибка: " + e); }
finally { Fortress.EditorTools.Platformer01Sim.End(); }
return sb.ToString();
