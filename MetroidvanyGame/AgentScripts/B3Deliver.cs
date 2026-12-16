using UnityEngine; using Fortress.Platformer;
public static class B3Deliver
{
    // Только в Play: как -startAtShop — тело альпиниста кладётся в зону «на лечение» (без клика по финальным кнопкам).
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play"; var c = PfClimber.Live; var s0 = Object.FindAnyObjectByType<PfBodyShop>(); if (!c || !s0) return "нет альпиниста или приёмной";
        var z0 = s0.dropoffs[0].zone; Vector3 p = z0.transform.TransformPoint(z0.center) + Vector3.up * 0.4f; c.PlaceRest(p, Quaternion.identity);
        return "тело положено в зону «" + s0.dropoffs[0].name + "» " + p.ToString("F1");
    }
}
