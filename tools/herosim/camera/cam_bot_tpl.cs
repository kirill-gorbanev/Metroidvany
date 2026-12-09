if (!UnityEditor.EditorApplication.isPlaying) return "не Play";
var H = Fortress.Hero.Arm2.Arm2Hero.Live;
var sb = new System.Text.StringBuilder();
foreach (bool avoid in new[]{false, true}) {
 string err = Fortress.EditorTools.Platformer01Sim.Begin(); if (err != null) return err;
 var cam = H.cam; cam.avoidSolids = avoid;
 var hitsBuf = new RaycastHit[64]; var ovBuf = new Collider[64];
 System.Func<Vector3,Vector3,bool> blocked = (a,bp) => { var d=bp-a; float L=d.magnitude; int n=Physics.RaycastNonAlloc(a,d/L,hitsBuf,L,~0,QueryTriggerInteraction.Ignore); for(int i=0;i<n;i++) if(cam.Solid(hitsBuf[i].collider)) return true; return false; };
 System.Func<Vector3,float> clearance = p => { float lo=0f, hi=0.6f; for(int k=0;k<10;k++){ float r=(lo+hi)/2; int n=Physics.OverlapSphereNonAlloc(p,r,ovBuf,~0,QueryTriggerInteraction.Ignore); bool any=false; for(int i=0;i<n;i++) if(cam.Solid(ovBuf[i])){any=true;break;} if(any) hi=r; else lo=r;} return lo; };
 var terr = Terrain.activeTerrain;
 H.PlaceAtStart(new Vector3(PX), Quaternion.Euler(0, YAW, 0)); cam.SetView(YAW, PITCH, 2.6f);
 int frames=0, occl=0, near=0, under=0, flips=0; bool prevOcc=false; float maxJ=0, minClr=9, maxRaise=0, minDist=9; Vector3 prevP = cam.transform.position; float maxAv=0, prevPN=-1, prevDN=0; float t=0;
 System.Action<Vector3,float,bool,Vector2> hold = (c, sec, l, d) => {
  for (float s = 0; s < sec - 1e-4f; s += 0.02f) {
   Fortress.EditorTools.Platformer01Sim.Hold(c, 0.02f, l, d); t += 0.02f; frames++;
   Vector3 p = cam.transform.position, fc = cam.Focus;
   if (frames > 1) maxJ = Mathf.Max(maxJ, (p - prevP).magnitude); prevP = p;
   bool occ = blocked(fc, p); if (occ) occl++; if (occ != prevOcc && frames > 1) flips++; prevOcc = occ;
   if (p.y < terr.SampleHeight(p) + terr.transform.position.y) under++;
   float cl = clearance(p); minClr = Mathf.Min(minClr, cl); if (cl < 0.15f) near++;
   if (prevPN >= 0) maxAv = Mathf.Max(maxAv, Mathf.Abs(cam.DistanceNow-prevDN) + cam.DistanceNow*Mathf.Abs(cam.PitchNow-prevPN)*Mathf.Deg2Rad); prevPN = cam.PitchNow; prevDN = cam.DistanceNow;
   maxRaise = Mathf.Max(maxRaise, cam.PitchNow - cam.pitch); minDist = Mathf.Min(minDist, cam.DistanceNow);
  } };
 Vector3 B() => H.body.transform.position;
 Vector3 Fwd() { var f = H.body.transform.forward; f.y = 0; return f.normalized; }
 SCRIPT
 Fortress.EditorTools.Platformer01Sim.End();
 sb.AppendLine($"NAME обход={avoid} {t:F1}с кадров(20мс)={frames} закрыт={100f*occl/frames:F1}% смен={flips} под_террейном={100f*under/frames:F1}% ближе0.15={100f*near/frames:F1}% мин_зазор={minClr:F2} скачок/кадр20мс={maxJ*100:F1}см обход_скачок={maxAv*100:F1}см подъём_макс={maxRaise:F0}° дальность_мин={minDist:F2} тело={B()}");
}
return sb.ToString();
