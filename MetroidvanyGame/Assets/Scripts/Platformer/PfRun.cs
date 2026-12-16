using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Platformer
{
    /// <summary>СОСТОЯНИЕ ЗАБЕГА «Платформер 01»: монеты (2026-11-27), последняя отметка с возвратом к ней и время забега (2026-11-28).
    /// Время идёт с первого нажатия ЛКМ игроком (пока герой лежит — не идёт), стоит в паузе (PfPause) и у бота. Экран финиша — потом. Пока HUD нет — строки в углу.
    /// Возврат к отметке — ЕДИНСТВЕННЫЙ телепорт героя, и только по кнопке игрока (пока клавиша R; потом — пункт паузы).</summary>
    public class PfRun : MonoBehaviour
    {
        static readonly List<PfCoin> coins = new List<PfCoin>();
        static readonly List<PfCheckpoint> visited = new List<PfCheckpoint>();
        public static int Coins { get; private set; }
        public static int CoinsTotal => coins.Count;
        public static PfCheckpoint Last { get; private set; }
        public static int Returns { get; private set; }
        static Vector3 startPos; static float startYaw; static bool hasStart;
        static string toast; static float toastTime; static bool toastOk;
        public static float RunTime { get; private set; }
        public static bool Started { get; private set; }
        public static string Clock(float t) => $"{(int)(t / 60f):00}:{t % 60f:00.0}";

        public static void Register(PfCoin c) { if (!coins.Contains(c)) coins.Add(c); }
        public static void Unregister(PfCoin c) { coins.Remove(c); }
        public static void Take(PfCoin c) { Coins++; }
        /// <summary>Сколько раз попало стрелой (для экрана финиша).</summary>
        public static int Hits { get; private set; }
        public static void Hit() { Hits++; }
        /// <summary>Сколько раз отбросило лазером.</summary>
        public static int Burns { get; private set; }
        public static void Burn() { Burns++; }
        /// <summary>Сколько раз поймал страж.</summary>
        public static int Catches { get; private set; }
        public static void Caught() { Catches++; }
        /// <summary>Сколько раз подбросило батутом.</summary>
        public static int Bounces { get; private set; }
        public static void Bounce() { Bounces++; }

        /// <summary>Новый забег: все монеты на место, счёт в ноль.</summary>
        public static void ResetCoins()
        {
            Coins = 0;
            foreach (var c in coins.ToArray()) if (c) c.ResetCoin();
        }

        /// <summary>Своё ли это (тело героя или звено руки — они не дети героя).</summary>
        public static bool IsHero(Collider c)
        {
            var h = Arm2Hero.Live; if (!h) return false;
            if (armLayer < 0) armLayer = LayerMask.NameToLayer("HeroArm");
            return (h.body && c.attachedRigidbody == h.body.Rb) || c.gameObject.layer == armLayer || c.transform.IsChildOf(h.transform);
        }
        static int armLayer = -1;

        public static void SetCheckpoint(PfCheckpoint cp)
        {
            if (Last) Last.Show(false);
            Last = cp; if (!visited.Contains(cp)) visited.Add(cp);
            cp.Show(true);
        }

        /// <summary>Вернуть героя к последней отметке (или к старту уровня, если отметок ещё не было). Только по действию игрока.</summary>
        public static void ReturnToCheckpoint()
        {
            var h = Arm2Hero.Live; if (!h || !h.body || PfGuard.Carrying) return;   // страж несёт — не вырываться телепортом
            Vector3 p = Last ? Last.spawn : startPos; float yaw = Last ? Last.yaw : startYaw;
            if (!Last && !hasStart) return;
            Vector3 at = p + Vector3.up * (Arm2Body.Height * 0.5f + 0.005f); Quaternion face = Quaternion.Euler(0f, yaw, 0f);
            if (PfClimber.Live) PfClimber.Live.TeleportWith(() => h.PlaceAtStart(at, face));    // альпинист на спине едет с героем
            else h.PlaceAtStart(at, face);
            if (h.cam) h.cam.ResetView();
            Returns++;
        }

        static void Toast(string s, bool ok = false) { toast = s; toastTime = Time.unscaledTime; toastOk = ok; }
        /// <summary>Строка посреди экрана на пару секунд (провал уровня 2 и т. п.).</summary>
        public static void Say(string s, bool ok = false) => Toast(s, ok);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { ResetAll(); }

        /// <summary>Всё в ноль — перед «начать заново» (сцена грузится заново, статика бы осталась).</summary>
        public static void ResetAll()
        {
            coins.Clear(); visited.Clear(); Coins = 0; Last = null; Returns = 0; Hits = 0; Burns = 0; Catches = 0; Bounces = 0; hasStart = false; toast = null; RunTime = 0f; Started = false;
        }

        void Start()
        {
            PfHints.Reset();
            CaptureStart();
        }

        /// <summary>Точка старта для «назад к старту» (поломка робота до первого флажка). Герой может появиться позже Start() — тогда берётся в первом Update; без этого возврат молча не работал.</summary>
        /// <summary>Старт задан снаружи (билд 2: PfOpening переносит героя к первым зацепам) — «назад к старту» возвращает туда же.</summary>
        public static void SetStart(Vector3 ground, float yaw) { startPos = ground; startYaw = yaw; hasStart = true; }

        static void CaptureStart()
        {
            if (hasStart) return;
            var h = Arm2Hero.Live;
            if (h && h.body) { startPos = h.body.Rb.position - Vector3.up * (Arm2Body.Height * 0.5f); startYaw = h.body.Rb.rotation.eulerAngles.y; hasStart = true; }
        }

        void Update()
        {
            CaptureStart();
            if (Arm2Hero.Manual && !PfGuard.Carrying) return;    // бот ведёт героя сам (и пауза — тоже через Manual); страж несёт — время идёт
            var ms = Mouse.current;
            if (!Started && ms != null && ms.leftButton.wasPressedThisFrame) Started = true;
            if (Started && !PfFinish.Done) RunTime += Time.deltaTime;
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) ReturnToCheckpoint();
        }

        public bool coinsHud = true;   // уровень 2 без монет: строку «Монеты» не показывать
        GUIStyle style, small, big;
        int coinsShown = -1, coinsTotalShown = -1, timeShown = -1; string coinsText, timeText;
        void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.85f, 0.88f, 0.9f) } };
                big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            float u = PfHints.U;
            if (coinsHud)
            {   // прежний экран уровней с монетами
                if (Coins != coinsShown || CoinsTotal != coinsTotalShown) { coinsShown = Coins; coinsTotalShown = CoinsTotal; coinsText = $"Монеты {Coins} / {CoinsTotal}"; }
                GUI.Label(new Rect(Screen.width - 330, 12, 320, 34), coinsText, style);
                int tenths = Mathf.FloorToInt(RunTime * 10f); if (tenths != timeShown || timeText == null) { timeShown = tenths; timeText = "Время " + Clock(RunTime); }
                GUI.Label(new Rect(Screen.width - 330, 44, 320, 34), timeText, style);
            }
            else { PfGauges.TopPlates(); PfGauges.Bottom(); }     // Гора 01: деньги/время шильдиками сверху, приборы в нижних углах (макет 2026-12-13)
            // подсказки по контексту: R — только когда есть сохранение на флажке; Esc — всегда, прячется только в самой паузе (автор 2026-12-13)
            float aR = PfHints.Alpha(1, Last != null && !Arm2Hero.Manual);
            PfHints.RowAt(Screen.width - 24f * u, 2, 88f * u, aR, "к отметке", new PfHints.Item { key = "R" });
            float aEsc = PfHints.Alpha(2, !Arm2Hero.Manual);
            if (coinsHud) PfHints.RowAt(24f * u, 0, Screen.height - 64f * u, aEsc, "пауза", new PfHints.Item { key = "Esc" });
            else PfHints.RowAt(24f * u, 0, 88f * u, aEsc, "пауза", new PfHints.Item { key = "Esc" });     // слева под «Деньги», как R справа под «Время»
            // сообщения-события (минимум: срыв, «не взял», «Сдано +N»): та же пластина сверху по центру, выезд 0.25 с, держится 3 с (удача 2.5 с), гаснет 0.35 с
            if (toast != null)
            {
                float t = Time.unscaledTime - toastTime, hold = toastOk ? 2.5f : 3f;
                float a = Mathf.Min(Mathf.Clamp01(t / 0.25f), 1f - Mathf.Clamp01((t - hold) / 0.35f));
                if (a > 0f) PfHints.Msg(PfHints.SlotMsgY, a, toast, toastOk);
            }
        }
    }
}
