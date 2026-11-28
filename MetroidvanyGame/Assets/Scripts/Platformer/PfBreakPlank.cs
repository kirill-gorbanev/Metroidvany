using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЛОМКАЯ ДОСКА МОСТА уровня «Платформер 01» (2026-11-28; эпизод 6: «подвесной мост — может проломиться под тобой,
    /// быстро пропадает из-под ног»; план: «доска под телом трещит и откидывается вниз на петле, через 4 с плавно встаёт»).
    /// Корень — петля по нижнему ближнему ребру доски (кинематический Rigidbody, только MoveRotation в шаге физики), ось z корня —
    /// к свободному концу. Центр тела над доской → трещит creak с (дрожит только вид, коллайдер стоит) → свободный конец уходит
    /// вниз (петля держит) → висит down с → встаёт за riseTime, но только если под ней (в дуге подъёма) нет героя: доска героя не
    /// толкает и сквозь него не проходит. Рука на доске трещать её не заставляет — можно браться за следующую.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class PfBreakPlank : MonoBehaviour
    {
        public Vector3 size = new Vector3(1f, 0.06f, 0.5f);   // x поперёк, y толщина, z вдоль (от петли к свободному концу)
        [Tooltip("Сколько трещит под телом до провала (с). Главная ручка тайминга.")] public float creak = 3f;
        [Tooltip("Сколько висит вниз (с).")] public float down = 4f;
        public float dropTime = 0.45f, riseTime = 1.5f, angle = 88f;
        public Transform look; public Renderer lookR; public Material calm, cracking;

        public static readonly List<PfBreakPlank> All = new List<PfBreakPlank>();
        public enum State { Idle, Creak, Drop, Down, Rise }
        public State Now { get; private set; }
        /// <summary>Сколько ещё в этом состоянии (для бота и подсказок).</summary>
        public float Left => Mathf.Max(0f, Duration(Now) - t);

        Rigidbody rb; Quaternion rot0; Vector3 pos0; float t, a, riseFrom;
        static readonly Collider[] hits = new Collider[16];

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var bc = GetComponent<BoxCollider>(); bc.size = size; bc.center = new Vector3(0f, size.y * 0.5f, size.z * 0.5f);
            rot0 = rb.rotation; pos0 = rb.position;
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        float Duration(State s) => s == State.Creak ? creak : s == State.Drop ? dropTime : s == State.Down ? down : s == State.Rise ? riseTime : 0f;

        /// <summary>Снова целая и на месте — новый прогон бота, «начать заново».</summary>
        public void ResetPlank()
        {
            Now = State.Idle; t = 0f; a = 0f;
            rb.position = pos0; rb.rotation = rot0; transform.SetPositionAndRotation(pos0, rot0);
            Look(false, 0f);
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            t += dt;
            switch (Now)
            {
                case State.Idle: if (BodyOnTop()) Go(State.Creak); break;
                case State.Creak: Look(true, t); if (t >= creak) { Look(false, 0f); Go(State.Drop); } break;
                case State.Drop:
                {
                    float u = Mathf.Clamp01(t / dropTime);
                    a = angle * u * u;                                   // падает с разгоном, как под весом
                    if (u >= 1f) Go(State.Down);
                    break;
                }
                case State.Down: if (t >= down && !HeroInSweep()) { riseFrom = a; Go(State.Rise); } break;
                case State.Rise:
                    if (HeroInSweep()) { t -= dt; break; }               // под доской герой — стоит, пока не уйдёт
                    a = riseFrom * (0.5f + 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(t / riseTime)));
                    if (t >= riseTime) { a = 0f; Go(State.Idle); }
                    break;
            }
            rb.MoveRotation(rot0 * Quaternion.Euler(a, 0f, 0f));
        }

        void Go(State s) { Now = s; t = 0f; }

        /// <summary>Центр тела героя над доской (в её покое), не выше 0.35 над верхом.</summary>
        bool BodyOnTop()
        {
            var h = Arm2Hero.Live; if (!h || !h.body) return false;
            Vector3 l = Quaternion.Inverse(rot0) * (h.body.Rb.position - pos0);
            return Mathf.Abs(l.x) <= size.x * 0.5f && l.z >= 0f && l.z <= size.z && l.y >= size.y && l.y <= size.y + 0.35f;
        }

        /// <summary>Любая часть героя в дуге, по которой доска встаёт (четверть круга под ней в покое).</summary>
        bool HeroInSweep()
        {
            // только под местом доски: не над ним и не над соседней доской — кисть, лежащая на соседней у самой щели, доску не держит
            // (бот ждал её 50 с: кисть на опоре у петли попадала в старый, чуть больший объём)
            float depth = size.z + 0.05f, top = size.y * 0.5f, z0 = 0.02f;
            Vector3 c = pos0 + rot0 * new Vector3(0f, (top - depth) * 0.5f, (z0 + size.z) * 0.5f);
            Vector3 half = new Vector3(size.x * 0.5f, (top + depth) * 0.5f, (size.z - z0) * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(c, half, hits, rot0, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (PfRun.IsHero(hits[i])) return true;
            return false;
        }

        /// <summary>Трещит — дрожит и краснеет только вид (коллайдер на месте, тело не трясёт).</summary>
        void Look(bool on, float time)
        {
            if (lookR && calm && cracking) lookR.sharedMaterial = on ? cracking : calm;
            if (!look) return;
            float k = on ? Mathf.Lerp(0.6f, 2.2f, creak > 0f ? time / creak : 1f) : 0f;   // к концу дрожит сильнее
            look.localRotation = Quaternion.Euler(Mathf.Sin(time * 41f) * k, 0f, Mathf.Sin(time * 33f + 1f) * k * 0.7f);
        }
    }
}
