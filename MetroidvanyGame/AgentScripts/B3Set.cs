using System.Reflection; using UnityEngine; using Fortress.Platformer; using Fortress.Rendering; using Fortress.Sound;
// Только в Play: переключает настройки теми же функциями, что кнопки паузы, и читает состояние.
public static class B3Set
{
    static string No => Application.isPlaying ? null : "не в Play";
    static void Tab(int i) { var p = Object.FindAnyObjectByType<PfPause>(); typeof(PfPause).GetField("tab", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, i); }
    public static string Tab0() { if (No != null) return No; Tab(0); return "вкладка 0"; }
    public static string Tab1() { if (No != null) return No; Tab(1); return "вкладка 1"; }
    public static string Tab2() { if (No != null) return No; Tab(2); return "вкладка 2"; }
    public static string Tab3() { if (No != null) return No; Tab(3); return "вкладка 3"; }
    public static string LangRu() { if (No != null) return No; PfText.Select(0); return "ru"; }
    public static string LangEn() { if (No != null) return No; PfText.Select(1); return "en"; }
    public static string LangZh() { if (No != null) return No; PfText.Select(2); return "zh"; }
    public static string Fps30() { if (No != null) return No; PfSettings.SetFps(30); return "30"; }
    public static string Fps60() { if (No != null) return No; PfSettings.SetFps(60); return "60"; }
    public static string CloudsOff() { if (No != null) return No; PfSettings.SetClouds(false); PfSettings.SetParticles(false); return "облака и снег выкл"; }
    public static string CloudsOn() { if (No != null) return No; PfSettings.SetClouds(true); PfSettings.SetParticles(true); return "облака и снег вкл"; }
    public static string Vol() { if (No != null) return No; PfSettings.SetVolumes(0.3f, 0.5f, 0.8f); PfSettings.SaveVolumes(); return "громкости 0.3/0.5/0.8"; }
    public static string Vol1() { if (No != null) return No; PfSettings.SetVolumes(1f, 1f, 1f); PfSettings.SaveVolumes(); return "громкости 1/1/1"; }
    public static string Bench() { if (No != null) return No; PfSettings.Live.RunBench(); return "замер запущен"; }
    static int f0; static float t0;
    public static string Read()
    {
        if (No != null) return No; var a = Object.FindAnyObjectByType<MountainAtmosphere>(); var d = MountainDevicePreset.Live;
        float fps = t0 > 0f ? (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0) : 0f; f0 = Time.frameCount; t0 = Time.realtimeSinceStartup;
        return $"targetFrameRate={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} кадров/с с прошлого чтения={fps:F0} | качество={(d ? d.device.ToString() : "нет")} облака={(a ? a.cloudsBelow + "/" + a.borderMist : "нет")} снег={(a ? a.snow + "/" + a.wind : "нет")} | громкость {MountainSound.MusicLevel}/{MountainSound.AmbienceLevel}/{MountainSound.SfxLevel} | язык {PfText.Codes[PfText.Lang]} | замер идёт={PfSettings.BenchRunning} итог: {PfSettings.BenchText()} | {PfText.Coverage()}";
    }
}
