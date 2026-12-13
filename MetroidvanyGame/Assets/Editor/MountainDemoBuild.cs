using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>Сборка демо «Гора 01» для itch.io: Windows x64, Mono, без Development Build, одна сцена Mountain01.
    /// Список сцен задан здесь явно — EditorBuildSettings и ProjectSettings не трогаются. Вывод вне git:
    /// D:\MetroidvanyBuilds\Mountain01_demo_ГГГГММДД\Mountain01.exe (zip рядом делает скрипт снаружи).
    /// В сборке пресет «Слабое устройство» по умолчанию (MountainDevicePreset, PlayerPrefs), переключение — пауза → «Графика».</summary>
    public static class MountainDemoBuild
    {
        public const string Scene = "Assets/Scenes/Mountain01.unity";
        public const string Root = "D:/MetroidvanyBuilds";

        [MenuItem("Fortress/Сборка/Демо Гора 01 (Windows)")]
        public static void BuildMenu() => Debug.Log(Build(System.DateTime.Now.ToString("yyyyMMdd")));

        public static string Build(string stamp)
        {
            if (EditorApplication.isPlaying) return "в Play — сборка не запущена";
            string dir = $"{Root}/Mountain01_demo_{stamp}";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var opt = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                locationPathName = $"{dir}/Mountain01.exe",
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opt);
            var s = report.summary;
            return $"{s.result}: {s.outputPath}, {s.totalSize / 1048576f:F0} МБ, {s.totalTime.TotalMinutes:F1} мин, ошибок {s.totalErrors}, предупреждений {s.totalWarnings}";
        }
    }
}
