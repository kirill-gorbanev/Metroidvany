// В Play: герой рядом с альпинистом (как подходит игрок), крюк — как по F (PfClimber.Hook)
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; if (!h || !h.body || !h.body.Rb) return "hero not started";
var cl = Fortress.Platformer.PfClimber.Live; if (!cl) return "no climber";
UnityEngine.Application.runInBackground = true;
var rbs = cl.GetComponentsInChildren<UnityEngine.Rigidbody>(); UnityEngine.Vector3 com = UnityEngine.Vector3.zero; float m = 0f; foreach (var r in rbs) { com += r.worldCenterOfMass * r.mass; m += r.mass; } com /= m;
UnityEngine.Vector3 side = cl.transform.right; side.y = 0f; side.Normalize();
UnityEngine.Vector3 p = com + side * 0.55f; p.y = com.y + 0.05f;
if (UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * 1f, UnityEngine.Vector3.down, out var hit, 3f, ~0, UnityEngine.QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(cl.transform)) p.y = hit.point.y + Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + 0.01f;
h.PlaceAtStart(p, UnityEngine.Quaternion.LookRotation(-side));
bool ok = cl.Hook();
return $"герой {p:F2}, альпинист (центр масс) {com:F2}, Hook()={ok}, в досягаемости {cl.InRange}";
