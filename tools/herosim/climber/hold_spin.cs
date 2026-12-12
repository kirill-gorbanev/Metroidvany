// ХВАТ АЛЬПИНИСТА КИСТЬЮ (жалоба автора 12.12: «рэгдолл в руках крутится, вертится»). Живой бот: игра идёт своим ходом,
// бот подаёт кадры ввода (Arm2Input.feed): курсор на часть альпиниста, ЛКМ — кисть берётся за неё; дальше держит на месте (hold)
// или водит мышью (carry: «на себя», поворот вбок, «от себя»). Пишет угловую скорость схваченной части и таза, набегающий угол,
// энергию вращения всего рэгдолла, силы руки. Результат — в hold_spin_out.txt (статика между запусками script run не живёт).
// Запуск (Play, сцена PlatformLab):  unity command script run --file .../hold_spin.cs --entry HoldSpin.Start --args '["HIPS","hold",10]'
using System.Text;
using Fortress.Hero.Arm2;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

public static class HoldSpin
{
    const string Out = "D:/Metroidvany/tools/herosim/climber/hold_spin_out.txt";
    static Arm2Hero H; static PfClimber C; static Rigidbody part, pelvis, got; static Collider pc;
    static string mode; static float dur, t0, tGrip, angPart, angPelvis, maxW, maxWlate, maxKE, lastT; static int phase;
    static Quaternion qPart, qPelvis, qGot0; static StringBuilder log; static Vector2 cur;
    static float sumYaw; static int framesStand, framesHang, frames;

    public static float dist = 0.55f;
    public static string Start(string bone, string m, float seconds, float d)
    {
        if (!EditorApplication.isPlaying) return "not playing";
        H = Arm2Hero.Live; if (!H || !H.body || !H.body.Rb) return "hero not started";
        C = PfClimber.Live; if (!C) return "no climber";
        Application.runInBackground = true;
        dist = d; mode = m; dur = seconds; part = null;
        foreach (var b in C.Bodies) { if (b.name == bone) part = b; if (!b.GetComponent<Joint>()) pelvis = b; }
        if (!part) return "нет тела " + bone;
        C.PlaceRest(new Vector3(0.75f, 0f, 0.1f), Quaternion.identity);
        pc = null; foreach (var c in part.GetComponentsInChildren<Collider>()) if (c.attachedRigidbody == part) { pc = c; break; }
        // герой — сбоку от части, лицом к ней (кисть достаёт): тело в 0.75 м по горизонтали
        Vector3 p = pc.bounds.center; Vector3 side = Vector3.left;
        Vector3 hp = new Vector3(p.x, Arm2Body.Height * 0.5f + 0.01f, p.z) + side * dist;
        H.PlaceAtStart(hp, Quaternion.LookRotation(-side));
        phase = 0; t0 = Time.time; log = new StringBuilder($"хват за «{bone}» ({part.mass} кг), режим {mode}, {seconds} с\n");
        H.input.feed = Feed;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        System.IO.File.WriteAllText(Out, "BUSY");
        return "начат: " + bone + " " + mode;
    }

    static Vector2 Aim()
    {
        var cam = H.intent.cam; Vector3 c = pc.bounds.center, top = c + Vector3.up * 1f;
        Vector3 pt = pc.Raycast(new Ray(top, Vector3.down), out var hit, 2f) ? hit.point : c;
        Vector3 vp = cam.WorldToViewportPoint(pt); return new Vector2(vp.x * cam.pixelWidth, vp.y * cam.pixelHeight);
    }

    static Arm2InputFrame Feed()
    {
        var cam = H.intent.cam; int w = cam.pixelWidth, hh = cam.pixelHeight;
        float t = Time.time - t0; var f = new Arm2InputFrame { dt = Time.deltaTime, screenW = w, screenH = hh };
        if (phase <= 1) { cur = Aim(); f.pos = cur; f.lmb = phase == 1; f.lmbDown = phase == 1 && lastLmbDown; lastLmbDown = false; return f; }
        f.pos = cur; f.lmb = phase == 2;
        if (phase == 2 && mode == "carry")
        {
            // цикл 4 с: 0–0.6 «на себя» (мышь вниз), 1–2 вбок вправо, 2.4–3 «от себя», 3–3.6 вбок влево
            float u = (Time.time - tGrip) % 4f; float px = 3f;
            if (u < 0.6f) f.delta = new Vector2(0f, -px);
            else if (u >= 1f && u < 2f) f.delta = new Vector2(px, 0f);
            else if (u >= 2.4f && u < 3f) f.delta = new Vector2(0f, px);
            else if (u >= 3f && u < 3.6f) f.delta = new Vector2(-px * 1.6f, 0f);
            cur += f.delta;
        }
        if (phase == 2 && mode == "jerk")
        {
            // рывок, потом держит: 0–0.6 с «на себя» и 0.6–1.2 вбок, дальше мышь стоит
            float u = Time.time - tGrip; float px = 4f;
            if (u < 0.6f) f.delta = new Vector2(0f, -px); else if (u < 1.2f) f.delta = new Vector2(px, 0f);
            cur += f.delta;
        }
        return f;
    }
    static bool lastLmbDown; static float maxOff, workOff; static Vector3 prevPull; static int flips, atCap;

