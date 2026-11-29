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
    /// Статичная часть — по финальной схеме (Figma, Frame 5, узел 1184:294; автор 2026-11-29: «в начале просто прямая — потом
    /// немного поворота», «стены стоит раздвинуть вдвое»): прямой коридор на восток, небольшой излом влево, дальше прямой путь
    /// на восток (+X) из «пролётов»: место, яма, выход, яма, выход, место до спуска, спуск, навес на два места, место, три подъёма.
    /// Туннеля, быстрых ступенек и «вниз-вверх-под низом» на финальной схеме нет — автор их убрал.</summary>
    public static class Pf02Layout
    {
        // ЕДИНИЦЫ АВТОРА
        public const float M = 0.33f;           // одно место тела = одно движение, м
        public static float V = 0.66f;          // скорость тела v, м/с (≈ 0.33 м за 0.5 с); механизмы — в долях v
        public static float Df = 0f;            // торможение движущихся платформ на точках разворота (автор: «пока 0»)

        // ОБЩИЕ РАЗМЕРЫ
        public const float Half = 0.6f;         // полуширина коридора 0.6 (автор: «стены раздвинуть вдвое» — было 0.3)
        public const float HalfWide = Half;     // ямы той же ширины: в коридоре 1.2 развернуться есть где
        public const float WallOut = 0.9f;      // внешний край стен от оси пути
        public const float WallUp = 0.6f;       // стена выше пола на 0.6: не взяться (хват ≤ 0.4) и не перелезть
        public const float RoofUp = 0.95f;      // низ навеса над полом: рука не достаёт (плечо 0.24 + рука 0.62 = 0.86)
        public const float RoofT = 0.12f;       // толщина навеса
        public const float Bottom = -1.5f;      // низ всех плит пола

        public const float StartYaw = 90f;      // старт лицом на восток (+X)

        /// <summary>Блок 1: ось коридора ломаной (на опоре, y = 0). Старт у западного торца, 3 движения прямо на восток,
        /// излом на 30° влево («немного поворота») на 2 движения, снова на восток — полтора движения до первой ямы.</summary>
        public static readonly Vector3[] Bend = BendPoints();
        static Vector3[] BendPoints()
        {
            Vector3 p0 = new Vector3(-0.35f, 0f, 0f), p1 = new Vector3(3f * M, 0f, 0f);
            Vector3 p2 = p1 + Quaternion.Euler(0f, -30f, 0f) * Vector3.right * (2f * M);
            Vector3 p3 = p2 + Vector3.right * (1.5f * M);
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
            // 2 — яма, выход, яма, выход. Ямы по полтора тела: в канаве длиной в одно тело тело ложится носом в стенку и не
            // вылезает (замер точки 2). Перепады по 0.2: с кромки 0.3 кисть не достаёт до дна (≈ 0.66 м от плеча при руке 0.62)
            S(2, "яма 1",              1.5f, -0.2f),
            S(2, "выход 1",            1f,    0f),
            S(2, "яма 2",              1.5f, -0.2f),
            S(2, "выход 2 (1 движение до спуска)", 1f, 0f),
            // 3 — спуск ступеньками: полдвижения, ступенька — трижды
            S(3, "ступенька вниз 1",   0.6f, -0.2f),
            S(3, "ступенька вниз 2",   0.6f, -0.4f),
            S(3, "низ спуска",         0.6f, -0.6f),
            // 4 — проход под навесом на два места («прячет взгляд»; на схеме — штриховка), за ним место
            S(4, "под навесом",        2f,   -0.6f, Half, true),
            S(4, "за навесом",         1f,   -0.6f),
            // 5 — три подъёма по 0.2, проступь полтора тела (в одно тело тело съезжало назад при следующем хвате — замер точки 2)
            S(5, "подъём 1",           1.5f, -0.4f),
            S(5, "подъём 2",           1.5f, -0.2f),
            S(5, "подъём 3 (на высоте, до платформ)", 1f, 0f),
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
        };
        public const int LastStaticBlock = 5;
        /// <summary>Сколько движений на блок насчитал автор (расшифровка эпизода 8). 0 — автор не называл числа.</summary>
        public static readonly float[] AuthorMoves = { 0f, 5f, 0f, 2.5f, 2f, 3f };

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
