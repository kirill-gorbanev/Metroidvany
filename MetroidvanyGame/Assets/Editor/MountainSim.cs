using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>БОТ среза «Гора 01»: тот же ползун, что в уровнях 01–02 (Platformer01Sim.RunRoute — настоящий ввод: курсор,
    /// ЛКМ, жест «на себя»), участки — MountainLayout.Sections. Считает жесты на участок против подсчёта автора.
    /// Отчёт: tools/herosim/out/mountain_sections.txt. Только в Play со сценой Mountain01.</summary>
    public static class MountainSim
    {
        [MenuItem("Fortress/Mountain/Бот: статичные участки (в Play)")]
        public static void SectionsMenu() { Debug.Log(Sections()); }

        public static string Sections(float maxSeconds = 90f)
        {
            var sb = new StringBuilder(); var table = new StringBuilder();
            table.Append("| Участок | Жестов (бот) | Шагов по автору | Время бота, с | Итог |\n|---|---|---|---|---|\n");
            foreach (var s in MountainLayout.Sections())
            {
                Vector3 d = s.route[0] - s.start; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                var z = new Pf01Layout.Zone { name = s.name, start = s.start, yaw = yaw, route = s.route };
                string r = Platformer01Sim.RunRoute(z, s.route, s.name, -1, maxSeconds);
                sb.Append(r).Append('\n');
                var m = Regex.Match(r, @"(ПРОЙДЕНА|НЕ ПРОЙДЕНА) за (\d+) с.*?жестов (\d+)");
                if (m.Success) table.Append($"| {s.name} | {m.Groups[3].Value} | {(s.authorMoves > 0 ? s.authorMoves.ToString("0.#") : "—")} | {m.Groups[2].Value} | {m.Groups[1].Value} |\n");
                else table.Append($"| {s.name} | ? | | | {r.Split('\n')[0]} |\n");
            }
            string all = table + "\n" + sb;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/herosim/out"));
            Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "mountain_sections.txt"), all, Encoding.UTF8);
            return table.ToString();
        }
    }
}
