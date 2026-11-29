using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПЛАТФОРМЕР 02 — данные уровня (одни для сборщика и бота). Схема автора из эпизода 8 (Figma «Метроидвания»,
    /// нарисовано видом сверху), план — design/platformer_02.md. Строится «с нуля»: из первого уровня не переносится ничего.
    ///
    /// Единицы автора: «место тела» = одно движение рукой в амплитуду ≈ M = 0.33 м (ответ автора 2026-11-29: «считать по тому,
    /// что в Unity»). Скорость тела v, торможение на разворотах Df — по одному числу на весь уровень: ускорится герой —
    /// меняешь v, механизмы ускоряются вместе с ним.
    ///
    /// Статичная часть (блоки 1–7): блок 1 — ломаная (коридор на восток, поворот на 45° влево, снова на восток), дальше
    /// прямой путь на восток (+X) из «пролётов»: у каждого своя длина в движениях, высота пола, полуширина, навес.</summary>
    public static class Pf02Layout
    {
        // ЕДИНИЦЫ АВТОРА
        public const float M = 0.33f;           // одно место тела = одно движение, м
        public static float V = 0.66f;          // скорость тела v, м/с (≈ 0.33 м за 0.5 с); механизмы — в долях v
        public static float Df = 0f;            // торможение движущихся платформ на точках разворота (автор: «пока 0»)

        // ОБЩИЕ РАЗМЕРЫ
        public const float Half = 0.3f;         // полуширина коридора (узкий: «приятнее перемещаться»)
        public const float HalfWide = 0.45f;    // полуширина ям и выхода по быстрым ступенькам («развернуться в обе стороны»)
        public const float WallOut = 0.9f;      // внешний край стен от оси пути (стены толстые: щелей на стыках нет)
        public const float WallUp = 0.6f;       // стена выше пола на 0.6: не взяться (хват ≤ 0.4) и не перелезть
        public const float RoofUp = 0.95f;      // низ навеса над полом: рука не достаёт (плечо 0.24 + рука 0.62 = 0.86)
        public const float RoofT = 0.12f;       // толщина навеса
        public const float Bottom = -1.5f;      // низ всех плит пола

        public const float StartYaw = 90f;      // старт лицом на восток (+X)

        /// <summary>Блок 1: ось коридора ломаной (на опоре, y = 0). Старт у западного торца, 3 движения на восток,
        /// поворот на 45° влево, 2 движения, снова на восток (последний отрезок — короткий хвост до прямого пути).</summary>
        public static readonly Vector3[] Bend = BendPoints();
        static Vector3[] BendPoints()
        {
            Vector3 p0 = new Vector3(-0.35f, 0f, 0f), p1 = new Vector3(3f * M, 0f, 0f);
            Vector3 p2 = p1 + new Vector3(1f, 0f, 1f).normalized * (2f * M);
            Vector3 p3 = p2 + Vector3.right * M;
            return new[] { p0, p1, p2, p3 };
        }
        public static Vector3 Start => new Vector3(0f, 0f, 0f);
        /// <summary>Ось прямого пути (z) и откуда он начинается (x) — конец ломаной.</summary>
        public static float Zc => Bend[Bend.Length - 1].z;
        public static float X0 => Bend[Bend.Length - 1].x;

        public struct Span
        {
            public string name;
            public float len;      // длина в движениях (M)
            public float y;        // высота пола
            public float half;     // полуширина
            public bool roof;      // навес на всю длину
            public int block;      // номер блока по схеме (2…7)
            public float x0, x1;   // считается: начало и конец по x
        }

        static Span S(int block, string name, float len, float y, float half = Half, bool roof = false)
            => new Span { block = block, name = name, len = len, y = y, half = half, roof = roof };

        /// <summary>Прямой путь на восток, пролёты по порядку схемы. Длины — в движениях, как считал автор.</summary>
        public static readonly Span[] Spans = Lay(new[]
        {
            // 2 — яма, выход, яма, выход («внутри пространство побольше: перевернуться в обе стороны»)
            S(2, "яма 1",              2.4f, -0.3f, HalfWide),
            S(2, "выход 1",            1f,    0f),
            S(2, "яма 2",              2.4f, -0.3f, HalfWide),
            S(2, "выход 2 (1 движение до спуска)", 1f, 0f),
            // 3 — спуск ступеньками: полдвижения, ступенька — трижды
            S(3, "ступенька вниз 1",   0.6f, -0.2f),
            S(3, "ступенька вниз 2",   0.6f, -0.4f),
            S(3, "низ спуска",         1f,   -0.6f),
            // 4 — проход под навесом на пару шагов («прячет взгляд»)
            S(4, "под навесом",        2f,   -0.6f, Half, true),
            // 5 — три подъёма вверх по 0.2 с проступью в полтора тела (в одно тело — 0.33 — тело съезжало назад при следующем хвате: бот не прошёл ни при 0.3, ни при 0.2)
            S(5, "подъём 1",           1.5f,   -0.4f),
            S(5, "подъём 2",           1.5f,   -0.2f),
            S(5, "подъём 3 (на высоте)", 1.5f,  0f),
            // перепады вниз — по 0.2, как спуск блока 3: с 0.3 кисть с кромки не достаёт до нижнего пола (≈ 0.66 м от плеча при руке 0.62),
            // бот топтался у края (2 прогона из 2 в блоке 6)
            // 6 — два шага под землёй, быстрые ступеньки на два шага (шире: «чтобы мы вышли»), четыре свободных шага (автор: «пустота»)
            S(6, "под землёй",         2f,   -0.2f, Half, true),
            S(6, "быстрая ступенька 1", 0.67f, -0.13f, HalfWide),
            S(6, "быстрая ступенька 2", 0.67f, -0.07f, HalfWide),
            S(6, "быстрая ступенька 3", 0.66f, 0f,   HalfWide),
            S(6, "четыре свободных шага", 4f, 0f),
            // 7 — вниз, вверх, вниз и под низом, вверх (на одно движение короче — просил автор)
            // провалы — по полтора тела: в канаве длиной в одно тело (0.33) тело ложится носом в стенку и не вылезает на 0.3 (бот застрял)
            S(7, "вниз",               1.5f, -0.2f),
            S(7, "вверх",              1f,    0f),
            S(7, "вниз и под низом",   1.5f, -0.2f, Half, true),
            S(7, "вверх (конец статичной части)", 1f, 0f),
        });

        static Span[] Lay(Span[] s)
        {
            float x = X0;
            for (int i = 0; i < s.Length; i++) { s[i].x0 = x; x += s[i].len * M; s[i].x1 = x; }
            return s;
        }
        public static float XEnd => Spans[Spans.Length - 1].x1;

        public static readonly string[] BlockNames =
        {
            "", "1 Обучение", "2 Яма с выходом", "3 Спуск ступеньками", "4 Под навесом", "5 Три подъёма",
            "6 Под землёй и быстрые ступеньки", "7 Вниз-вверх-под низом",
        };
        /// <summary>Сколько движений на блок насчитал автор (расшифровка эпизода 8). 0 — автор не называл числа.</summary>
        public static readonly float[] AuthorMoves = { 0f, 5f, 0f, 2.5f, 2f, 3f, 8f, 4f };

        /// <summary>Точки пути блока для бота (на опоре): блок 1 — по ломаной, дальше — центры пролётов блока.
        /// start — откуда блок начинается (конец предыдущего).</summary>
        public static Vector3[] Route(int block, out Vector3 start)
        {
            var r = new List<Vector3>();
            if (block == 1)
            {
                start = Start;
                for (int i = 1; i < Bend.Length; i++) r.Add(Bend[i]);
                return r.ToArray();
            }
            start = Bend[Bend.Length - 1];
            foreach (var s in Spans)
            {
                if (s.block < block) { start = new Vector3(s.x1 - 0.1f, s.y, Zc); continue; }
                if (s.block > block) break;
                // длинный пролёт — две точки (центр и почти конец), короткий — центр
                if (s.len >= 2f) r.Add(new Vector3(s.x0 + s.len * M * 0.5f, s.y, Zc));
                r.Add(new Vector3(s.len >= 2f ? s.x1 - 0.12f : (s.x0 + s.x1) * 0.5f, s.y, Zc));
            }
            return r.ToArray();
        }
    }
}
