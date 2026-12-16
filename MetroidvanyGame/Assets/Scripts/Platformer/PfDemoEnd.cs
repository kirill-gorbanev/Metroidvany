using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>КОНЦОВКА ДЕМО (автор 2026-12-12: «я принёс тело — его надо обменять на деньги — и потом финальный экран: „демка закончилась —
    /// вторая часть через месяц“ и ссылки на ютуб, на dtf»). Висит на приёмной (рядом с PfBodyShop). Когда тело сдано и деньги начислены:
    /// пара секунд, чтобы тело улеглось (обычная физика), затем плавное затемнение, время и герой замирают (Time.timeScale 0 и
    /// Arm2Hero.Manual — тот же флаг, что у паузы; контроллер и ввод героя не трогаются, R и Esc при этом мертвы), курсор показывается,
    /// проявляются текст и две кнопки-ссылки. Пустой адрес скрывает свою кнопку. Под ссылками — кнопка «Сыграть ещё раз» (автор 16.12). Ничего сверх: ни счётчиков, ни подсказок, ни «выйти».
    /// Раскладка по спеке дизайнера: единица u = высота экрана / 1080, всё от u.</summary>
    public class PfDemoEnd : MonoBehaviour
    {
        [Header("Адреса кнопок (пусто — кнопка скрыта)")]
        public string youtubeUrl = "";
        public string dtfUrl = "";

        [Header("Тайминг, с")]
        [Tooltip("От сдачи тела до начала затемнения: тело успевает лечь")] public float settle = 2.0f;
        public float fade = 1.6f, textDelay = 0.8f, textIn = 1.0f, buttonsDelay = 0.5f, buttonsIn = 1.0f;

        public static bool Ended { get; private set; }
        PfBodyShop shop; float since = -1f, t;       // since — время с момента сдачи (реальное); t — время с начала затемнения (реальное)
        Texture2D white; GUIStyle title, sub, btn;
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f), Cool = new Color(0.03f, 0.04f, 0.06f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Ended = false; }

        void Awake() { shop = GetComponent<PfBodyShop>(); Ended = false; }       // Ended — статика: после «начать заново» сцена новая, финала ещё не было
        /// <summary>Открыть ссылку (в веб-сборке — новая вкладка); строка в лог — видно в Player.log, что клик дошёл.</summary>
        public static void Open(string url) { url = url == null ? "" : url.Trim(); Debug.Log("[Финал] открываю ссылку: " + url); if (url.Length > 0) Application.OpenURL(url); }
        public string YoutubeUrl => youtubeUrl; public string DtfUrl => dtfUrl;

        void Update()
        {
            if (Ended) { t += Time.unscaledDeltaTime; return; }
            if (!shop || !shop.Delivered) return;
            if (since < 0f) since = 0f;
            since += Time.deltaTime;
            if (since >= settle) Begin();
        }

        void Begin()
        {
            Ended = true; t = 0f;
            Time.timeScale = 0f; Arm2Hero.Manual = true;
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
        }

        void Init()
        {
            white = Texture2D.whiteTexture;
            title = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sub = new GUIStyle(title);
            btn = new GUIStyle { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };     // без стандартной обложки: заливка и рамка рисуются ниже
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void OnGUI()
        {
            if (!Ended) return;
            if (title == null) Init();
            float u = Screen.height / 1080f, W = Screen.width, H = Screen.height;
            GUI.depth = -100;
            // 1. затемнение: холодный, почти чёрный
            float fa = Smooth(t / Mathf.Max(0.01f, fade));
            GUI.color = new Color(Cool.r, Cool.g, Cool.b, fa); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;

            float tt = t - fade - textDelay, ta = Mathf.Clamp01(tt / textIn);
            float bt = tt - textIn * 0f - buttonsDelay, ba = Mathf.Clamp01(bt / buttonsIn);
            bool yt = !string.IsNullOrWhiteSpace(youtubeUrl), dt = !string.IsNullOrWhiteSpace(dtfUrl);
            int n = (yt ? 1 : 0) + (dt ? 1 : 0);
            bool restart = false;

            // 2. текст
            if (ta > 0f)
            {
                float cy = 0.40f * H, bw = 0.8f * W;
                title.fontSize = Mathf.RoundToInt(64f * u); sub.fontSize = Mathf.RoundToInt(40f * u);
                title.normal.textColor = new Color(Gold.r, Gold.g, Gold.b, ta); sub.normal.textColor = new Color(0.85f, 0.9f, 0.95f, ta);
                float h1 = 80f * u, h2 = 56f * u, gap = 16f * u, top = cy - (h1 + gap + h2) * 0.5f;
                GUI.Label(new Rect((W - bw) * 0.5f, top, bw, h1), PfText.T("Демка закончилась."), title);
                GUI.Label(new Rect((W - bw) * 0.5f, top + h1 + gap, bw, Mathf.Max(h2, 0f)), PfText.T("Вторая часть — через месяц"), sub);
            }

            // 3. кнопки-ссылки и «сыграть ещё раз» под ними (кликаются, только когда полностью проявились)
            if (ba > 0f)
            {
                float bwid = 300f * u, bh = 76f * u, gap = 40f * u, total = n * bwid + (n - 1) * gap, x = (W - total) * 0.5f, y = 0.62f * H - bh * 0.5f;
                btn.fontSize = Mathf.RoundToInt(30f * u);
                bool on = ba >= 0.99f; var prev = GUI.enabled; GUI.enabled = on; GUI.color = new Color(1f, 1f, 1f, ba);
                void One(string label, System.Action act)
                {
                    var r = new Rect(x, y, bwid, bh); x += bwid + gap;
                    var hov = on && r.Contains(Event.current.mousePosition); bool down = hov && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
                    btn.normal.textColor = hov ? new Color(1f, 0.95f, 0.7f) : Gold;
                    var rr = down ? new Rect(r.x, r.y + 2f * u, r.width, r.height) : r;
                    var fill = down ? new Color(Gold.r, Gold.g, Gold.b, 0.38f) : hov ? new Color(Gold.r, Gold.g, Gold.b, 0.18f) : new Color(1f, 1f, 1f, 0.05f);
                    GUI.color = new Color(fill.r, fill.g, fill.b, fill.a * ba); GUI.DrawTexture(r, white); GUI.color = new Color(1f, 1f, 1f, ba);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) act();
                    GUI.Label(rr, label, btn);
                    float b2 = Mathf.Max(2f * u, 1f); var edge = new Color(Gold.r, Gold.g, Gold.b, hov ? 1f : 0.55f); GUI.color = new Color(edge.r, edge.g, edge.b, edge.a * ba);
                    GUI.DrawTexture(new Rect(r.x, r.y, r.width, b2), white); GUI.DrawTexture(new Rect(r.x, r.yMax - b2, r.width, b2), white);
                    GUI.DrawTexture(new Rect(r.x, r.y, b2, r.height), white); GUI.DrawTexture(new Rect(r.xMax - b2, r.y, b2, r.height), white);
                    GUI.color = new Color(1f, 1f, 1f, ba);
                }
                if (yt) One("YouTube", () => Open(youtubeUrl)); if (dt) One("DTF", () => Open(dtfUrl));
                x = (W - bwid) * 0.5f; if (n > 0) y += bh + 28f * u;
                One(PfText.T("Сыграть ещё раз"), () => restart = true);
                GUI.color = Color.white; GUI.enabled = prev;
            }
            if (restart) { Debug.Log("[Финал] сыграть ещё раз"); PfPause.RestartRun(); }
        }
    }
}
