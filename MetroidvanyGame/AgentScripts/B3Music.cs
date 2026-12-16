using System.Linq; using UnityEngine; using Fortress.Sound; using Fortress.Hero.Arm2; using Fortress.Platformer;
public static class B3Music
{
    public static string Read()
    {
        if (!Application.isPlaying) return "не в Play"; var m = Object.FindAnyObjectByType<MusicLayers>(); if (!m) return "нет музыки";
        return "слышно дорожек: " + m.Audible + " | " + string.Join("; ", m.GetComponentsInChildren<AudioSource>().Where(a => a.name.StartsWith("музыка")).Select(a => a.name + " громк " + a.volume.ToString("F2") + " срез " + a.GetComponent<AudioHighPassFilter>().cutoffFrequency.ToString("F0") + " Гц")) + " | активность " + m.Activity.ToString("F2") + " опасность " + m.Danger.ToString("F2");
    }
    // имитация движения: телу задаётся скорость (как при ползании), чтобы «активность» выросла
    public static string Move() { if (!Application.isPlaying) return "не в Play"; var h = Arm2Hero.Live; PfRobotBreak.Ignore(3f); h.body.Rb.linearVelocity = h.body.Rb.rotation * Vector3.forward * 1.2f; return "толчок"; }
}
