using System.Collections.Generic;
using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЛОВУШКА ДЛЯ СТРАЖА уровня «Платформер 01» (2026-11-28; эпизод 6: «активировать ловушку для стража»; план: «плита в
    /// тоннеле роняет решётку»). Клетка-решётка висит над местом дозора; плита (PfPlate) её спускает: падает за dropTime,
    /// стоит down с, плавно поднимается. Кинематический Rigidbody, только MovePosition. Страж внутри следа клетки при её
    /// приземлении — стоит, пока клетка не поднимется. Героя клетка не давит: если герой под ней — висит, пока он не уйдёт.</summary>
    [DefaultExecutionOrder(-85)]
    [RequireComponent(typeof(Rigidbody))]
    public class PfGuardTrap : MonoBehaviour
    {
        public Vector3 size = new Vector3(1.4f, 1.6f, 1.4f);     // след и высота клетки (низ — у корня)
        public float hang = 2.0f, dropTime = 0.5f, down = 90f, riseTime = 2f;
        public enum State { Armed, Drop, Down, Rise }
        public State Now { get; private set; }
        public float DownLeft => Now == State.Down ? down - t : 0f;
        public static readonly List<PfGuardTrap> All = new List<PfGuardTrap>();

        Rigidbody rb; Vector3 ground; float t;

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            ground = rb.position - Vector3.up * hang; ResetTrap();
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ResetTrap()
        {
            Now = State.Armed; t = 0f;
            rb.position = ground + Vector3.up * hang; transform.position = rb.position;
        }

        /// <summary>Плита нажата: падает, если взведена.</summary>
        public void Spring() { if (Now == State.Armed) { Now = State.Drop; t = 0f; } }

        void FixedUpdate() { if (!Arm2Hero.Manual) FixedStep(Time.fixedDeltaTime); }

        public void FixedStep(float dt)
        {
            t += dt;
            switch (Now)
            {
                case State.Drop:
                {
                    float u = Mathf.Clamp01(t / dropTime);
                    if (HeroUnder() && u > 0.3f) { t -= dt; break; }              // под клеткой герой — не давить
                    rb.MovePosition(ground + Vector3.up * hang * (1f - u * u));
                    var g = PfGuard.Live;
                    if (g && Inside(g.Pos) && !g.IsTrapped) g.Trap(down + riseTime * 0.5f + dropTime);   // под падающей клеткой — накрыт
                    if (u >= 1f) { Now = State.Down; t = 0f; }
                    break;
                }
                case State.Down: if (t >= down) { Now = State.Rise; t = 0f; } break;
                case State.Rise:
                {
                    float u = Mathf.Clamp01(t / riseTime);
                    rb.MovePosition(ground + Vector3.up * hang * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * u)));
                    if (u >= 1f) { Now = State.Armed; t = 0f; }
                    break;
                }
            }
        }

        public bool Inside(Vector3 p)
        {
            Vector3 l = p - ground; return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.z * 0.5f;
        }

        bool HeroUnder()
        {
            var h = Arm2Hero.Live; if (!h || !h.body) return false;
            Vector3 l = h.body.Rb.position - ground;
            return Mathf.Abs(l.x) < size.x * 0.5f + 0.2f && Mathf.Abs(l.z) < size.z * 0.5f + 0.2f;
        }
    }
}
