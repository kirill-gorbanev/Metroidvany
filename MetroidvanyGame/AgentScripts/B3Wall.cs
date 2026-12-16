using System.Linq; using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
public static class B3Wall
{
    // Только в Play: герой вплотную к фасаду снаружи (0.35 м от стены), потом читается, скрыта ли обшивка.
    public static string Put()
    {
        if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; var shell = Object.FindAnyObjectByType<PfShopShell>(); if (!h || !h.body || !shell) return "нет героя или обшивки";
        Transform s = shell.transform; Vector3 p = s.TransformPoint(new Vector3(1.2f, 0.25f, 1.6f + 1.3f));
        PfRobotBreak.Ignore(2f); h.PlaceAtStart(p, s.rotation * Quaternion.Euler(0, 180, 0)); Physics.SyncTransforms(); if (h.cam) h.cam.ResetView();
        return "у фасада снаружи " + p.ToString("F1");
    }
    public static string Read() { if (!Application.isPlaying) return "не в Play"; var s = Object.FindAnyObjectByType<PfShopShell>(); var shop = Object.FindAnyObjectByType<PfBodyShop>(); return "в доме=" + PfShopShell.Inside + " скрыто деталей=" + s.HiddenCount + " | коллайдеров у предметов Prop_: " + shop.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Prop_")).Count(t => t.GetComponentInChildren<Collider>()) + " из " + shop.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Prop_")) + " | финал=" + PfDemoEnd.Ended + " деньги=" + PfBodyShop.Money + " дверь открыта=" + PfOpening.DoorOpen + " timeScale=" + Time.timeScale; }
    public static string Restart() { if (!Application.isPlaying) return "не в Play"; PfPause.RestartRun(); return "рестарт вызван"; }
}
