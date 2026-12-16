using Fortress.Hero.Arm2;
using Fortress.Rendering;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПРИБОРЫ ЭКРАНА «Горы 01» (макет design/mountain_01_hud_mockup.html, автор 2026-12-13: «реализм», круглые приборы в нижнем левом углу).
    /// Реалистичные «полевые приборы»: графитовые шильдики с гравировкой, шкала высоты, круглый ветромер со стеклом. Только существующие величины:
    /// высота героя (мировая Y), ветер (MountainAtmosphere.Wind), груз на спине (PfClimber.Hooked), поломки (PfRobotBreak.Breaks), деньги (PfBodyShop.Money), время (PfRun).
    /// Рисуется из PfRun.OnGUI (отдельный объект в сцене не нужен). Всё в долях u = высота экрана / 1080. Ничего не двигает и не считает сверх показаний.</summary>
    public static class PfGauges
    {
        static GUIStyle labelS, valueS, tickS; static int styleH = -1;
        static Texture2D dial, hub; static float needle, needleV; static int lastMoney; static bool moneySeen;
        static MountainAtmosphere atmo; static float lastAtmoLook = -10f;

        static readonly Color Engrave = new Color(0.62f, 0.66f, 0.7f, 1f), Ink = new Color(0.92f, 0.94f, 0.95f, 1f), Signal = new Color(0.79f, 0.38f, 0.17f, 1f);

        static void Styles()
        {
            if (labelS != null && styleH == Screen.height) return; styleH = Screen.height; float u = PfHints.U;
            labelS = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14f * u), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(), margin = new RectOffset() };
            valueS = new GUIStyle(labelS) { fontSize = Mathf.RoundToInt(26f * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            tickS = new GUIStyle(labelS) { fontSize = Mathf.RoundToInt(13f * u), alignment = TextAnchor.MiddleCenter };
        }

        // строки значений пересобираются только при смене числа (не выделяем память каждый кадр)
        struct Cache { public int key; public string text; }
        static Cache cMoney = new Cache { key = -1 }, cTime = new Cache { key = -1 }, cHeight = new Cache { key = -99999 }, cBreaks = new Cache { key = -1 };
        static string Cached(ref Cache c, int key, System.Func<int, string> make) { if (c.key != key || c.text == null) { c.key = key; c.text = make(key); } return c.text; }
        static readonly System.Func<int, string> MoneyS = v => v.ToString(), TimeS = v => PfRun.Clock(v / 10f), HeightS = v => v + PfText.T(" м"), BreaksS = v => v.ToString("00");

        /// <summary>Шильдик: пластина + гравировка слева (мелкие капсы) + значение справа.</summary>
        static void Nameplate(Rect r, string label, string value, float a)
        {
            PfHints.Plate(r, a); float u = PfHints.U;
            labelS.normal.textColor = new Color(Engrave.r, Engrave.g, Engrave.b, a); GUI.Label(new Rect(r.x + 14f * u, r.y, r.width * 0.5f, r.height), PfText.T(label), labelS);
            valueS.normal.textColor = new Color(Ink.r, Ink.g, Ink.b, a); GUI.Label(new Rect(r.x + r.width * 0.3f, r.y, r.width * 0.7f - 14f * u, r.height), value, valueS);
        }

        /// <summary>Деньги слева сверху, время справа сверху (по 24u от краёв и сверху), + «Сдано +N» через PfRun.Say при росте суммы.</summary>
        public static void TopPlates()
        {
            if (Event.current.type != EventType.Repaint) return;
            Styles(); float u = PfHints.U, h = 56f * u;
            if (!moneySeen) { lastMoney = PfBodyShop.Money; moneySeen = true; }
            if (PfBodyShop.Money > lastMoney) PfRun.Say(PfText.T("Сдано +") + (PfBodyShop.Money - lastMoney), true);
            lastMoney = PfBodyShop.Money;
            Nameplate(new Rect(24f * u, 24f * u, 190f * u, h), "ДЕНЬГИ", Cached(ref cMoney, PfBodyShop.Money, MoneyS), 1f);
            Nameplate(new Rect(Screen.width - 24f * u - 210f * u, 24f * u, 210f * u, h), "ВРЕМЯ", Cached(ref cTime, Mathf.FloorToInt(PfRun.RunTime * 10f), TimeS), 1f);
        }

        /// <summary>Нижние углы: шкала и шильдик высоты, ветромер слева; груз на спине и поломки справа.</summary>
        public static void Bottom()
        {
            if (Event.current.type != EventType.Repaint) return;
            Styles(); float u = PfHints.U, H = Screen.height, W = Screen.width;
            // --- высота героя: мировая Y, шкала от низа до вершины (snowHeights атмосферы) ---
            var hero = Arm2Hero.Live; float y = hero && hero.body ? hero.body.Rb.position.y : 0f;
            if (!atmo && Time.unscaledTime - lastAtmoLook > 2f) { lastAtmoLook = Time.unscaledTime; atmo = Object.FindFirstObjectByType<MountainAtmosphere>(); }
            Vector2 hs = atmo ? atmo.snowHeights : new Vector2(0f, 100f); float k = Mathf.Clamp01(Mathf.InverseLerp(hs.x, hs.y, y));
            var rail = new Rect(24f * u, H - 30f * u - 220f * u, 30f * u, 220f * u);
            PfHints.Plate(rail, 1f);
            var slot = new Rect(rail.x + 11f * u, rail.y + 12f * u, 8f * u, rail.height - 24f * u);
            var wt = Texture2D.whiteTexture; var old = GUI.color;
            GUI.color = new Color(0.02f, 0.025f, 0.03f, 1f); GUI.DrawTexture(slot, wt);
            for (int i = 0; i <= 10; i++)                                             // деления
            {
                float ty = slot.yMax - slot.height * i / 10f; bool major = i % 5 == 0;
                GUI.color = new Color(Engrave.r, Engrave.g, Engrave.b, major ? 0.9f : 0.5f);
                GUI.DrawTexture(new Rect(rail.x + (major ? 3f : 6f) * u, ty - 0.5f * u, (major ? 6f : 4f) * u, Mathf.Max(1f, u)), wt);
            }
            float my = slot.yMax - slot.height * k;
            GUI.color = Signal; GUI.DrawTexture(new Rect(rail.x + 2f * u, my - 1.5f * u, 26f * u, 3f * u), wt);   // указатель
            GUI.color = old;
            Nameplate(new Rect(64f * u, H - 30f * u - 56f * u, 176f * u, 56f * u), "ВЫСОТА", Cached(ref cHeight, Mathf.RoundToInt(y), HeightS), 1f);
            Dial(new Rect(254f * u, H - 30f * u - 120f * u, 120f * u, 120f * u));
            // --- справа: груз на спине (пока крюк держит альпиниста) и поломки ---
            var c = PfClimber.Live;
            float ag = PfHints.Alpha(10, c && (c.Hooked || !c.Alive));
            if (ag > 0.003f) Nameplate(new Rect(W - 24f * u - 236f * u, H - 98f * u - 56f * u, 236f * u, 56f * u), "ГРУЗ", PfText.T(c && !c.Alive ? "погиб" : "на спине"), ag);
            Nameplate(new Rect(W - 24f * u - 236f * u, H - 30f * u - 56f * u, 236f * u, 56f * u), "ПОЛОМКИ", Cached(ref cBreaks, PfRobotBreak.Breaks, BreaksS), 1f);
        }

        // ---------- ветромер: круглый циферблат со стеклом, стрелка — скорость ветра 0–20 м/с ----------
        const float WindMax = 20f; static readonly string[] Ticks = { "0", "10", "20" };
        static void Dial(Rect r)
        {
            if (!dial) MakeDial();
            float u = PfHints.U;
            float v = Mathf.Clamp(MountainAtmosphere.Wind.magnitude, 0f, WindMax);
            needle = Mathf.SmoothDamp(needle, v, ref needleV, 0.35f, 100f, Time.unscaledDeltaTime);   // стрелка идёт плавно, не дёргается
            var old = GUI.color; GUI.color = Color.white; GUI.DrawTexture(r, dial); GUI.color = old;
            Vector2 c = r.center;
            for (int i = 0; i <= 2; i++)                                                              // 0, 10, 20
            {
                float ang = (-135f + 270f * i / 2f) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * r.width * 0.3f;
                tickS.normal.textColor = new Color(Engrave.r, Engrave.g, Engrave.b, 0.95f);
                GUI.Label(new Rect(p.x - 14f * u, p.y - 8f * u, 28f * u, 16f * u), Ticks[i], tickS);
            }
            tickS.normal.textColor = new Color(Engrave.r, Engrave.g, Engrave.b, 0.8f);
            GUI.Label(new Rect(c.x - 22f * u, c.y + r.width * 0.18f, 44f * u, 14f * u), PfText.T("м/с"), tickS);
            float a = -135f + 270f * needle / WindMax; var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(a, c);
            GUI.color = Signal; GUI.DrawTexture(new Rect(c.x - 1.5f * u, c.y - r.width * 0.36f, 3f * u, r.width * 0.42f), Texture2D.whiteTexture);
            GUI.matrix = m; GUI.color = Color.white;
            GUI.DrawTexture(new Rect(c.x - 6f * u, c.y - 6f * u, 12f * u, 12f * u), hub);
            GUI.color = old;
        }

        static void MakeDial()
        {
            const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N]; float c = (N - 1) * 0.5f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy) / c; Color col; float al = 1f;
                    if (r > 1f) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                    if (r > 0.97f) al = Mathf.Clamp01((1f - r) / 0.03f);                               // сглаженный край
                    float ang = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;                                    // от «вверх» по часовой, градусы
                    if (r > 0.86f) { float g = 0.5f + 0.22f * Mathf.Cos((ang - 135f) * Mathf.Deg2Rad) + 0.03f * Mathf.Sin(ang * 9f); col = new Color(g * 0.9f, g * 0.93f, g, 1f); }      // анодированный ободок
                    else if (r > 0.82f) col = new Color(0.03f, 0.035f, 0.04f, 1f);
                    else
                    {
                        float f = 0.05f + 0.05f * (1f - r);
                        col = new Color(f, f * 1.05f, f * 1.15f, 1f);
                        if (ang >= -135f && ang <= 135f && r > 0.62f && r < 0.8f)                       // риски 0–20, большие на 0/5/10/15/20
                        {
                            float tv = (ang + 135f) / 270f * WindMax, d = Mathf.Abs(tv - Mathf.Round(tv)); int ti = Mathf.RoundToInt(tv); bool major = ti % 5 == 0;
                            float arc = d / WindMax * 270f * Mathf.Deg2Rad * r * c;                         // расстояние до риски в пикселях
                            if (arc < (major ? 1.5f : 0.8f) && r > (major ? 0.64f : 0.72f)) col = new Color(0.78f, 0.81f, 0.84f, 1f);
                        }
                        float hl = Mathf.Clamp01(1f - Mathf.Abs(r - 0.55f) / 0.4f) * Mathf.Clamp01((-dx * 0.7f + dy * 0.7f) / c) * 0.09f;   // блик стекла
                        col = new Color(col.r + hl, col.g + hl, col.b + hl, 1f);
                    }
                    px[y * N + x] = new Color(col.r, col.g, col.b, al);
                }
            t.SetPixels32(px); t.Apply(false); dial = t;
            const int M = 32; var h = new Texture2D(M, M, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var hp = new Color32[M * M]; float hc = (M - 1) * 0.5f;
            for (int y = 0; y < M; y++) for (int x = 0; x < M; x++) { float r = Mathf.Sqrt((x - hc) * (x - hc) + (y - hc) * (y - hc)) / hc; float g = 0.35f + 0.3f * (1f - r); hp[y * M + x] = r > 1f ? new Color32(0, 0, 0, 0) : (Color32)new Color(g, g, g * 1.05f, Mathf.Clamp01((1f - r) / 0.1f)); }
            h.SetPixels32(hp); h.Apply(false); hub = h;
        }
    }
}
