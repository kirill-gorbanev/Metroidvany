using System.Linq; using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
public static class B3Start
{
    static string Info()
    {
        var h = Arm2Hero.Live; Vector3 p = h.body.Rb.position; var rocks = GameObject.Find("Гора: камни-зацепы").GetComponentsInChildren<Collider>();
        var st = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Include).First(c => c.title == "Старт");
        return "тело " + p.ToString("F2") + " скорость " + h.body.Rb.linearVelocity.magnitude.ToString("F2") + " | до ближайшего камня (поверхность) " + rocks.Min(c => Vector3.Distance(c.ClosestPoint(p), p)).ToString("F2") + " м | отметка «Старт»: возврат " + st.spawn.ToString("F2") + ", флажок " + st.transform.position.ToString("F2") + ", от тела до точки возврата " + Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(st.spawn.x, 0, st.spawn.z)).ToString("F2") + " м | последняя отметка: " + (PfRun.Last ? PfRun.Last.title : "нет");
    }
    public static string Read() => !Application.isPlaying ? "не в Play" : Info();
    public static string Away() { if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; PfRobotBreak.Ignore(2f); h.PlaceAtStart(new Vector3(-3f, 0.6f, 6.5f), Quaternion.identity); Physics.SyncTransforms(); return "унесён в загон"; }
    public static string Return() { if (!Application.isPlaying) return "не в Play"; PfRun.ReturnToCheckpoint(); return "возврат к отметке вызван"; }
}
