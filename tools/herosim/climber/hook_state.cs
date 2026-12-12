if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var h = Fortress.Hero.Arm2.Arm2Hero.Live; var cl = Fortress.Platformer.PfClimber.Live; if (!h || !cl) return "нет героя или альпиниста";
var rbs = cl.GetComponentsInChildren<UnityEngine.Rigidbody>(); UnityEngine.Vector3 com = UnityEngine.Vector3.zero; float m = 0f; float vmax = 0f; foreach (var r in rbs) { com += r.worldCenterOfMass * r.mass; m += r.mass; vmax = UnityEngine.Mathf.Max(vmax, r.linearVelocity.magnitude); } com /= m;
var hb = h.body.Rb; var loc = UnityEngine.Quaternion.Inverse(hb.rotation) * (com - hb.position);
return $"hooked {cl.Hooked} seated {cl.Seated} угол {cl.PullAngle:F1}° предел {cl.PullLimit:F3} срывов {cl.Breaks} пик силы {cl.PeakForce:F0} Н | центр масс альпиниста в осях героя {loc:F3} | скорость сегментов до {vmax:F2} м/с | тело героя {hb.position:F2}, наклон {UnityEngine.Vector3.Angle(hb.rotation * UnityEngine.Vector3.up, UnityEngine.Vector3.up):F1}°";