    static float KE()
    {
        float e = 0f;
        foreach (var b in C.Bodies) { Vector3 wl = Quaternion.Inverse(b.rotation * b.inertiaTensorRotation) * b.angularVelocity; Vector3 I = b.inertiaTensor; e += 0.5f * (I.x * wl.x * wl.x + I.y * wl.y * wl.y + I.z * wl.z * wl.z); }
        return e;
    }

    static void Done(string tail)
    {
        EditorApplication.update -= Tick; if (H && H.input) H.input.feed = null;
        log.Append(tail); System.IO.File.WriteAllText(Out, log.ToString());
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !H) { EditorApplication.update -= Tick; return; }
        float t = Time.time - t0; var st = H.state;
        switch (phase)
        {
            case 0: if (t > 1.0f) { phase = 1; lastLmbDown = true; t0 = Time.time; } return;
            case 1:
                if ((st.gripped && st.gripBody && System.Array.IndexOf(C.Bodies, st.gripBody) >= 0) || st.heldItem)
                {
                    got = st.gripBody ? st.gripBody : st.heldItem;
                    phase = 2; tGrip = Time.time; lastT = 0f; qPart = got ? got.rotation : Quaternion.identity; qGot0 = qPart; qPelvis = pelvis.rotation; angPart = angPelvis = maxW = maxWlate = maxKE = sumYaw = 0f; frames = framesStand = framesHang = 0; maxOff = 0f; workOff = 0f; flips = atCap = 0; prevPull = Vector3.zero;
                    log.Append($"кисть {H.arm.HandPos:F3}, часть {pc.bounds.center:F3} ± {pc.bounds.extents:F3}, тело героя {H.body.Rb.position:F3}, цель кисти — курсор {cur:F0}\n");
                    log.Append($"взялся через {t:F2} с: {(st.heldItem ? "как ПРЕДМЕТ" : "как опору")} за «{(got ? got.name : "мир")}»{(st.gripWall ? " (упор)" : "")}\n");
                    log.Append("t, с | |ω| схв., рад/с | |ω| таза | E вращ., Дж | угол схв. от начала, ° | курс героя ω.y | pullVec, Н | carry, Н | стоит на ней | вис | отдача от кисти, см\n");
                    return;
                }
                if (t > 8f) Done($"НЕ ВЗЯЛСЯ за 8 с (хват {st.gripped}, за {(st.gripBody ? st.gripBody.name : "мир")}, кисть {H.arm.HandPos:F3}): {Arm2Grip.Last}\n");
                return;
            case 2:
            {
                float tg = Time.time - tGrip;
                if (!st.gripped && !st.heldItem) { Done($"хват потерян на {tg:F2} с\n"); return; }
                if (!got) { Done("держит мир\n"); return; }
                angPart += Quaternion.Angle(qPart, got.rotation); qPart = got.rotation;
                angPelvis += Quaternion.Angle(qPelvis, pelvis.rotation); qPelvis = pelvis.rotation;
                float w = got.angularVelocity.magnitude, e = KE(); maxW = Mathf.Max(maxW, w); maxKE = Mathf.Max(maxKE, e);
                if (tg > dur - 2f) maxWlate = Mathf.Max(maxWlate, w);
                frames++; sumYaw += H.body.Rb.angularVelocity.y * Time.deltaTime; if (st.hanging) framesHang++;
                var bc = H.arm.bodyContact; bool stand = false;
                if (bc) for (int i = 0; i < bc.count; i++) if (bc.normals[i].y > 0.3f && bc.bodies[i] && System.Array.IndexOf(C.Bodies, bc.bodies[i]) >= 0) stand = true;
                if (Vector3.Dot(st.pullVec, prevPull) < 0f) flips++; prevPull = st.pullVec; if (st.pullVec.magnitude > 590f) atCap++;
                if (stand) framesStand++; maxOff = Mathf.Max(maxOff, (st.gripPoint - H.arm.HandPos).magnitude);
                { Vector3 F = -st.pullVec + Vector3.down * st.carryForce; Vector3 tau = Vector3.Cross(st.gripPoint - H.arm.HandPos, F); workOff += Vector3.Dot(tau, got.angularVelocity) * Time.fixedDeltaTime * (Time.deltaTime / Time.fixedDeltaTime); }
                if (tg - lastT >= 0.5f)
                {
                    lastT = tg;
                    log.Append($"{tg,5:F1} | {w,5:F2} | {pelvis.angularVelocity.magnitude,5:F2} | {e,6:F3} | {Quaternion.Angle(qGot0, got.rotation),5:F0} | {H.body.Rb.angularVelocity.y,5:F2} | {st.pullVec.magnitude,5:F0} | {st.carryForce,4:F0} | {stand} | {st.hanging} | {(st.gripPoint - H.arm.HandPos).magnitude * 100f:F1}\n");
                }
                if (tg >= dur)
                    Done($"ИТОГ: путь поворота схваченной части {angPart:F0}° (оборотов {angPart / 360f:F2}), таза {angPelvis:F0}°; |ω| схв. макс {maxW:F2}, за последние 2 с макс {maxWlate:F2} рад/с; E вращ. макс {maxKE:F3} Дж; курс героя повернул на {sumYaw * Mathf.Rad2Deg:F0}°; кадров «стоит на альпинисте» {framesStand}/{frames}, вис {framesHang}; точка отдачи тяги дальше от кисти макс {maxOff * 100f:F1} см; тяга руки: смен направления {flips} за {frames} кадров, кадров на пределе 595 Н {atCap}\n");
                return;
            }
        }
    }
}
