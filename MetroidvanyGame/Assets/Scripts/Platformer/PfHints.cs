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

        // ПОЗИЦИИ (макет 2026-12-13, тосты сверху по центру, шаг 60u = строка 40u + зазор 20u — строки не касаются): 0 — сообщения (32u), 1 — крюк F, 2 — радио
        public static float SlotMsgY => 32f * U;
        public static float SlotHookY => 92f * U;
        public static float SlotRadioY => 152f * U;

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

        static GUIStyle label, glyph;
        static int styleH = -1;
        static readonly Dictionary<string, float> widths = new Dictionary<string, float>();
        static readonly Dictionary<string, Texture2D> keyTex = new Dictionary<string, Texture2D>();
        static readonly GUIContent tmp = new GUIContent();

        static void Styles()
        {
            if (label != null && styleH == Screen.height) return;
            styleH = Screen.height; widths.Clear(); float u = U;
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(19f * u), alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(), margin = new RectOffset() };
            glyph = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(17f * u) };
        }
        static float W(GUIStyle s, string text)
        {
            string k = (s == label ? "l:" : "g:") + text;
            if (!widths.TryGetValue(k, out float w)) { tmp.text = text; w = s.CalcSize(tmp).x; widths[k] = w; }
            return w;
        }
        /// <summary>Спрайт клавиши (Xelu, CC0, тёмный набор): Resources/Hints/Keys/{key}.png. Нет файла — null, рисуем текстом.</summary>
        static Texture2D Key(string key)
        {
            if (!keyTex.TryGetValue(key, out var t)) { t = Resources.Load<Texture2D>("Hints/Keys/" + key); keyTex[key] = t; }
            return t;
        }

        /// <summary>Графитовая пластина-шильдик: тень, матовый графит, светлая фаска сверху, тонкая обводка. lamp — полоска-индикатор слева (для сообщений).</summary>
        public static void Plate(Rect r, float a, Color? lamp = null)
        {
            float u = U, b = Mathf.Max(1f, u); var old = GUI.color; var wt = Texture2D.whiteTexture;
            GUI.color = new Color(0f, 0f, 0f, 0.35f * a); GUI.DrawTexture(new Rect(r.x, r.y + 2f * u, r.width, r.height), wt);
            GUI.color = new Color(0.09f, 0.1f, 0.12f, 0.9f * a); GUI.DrawTexture(r, wt);
            GUI.color = new Color(1f, 1f, 1f, 0.16f * a); GUI.DrawTexture(new Rect(r.x, r.y, r.width, b), wt);
            GUI.color = new Color(1f, 1f, 1f, 0.07f * a); GUI.DrawTexture(new Rect(r.x, r.yMax - b, r.width, b), wt); GUI.DrawTexture(new Rect(r.x, r.y, b, r.height), wt); GUI.DrawTexture(new Rect(r.xMax - b, r.y, b, r.height), wt);
            if (lamp.HasValue) { var l = lamp.Value; GUI.color = new Color(l.r, l.g, l.b, a); GUI.DrawTexture(new Rect(r.x, r.y, 3f * u, r.height), wt); }
            GUI.color = old;
        }

        public struct Item { public string key, arrow; public Color arrowColor; public bool bob; }

        /// <summary>Строка подсказки — «шильдик»: графитовая пластина (матовая, фаска 1u), клавиша-спрайт, 1–2 слова. x — левый край (center — середина экрана, right — правый край), y — верх, a — прозрачность.
        /// Выезжает сверху на 16u вместе с появлением (a: 0→1), уходит обратно вверх.</summary>
        public static void Row(float x, bool center, float y, float a, string text, params Item[] items) => RowAt(x, center ? 1 : 0, y, a, text, items);
        /// <summary>Сообщение (событие): та же пластина, без клавиши, слева лампа: оранжевая — неудача, зелёно-серая — удача.</summary>
        public static void Msg(float y, float a, string text, bool ok)
        {
            if (a <= 0.003f || Event.current.type != EventType.Repaint) return;
            text = PfText.T(text);
            Styles(); float u = U, h = 40f * u, w = W(label, text) + 40f * u; y -= (1f - a) * (1f - a) * 16f * u;
            Plate(new Rect((Screen.width - w) * 0.5f, y, w, h), a, ok ? new Color(0.5f, 0.66f, 0.55f) : new Color(0.79f, 0.38f, 0.17f));
            label.normal.textColor = new Color(0.9f, 0.92f, 0.94f, a); GUI.Label(new Rect((Screen.width - w) * 0.5f + 20f * u, y, w, h), text, label);
        }
        public static void RowAt(float x, int mode, float y, float a, string text, params Item[] items)
        {
            if (a <= 0.003f || Event.current.type != EventType.Repaint) return;
            text = PfText.T(text);
            Styles(); float u = U, h = 40f * u, padL = 8f * u, padR = 14f * u, gap = 10f * u, ks = 32f * u;
            y -= (1f - a) * (1f - a) * 16f * u;                       // выезд сверху вниз
            float width = padL + padR;
            foreach (var it in items) width += ks + (it.arrow != null ? 18f * u : 0f) + gap;
            float tw = string.IsNullOrEmpty(text) ? 0f : W(label, text) + 4f;
            if (tw > 0f) width += tw; else if (items.Length > 0) width -= gap;
            if (mode == 1) x = (Screen.width - width) * 0.5f; else if (mode == 2) x -= width;
            var old = GUI.color; Plate(new Rect(x, y, width, h), a);
            float cx = x + padL, cy = y + (h - ks) * 0.5f;
            foreach (var it in items)
            {
                var tex = Key(it.key);
                GUI.color = new Color(1f, 1f, 1f, a);
                if (tex) GUI.DrawTextureWithTexCoords(new Rect(cx, cy, ks, ks), tex, new Rect(0.08f, 0.08f, 0.84f, 0.84f));   // у спрайта поля по краям — обрезаем, клавиша крупнее
                else { label.alignment = TextAnchor.MiddleCenter; GUI.Label(new Rect(cx, cy, ks, ks), it.key, label); label.alignment = TextAnchor.MiddleLeft; }
                cx += ks;
                if (it.arrow != null)
                {
                    float by = it.bob ? Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f) * 2f * u : 0f;
                    glyph.normal.textColor = new Color(it.arrowColor.r, it.arrowColor.g, it.arrowColor.b, it.arrowColor.a * a);
                    GUI.Label(new Rect(cx, cy + by, 18f * u, ks), it.arrow, glyph); cx += 18f * u;
                }
                cx += gap;
            }
            if (tw > 0f)
            {
                var r = new Rect(cx, y, tw + 8f, h);
                label.normal.textColor = new Color(0.9f, 0.92f, 0.94f, a); GUI.Label(r, text, label);
            }
            GUI.color = old;
        }

        public static readonly Color Bright = new Color(0.89f, 0.91f, 0.92f, 1f), Dim = new Color(0.89f, 0.91f, 0.92f, 0.3f), Moving = new Color(0.79f, 0.38f, 0.17f, 1f);   // приглушённый оранжевый, как флажок
    }
}
