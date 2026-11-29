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

        /// <summary>ЗАМЕР ЕЗДЫ (точка 3): герой лежит на платформе j квадрата k без хвата (рука не трогает) — едет ли он с ней
        /// на 4v с Df, или его сбрасывает. Каждые 0.1 с — смещение тела от центра платформы. Падение — провал вернёт к началу.</summary>
        public static string Ride(int k, int j, float seconds, bool holdGrip, float speedMul = 1f, float brake = -1f)
        {
            string err = Platformer01Sim.Begin(); if (err != null) return err;
            var sb = new StringBuilder();
            try
            {
                var h = Fortress.Hero.Arm2.Arm2Hero.Live;
                foreach (var m in PfMover.All) if (m.loop != null) { m.loopSpeed = Pf02Layout.SquareSpeed * speedMul; m.brake = brake < 0f ? Pf02Layout.Df : brake; }
                foreach (var m in PfMover.All) m.ResetPhase();
                string name = $"квадрат {Pf02Layout.SquareNames[k]}: платформа {j + 1}";
                PfMover plat = null; foreach (var m in PfMover.All) if (m.name == name) plat = m;
                if (!plat) return "нет платформы " + name;
                Vector3 top = plat.Rb.position + Vector3.up * (Pf02Layout.PlatT * 0.5f);
                h.PlaceAtStart(top + Vector3.up * (Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + 0.005f), Quaternion.Euler(0f, 90f, 0f));
                // с хватом: сперва платформы почти стоят — кисть берётся (1.2 с), потом скорость замера и фаза с нуля
                // (платформа за это время сдвинулась на миллиметр — перестановка фазы без заметного скачка)
                if (holdGrip)
                {
                    float sp = plat.loopSpeed; foreach (var m in PfMover.All) if (m.loop != null) m.loopSpeed = 0.001f;
                    Vector3 hp = plat.Rb.position + Vector3.up * (Pf02Layout.PlatT * 0.5f) + Vector3.right * 0.12f;
                    Platformer01Sim.Hold(hp, 0.5f, false, Vector2.zero); Platformer01Sim.Hold(hp, 0.7f, true, Vector2.zero);
                    sb.Append($"  хват до старта: {h.state.gripped} ({(h.state.gripBody ? h.state.gripBody.name : "мир")})\n");
                    foreach (var m in PfMover.All) if (m.loop != null) { m.loopSpeed = sp; m.ResetPhase(); }
                }
                int falls0 = PfFallZone.Falls; float maxOff = 0f; int steps = Mathf.RoundToInt(seconds / 0.1f);
                for (int i = 0; i < steps; i++)
                {
                    Vector3 hand = plat.Rb.position + Vector3.up * (Pf02Layout.PlatT * 0.5f) + Vector3.right * 0.12f;
                    Platformer01Sim.Hold(holdGrip ? hand : h.arm.HandPos, 0.1f, holdGrip, Vector2.zero);
                    Vector3 off = h.body.Rb.position - (plat.Rb.position + Vector3.up * (Pf02Layout.PlatT * 0.5f + Fortress.Hero.Arm2.Arm2Body.Height * 0.5f));
                    float o = new Vector2(off.x, off.z).magnitude; maxOff = Mathf.Max(maxOff, o);
                    if (PfFallZone.Falls > falls0) { sb.Append($"  СБРОСИЛО за {i * 0.1f + 0.1f:F1} с (смещение до падения {maxOff:F2} м)\n"); break; }
                    if (i % 5 == 4) sb.Append($"  {i * 0.1f + 0.1f:F1} с: смещение от центра {o:F2} м, высота {off.y:+0.00;-0.00}\n");
                }
                sb.Insert(0, $"Езда на «{name}», {plat.loopSpeed / Pf02Layout.V:0.##}v = {plat.loopSpeed:F2} м/с, Df = {plat.brake:0.##}, {(holdGrip ? "держится рукой" : "без хвата")}: " +
                             $"{(PfFallZone.Falls > falls0 ? "УПАЛ" : "ДОЕХАЛ")}, макс. смещение {maxOff:F2} м (полплатформы {Pf02Layout.Plat * 0.5f:F2})\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e); }
            finally { Platformer01Sim.End(); }
            return sb.ToString();
        }

        /// <summary>ЗАМЕР ПОСАДКИ (точка 3): герой у края коридора лицом к провалу. Ждёт, пока платформа 1 левого квадрата
        /// будет в lead секундах от угла у входа, и делает один жест, как игрок: курсор на платформу, ЛКМ, «на себя».
        /// Удачно — через 2 с тело стоит на какой-нибудь платформе (луч вниз попал в PfMover).</summary>
        public static string Board(float[] leads, float pullSec = 1.4f)
        {
            string err = Platformer01Sim.Begin(); if (err != null) return err;
            var sb = new StringBuilder(); int ok = 0;
            try
            {
                var h = Fortress.Hero.Arm2.Arm2Hero.Live;
                PfMover plat = null; foreach (var m in PfMover.All) if (m.name == "квадрат левый: платформа 1") plat = m;
                Vector3 corner = Pf02Layout.SquareBL(0), up = Vector3.up * (Pf02Layout.PlatT * 0.5f);
                foreach (float lead in leads)
                {
                    foreach (var m in PfMover.All) m.ResetPhase();
                    int f0 = PfFallZone.Falls;
                    h.PlaceAtStart(Pf02Layout.Entry + Vector3.left * 0.2f + Vector3.up * (Fortress.Hero.Arm2.Arm2Body.Height * 0.5f + 0.005f), Quaternion.Euler(0f, 90f, 0f));
                    Platformer01Sim.Hold(h.arm.HandPos, 0.5f, false, Vector2.zero);
                    // ждать: платформа подъезжает к углу у входа (идёт по низу справа налево — последний отрезок обхода)
                    float waited = 0f;
                    while (waited < 8f)
                    {
                        Vector3 p = plat.Rb.position + up; float d = Vector3.Distance(p, corner);
                        bool arriving = Vector3.Dot(plat.Velocity, corner - p) > 0f;
                        if (arriving && d <= Mathf.Max(0.02f, plat.Velocity.magnitude * lead)) break;
                        Platformer01Sim.Hold(h.arm.HandPos, 0.02f, false, Vector2.zero); waited += 0.02f;
                    }
                    // жест: курсор ведёт за платформой (игрок держит курсор на ней), ЛКМ, «на себя»
                    for (int i = 0; i < 15; i++) Platformer01Sim.Hold(plat.Rb.position + up, 0.02f, i > 4, Vector2.zero);
                    bool gripped = h.state.gripped; string on = h.state.gripBody ? h.state.gripBody.name : "мир";
                    int pullN = Mathf.Max(1, Mathf.RoundToInt(pullSec / 0.04f)); for (int i = 0; i < pullN; i++) Platformer01Sim.Hold(plat.Rb.position + up, 0.04f, true, new Vector2(0f, -3f * 1.4f / pullSec));
                    Platformer01Sim.Hold(h.arm.HandPos, 0.3f, false, Vector2.zero);
                    Platformer01Sim.Hold(h.arm.HandPos, 2f, false, Vector2.zero);
                    string under = "ничего";
                    if (Physics.Raycast(h.body.Rb.position, Vector3.down, out RaycastHit hit, 0.4f, ~(1 << LayerMask.NameToLayer("HeroArm")), QueryTriggerInteraction.Ignore))
                        under = hit.collider.name;
                    bool good = under.StartsWith("квадрат");
                    if (good) ok++;
                    sb.Append($"  упреждение {lead:F2} с: хват {gripped} ({on}), через 2 с под телом — {under}{(PfFallZone.Falls > f0 ? " (падал в провал)" : "")}{(good ? " — ЕДЕТ" : "")}\n");
                }
                sb.Insert(0, $"Посадка с края коридора на платформу (скорость {plat.loopSpeed:F2} м/с, Df {plat.brake}, пауза на углу {plat.cornerPause} с, тяга {pullSec:F1} с): удачно {ok} из {leads.Length}\n");
            }
            catch (System.Exception e) { sb.Append("ошибка: " + e); }
            finally { Platformer01Sim.End(); }
            return sb.ToString();
        }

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
