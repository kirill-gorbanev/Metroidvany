using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПОДСКАЗКИ УПРАВЛЕНИЯ на экране (автор 2026-12-12: «кнопки не тупо текстом, и только по контексту»; макет design/mountain_01_hints_mockup.html).
    /// Строка = тёмная плашка + значок клавиши (светлая плашка с тёмной буквой) + 1–2 слова. Показ только по контексту: кто рисует, тот и решает, нужна ли строка;
    /// здесь — плавное появление (0.25 с) и гашение (0.4 с), минимум 1.2 с на экране, чтобы не мигало. Только рисование: ввод и управление не трогаются.
    /// Значки пока плашки из кода; готовый набор CC0 — после «да» автора на список файлов. Размеры в долях u = высота экрана / 1080.</summary>
    public static class PfHints
    {
        public static float U => Screen.height / 1080f;

        // ПОЗИЦИИ слота внизу по центру (низ слота 130u от низа экрана, строка 48u, зазор 10u): F сверху, радио под ним
        public static float SlotRadioY => Screen.height - 130f * U - 48f * U;
        public static float SlotHookY => SlotRadioY - 58f * U;

        struct Fade { public float a, shownAt; public bool was; }
        static readonly Dictionary<int, Fade> fades = new Dictionary<int, Fade>();
        const float FadeIn = 0.25f, MinShow = 1.2f;

        /// <summary>Прозрачность строки id: плавно к want. Вызывать раз за кадр (только в Repaint).</summary>
        public static float Alpha(int id, bool want, float fadeOut = 0.4f)
        {
            fades.TryGetValue(id, out var f);
            if (Event.current != null && Event.current.type != EventType.Repaint) return f.a;
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (want && !f.was) f.shownAt = t;
            f.was = want;
            bool hold = want || (f.a > 0f && t < f.shownAt + MinShow);
            f.a = hold ? Mathf.MoveTowards(f.a, 1f, dt / FadeIn) : Mathf.MoveTowards(f.a, 0f, dt / fadeOut);
            fades[id] = f;
            return f.a;
        }
        public static void Reset() { fades.Clear(); }

        static GUIStyle label, keyStyle, glyph;
        static int styleH = -1;
        static readonly Dictionary<string, float> widths = new Dictionary<string, float>();
        static readonly GUIContent tmp = new GUIContent();

        static void Styles()
        {
            if (label != null && styleH == Screen.height) return;
            styleH = Screen.height; widths.Clear(); float u = U;
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22f * u), alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(), margin = new RectOffset() };
            keyStyle = new GUIStyle(label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20f * u) };
            glyph = new GUIStyle(keyStyle) { fontSize = Mathf.RoundToInt(22f * u) };
        }
        static float W(GUIStyle s, string text)
        {
            string k = (s == label ? "l:" : s == keyStyle ? "k:" : "g:") + text;
            if (!widths.TryGetValue(k, out float w)) { tmp.text = text; w = s.CalcSize(tmp).x; widths[k] = w; }
            return w;
        }

        public struct Item { public string key, arrow; public Color arrowColor; public bool bob; }

        /// <summary>Строка подсказки. x — левый край (если center — середина экрана), y — верх, a — прозрачность. Пункты: клавиша + стрелка; подпись — после них.</summary>
        public static void Row(float x, bool center, float y, float a, string text, params Item[] items)
        {
            if (a <= 0.003f || Event.current.type != EventType.Repaint) return;
            Styles(); float u = U, h = 48f * u, pad = 14f * u, gap = 8f * u, keyH = 34f * u;
            float width = pad * 2f;
            foreach (var it in items) { width += Mathf.Max(34f * u, W(keyStyle, it.key) + 16f * u) + (it.arrow != null ? gap * 0.5f + 22f * u : 0f) + gap; }
            float tw = string.IsNullOrEmpty(text) ? 0f : W(label, text) + 4f;
            if (tw > 0f) width += tw; else if (items.Length > 0) width -= gap;
            if (center) x = (Screen.width - width) * 0.5f;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f * a); GUI.DrawTexture(new Rect(x, y, width, h), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.14f * a);
            GUI.DrawTexture(new Rect(x, y, width, Mathf.Max(1f, u)), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y + h - Mathf.Max(1f, u), width, Mathf.Max(1f, u)), Texture2D.whiteTexture);
            float cx = x + pad, cy = y + (h - keyH) * 0.5f;
            foreach (var it in items)
            {
                float kw = Mathf.Max(34f * u, W(keyStyle, it.key) + 16f * u);
                GUI.color = new Color(0.2f, 0.22f, 0.26f, a); GUI.DrawTexture(new Rect(cx, cy + 3f * u, kw, keyH - 3f * u), Texture2D.whiteTexture);   // нижняя грань
                GUI.color = new Color(0.93f, 0.945f, 0.957f, a); GUI.DrawTexture(new Rect(cx, cy, kw, keyH - 4f * u), Texture2D.whiteTexture);
                keyStyle.normal.textColor = new Color(0.12f, 0.13f, 0.16f, a); GUI.Label(new Rect(cx, cy, kw, keyH - 4f * u), it.key, keyStyle);
                cx += kw;
                if (it.arrow != null)
                {
                    cx += gap * 0.5f; float by = it.bob ? Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f) * 2f * u : 0f;
                    glyph.normal.textColor = new Color(it.arrowColor.r, it.arrowColor.g, it.arrowColor.b, it.arrowColor.a * a);
                    GUI.Label(new Rect(cx, cy + by, 22f * u, keyH), it.arrow, glyph); cx += 22f * u;
                }
                cx += gap;
            }
            if (tw > 0f)
            {
                var r = new Rect(cx, y, tw + 8f, h);
                label.normal.textColor = new Color(0f, 0f, 0f, 0.7f * a); GUI.Label(new Rect(r.x + 2f * u, r.y + 2f * u, r.width, r.height), text, label);
                label.normal.textColor = new Color(1f, 0.93f, 0.7f, a); GUI.Label(r, text, label);
            }
            GUI.color = old;
        }

        public static readonly Color Bright = new Color(1f, 1f, 1f, 1f), Dim = new Color(1f, 1f, 1f, 0.3f), Moving = new Color(1f, 0.82f, 0.3f, 1f);
    }
}
