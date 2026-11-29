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
        // торможение движущихся платформ на точках разворота. Автор: «пока 0, потом, может, поменяю». Замер точки 3 (2v):
        // при 0 тело сбрасывает на развороте за 0.4–1 с — и без хвата, и держась рукой; при 0.5 и 1 едет, смещение ≤ 0.05 м
        public static float Df = 0.5f;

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
            // 4 — проход под навесом («прячет взгляд»; на схеме — штриховка). Автор 2026-11-29: «удлини кусок с перегородкой —
            // надо длиннее — и больше запаса спереди-сзади + надпись „ПКМ вращать камеру“» — навес 4 движения, запас 1.5 и 2
            S(4, "перед навесом",      1.5f, -0.6f),
            S(4, "под навесом",        4f,   -0.6f, Half, true),
            S(4, "за навесом",         2f,   -0.6f),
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

        // БЛОК 8 — ПЛАТФОРМЫ ПО КВАДРАТУ (Figma: Group 98 — левый, 99 — правый верхний, 100 — правый нижний; 1 м = 344 px).
        // Автор: «синий квадрат размером с тело — платформа», 4 платформы в углах квадрата ходят синхронно по стрелкам,
        // сторона — 3 тела, скорость 4v, Df = 0. Два пути: по верхнему или по нижнему квадрату.
        public const float Side = 3f * M;        // сторона квадрата ≈ 1.0 м (центр угла — центр угла)
        public const float Plat = 0.45f;         // платформа (место тела) и её толщина
        public const float PlatT = 0.1f;
        public const float Gap0 = 0.365f;        // от конца коридора до центра первой платформы (зазор кромок ≈ 0.14)
        public const float RightDX = 1.5f;       // правые квадраты правее левого на 1.5 (схема: 511 px); соседние углы — 0.5 м
        public const float PitY = -1.0f;         // дно провала под платформами
        public const float ArenaPad = 0.6f;      // от крайних платформ до стен вокруг
        public static float CornerPause = 0.4f;     // автор 2026-11-29: «микропауза на 0.2 с», потом «паузу на месте вдвое увеличь» — 0.4
        public static float SquareSpeed => 2f * V;   // автор: «4v», потом «замедляем всё вдвое» (2026-11-29) — 2v
        public static Vector3 Entry => new Vector3(XEnd, 0f, Zc);
        /// <summary>Нижний левый угол квадрата k (0 — левый, 1 — правый верхний, 2 — правый нижний), центр платформы на опоре.</summary>
        public static Vector3 SquareBL(int k)
        {
            Vector3 l = Entry + Vector3.right * Gap0;
            return k == 0 ? l : l + new Vector3(RightDX, 0f, k == 1 ? Side : -Side);
        }
        /// <summary>Углы обхода по стрелкам схемы (вид сверху, север — +Z): вверх по левой стороне, вправо по верху, вниз
        /// по правой, влево по низу — по часовой.</summary>
        public static Vector3[] SquareLoop(int k)
        {
            Vector3 bl = SquareBL(k);
            return new[] { bl, bl + Vector3.forward * Side, bl + new Vector3(Side, 0f, Side), bl + Vector3.right * Side };
        }
        public static readonly string[] SquareNames = { "левый", "правый верхний", "правый нижний" };
        // БЛОК 9 — ДВА ВРАЩАЮЩИХСЯ КРУГА И МОСТИК (Figma: Ellipse 38/39, ⌀ 409 px; подписи «2v» у круга, «3», «4v» у мостика).
        // Автор: «замедляем всё вдвое» — край круга v, мостик 2v. Круг стоит справа от правого квадрата (Figma: 312 px от угла
        // до центра); между кругами — 1 м («мостик закрывает расстояние в три человечка»). Мостик ездит туда-обратно,
        // с кругами НЕ синхронно (автор: «придётся крутиться, чтобы дождаться панельки»).
        public const float CircleR = 0.595f;
        public const float CircleT = 0.1f;
        // Круги прилегают к краям (автор 2026-11-29: «на рисунке круги специально прилегают к краям — оттуда легче слезть
        // с квадрата на круг»): верхний — на уровне верхнего правого угла верхнего квадрата, нижний — нижнего правого угла
        // нижнего квадрата; от кромки угловой платформы до кромки круга — 0.05, как между квадратами.
        public const float CircleEdgeGap = 0.05f;
        public static float CircleSpin => V / CircleR * Mathf.Rad2Deg;   // °/с: скорость края — v
        public static float BridgeSpeed => 2f * V;
        static float CircleX => SquareBL(1).x + Side + Plat * 0.5f + CircleEdgeGap + CircleR;
        static float MidZ => Zc + Side * 0.5f;    // середина между правыми квадратами
        public static Vector3 CircleUp => new Vector3(CircleX, 0f, SquareBL(1).z + Side);
        public static Vector3 CircleDown => new Vector3(CircleX, 0f, SquareBL(2).z);
        public static float CircleGap => CircleUp.z - CircleDown.z - 2f * CircleR;   // между кругами (кромка — кромка)
        /// <summary>Мостик: центр у нижнего круга (старт) и ход вдоль +Z до верхнего; зазор до кромки круга 0.03.</summary>
        public static Vector3 BridgeLow => new Vector3(CircleX, 0f, CircleDown.z + CircleR + 0.03f + Plat * 0.5f);
        public static float BridgeTravel => CircleGap - 0.06f - Plat;

        // ФИНИШ — площадка за кругами (на схеме её нет: после кругов у автора разрушающиеся блоки; место выбрано мной,
        // автор: «финиш — пока плита-триггер»). С кругов на неё — через зазор 0.1.
        public static float FinishX0 => CircleX + CircleR + 0.1f;
        public const float FinishLen = 1.2f;
        public static Vector3 FinishAt => new Vector3(FinishX0 + FinishLen * 0.5f, 0f, MidZ);

        /// <summary>Провал с платформами: x, z границы внутри стен.</summary>
        public static float ArenaX0 => XEnd;
        public static float ArenaX1 => FinishX0;
        public static float ArenaZ0 => SquareBL(2).z - Plat * 0.5f - ArenaPad;
        public static float ArenaZ1 => SquareBL(1).z + Side + Plat * 0.5f + ArenaPad;

        /// <summary>Надписи-подсказки на полу (автор: «в начало надпись — ЛКМ двигаться», перед навесом — «ПКМ вращать камеру»).</summary>
        public static (Vector3 at, float yaw, string text)[] Hints()
        {
            var before = System.Array.Find(Spans, s => s.name == "перед навесом");
            return new[]
            {
                (new Vector3(0.75f, 0f, 0f), StartYaw, "ЛКМ — двигаться"),   // впереди героя (старт — x 0)
                (new Vector3(before.x0 + 0.15f, before.y, Zc), StartYaw, "ПКМ — вращать камеру"),   // ближе к началу запаса: не под краем навеса
            };
        }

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
