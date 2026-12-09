var H = Fortress.Hero.Arm2.Arm2Hero.Live; string err = Fortress.EditorTools.Platformer01Sim.Begin(); if (err != null) return err;
H.cam.avoidSolids = AVOID;
H.PlaceAtStart(new Vector3(0.023f, 10.75f, 25.5f), Quaternion.Euler(0, 137f, 0)); H.cam.SetView(137f, 40f, 2.6f);
var B = H.body.transform; Vector3 c() { var f = B.forward; f.y = 0; return B.position + f.normalized; }
Fortress.EditorTools.Platformer01Sim.Hold(c(), 0.5f, false, Vector2.zero);
for (int k=0;k<40;k++) { var f0 = new Fortress.Hero.Arm2.Arm2InputFrame{ rmb=true, delta=new Vector2(0, 6f), screenH=1080, dt=0.02f }; H.cam.Step(0f, f0); Fortress.EditorTools.Platformer01Sim.Hold(c(), 0.02f, false, Vector2.zero); }
Fortress.EditorTools.Platformer01Sim.Hold(c(), 1.0f, false, Vector2.zero);
return $"cam={H.cam.transform.position} pitchNow={H.cam.PitchNow:F0} dist={H.cam.DistanceNow:F2}";
