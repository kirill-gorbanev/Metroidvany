using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2; using System.Linq;
public static class B3Pos
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play";
        var h = Arm2Hero.Live; if (!h || !h.body) return "героя ещё нет";
        var f = Object.FindObjectsByType<PfCheckpoint>(FindObjectsInactive.Exclude).First(c => c.title == "Начало тропы").spawn;
        Vector3 p = h.body.Rb.position, d = f - p; d.y = 0f;
        return "t=" + Time.time.ToString("F1") + " тело " + p.ToString("F2") + " до флажка по горизонтали " + d.magnitude.ToString("F2") + " скорость " + h.body.Rb.linearVelocity.magnitude.ToString("F2") + " наклон тела " + Vector3.Angle(h.body.Rb.rotation * Vector3.up, Vector3.up).ToString("F0") + "° intro=" + PfOpening.Playing + " ready=" + PfOpening.Ready;
    }
}
