using System.Linq;
var sc = UnityEngine.Object.FindAnyObjectByType<Fortress.Hero.Arm2.Arm2Camera>();
var heroRoot = sc.target.transform.root;
var inv = System.Globalization.CultureInfo.InvariantCulture;
System.Func<string,float> F = s => float.Parse(s, inv);
var go = new GameObject("cam probe"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Fortress.Hero.Arm2.Arm2Camera>(); cam.target = sc.target;
cam.minPitch=sc.minPitch; cam.maxPitch=sc.maxPitch; cam.minDistance=sc.minDistance; cam.lookHeight=sc.lookHeight;
var hitsBuf = new RaycastHit[64]; var ovBuf = new Collider[64];
System.Func<Vector3,Vector3,bool> blocked = (a,bp) => { var d=bp-a; float L=d.magnitude; int n=Physics.RaycastNonAlloc(a,d/L,hitsBuf,L,~0,QueryTriggerInteraction.Ignore); for(int i=0;i<n;i++) if(cam.Solid(hitsBuf[i].collider)) return true; return false; };
System.Func<Vector3,float> clearance = p => { float lo=0f, hi=0.6f; for(int k=0;k<10;k++){ float r=(lo+hi)/2; int n=Physics.OverlapSphereNonAlloc(p,r,ovBuf,~0,QueryTriggerInteraction.Ignore); bool any=false; for(int i=0;i<n;i++) if(cam.Solid(ovBuf[i])){any=true;break;} if(any) hi=r; else lo=r;} return lo; };
var terr = Terrain.activeTerrain;
var flags = UnityEngine.Object.FindObjectsByType<Fortress.Platformer.PfCheckpoint>().Select(x=>x.GetComponent<Collider>()).Where(x=>x && !x.isTrigger).ToList(); foreach (var fc in flags) fc.isTrigger = true; // в игре флажки — триггеры
Physics.SyncTransforms();
var sb = new System.Text.StringBuilder();
string dir = @"D:\Metroidvany\tools\herosim\rec";
var only = new string[]{};
foreach (bool avoid in new[]{false,true}) {
 sb.AppendLine(avoid ? "--- ПОСЛЕ (обход)" : "--- ДО");
 cam.avoidSolids = avoid;
 foreach (var txt in System.IO.Directory.GetFiles(dir, "rec_20261209_*_Arm2.txt").OrderBy(x=>x)) {
  string id = System.IO.Path.GetFileName(txt).Substring(13,6); if (only.Length>0 && !only.Contains(id)) continue;
  var st = System.IO.File.ReadAllLines(txt.Replace(".txt","_state.csv")).Skip(1).Select(l=>l.Split(';')).ToArray();
  var lines = System.IO.File.ReadAllLines(txt); var h = lines[0].Split('|'); var c5=h[5].Split(' ');
  float yaw=F(c5[0]); cam.pitch=F(c5[1]); cam.distance=F(c5[2]);
  int si=0; float t=0; Vector3 focus=Vector3.zero; float lastBY=0; bool first=true;
  int frames=0, occl=0, under=0, near=0, flips=0; bool prevOcc=false; float maxDepth=0, minClr=9;
  float maxJ60=0, winT=0; Vector3 winP=Vector3.zero; float maxRaise=0, minDist=9, maxAv=0, prevPN=-1, prevDN=0; var pitchLog = new System.Collections.Generic.List<float>();
  for (int i=1;i<lines.Length;i++){ var c=lines[i].Split(';'); if(c.Length<9) continue;
    float dt=F(c[0]); t+=dt; int b=int.Parse(c[5],inv); float dy=F(c[4]); int sh=int.Parse(c[8],inv);
    while(si<st.Length-1 && F(st[si+1][0])<=t) si++;
    var r=st[si]; Vector3 bp=new Vector3(F(r[1]),F(r[2]),F(r[3])); float by=F(r[4]);
    Vector3 want=bp+Vector3.up*cam.lookHeight;
    if(first){focus=want; lastBY=by;}
    if((b&4)!=0) cam.pitch=Mathf.Clamp(cam.pitch-dy*(1080f/Mathf.Max(1,sh))*cam.pitchSpeed,cam.minPitch,cam.maxPitch);
    yaw+=Mathf.DeltaAngle(lastBY,by); lastBY=by;
    focus=Vector3.Lerp(focus,want,1f-Mathf.Exp(-cam.follow*dt));
    cam.ProbeStep(focus, yaw, dt, first);
    Vector3 p=cam.transform.position;
    if(first){winP=p; winT=0;} first=false;
    winT+=dt; if(winT>=1f/60f){ maxJ60=Mathf.Max(maxJ60,(p-winP).magnitude); winP=p; winT=0; }
    frames++;
    bool occ = blocked(focus,p); if(occ) occl++; if(occ!=prevOcc && frames>1) flips++; prevOcc=occ;
    float th=terr.SampleHeight(p)+terr.transform.position.y; if(p.y<th){under++; maxDepth=Mathf.Max(maxDepth,th-p.y);}
    float cl=clearance(p); minClr=Mathf.Min(minClr,cl); if(cl<0.15f) near++;
    if(prevPN>=0) maxAv=Mathf.Max(maxAv, Mathf.Abs(cam.DistanceNow-prevDN) + cam.DistanceNow*Mathf.Abs(cam.PitchNow-prevPN)*Mathf.Deg2Rad); prevPN=cam.PitchNow; prevDN=cam.DistanceNow;
    maxRaise=Mathf.Max(maxRaise,cam.PitchNow-cam.pitch); minDist=Mathf.Min(minDist,cam.DistanceNow);
  }
  sb.AppendLine($"{id} кадров={frames} закрыт={100f*occl/frames:F1}% смен={flips} под_террейном={100f*under/frames:F1}% (до {maxDepth:F2} м) ближе0.15={100f*near/frames:F1}% мин_зазор={minClr:F2} скачок/кадр60={maxJ60*100:F1}см обход_скачок/кадр={maxAv*100:F1}см подъём_макс={maxRaise:F0}° дальность_мин={minDist:F2}");
 }
}
UnityEngine.Object.DestroyImmediate(go); foreach (var fc in flags) fc.isTrigger = false; Physics.SyncTransforms();
return sb.ToString();
