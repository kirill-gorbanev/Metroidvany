using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Fortress.Platformer;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>БОТ уровня «Платформер 02»: тот же ползун, что в первом уровне (Platformer01Sim.RunRoute — настоящий ввод:
    /// курсор, ЛКМ, жест «на себя»), маршруты — из Pf02Layout. Считает движения (жесты) на каждый блок и сравнивает
    /// с подсчётом автора. Отчёт: tools/herosim/out/pf02_blocks.txt. Только в Play со сценой Platformer02.</summary>
    public static class Platformer02Sim
    {
        static Pf01Layout.Zone Zone(int block, out Vector3[] route)
        {
            route = Pf02Layout.Route(block, out Vector3 start);
            // лицом — к первой точке блока
            Vector3 d = route[0] - start; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return new Pf01Layout.Zone { name = Pf02Layout.BlockNames[block], start = start, yaw = yaw, route = route };
        }

        [MenuItem("Fortress/Platformer/Бот уровня 02: статичные блоки (в Play)")]
        public static void BlocksMenu() { Debug.Log(Blocks(1, Pf02Layout.LastStaticBlock)); }

        public static string Blocks(int from, int to)
        {
            var sb = new StringBuilder(); var table = new StringBuilder();
            table.Append("| Блок | Движений (бот) | По автору | Время бота, с | Итог |\n|---|---|---|---|---|\n");
            for (int b = from; b <= to; b++)
            {
                var z = Zone(b, out var route);
                string r = Platformer01Sim.RunRoute(z, route, z.name, -1, 120f);
                sb.Append(r).Append('\n');
                var m = Regex.Match(r, @"(ПРОЙДЕНА|НЕ ПРОЙДЕНА) за (\d+) с.*?жестов (\d+)");
                float am = Pf02Layout.AuthorMoves[b];
                if (m.Success) table.Append($"| {z.name} | {m.Groups[3].Value} | {(am > 0 ? am.ToString("0.#") : "—")} | {m.Groups[2].Value} | {m.Groups[1].Value} |\n");
                else table.Append($"| {z.name} | ? | | | {r.Split('\n')[0]} |\n");
            }
            string all = table + "\n" + sb;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/herosim/out"));
            Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "pf02_blocks.txt"), all, Encoding.UTF8);
            return table.ToString();
        }
    }
}
