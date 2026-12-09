using System.Linq;
if (!UnityEditor.EditorApplication.isPlaying) return "не Play";
var H = Fortress.Hero.Arm2.Arm2Hero.Live; if (!H) return "героя нет";
string err = Fortress.EditorTools.Platformer01Sim.Begin(); if (err != null) return err;
var stepM = typeof(Fortress.EditorTools.Platformer01Sim).GetMethod("Step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
float Dt = Time.fixedDeltaTime;
var cam = H.cam; cam.avoidSolids = AVOID;
var rec = Fortress.Hero.Arm2.Arm2Recording.Load(System.IO.Directory.GetFiles(@"D:\Metroidvany\tools\herosim\rec", "rec_20261209_REC_*_Arm2.txt")[0]);
foreach (var m in Fortress.Hero.Arm2.Arm2Mover.All) m.ResetPhase();
H.PlaceAtStart(rec.bodyPos, rec.bodyRot);
if (rec.frames.Count > 0 && rec.frames[0].lmb && !rec.frames[0].lmbDown) { var f0 = rec.frames[0]; f0.lmbDown = true; rec.frames[0] = f0; }
cam.SetView(rec.camYaw, rec.camPitch, rec.camDist);
var hitsBuf = new RaycastHit[64]; var ovBuf = new Collider[64];
System.Func<Vector3,Vector3,bool> blocked = (a,bp) => { var d=bp-a; float L=d.magnitude; int n=Physics.RaycastNonAlloc(a,d/L,hitsBuf,L,~0,QueryTriggerInteraction.Ignore); for(int i=0;i<n;i++) if(cam.Solid(hitsBuf[i].collider)) return true; return false; };
System.Func<Vector3,float> clearance = p => { float lo=0f, hi=0.6f; for(int k=0;k<10;k++){ float r=(lo+hi)/2; int n=Physics.OverlapSphereNonAlloc(p,r,ovBuf,~0,QueryTriggerInteraction.Ignore); bool any=false; for(int i=0;i<n;i++) if(cam.Solid(ovBuf[i])){any=true;break;} if(any) hi=r; else lo=r;} return lo; };
var terr = Terrain.activeTerrain;
float stopAt = STOPAT; float frameDt = Dt * 2f;
int fi = 0; float t = 0; bool lastL = false; int frames=0, occl=0, near=0, under=0, flips=0; bool prevOcc=false; float maxJ=0, minClr=9, maxRaise=0, minDist=9, maxAv=0, prevPN=-1, prevDN=0; Vector3 prevP = cam.transform.position;
while (fi < rec.frames.Count && (stopAt < 0 || t < stopAt)) {
  // собрать кадры записи в один кадр бота (frameDt): ход мыши суммой, кнопки — последние, нажатие — если было
  var agg = new Fortress.Hero.Arm2.Arm2InputFrame(); float acc = 0; bool down = false;
  while (fi < rec.frames.Count && acc < frameDt) { var f = rec.frames[fi++]; acc += f.dt; agg.delta += f.delta; agg.scroll += f.scroll; agg.pos = f.pos; agg.lmb = f.lmb; agg.rmb = f.rmb; agg.screenW = f.screenW; agg.screenH = f.screenH; down |= f.lmbDown; }
  agg.dt = frameDt; agg.lmbDown = down || (agg.lmb && !lastL); lastL = agg.lmb;
  H.FrameStep(agg); H.LateStep(agg.dt); stepM.Invoke(null, null); stepM.Invoke(null, null);
  t += frameDt; frames++;
  Vector3 p = cam.transform.position, fc = cam.Focus;
  if (frames > 1) maxJ = Mathf.Max(maxJ, (p - prevP).magnitude); prevP = p;
  bool occ = blocked(fc, p); if (occ) occl++; if (occ != prevOcc && frames > 1) flips++; prevOcc = occ;
  float th = terr.SampleHeight(p) + terr.transform.position.y; if (p.y < th) under++;
  float cl = clearance(p); minClr = Mathf.Min(minClr, cl); if (cl < 0.15f) near++;
  if (prevPN >= 0) maxAv = Mathf.Max(maxAv, Mathf.Abs(cam.DistanceNow-prevDN) + cam.DistanceNow*Mathf.Abs(cam.PitchNow-prevPN)*Mathf.Deg2Rad); prevPN = cam.PitchNow; prevDN = cam.DistanceNow;
  maxRaise = Mathf.Max(maxRaise, cam.PitchNow - cam.pitch); minDist = Mathf.Min(minDist, cam.DistanceNow);
}
if (stopAt < 0) Fortress.EditorTools.Platformer01Sim.End();
return $"REC avoid={AVOID} t={t:F2}s кадров(10мс)={frames} закрыт={100f*occl/Mathf.Max(1,frames):F1}% смен={flips} под_террейном={100f*under/Mathf.Max(1,frames):F1}% ближе0.15={100f*near/Mathf.Max(1,frames):F1}% мин_зазор={minClr:F2} скачок/кадр={maxJ*100:F1}см обход_скачок/кадр={maxAv*100:F1}см подъём_макс={maxRaise:F0}° дальность_мин={minDist:F2} тело={H.body.transform.position}";
