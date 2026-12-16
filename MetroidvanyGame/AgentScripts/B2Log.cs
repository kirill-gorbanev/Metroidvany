using Fortress.Platformer;
using UnityEngine;
public static class B2Log
{
    public static string Run()
    {
        if (!Application.isPlaying) return "не в Play";
        var ml = Object.FindAnyObjectByType<Fortress.Sound.MusicLayers>(); var lift = Object.FindAnyObjectByType<PfLift>();
        return "код: " + PfRunLog.Code() + " | управление с " + PfRunLog.ControlAt.ToString("F1") + " с | музыка farCross " + (ml ? ml.farCross.ToString() : "нет") + " | подъёмник в радио=" + (lift ? lift.InRadio.ToString() : "нет");
    }
}
