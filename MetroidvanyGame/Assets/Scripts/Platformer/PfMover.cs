using System.Collections.Generic;
using UnityEngine;
using Fortress.Hero.Arm2;

namespace Fortress.Platformer
{
    /// <summary>ДВИЖУЩАЯСЯ ПЛАТФОРМА уровня «Платформер 01» (2026-11-27). Как Arm2Mover песочницы героя (кинематический Rigidbody,
    /// только MovePosition / MoveRotation в шаге физики — трение везёт стоящего, хват держится), но челнок СТОИТ на концах dwell
    /// секунд: герою с одной рукой нужно ≈ 2–3 с, чтобы перебраться (план: «островки для ожидания»). Ход — по косинусу,
    /// без рывков на разгоне и остановке. Arm2Mover не трогаю — он часть контроллера.</summary>
    [DefaultExecutionOrder(-100)]   // раньше героя (-50), как Arm2Mover
    [RequireComponent(typeof(Rigidbody))]
    public class PfMover : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float travel = 1f, speed = 0.3f, dwell = 3f, phase = 0f, spin = 0f;
        /// <summary>Вертушка с остановками (автор 06.12: «время подобрать пересечения»). Если spinDwell больше нуля — поворот шагами: шаг
        /// занимает spinMove секунд (плавно), потом вертушка СТОИТ spinDwell секунд. Шаги чередуются: spinStepA градусов, spinStepB градусов
        /// (в сумме 360): линия площадок изгибается, и ось вертушки на стоянках по очереди смотрит на левого и на правого соседа.
        /// Направление — по знаку spin. Ноль — крутится непрерывно со скоростью spin.</summary>
        public float spinDwell = 0f, spinMove = 1f, spinStepA = 180f, spinStepB = 180f;
        // ХОД ПО ЗАМКНУТОЙ ЛОМАНОЙ (уровень 2, «платформы по квадрату», 2026-11-29): loop — углы в мире по порядку обхода,
        // loopSpeed — скорость на отрезке, brake — торможение на углах (Df автора: 0 — разворот без замедления, 1 — разгон и
        // торможение по косинусу на весь отрезок). Если loop задан, travel/dwell не используются. Платформы одного квадрата —
        // те же углы и та же фаза, но старт с разных углов (loopStart) — поэтому ходят синхронно.
        public Vector3[] loop; public float loopSpeed = 1f, brake = 0f, cornerPause = 0f; public int loopStart = 0;   // cornerPause — стоит на каждом углу, с
        bool Looping => loop != null && loop.Length >= 2 && loopSpeed > 0f;

        public static readonly List<PfMover> All = new List<PfMover>();
        Rigidbody rb; Vector3 origin; Quaternion rot0; float t;
        public Rigidbody Rb => rb;
        /// <summary>Скорость хода сейчас (без вращения) и «едет ли» — для бота и будущих подсказок.</summary>
        public Vector3 Velocity { get; private set; }
        public bool Moving => Velocity.sqrMagnitude > 1e-4f;
        /// <summary>Сколько ещё стоять на конце (0 — едет).</summary>
        public float DwellLeft
        {
            get
            {
                float tm = MoveTime; if (tm <= 0f || Looping) return 0f;
                float u = Mathf.Repeat(t, 2f * (tm + dwell));
                if (u < dwell) return dwell - u;
                if (u >= dwell + tm && u < 2f * dwell + tm) return 2f * dwell + tm - u;
                return 0f;
            }
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            origin = rb.position; rot0 = rb.rotation; ResetPhase();   // фаза ставится до первого кадра — без скачка в игре
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ResetPhase()
        {
            t = phase; rb.position = Pos(t); rb.rotation = Rot(t); transform.SetPositionAndRotation(rb.position, rb.rotation);
        }

        float MoveTime => travel > 0f && speed > 0f ? travel * Mathf.PI / (2f * speed) : 0f;   // косинус: пиковая скорость = speed

        /// <summary>Время на один отрезок ломаной: при торможении по косинусу пиковая скорость — loopSpeed, отрезок дольше.</summary>
        float MoveLegTime(float len) => len / loopSpeed * (1f + Mathf.Clamp01(brake) * (Mathf.PI * 0.5f - 1f));
        float LegTime(float len) => cornerPause + MoveLegTime(len);   // пауза на углу в начале отрезка + ход

        Vector3 LoopPos(float time)
        {
            int n = loop.Length; float total = 0f;
            for (int i = 0; i < n; i++) total += LegTime(Vector3.Distance(loop[i], loop[(i + 1) % n]));
            float u = Mathf.Repeat(time, total);
            for (int k = 0; k < n; k++)
            {
                int i = (loopStart + k) % n; Vector3 a = loop[i], b = loop[(i + 1) % n];
                float lt = LegTime(Vector3.Distance(a, b));
                if (u <= lt)
                {
                    if (u < cornerPause) return a;                     // микропауза на углу (автор: «0.2 с»)
                    float x = (u - cornerPause) / (lt - cornerPause), df = Mathf.Clamp01(brake);
                    float sCos = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * x);
                    return Vector3.Lerp(a, b, Mathf.Lerp(x, sCos, df));
                }
                u -= lt;
            }
            return loop[loopStart % n];
        }

        Vector3 Pos(float time)
        {
            if (Looping) return LoopPos(time);
            float tm = MoveTime; if (tm <= 0f) return origin;
            float cycle = 2f * (tm + dwell), u = Mathf.Repeat(time, cycle), s;
            if (u < dwell) s = 0f;
            else if (u < dwell + tm) s = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (u - dwell) / tm);
            else if (u < 2f * dwell + tm) s = 1f;
            else s = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (u - 2f * dwell - tm) / tm);
            return origin + axis.normalized * (travel * s);
        }
        Quaternion Rot(float time)
        {
            if (spinDwell <= 0f || Mathf.Abs(spin) < 0.001f) return rot0 * Quaternion.AngleAxis(spin * time, Vector3.up);
            float mt = Mathf.Max(spinMove, 0.01f), h = mt + spinDwell, kf = Mathf.Floor(time / h), u = time - kf * h; int k = (int)kf;
            float pair = spinStepA + spinStepB, start = Mathf.Floor(k * 0.5f) * pair + ((k & 1) == 1 ? spinStepA : 0f), step = (k & 1) == 0 ? spinStepA : spinStepB;
            float a = u < mt ? step * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * u / mt)) : step;
            return rot0 * Quaternion.AngleAxis(Mathf.Sign(spin) * (start + a), Vector3.up);
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            Vector3 p0 = Pos(t); t += dt; Vector3 p1 = Pos(t);
            Velocity = (p1 - p0) / Mathf.Max(dt, 1e-5f);
            if (MoveTime > 0f || Looping) rb.MovePosition(p1);
            if (Mathf.Abs(spin) > 0.001f) rb.MoveRotation(Rot(t));
        }
    }
}
