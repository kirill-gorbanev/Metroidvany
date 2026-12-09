// Повтор записей 215134 / 214853 ботом Platformer01Sim (Гора 01, в Play): шаги с ЛКМ без хвата и причины. Фаза вагонеток не восстанавливается — повтор расходится с записью.
using UnityEngine;
using Fortress.Hero.Arm2;
if (!UnityEditor.EditorApplication.isPlaying || !Arm2Hero.Live) return "не Play";
var H = Arm2Hero.Live;
string err = Fortress.EditorTools.Platformer01Sim.Begin(); if (err != null) return err;
var step = typeof(Fortress.EditorTools.Platformer01Sim).GetMethod("Step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var sb = new System.Text.StringBuilder();
try {
 foreach (var r in new[]{ "215134", "214853", "215134", "214853" }) {
  var rec = Arm2Recording.Load("D:/Metroidvany/tools/herosim/rec/rec_20261209_" + r + "_Mountain01_Arm2.txt");
  foreach (var m in Arm2Mover.All) m.ResetPhase();
  H.PlaceAtStart(rec.bodyPos, rec.bodyRot);
  if (rec.frames.Count > 0 && rec.frames[0].lmb && !rec.frames[0].lmbDown) { var f0 = rec.frames[0]; f0.lmbDown = true; rec.frames[0] = f0; }
  if (H.cam) { if (rec.hasCam) H.cam.SetView(rec.camYaw, rec.camPitch, rec.camDist); else H.cam.ResetView(); }
  int dumped = 0; float Dt = Time.fixedDeltaTime, acc = 0f; int lmbF = 0, noGrip = 0, gripF = 0, onHold = 0;
  var why = new System.Collections.Generic.Dictionary<string,int>(); var what = new System.Collections.Generic.Dictionary<string,int>();
  Vector3 start = H.body.Rb.position; float maxDev = 0f;
  foreach (var f in rec.frames) {
    acc += Mathf.Min(f.dt, H.maxFrame);
    while (acc >= Dt) {
      acc -= Dt; Arm2Grip.Last = "-"; step.Invoke(null, null);
      if (f.lmb) { lmbF++; if (!H.state.gripped) { noGrip++; why.TryGetValue(Arm2Grip.Last, out int k); why[Arm2Grip.Last] = k + 1;
          var c = H.grip.contact; string w = c && c.other ? c.other.name + " n.y " + c.normal.y.ToString("F1") : "—"; what.TryGetValue(w, out int q); what[w] = q + 1;
          if (Arm2Grip.Last.StartsWith("норм") && dumped++ < 0) { var cb = c.other.bounds; sb.AppendLine("   кисть " + H.arm.HandPos.ToString("F3") + " цель " + H.state.handTarget.ToString("F3") + " курсор " + H.state.cursorPoint.ToString("F3") + " тело " + H.body.Rb.position.ToString("F3") + " наклон " + Vector3.Angle(H.body.Rb.rotation*Vector3.up, Vector3.up).ToString("F0") + " касание " + c.point.ToString("F3") + " n " + c.normal.ToString("F2") + " вагонетка верх " + cb.max.y.ToString("F3") + " x " + cb.min.x.ToString("F2") + ".." + cb.max.x.ToString("F2") + " z " + cb.min.z.ToString("F2") + ".." + cb.max.z.ToString("F2") + " targetWall " + H.state.targetWall); } }
        else { gripF++; if (H.state.gripOnHold) onHold++; } }
    }
    H.FrameStep(f); H.LateStep(f.dt);
  }
  sb.AppendLine(r + ": шагов с ЛКМ " + lmbF + ", без хвата " + noGrip + ", с хватом " + gripF + " (за зацеп " + onHold + "); тело " + start.ToString("F2") + " → " + H.body.Rb.position.ToString("F2"));
  foreach (var kv in why) sb.AppendLine("   why " + kv.Key + ": " + kv.Value);
  foreach (var kv in what) if (kv.Value > 10) sb.AppendLine("   касание " + kv.Key + ": " + kv.Value);
 }
} finally { Fortress.EditorTools.Platformer01Sim.End(); }
return sb.ToString();
