using UnityEngine; using Fortress.Hero.Arm2; using Fortress.Platformer; using System.Linq;
public static class B3View
{
    static string V(float dyaw, float pitch, float dist) { if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; h.cam.SetView(h.body.Yaw(0f) + dyaw, pitch, dist); return "вид"; }
    public static string High() => V(0f, 62f, 6.5f);
    public static string Side() => V(70f, 28f, 4.2f);
    public static string Back() => V(180f, 55f, 7.5f);
    public static string Top() => V(0f, 84f, 8f);
}
