using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>РЫЧАГ уровня «Платформер 01» (2026-11-28; эпизод 6: «рычаг открывает дверь вперёд»; автор: «только рычаг, без кубика»).
    /// Рукоять — кинематическое тело на оси у основания (только MoveRotation в шаге физики). Кисть держится за верх ручки (не выше 0.4)
    /// и тянет себя «на себя» — на сколько тело подтянулось к ручке, на столько рукоять поворачивается к герою (degPerMeter).
    /// Довёл до openAt — двери открыты (насовсем), рукоять остаётся опущенной.
    /// Первый вариант был на HingeJoint с лёгким телом — кисть не получала касания с подвижной ручкой («зазор &gt; 12 мм»), бот не открыл.</summary>
    [DefaultExecutionOrder(-65)]
    public class PfLever : MonoBehaviour
    {
        public Rigidbody arm;                  // кинематическая рукоять, корень — на оси
        public Vector3 axis = Vector3.right;   // мировая ось поворота; к герою — отрицательный угол
        public float maxAngle = 80f, openAt = 15f, degPerMeter = 350f;
        public PfDoor[] doors;
        public Renderer handleR; public Material idle, done;
        public Collider handle;
        public bool Opened { get; private set; }
        public float Angle => angle;
        public static readonly List<PfLever> All = new List<PfLever>();
        Quaternion rot0; float angle; bool had; float lastDist;

        void Awake() { if (arm) { arm.isKinematic = true; rot0 = arm.rotation; } }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ResetLever()
        {
            Opened = false; angle = 0f; had = false;
            if (arm) { arm.rotation = rot0; arm.transform.rotation = rot0; }
            if (handleR && idle) handleR.sharedMaterial = idle;
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            if (!arm || !handle) return;
            var h = Arm2Hero.Live;
            bool holding = h && h.state != null && h.state.gripped && handle.bounds.SqrDistance(h.state.gripPoint) < 0.06f * 0.06f;
            if (holding)
            {
                // ход тяги — по длине «плечо–кисть», которую тянет игрок (st.pullLength): тело может уже стоять вплотную к рычагу,
                // а тяга идёт — рычаг поворачивается (по пути тела бот, подойдя сбоку, доводил лишь до 6°)
                float dist = h.state.pullLength;
                if (had && dist < lastDist) angle = Mathf.Min(maxAngle, angle + (lastDist - dist) * degPerMeter);
                lastDist = dist; had = true;
                // поворот — в сторону героя: знак оси выбирается так, чтобы верх рукояти шёл к телу
                arm.MoveRotation(Quaternion.AngleAxis(-angle, axis) * rot0);
            }
            else had = false;
            if (!Opened && angle >= openAt)
            {
                Opened = true;
                if (doors != null) foreach (var dr in doors) if (dr) dr.Open();
                if (handleR && done) handleR.sharedMaterial = done;
            }
        }
    }
}
