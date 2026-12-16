using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
// Только чтение, только в Play: где метка цели и как глубоко цель относительно плоскости камеры.
public static class B3Mark
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play";
        var h = Arm2Hero.Live; var c = PfClimber.Live; if (!h || !h.body || !c) return "героя ещё нет";
        var cam = h.cam ? h.cam.GetComponent<Camera>() : Camera.main;
        Vector3 t = c.Center + Vector3.up * 0.5f, v = cam.transform.InverseTransformPoint(t), sp = cam.WorldToScreenPoint(t);
        return "intro=" + PfOpening.Playing + " ready=" + PfOpening.Ready + " метка " + PfOpening.MarkPos + " экран " + Screen.width + "x" + Screen.height + " | цель в осях камеры " + v.ToString("F2") + " угол к оси взгляда " + Vector3.Angle(cam.transform.forward, t - cam.transform.position).ToString("F1") + "° | старая формула: sp=" + sp.ToString("F0");
    }
}
