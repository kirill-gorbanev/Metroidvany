using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Hero.Arm2
{
    /// <summary>СХЕМЫ УПРАВЛЕНИЯ (автор 2026-12-08: «давай всё же управление — ещё версий, я хочу кардинально разные, пробовать
    /// проходить локацию; на F1 покажи мне разные настройки»).
    /// «Варианты» в F1 (Arm2Tuning) — это одно и то же управление с разными числами. Схема — ДРУГОЙ СПОСОБ отдавать команды.
    /// Схема ничего не двигает и своих правил хвата и тяги не имеет: она «виртуальный палец» поверх прежних блоков, как Arm2Auto, —
    /// подменяет кадр ввода (держит ЛКМ за игрока) и просит тягу «на себя» (autoPull). Куда ляжет кисть, возьмётся ли, как
    /// поедет тело — решают те же блоки, что и раньше, по тем же правилам.
    ///   0 «Жест»            — как было: ЛКМ держит хват, мышь вниз тянет, вбок поворачивает.
    ///   1 «Держу — тянет»   — ЛКМ держит хват, и рука сама тянет тело к кисти, пока держишь. Мышь вбок — поворот.
    ///   2 «Клик — подтяг»   — клик: кисть берётся в этой точке, подтягивает тело до упора и отпускает сама.
    ///   3 «Клавиши»         — W: ползёт вперёд сам (берётся, тянет, перехватывается), A / D — поворот. Мышь не нужна.
    ///   4 «Джойстик мышью»  — прежний автоход (F2): нажал ЛКМ далеко впереди — ползёт, пока держишь; мышь вбок — поворот.
    /// Выбор и числа схем запоминаются между запусками (PlayerPrefs). Бот и повтор записей идут без схемы (AlsoInSim = false).</summary>
    public static class Arm2Scheme
    {
        public static readonly string[] Names = { "Жест", "Держу — тянет", "Клик — подтяг", "Клавиши W A D", "Джойстик мышью" };
        public static readonly string[] About =
        {
            "Как было. ЛКМ зажата — кисть держит. Мышь вниз — тело к кисти, вверх — от кисти, вбок — поворот.",
            "ЛКМ зажата — кисть держит, и рука сама тянет тело к кисти, пока держишь. Водить мышью вниз не надо. Вбок — поворот. Отпустил — отпустил.",
            "Клик в точку: кисть берётся там, подтягивает тело до упора и сама отпускает. Один клик — один подтяг. Клик во время подтяга — бросить.",
            "W — ползёт вперёд сам: берётся, тянет, перехватывается. A и D — поворот на ходу. Мышь только для камеры и предметов.",
            "Нажал ЛКМ далеко впереди — ползёт вперёд, пока держишь; мышь вбок от места нажатия — поворот. Нажал рядом — обычный жест.",
        };
        public static int Current { get; private set; }
        /// <summary>«Держу — тянет»: скорость тяги, м/с.</summary>
        public static float holdSpeed = 0.8f;
        /// <summary>«Клик — подтяг»: скорость тяги, м/с.</summary>
        public static float clickSpeed = 1.2f;
        /// <summary>Замер: применять схему и в ручном шаге (бот); TestW / TestStick — «клавиши» бота.</summary>
        public static bool AlsoInSim, TestW; public static float TestStick;
        /// <summary>Сколько подтягов сделала схема «Клик» (для замеров).</summary>
        public static int ClickStrokes { get; private set; }

        const string PrefKey = "Arm2.Scheme", PrefHold = "Arm2.Scheme.hold", PrefClick = "Arm2.Scheme.click";
        static bool loaded, clickOn, lastPhys, wWas; static float waitT, gripT;

        static void Load()
        {
            if (loaded) return; loaded = true;
            holdSpeed = PlayerPrefs.GetFloat(PrefHold, holdSpeed); clickSpeed = PlayerPrefs.GetFloat(PrefClick, clickSpeed);
            Select(Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Names.Length - 1), false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { loaded = false; clickOn = false; lastPhys = false; wWas = false; AlsoInSim = false; TestW = false; TestStick = 0f; ClickStrokes = 0; }

        public static void Select(int index, bool remember = true)
        {
            loaded = true;
            Current = Mathf.Clamp(index, 0, Names.Length - 1);
            clickOn = false; wWas = false; Arm2Auto.KeyDrive = false; Arm2Auto.KeyStick = 0f;
            Arm2Auto.SetOff(Current != 4);                       // прежний джойстик мышью — только в своей схеме
            if (remember) { PlayerPrefs.SetInt(PrefKey, Current); PlayerPrefs.Save(); }
        }

        public static void SaveNumbers() { PlayerPrefs.SetFloat(PrefHold, holdSpeed); PlayerPrefs.SetFloat(PrefClick, clickSpeed); PlayerPrefs.Save(); }

        /// <summary>Кадр ввода → кадр, который увидят блоки героя. Зовёт корень перед FrameStep.</summary>
        public static Arm2InputFrame Filter(Arm2Hero hero, Arm2InputFrame f)
        {
            Load();
            bool phys = f.lmb, down = f.lmbDown || (phys && !lastPhys); lastPhys = phys;
            Arm2Auto.KeyDrive = false;
            switch (Current)
            {
                case 2:     // клик — подтяг
                    if (down)
                    {
                        if (clickOn) { clickOn = false; f.lmb = false; f.lmbDown = false; }      // клик во время подтяга — бросить
                        else { clickOn = true; waitT = 0f; gripT = 0f; }
                    }
                    if (clickOn) f.lmb = true;
                    break;
                case 3:     // клавиши
                    var kb = Keyboard.current;
                    bool w = AlsoInSim ? TestW : kb != null && kb.wKey.isPressed;
                    float stick = AlsoInSim ? TestStick : kb != null ? (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f) : 0f;
                    Arm2Auto.KeyDrive = w; Arm2Auto.KeyStick = stick;
                    if (w && !hero.state.heldItem && !phys) { f.lmb = true; if (!wWas) f.lmbDown = true; }
                    wWas = w;
                    break;
            }
            return f;
        }

        /// <summary>Шаг перед физикой, после «Автохода» (он обнуляет просьбы) и до «Хвата» и «Намерения».</summary>
        public static void FixedStep(Arm2Hero hero, float dt)
        {
            var st = hero.state;
            if (Current == 1)
            {
                if (st.gripped && st.frame.lmb && !st.heldItem && !st.frame.rmb)
                {
                    if (st.hanging) st.hangPullUp = true; else st.autoPull += holdSpeed * dt;
                }
            }
            else if (Current == 2 && clickOn)
            {
                if (st.heldItem) { clickOn = false; return; }
                if (!st.gripped)
                {
                    gripT = 0f; waitT += dt;
                    if (waitT > 1.2f) clickOn = false;                       // кисть не взялась (далеко, стена) — клик сгорел
                    return;
                }
                gripT += dt;
                if (st.hanging) st.hangPullUp = true; else st.autoPull += clickSpeed * dt;
                float len = hero.intent.TangentLength(hero.arm.HandPos, st.pullNormal);
                Vector3 v = hero.body.Rb.linearVelocity; v.y = 0f;
                // рука согнута до упора и тело встало — подтяг сделан; не идёт дольше 2.5 с (упёрся) — тоже отпустить
                if ((gripT > 0.15f && len <= st.pullMin + 0.03f && v.magnitude < 0.5f) || gripT > 2.5f) { clickOn = false; ClickStrokes++; }
            }
        }
    }
}
