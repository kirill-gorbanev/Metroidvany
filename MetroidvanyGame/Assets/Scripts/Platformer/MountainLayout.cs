using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ГОРА 01 — данные среза (одни для сборщика и бота). Схема автора из эпизода 9 (Figma «Метроидвания», Frame 6,
    /// узел 1201:449: верхний ряд — вид сверху, нижний — вид сбоку), план и ответы автора — design/mountain_01.md.
    ///
    /// Единицы автора: место тела = одно движение рукой ≈ M = 0.33 м, ход V = 0.66 м/с (как Pf02Layout).
    /// Масштаб схемы: сыпучка «на четыре шага» нарисована ≈ 155 px (кадр 2000 px) — выходит ≈ 105 px на метр;
    /// по нему взяты длины участков, высоты — с вида сбоку, перепады подогнаны под замеры героя (ступень 0.2, проступь 1.5 тела).
    ///
    /// Ход на восток (+X), север — +Z. Путь один и проходится в обе стороны (автор 2026-12-02).
    /// Точка 2 — серая коробка без механизмов: на местах механизмов (лифт, платформа с уклоном, качели, баланс,
    /// вращающаяся платформа) — пустые проёмы и надписи.</summary>
    public static class MountainLayout
    {
        // ЕДИНИЦЫ АВТОРА
        public const float M = 0.33f;           // одно место тела = одно движение, м
        public static float V = 0.66f;          // скорость тела v, м/с

        // ОБЩИЕ РАЗМЕРЫ
        public const float Half = 0.6f;         // полуширина коридора (как в уровне 02)
        public const float WallT = 0.3f;        // толщина стен
        public const float WallUp = 0.6f;       // стена выше пола на 0.6: не взяться и не перелезть
        public const float Bottom = -2.0f;      // низ всех плит
        public const float StartYaw = 90f;      // лицом на восток

        // ВЫСОТЫ ЯРУСОВ (вид сбоку: старт → развилка вверх → сыпучка → сейв → лёд вниз → ущелье, камнепад → лифт вверх → канатка → вершина)
        public const float Y0 = 0f;             // старт
        public const float Y1 = 0.6f;           // верх развилки, сейв после сыпучки
        public const float YSand = 0.4f;        // дно сыпучки — на ступень ниже: «запрыгнуть внутрь»
        public const float YLow = -0.4f;        // низ ледяного спуска, ущелье, камнепад
        public const float YLift = 1.3f;        // верх лифта
        public const float YTop = 1.6f;         // вершина HA
        public const float YChasm = -1.4f;      // дно обрыва под канаткой (скалы)

        // 1 СТАРТ H: ворота «0 из 1» на западе, коридор на восток (σ, «2x» кочки), поворот влево на 45° — два шага
        public static readonly Vector3[] StartLine =
        {
            new Vector3(-0.35f, 0f, 0f), new Vector3(1.82f, 0f, 0f),
            new Vector3(1.82f + 0.4667f, 0f, 0.4667f),       // два шага (0.66) на северо-восток
            new Vector3(2.55f, 0f, 0.4667f),
        };
        public static Vector3 Start => Vector3.zero;
        public static readonly (float x0, float x1)[] StartBumps = { (0.5f, 0.83f), (1.16f, 1.49f) };   // «2x»: кочки по 0.1
        public const float BumpH = 0.1f;
        public const float GateX = -0.35f;      // ворота — западный торец старта

        // 2–3 РАЗВИЛКА: площадка, непреодолимая стена посередине, обход слева (север, 45°, камни) и справа (юг, 60°, ступеньки)
        public const float LandX0 = 2.55f, LandX1 = 2.95f;
        public const float ForkZ0 = -0.65f, ForkZ1 = 1.75f;             // вся ширина развилки
        public const float BlockZ0 = 0.25f, BlockZ1 = 0.85f;           // непреодолимая стена
        public const float ForkTopX = 3.55f;                           // где обе ветки выходят наверх (Y1)
        public const float Slope45Run = Y1;                            // 45°: подъём 0.6 на 0.6
        public const int Steps60 = 3;                                  // 60°: три зарубки по 0.2
        public static float Step60Tread => 0.2f / Mathf.Tan(60f * Mathf.Deg2Rad);   // ≈ 0.115
        public const float UpX1 = 4.0f;                                // верхняя площадка до сыпучки

        // 4 СЫПУЧКА «на четыре шага», 5 СЕЙВ
        public const float SandZ = 0.4f;                               // ось коридора сыпучки и сейва
        public const float SandX0 = UpX1, SandX1 = SandX0 + 4f * M;
        public const float Save1X1 = SandX1 + 1.5f * M;

        // 6 ЛЕДЯНОЙ СПУСК: склон вниз на восток, вход в южной половине, выход — в северной (по диагонали, с отскоком от стены)
        public const float IceX0 = Save1X1, IceX1 = IceX0 + 2.0f;
        public const float IceZ0 = -0.2f, IceZ1 = 1.8f;
        public const float IceExitZ0 = 0.8f;                           // выход — z от 0.8 до IceZ1
        /// <summary>Выступы на льду (треугольники схемы): (x, z). Об них ломаются по пути вниз, по ним карабкаются наверх.</summary>
        public static readonly Vector2[] IceTeeth =
        {
            new Vector2(6.16f, 1.00f), new Vector2(6.51f, 1.37f), new Vector2(6.83f, 1.30f), new Vector2(7.39f, 1.25f),
            new Vector2(6.62f, 0.17f), new Vector2(7.28f, 0.13f), new Vector2(7.58f, 0.50f),
        };
        public const float ToothSize = 0.18f;
        /// <summary>Высота поверхности льда в точке x.</summary>
        public static float IceY(float x) => Mathf.Lerp(Y1, YLow, Mathf.InverseLerp(IceX0, IceX1, x));

        // 7 УЩЕЛЬЕ: узко, высокие стены, выступы на высоте головы
        public const float GorgeX0 = IceX1, GorgeX1 = GorgeX0 + 3f * M;
        public const float GorgeZ0 = IceExitZ0, GorgeZ1 = IceZ1;
        public static readonly float[] GorgeTeethX = { 8.05f, 8.45f };

        // 8 КАМНЕПАД: сейв на входе и выходе; гора — к северу, камни с неё (точка 5)
        public const float RockX0 = GorgeX1, RockS0 = RockX0 + 1.5f * M, RockX1 = RockS0 + 2.0f, RockS1 = RockX1 + 0.4f;
        public const float RockZ0 = -0.2f, RockZ1 = 2.2f;

        // 10 ЛИФТ С РЫЧАГОМ (на схеме — «R» у выхода из камнепада): шахта, наверху площадка
        public const float ShaftX0 = RockS1, ShaftX1 = ShaftX0 + 0.6f;
        public const float ShaftZ0 = 0.5f, ShaftZ1 = 1.5f;
        public const float LiftTopX1 = ShaftX1 + 0.6f;
        public const float LiftTopZ0 = 0.2f, LiftTopZ1 = 1.8f;

        // 9, 11, 12 ОБРЫВ ПОД КАНАТКОЙ: платформа с уклоном, качели, баланс на верёвке, вращающаяся платформа (точки 6–8)
        public const float ChasmX0 = LiftTopX1, ChasmX1 = ChasmX0 + 3.6f;
        public const float ChasmZ0 = -0.6f, ChasmZ1 = 2.4f;

        // 13 ВЕРШИНА HA: зеркало старта (кочки «2x»), ступени вверх к альпинисту, «неприятные камни» перед ним
        public const float TopZ = 0.6f;
        // площадка как у старта: σ, две кочки «2x» на тех же местах, запас перед ступенями (кочка вплотную к ступени — бот застревал)
        public const float TopX0 = ChasmX1, TopStepsX0 = TopX0 + 6f * M;
        public const int TopSteps = 3; public const float TopTread = 1.5f * M, TopRise = 0.2f;
        public static float TopUpX0 => TopStepsX0 + TopSteps * TopTread;
        public static float TopX1 => TopUpX0 + 1.0f;
        public static float YSummit => YTop + TopSteps * TopRise;
        public static (float x0, float x1)[] TopBumps => new[] { (TopX0 + 0.2f + 0.5f, TopX0 + 0.2f + 0.83f), (TopX0 + 0.2f + 1.16f, TopX0 + 0.2f + 1.49f) };
        public static Vector3 Climber => new Vector3(TopX1 - 0.3f, YSummit, TopZ);

        // ГОРА (Blender, blender/mountain): кусок локации к северу от камнепада, камни сыплются с неё
        public const float MountainScale = 0.2f;                       // 80 м → 16 м в ширину, ≈ 8 м в высоту
        public static Vector3 MountainAt => new Vector3((RockS0 + RockX1) * 0.5f, YLow, RockZ1 + WallT + 8f);

        // СЕЙВЫ (S схемы): точка на опоре, лицом на восток
        public static readonly (string name, Vector3 at)[] Saves =
        {
            ("Старт", new Vector3(0f, Y0, 0f)),
            ("Сейв после сыпучки", new Vector3((SandX1 + Save1X1) * 0.5f, Y1, SandZ)),
            ("Сейв: вход в камнепад", new Vector3((RockX0 + RockS0) * 0.5f, YLow, (GorgeZ0 + GorgeZ1) * 0.5f)),
            ("Сейв: выход из камнепада", new Vector3((RockX1 + RockS1) * 0.5f, YLow, (ShaftZ0 + ShaftZ1) * 0.5f)),
            ("Сейв: верх лифта", new Vector3((ShaftX1 + LiftTopX1) * 0.5f, YLift, (LiftTopZ0 + LiftTopZ1) * 0.5f)),
        };

        // УЧАСТКИ ДЛЯ БОТА (только статичные: механизмы — следующие точки)
        public struct Section
        {
            public string name;
            public float authorMoves;      // шагов по автору (0 — не называл)
            public Vector3 start;          // на опоре
            public Vector3[] route;
        }

        public static Section[] Sections()
        {
            var forkN = new Vector3(LandX1 - 0.1f, Y0, (BlockZ1 + ForkZ1) * 0.5f);
            var forkS = new Vector3(LandX1 - 0.1f, Y0, (ForkZ0 + BlockZ0) * 0.5f);
            float iceMidZ = (IceExitZ0 + IceZ1) * 0.5f;
            return new[]
            {
                new Section { name = "1 Старт H", authorMoves = 4f, start = Start,
                    route = new[] { new Vector3(1.0f, Y0, 0f), new Vector3(1.82f, Y0, 0f), StartLine[2], StartLine[3] } },
                new Section { name = "2–3 Развилка: 45° (север, камни)", authorMoves = 0f, start = StartLine[3],
                    route = new[] { forkN, new Vector3(ForkTopX + 0.15f, Y1, forkN.z), new Vector3(UpX1 - 0.1f, Y1, SandZ) } },
                new Section { name = "2–3 Развилка: 60° (юг, ступеньки)", authorMoves = 0f, start = StartLine[3],
                    route = new[] { forkS, new Vector3(ForkTopX + 0.15f, Y1, forkS.z), new Vector3(UpX1 - 0.1f, Y1, SandZ) } },
                new Section { name = "4 Сыпучка (без шаров)", authorMoves = 4f, start = new Vector3(UpX1 - 0.15f, Y1, SandZ),
                    route = new[] { new Vector3((SandX0 + SandX1) * 0.5f, YSand, SandZ), new Vector3(SandX1 - 0.15f, YSand, SandZ), new Vector3((SandX1 + Save1X1) * 0.5f, Y1, SandZ) } },
                new Section { name = "6 Ледяной спуск (без льда)", authorMoves = 0f, start = Saves[1].at,
                    route = new[] { new Vector3(IceX0 + 0.5f, IceY(IceX0 + 0.5f), 0.4f), new Vector3(IceX0 + 1.3f, IceY(IceX0 + 1.3f), 1.0f), new Vector3(IceX1 + 0.35f, YLow, iceMidZ) } },
                new Section { name = "7 Ущелье", authorMoves = 0f, start = new Vector3(IceX1 + 0.1f, YLow, iceMidZ),
                    route = new[] { new Vector3(GorgeX1 + 0.1f, YLow, iceMidZ) } },
                new Section { name = "8 Камнепад (без камней)", authorMoves = 4f, start = Saves[2].at,
                    route = new[] { new Vector3((RockS0 + RockX1) * 0.5f, YLow, 1.0f), Saves[3].at } },
                new Section { name = "13 Вершина HA", authorMoves = 4f, start = new Vector3(TopX0 + 0.2f, YTop, TopZ),
                    route = new[] { new Vector3(TopX0 + 1.0f, YTop, TopZ), new Vector3(TopStepsX0 - 0.15f, YTop, TopZ), new Vector3(TopUpX0 - 0.15f, YSummit - TopRise, TopZ), Climber + Vector3.left * 0.25f } },
            };
        }

        /// <summary>Надписи на полу: что будет на месте пустых проёмов и где что по схеме.</summary>
        public static (Vector3 at, float yaw, string text)[] Hints() => new[]
        {
            (new Vector3((ShaftX0 + ShaftX1) * 0.5f, YLow, (ShaftZ0 + ShaftZ1) * 0.5f), StartYaw, "лифт с рычагом\n(точка 6)"),
            (new Vector3(ChasmX0 - 0.2f, YLift, (LiftTopZ0 + LiftTopZ1) * 0.5f), StartYaw, "платформа с уклоном → качели →\nбаланс → вращающаяся платформа\n(точки 6–8)"),
            (Climber + Vector3.left * 0.05f, StartYaw, "альпинист\n(точка 9)"),
            (new Vector3((SandX0 + SandX1) * 0.5f, YSand, SandZ), StartYaw, "сыпучка (точка 3)"),
            (new Vector3((RockS0 + RockX1) * 0.5f, YLow, 1.0f), StartYaw, "камнепад (точка 5)"),
        };
    }
}
