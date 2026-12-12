// В Play, альпинист на спине: лучи камеры героя на каждую часть альпиниста — что видит курсор героя (Arm2Intent.FirstSurface,
// код героя не трогается) и что лежит на луче в физике
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live; if (!h || !cl || !cl.Seated) return "альпинист не на спине";
var cam = h.intent.cam; int rays = 0, physHit = 0, cursorOnClimber = 0; var sb = new System.Text.StringBuilder();
foreach (var c in cl.GetComponentsInChildren<UnityEngine.Collider>())
{
    var ray = new UnityEngine.Ray(cam.transform.position, (c.bounds.center - cam.transform.position).normalized); rays++;
    bool phys = false; foreach (var hh in UnityEngine.Physics.RaycastAll(ray, 60f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) if (hh.collider.transform.IsChildOf(cl.transform)) phys = true;
    if (phys) physHit++;
    bool any = h.intent.FirstSurface(ray, 60f, out var hit); bool onCl = any && hit.collider.transform.IsChildOf(cl.transform); if (onCl) cursorOnClimber++;
    sb.Append($"  {c.name}: на луче в физике {(phys ? "да" : "нет")}, курсор видит: {(any ? hit.collider.name : "ничего")}\n");
}
return $"лучей {rays}, альпинист на луче в физике {physHit}, курсор попал в альпиниста {cursorOnClimber}\n" + sb;
