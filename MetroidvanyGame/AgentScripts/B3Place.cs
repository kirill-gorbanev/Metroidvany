using UnityEngine; using Fortress.Platformer; using Fortress.Hero.Arm2;
public static class B3Place
{
    // Только в Play: поставить героя на старую точку старта в загоне (сцена не меняется).
    public static string Pen()
    {
        if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; if (!h || !h.body) return "героя ещё нет";
        PfRobotBreak.Ignore(2f); h.PlaceAtStart(new Vector3(-1.17f, 0.55f, 8.0f), Quaternion.identity); Physics.SyncTransforms(); if (h.cam) h.cam.ResetView();
        return "в загоне";
    }
}
