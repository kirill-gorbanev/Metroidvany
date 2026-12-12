using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>КАЛИТКА ЗАБОРА у старта «Горы 01» (автор 2026-12-05: «забор с дверцей — дверь открывается только когда рядом
    /// альпинист, робота не выпускает одного»). Створка на петле: кинематический Rigidbody, только MoveRotation.
    /// Альпинист ближе radius к калитке — створка плавно распахивается наружу; ушёл — закрывается. Сам робот её не открывает
    /// (хват и толчок кинематику не двигают). Альпинист — объект сцены с именем climberName (появится отдельным куском).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PfClimberGate : MonoBehaviour
    {
        public Transform climber;
        public string climberName = "Альпинист";
        [Tooltip("Альпинист ближе этого к середине проёма (по горизонтали) — открыто, м.")]
        public float radius = 2f;
        [Tooltip("Середина проёма в локальных осях петли.")]
        public Vector3 doorway = new Vector3(0.7f, 0f, 0f);
        public float openAngle = -100f, time = 1.2f;
        public bool IsOpen => t > 0.98f;
        public float Angle => openAngle * Ease(t);
        public static readonly List<PfClimberGate> All = new List<PfClimberGate>();

        Rigidbody rb; Quaternion closed; Vector3 doorwayWorld; float t, seek;

        static float Ease(float u) => u * u * (3f - 2f * u);

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            closed = rb.rotation; doorwayWorld = transform.TransformPoint(doorway);
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool ClimberNear()
        {
            if (!climber) return false;
            var pc = climber.GetComponent<PfClimber>();      // рэгдолл: корень остаётся, где лежал; где альпинист — по тазу
            Vector3 d = (pc ? pc.Center : climber.position) - doorwayWorld; d.y = 0f;
            return d.magnitude < radius;
        }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            if (!climber && (seek -= dt) <= 0f) { seek = 0.5f; var g = GameObject.Find(climberName); if (g) climber = g.transform; }
            float want = ClimberNear() ? 1f : 0f;
            if (Mathf.Approximately(t, want)) return;
            t = Mathf.MoveTowards(t, want, dt / Mathf.Max(0.05f, time));
            rb.MoveRotation(closed * Quaternion.Euler(0f, Angle, 0f));
        }
    }
}
