using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>Сборка «Платформер 01» под Windows (2026-11-28; задание: «пункт меню сборки — билд собирает автор»).
    /// Только одна сцена (Platformer01), папка D:\Metroidvany\builds\platformer01\ и zip рядом. ProjectSettings не трогает:
    /// название, версия и значок — как в проекте (автор: «название, версию, значок не трогать»). Отладка героя (F1, F9) остаётся.</summary>
    public static class Platformer01Build
    {
        const string OutDir = "D:/Metroidvany/builds/platformer01";
        const string ExeName = "Platformer01.exe";

        [MenuItem("Fortress/Platformer/Собрать билд Windows (Платформер 01)")]
        public static void BuildWindows()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Pf01] сборка: выйди из Play"); return; }
            Directory.CreateDirectory(OutDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { Platformer01Builder.ScenePath },
                locationPathName = Path.Combine(OutDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport rep = BuildPipeline.BuildPlayer(opts);
            if (rep.summary.result != BuildResult.Succeeded) { Debug.LogError($"[Pf01] сборка не удалась: {rep.summary.result}, ошибок {rep.summary.totalErrors}"); return; }
            string zip = OutDir + ".zip";
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(OutDir, zip, System.IO.Compression.CompressionLevel.Optimal, false);
            Debug.Log($"[Pf01] билд готов: {opts.locationPathName} ({rep.summary.totalSize / (1024 * 1024)} МБ), zip: {zip}");
            EditorUtility.RevealInFinder(zip);
        }
    }
}
