using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>МИШЕНЬ-ПУСКАТЕЛЬ уровня «Платформер 01» (2026-11-28; эпизод 6: «по краям мишени, из которых летят стрелы»;
    /// план: «стреляют по такту, видимый замах»). Стреляет каждые period с (своя phase — мишени не в такт друг другу);
    /// за windup с до выстрела центр мишени загорается и стрела выглядывает из жерла — игрок видит, что сейчас полетит.
    /// Стрела летит по прямой (ось z мишени) со скоростью speed. Толчок тела — импульс (а не масса стрелы: стрела в 40 кг тело
    /// не сдвинет): вдоль полёта, чуть вверх и с поворотом — «толкает и переворачивает». Держишься рукой — сустав хвата держит.</summary>
    [DefaultExecutionOrder(-90)]
    public class PfArrowLauncher : MonoBehaviour
    {
        public float period = 5f, phase = 0f, windup = 0.8f, speed = 2.5f;
        [Tooltip("Скорость, которую стрела придаёт телу вдоль полёта (м/с).")] public float push = 2.6f;
        [Tooltip("И вверх (м/с) — тело подскакивает и валится.")] public float lift = 1.2f;
        [Tooltip("Закрутка (рад/с) — «переворачивает».")] public float spin = 10f;
        public Renderer eye; public Material calm, aim;
        public Transform peek;                // стрела-рисунок в жерле: выглядывает при замахе
        public PfArrow[] arrows;

        public static readonly List<PfArrowLauncher> All = new List<PfArrowLauncher>();
        float t; int next;
        /// <summary>Через сколько вылетит следующая стрела.</summary>
        public float TimeToFire => period - Mathf.Repeat(t, period);
        /// <summary>Откуда и куда летит (для бота и подсказок).</summary>
        public Vector3 Mouth => transform.position + transform.forward * 0.12f;
        public Vector3 Dir => transform.forward;

        void Awake() { foreach (var a in arrows) if (a) a.Init(this); ResetLauncher(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ResetLauncher()
        {
            t = phase; foreach (var a in arrows) if (a) a.Hide();
            Look(0f);
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            float before = Mathf.Repeat(t, period); t += dt; float after = Mathf.Repeat(t, period);
            if (after < before) Fire();                                   // перешли через ноль такта
            Look(TimeToFire < windup ? 1f - TimeToFire / windup : 0f);
            foreach (var a in arrows) if (a && a.Now != PfArrow.State.Idle) a.FixedStep(dt);
        }

        void Fire()
        {
            if (arrows == null || arrows.Length == 0) return;
            var a = arrows[next]; next = (next + 1) % arrows.Length;
            a.Launch(Mouth + Dir * 0.2f, Dir, speed);
        }

        /// <summary>Толчок тела: импульс в точке попадания, чтобы тело сдвинуло, подкинуло и закрутило.</summary>
        public void Push(Rigidbody body, Vector3 at, Vector3 dir)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z).normalized;
            body.AddForce((flat * push + Vector3.up * lift) * body.mass, ForceMode.Impulse);
            body.AddTorque(Vector3.Cross(Vector3.up, flat) * spin * body.mass * 0.01f, ForceMode.Impulse);   // ось — поперёк полёта: валит на бок
            PfRun.Hit();
        }

        void Look(float k)
        {
            if (eye && calm && aim) eye.sharedMaterial = k > 0f ? aim : calm;
            if (peek) { peek.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-0.25f, 0.05f, k)); peek.gameObject.SetActive(k > 0f); }
        }
    }
}
