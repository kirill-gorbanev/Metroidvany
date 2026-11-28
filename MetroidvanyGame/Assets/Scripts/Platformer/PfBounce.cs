using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>БАТУТ уровня «Платформер 01» (2026-11-28; эпизод 6: «батут с возвышенностью, прыг-скок»; автор: «зона из 3–4
    /// батутов подряд; подкинуло — промахнулся — падаешь чуть ниже уступа (неглубоко), не в яму»).
    /// Прыжка у героя нет — подбрасывает батут: центр тела над батутом, тело почти стоит и кисть отпущена — батут заряжается
    /// charge с (пружина сжимается рисунком), потом даёт телу скорость: вверх up и вперёд по своей оси z forward (импульс к Rigidbody
    /// тела, ForceMode.VelocityChange). Держится рукой — батут ждёт (сустав хвата не даёт лететь).</summary>
    [DefaultExecutionOrder(-75)]
    public class PfBounce : MonoBehaviour
    {
        public Vector2 size = new Vector2(0.8f, 0.6f);        // x, z
        public float charge = 0.5f, up = 3.6f, forward = 1.3f, cooldown = 1.0f;
        public Transform spring; public Renderer padR; public Material calm, charged;
        public static readonly List<PfBounce> All = new List<PfBounce>();
        public bool Charging => t > 0f;
        float t, cool; Vector3 spring0;

        void Awake() { if (spring) spring0 = spring.localScale; }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public void ResetBounce() { t = 0f; cool = 0f; Look(0f); }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        /// <summary>Центр тела над батутом (в его плоскости).</summary>
        public bool Over(Vector3 p) { Vector3 l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.y * 0.5f && l.y > 0f && l.y < 0.35f; }

        public void FixedStep(float dt)
        {
            cool -= dt;
            var h = Arm2Hero.Live;
            bool on = h && h.body && cool <= 0f && Over(h.body.Rb.position) && h.body.Rb.linearVelocity.magnitude < 0.25f && !h.state.gripped;
            t = on ? t + dt : 0f;
            Look(Mathf.Clamp01(t / charge));
            if (on && t >= charge)
            {
                var rb = h.body.Rb;
                Vector3 want = Vector3.up * up + transform.forward * forward;
                rb.AddForce(want - rb.linearVelocity, ForceMode.VelocityChange);
                t = 0f; cool = cooldown; PfRun.Bounce();
            }
        }

        void Look(float k)
        {
            if (spring) spring.localScale = new Vector3(spring0.x, spring0.y * Mathf.Lerp(1f, 0.45f, k), spring0.z);
            if (padR && calm && charged) padR.sharedMaterial = k > 0f ? charged : calm;
        }
    }
}
