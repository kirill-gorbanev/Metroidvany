using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortress.Hero.Arm2
{
    /// <summary>БЛОК «АВТОХОД» — ДЖОЙСТИК (2026-11-29, третья версия). Автор: «давай всё же попробуем механизм джойстика, только
    /// как тач-инпут — пока нажимаю, то еду вперёд, но и повороты влияют».
    /// ПРАВИЛО: НАЖАЛИ ЛКМ, когда курсор впереди и дальше руки (на margin), — это джойстик, пока ЛКМ не отпустят:
    ///  • герой ползёт ВПЕРЁД, КУДА СМОТРИТ ЛИЦО, всё время, пока держат;
    ///  • место нажатия на экране — центр стика; увели мышь вбок от него — герой поворачивает в ту сторону, чем дальше, тем круче
    ///    (мёртвая зона stickDead, полный поворот на stickRange); вернули к центру — снова прямо;
    ///  • ручные жесты мыши (тяга, поворот на месте) в это время не исполняются: мышь — стик.
    /// Нажали ЛКМ в зоне руки — всё вручную, как без блока (даже если курсор потом уйдёт далеко).
    /// Блок ничего не двигает и своих правил хвата и тяги не имеет — он «виртуальный палец и жест» поверх прежних блоков:
    /// просит тягу «на себя» (autoPull) и поворот курса (autoTurn); рука согнулась до упора — отпускает хват, кисть летит вперёд
    /// (autoAim / autoGoal — точка перед лицом), долетела — берётся снова. Куда кисть ляжет и возьмётся ли — решают прежние блоки.
    /// Не работает: предмет в руке, вис, ПКМ, нажатие за спиной.
    /// История (design/hero_arm_knowledge.md): 1) шёл за курсором на экране — ходил по кругу (камера крутится с телом);
    /// 2) шёл к точке на земле и вставал у неё — автор попросил «пока нажимаю — еду».</summary>
    public class Arm2Auto : MonoBehaviour
    {
        public Arm2Hero hero;

        [Arm2Tune("джойстик: нажатие дальше руки на, м", 0.05f, 1f)]
        [Tooltip("ЛКМ нажата, когда курсор дальше досягаемости руки на столько, — включается джойстик. Ближе — ручное управление.")]
        public float margin = 0.2f;
        [Arm2Tune("джойстик: скорость тяги, м/с", 0.2f, 3f)]
        public float speed = 1.5f;
        [Arm2Tune("джойстик: поворот на полном стике, °/с", 0f, 240f)]
        public float turn = 90f;
        [Arm2Tune("джойстик: мёртвая зона, px", 0f, 80f)]
        [Tooltip("Мышь ближе этого к месту нажатия по горизонтали — едет прямо (px при высоте экрана 1080).")]
        public float stickDead = 15f;
        [Arm2Tune("джойстик: полный поворот на, px", 40f, 500f)]
        public float stickRange = 160f;
        [Tooltip("Рука согнута до упора с этим запасом (м) — пора перехватиться.")]
        public float strokeEnd = 0.03f;
        [Tooltip("Тело медленнее этого (м/с) — перехват (чтобы не отпускать на полном ходу).")]
        public float releaseSpeed = 0.5f;

        /// <summary>ВЫКЛЮЧАТЕЛЬ. Автор 29.11: «фича автодвижения не постоянная и должна легко отключаться — просто метод поверх».
        /// Блок лежит ПОВЕРХ остальных: выключен — ничего не просит, и герой ведёт себя ровно как без него.
        /// Переключается галочкой в F1 или клавишей F2; выбор запоминается между запусками.</summary>
        public static bool Off;
        /// <summary>СХЕМА «КЛАВИШИ» (Arm2Scheme, 08.12): джойстик ведут клавиши — W держит его включённым, KeyStick (−1…+1) — стик.
        /// Работает и при выключенном джойстике мышью; кисть с первого же хвата целится вперёд по лицу, а не в курсор.</summary>
        public static bool KeyDrive; public static float KeyStick;
        const string PrefKey = "Arm2.AutoOff2";
        void Awake() { Off = PlayerPrefs.GetInt(PrefKey, 1) != 0; }
        public static void SetOff(bool off) { Off = off; PlayerPrefs.SetInt(PrefKey, off ? 1 : 0); PlayerPrefs.Save(); }
        // клавиша — через Input System (активен только он): старый Input.GetKeyDown бросал исключение каждый кадр
        void Update() { var kb = Keyboard.current; if (!Arm2Hero.Manual && kb != null && kb.f2Key.wasPressedThisFrame) SetOff(!Off); }
        /// <summary>Джойстик сейчас ведёт героя (тянет или перехватывается).</summary>
        public bool Active { get; private set; }
        /// <summary>Джойстик включён этим нажатием (до отпускания ЛКМ).</summary>
        public bool Armed => armed;
        /// <summary>Сколько перехватов сделал (для замеров).</summary>
        public int Strokes { get; private set; }
        /// <summary>Отклонение стика −1…+1 (плюс — вправо).</summary>
        public float Stick { get; private set; }

        bool armed, released, lastLmb; float freeT; Vector2 stick0;

        /// <summary>Кадр: нажатие ЛКМ далеко впереди включает джойстик; дальше — отклонение мыши от места нажатия.</summary>
        public void FrameStep(Arm2InputFrame f)
        {
            var st = hero.state; var it = hero.intent;
            bool down = f.lmb && !lastLmb; lastLmb = f.lmb;
            if ((Off && !KeyDrive) || !f.lmb || !it || !it.cam || f.screenW <= 0 || f.screenH <= 0 || st.heldItem) { armed = false; Stick = 0f; return; }
            if (KeyDrive) { if (!armed) { armed = true; strokes0 = Strokes; hasHeading = false; } Stick = Mathf.Clamp(KeyStick, -1f, 1f); return; }
            if (down) armed = !f.rmb && !st.gripped && !st.targetHold && PressedFar(f, it);
            if (armed)
            {
                if (down) { stick0 = f.pos; strokes0 = Strokes; hasHeading = false; }
                float dx = (f.pos.x - stick0.x) * (1080f / f.screenH), a = Mathf.Abs(dx);
                Stick = a <= stickDead ? 0f : Mathf.Sign(dx) * Mathf.Clamp01((a - stickDead) / Mathf.Max(1f, stickRange - stickDead));
            }
            else Stick = 0f;
        }

        /// <summary>Точка под курсором впереди и дальше руки на margin? Один луч, только в кадре нажатия.</summary>
        bool PressedFar(Arm2InputFrame f, Arm2Intent it)
        {
            var rb = hero.body.Rb;
            Vector3 c = rb.position, S = it.ShoulderWorld(), face = rb.rotation * Vector3.forward; face.y = 0f;
            if (face.sqrMagnitude < 0.01f) return false;
            face.Normalize();
            Ray ray = it.cam.ViewportPointToRay(new Vector3(f.pos.x / f.screenW, f.pos.y / f.screenH, 0f));
            Vector3 p;
            if (it.FirstSurface(ray, 60f, out RaycastHit hit)) p = hit.point;
            else
            {
                if (ray.direction.y > -0.01f) return false;
                p = ray.GetPoint((c.y - Arm2Body.Height * 0.5f - ray.origin.y) / ray.direction.y);
            }
            Vector3 v = p - S; v.y = 0f; Vector3 fromBody = p - c; fromBody.y = 0f;
            return v.magnitude > it.Reach + margin && Vector3.Dot(fromBody, face) > it.mirrorBand;
        }

        /// <summary>Шаг перед физикой, ПЕРВЫМ из блоков: нажатие и отпускание, которые он просит, читает блок «Хват» на этом же шаге.</summary>
        public void FixedStep(float dt)
        {
            var st = hero.state;
            st.autoPull = 0f; st.autoTurn = 0f; st.autoAim = false; st.autoDrive = false;
            bool off = Off && !KeyDrive;
            if (off || !armed || !st.frame.lmb || st.heldItem) { released = false; Active = false; armed = armed && st.frame.lmb && !off; return; }
            if (st.hanging || st.frame.rmb) { Active = false; return; }      // вис и ПКМ — как без блока (жесты игрока исполняются)
            st.autoDrive = true;                                             // мышь — стик: ручные жесты не исполняются
            // кисть, пока не сцеплена, целится ВПЕРЁД ПО ЛИЦУ — не туда, куда сейчас смотрит курсор (он теперь стик).
            // До первого хвата — как обычно, в точку нажатия: первая посадка кисти там, куда показали.
            var rb = hero.body.Rb;
            Vector3 face = rb.rotation * Vector3.forward; face.y = 0f;
            if ((KeyDrive || Strokes > strokes0) && !st.gripped && face.sqrMagnitude > 0.01f)
            { st.autoAim = true; Vector3 sh = hero.intent.ShoulderWorld(); st.autoGoal = new Vector3(sh.x, rb.position.y - Arm2Body.Height * 0.5f, sh.z) + face.normalized * 3f; }
            if (released)
            {
                // кисть отпущена блоком и летит вперёд. Берёмся, когда долетела и ушла от плеча; не долетает (упёрлась) — через 0.6 с
                // берёмся там, где есть.
                freeT += dt;
                float len = hero.intent.TangentLength(hero.arm.HandPos, st.pullNormal);
                if (st.pendingRelease) { released = false; Active = false; armed = false; return; }       // игрок сам отпустил ЛКМ
                if ((freeT > 0.06f && st.handLag < 0.03f && len > hero.intent.dMin + 0.1f) || freeT > 0.6f)
                { st.pendingPress = true; released = false; }
                return;
            }
            Active = st.gripped;
            if (!Active) return;
            st.autoPull = speed * dt;
            // ДЖОЙСТИК ДЕРЖИТ СВОЙ КУРС (замер: без этого курс сбрасывался при каждом перехвате — за 2 м уплывал на 5°, а поворот
            // на стике давал 14° вместо 80°). Курс запоминается при первом хвате, стик его крутит, тело доворачивается к нему.
            float yaw = hero.body.YawRb(st.yawTarget);
            if (!hasHeading) { heading = yaw; hasHeading = true; }
            heading += Stick * turn * dt;
            heading = yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, heading), -headingLead, headingLead);      // тело упёрлось — курс не убегает
            st.autoTurn = Mathf.DeltaAngle(st.yawTarget, heading);
            // рука согнута до упора — перехват
            float l = hero.intent.TangentLength(hero.arm.HandPos, st.pullNormal);
            Vector3 vel = rb.linearVelocity; vel.y = 0f;
            if (l <= st.pullMin + strokeEnd && vel.magnitude < releaseSpeed)
            { st.pendingRelease = true; released = true; freeT = 0f; Strokes++; st.autoPull = 0f; st.autoTurn = 0f; }
        }
        int strokes0; bool hasHeading; float heading;
        [Tooltip("Курс джойстика не убегает от настоящего курса тела дальше этого (градусы).")]
        public float headingLead = 20f;

        public void ResetAuto() { armed = false; released = false; Active = false; Strokes = 0; strokes0 = 0; freeT = 0f; Stick = 0f; lastLmb = false; hasHeading = false; }
    }
}
