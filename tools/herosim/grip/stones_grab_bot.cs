// Бот «поле камней» (Гора 01, в Play): герой под камнем, курсор с промахом 0/5/10/15/20 см в 4 стороны, ЛКМ — доля хватов за камень.
// Подставить __FROM__/__TO__ (камни 0..30 по полю), __PRESSNOW__ (false — курсор подвели и держат 0.3 с, true — нажали сразу).
// Запуск: unity command script eval --file <копия с подстановкой> --timeout 200. Лог: scratchpad/stones_log.txt (путь в конце скрипта).
using UnityEngine;
using Fortress.Hero.Arm2;
using Fortress.Hero.Proto;
using Fortress.EditorTools;
if (!UnityEditor.EditorApplication.isPlaying) return "не Play";
var H = Arm2Hero.Live; if (!H || !H.body || !H.body.Rb) return "героя нет";
int FROM = __FROM__, TO = __TO__; bool PRESSNOW = __PRESSNOW__; bool DBG = false;
var nubs = new System.Collections.Generic.List<ProtoNub>(Object.FindObjectsByType<ProtoNub>(FindObjectsInactive.Exclude));
nubs.Sort((a, b) => (a.transform.position.z).CompareTo(b.transform.position.z));
string err = Platformer01Sim.Begin(); if (err != null) return err;
var sb = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
int[] ok = new int[5], tot = new int[5], surf = new int[5], tgt = new int[5], slid = new int[5], other = new int[5], none = new int[5];
float[] offs = { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
bool Ground(Vector3 p, out RaycastHit best)
{
    best = default; float bd = 99f; bool any = false;
    foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
    {
        if (h.collider.GetComponentInParent<ProtoHold>() || h.collider.transform.IsChildOf(H.transform) || h.collider.gameObject.layer == LayerMask.NameToLayer("HeroArm") || h.collider.attachedRigidbody == H.body.Rb) continue;
        if (h.distance < bd) { bd = h.distance; best = h; any = true; }
    }
    return any;
}
try
{
    H.intent.RescanHolds();
    for (int si = FROM; si < TO && si < nubs.Count; si += 1)
    {
        var nb = nubs[si * (nubs.Count / 30 > 0 ? nubs.Count / 30 : 1) % nubs.Count];
        Vector3 c = (nb.A + nb.B) * 0.5f, up = nb.transform.up;
        Vector3 down = new Vector3(up.x, 0f, up.z); if (down.sqrMagnitude < 1e-4f) down = Vector3.back; down.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, down).normalized;
        if (!Ground(c + down * 0.32f + side * 0.15f, out RaycastHit gh)) { sb.AppendLine("нет земли у " + nb.transform.parent.name); continue; }
        // направления промаха: вбок влево, вбок вправо, к себе (вниз по склону), от себя (вверх по склону)
        Vector3[] dirs = { side, -side, down, -down };
        string[] dn = { "L", "R", "D", "U" };
        for (int di = 0; di < 4; di++)
        for (int oi = 0; oi < offs.Length; oi++)
        {
            Vector3 n = gh.normal; Vector3 fwd = Vector3.ProjectOnPlane(-down, n).normalized;
            H.PlaceAtStart(gh.point + n * (Arm2Body.Height * 0.5f + 0.005f), Quaternion.LookRotation(fwd, n));
            if (H.cam) H.cam.ResetView();
            Vector3 aimXZ = c + dirs[di] * offs[oi];
            Vector3 aim;
            if (oi == 0) aim = c; else if (Ground(aimXZ, out RaycastHit ah)) aim = ah.point; else continue;
            // курсор подводят, держат 0.3 с, потом ЛКМ на 0.8 с
            Vector3 b0 = H.body.Rb.position;
            if (!PRESSNOW) Platformer01Sim.Hold(aim, 0.3f, false, Vector2.zero);
            bool hadT = H.state.targetHold == nb;
            if (DBG && di == 2 && oi == 2) {
              var cam = H.intent.cam; Vector3 vp = cam.WorldToViewportPoint(aim); Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
              H.intent.FirstSurface(ray, 60f, out RaycastHit hh);
              float sp = nb.ClosestTo(hh.point); Vector3 dv = Vector3.ProjectOnPlane(nb.At(sp) - hh.point, hh.normal);
              Vector3 hp = H.intent.HoldHandPoint(nb, nb.At(sp), H.intent.ShoulderWorld()); Vector3 hs = hp - H.intent.ShoulderWorld(); 
              Vector3 face = H.body.Rb.rotation * Vector3.forward; face.y = 0; Vector3 hs2 = hs; hs2.y = 0;
              sb.AppendLine(string.Format(inv, "DBG {0}: aim {1} hit {2} by {3} n {4} dist3d {5:F3} distProj {6:F3} reach {7:F3}/{8:F3} angle {9:F0} target {10} hand {11}", nb.transform.parent.name, aim.ToString("F3"), hh.point.ToString("F3"), hh.collider ? hh.collider.name : "-", hh.normal.ToString("F2"), (nb.At(sp) - hh.point).magnitude, dv.magnitude, hs.magnitude, H.intent.Reach, Vector3.SignedAngle(face, hs2, Vector3.up), H.state.handTarget.ToString("F3"), H.arm.HandPos.ToString("F3")));
            }
            float slideBefore = (H.body.Rb.position - b0).magnitude;
            if (DBG && di == 2 && oi == 2) { for (int fr = 0; fr < 40; fr++) { Platformer01Sim.Hold(aim, 0.02f, true, Vector2.zero); if (fr < 12 || fr % 8 == 0) sb.AppendLine(string.Format(inv, "  fr {0} grip {1} hold {2} tHold {3} hand {4} target {5} why {6} slip {7}", fr, H.state.gripped, H.state.gripOnHold, H.state.targetHold ? H.state.targetHold.transform.parent.name : "-", H.arm.HandPos.ToString("F3"), H.state.handTarget.ToString("F3"), Arm2Grip.Last, H.grip.Slipping)); } }
            else Platformer01Sim.Hold(aim, 0.8f, true, Vector2.zero);
            bool g = H.state.gripped, onNub = g && H.state.gripOnHold && H.grip.GripCollider && H.grip.GripCollider.GetComponentInParent<ProtoNub>() == nb;
            if (slideBefore > 0.04f || (H.body.Rb.position - b0).magnitude > 0.08f) { slid[oi]++; Platformer01Sim.Hold(aim, 0.05f, false, Vector2.zero); continue; }
            bool anyNub = g && H.state.gripOnHold;
            tot[oi]++; if (onNub) ok[oi]++; else if (anyNub) other[oi]++; else if (g) surf[oi]++; else none[oi]++; if (hadT) tgt[oi]++;
            float hd = (H.arm.HandPos - nb.At(nb.ClosestTo(H.arm.HandPos))).magnitude;
            sb.AppendLine(string.Format(inv, "{0} {1}{2:F2}: {3} hand-nub {4:F3} slide {5:F2} why {6}", nb.transform.parent ? nb.transform.parent.name : nb.name, dn[di], offs[oi], onNub ? "КАМЕНЬ" : anyNub ? "другой камень" : g ? "склон" : "нет", hd, (H.body.Rb.position - b0).magnitude, Arm2Grip.Last));
            Platformer01Sim.Hold(aim, 0.05f, false, Vector2.zero);
        }
    }
}
finally { Platformer01Sim.End(); }
var sum = new System.Text.StringBuilder("ИТОГ\n");
for (int i = 0; i < 5; i++) sum.AppendLine(string.Format(inv, "  {0:F2} м: этот камень {1}/{2}, другой камень {3}, склон {4}, нет хвата {5}, сползли (не в счёт) {6}", offs[i], ok[i], tot[i], other[i], surf[i], none[i], slid[i]));
System.IO.File.AppendAllText("C:/Users/Kirill/AppData/Local/Temp/claude/s/833285119144/scratchpad/stones_log.txt", sum.ToString() + sb.ToString());
return sum.ToString();
